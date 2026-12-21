using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Threading;
using Windows.Foundation;
using Windows.Graphics.Imaging;
using Windows.Media.Ocr;
using Windows.Storage.Streams;

namespace RoR2Companion.LiveSync
{
    /// <summary>
    /// 100% Vanilla (no-mod) real-time screen reader using Windows 10/11 native OCR (Windows.Media.Ocr)
    /// with high-contrast HUD text isolation, Exclusive Fullscreen black-frame detection, and live diagnostics.
    /// </summary>
    public class ScreenScannerService : IDisposable
    {
        [StructLayout(LayoutKind.Sequential)]
        private struct RECT
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct POINT
        {
            public int X;
            public int Y;
        }

        [DllImport("user32.dll")]
        private static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);

        [DllImport("user32.dll")]
        private static extern bool GetClientRect(IntPtr hWnd, out RECT lpRect);

        [DllImport("user32.dll")]
        private static extern bool ClientToScreen(IntPtr hWnd, ref POINT lpPoint);

        [DllImport("user32.dll")]
        private static extern bool IsIconic(IntPtr hWnd);

        private static readonly Regex StageRegex = new Regex(@"(?:stage|est[aá]gio|fase)\s*[:.#-]?\s*(\d{1,2})\b", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private static readonly Regex LevelRegex = new Regex(@"(?:lv|lvl|nv|n[ií]vel|level)\.?\s*[:.#-]?\s*(\d{1,2})\b", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private static readonly Regex TimerRegex = new Regex(@"\b(\d{1,3})\s*[:;]\s*(\d{2})\b", RegexOptions.Compiled);

        private OcrEngine _ocrEngine;
        private Thread _workerThread;
        private volatile bool _running;
        private volatile bool _enabled;
        private volatile bool _gameDetected;
        private volatile bool _blackFrameDetected;
        private string _detectedWindowInfo = "Nao encontrada";
        private string _lastRawOcrPreview = "(nenhum texto OCR lido ainda)";
        private int _tickCounter;

        // Per-item cooldown so a pickup banner staying on screen for 3-4s counts +1 only once
        private readonly Dictionary<string, DateTime> _recentPickups = new Dictionary<string, DateTime>(StringComparer.OrdinalIgnoreCase);

        public event Action<LiveRunSnapshot> SnapshotDetected;
        public event Action<string> DiagnosticLog;

        public bool IsGameWindowDetected { get { return _gameDetected; } }
        public bool IsBlackFrameDetected { get { return _blackFrameDetected; } }
        public bool IsOcrAvailable { get { return _ocrEngine != null; } }
        public string DetectedWindowInfo { get { return _detectedWindowInfo; } }
        public string LastRawOcrPreview { get { return _lastRawOcrPreview; } }

        public ScreenScannerService()
        {
            try
            {
                _ocrEngine = OcrEngine.TryCreateFromUserProfileLanguages();
            }
            catch
            {
                _ocrEngine = null;
            }
        }

        public void SetEnabled(bool enabled)
        {
            _enabled = enabled;
            if (enabled && !_running)
            {
                _running = true;
                _workerThread = new Thread(ScanLoop)
                {
                    IsBackground = true,
                    Name = "RoR2VanillaScreenScanner"
                };
                _workerThread.Start();
            }
        }

        public void TriggerManualScanNow()
        {
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    Rectangle rect;
                    string winDesc;
                    if (!TryFindRoR2Window(out rect, out winDesc))
                    {
                        _gameDetected = false;
                        _detectedWindowInfo = "Nao encontrada (abra o Risk of Rain 2)";
                        EmitDiag("Janela 'Risk of Rain 2' nao encontrada. Abra o jogo e tente novamente (Alt+S).");
                        return;
                    }
                    _gameDetected = true;
                    _detectedWindowInfo = winDesc;
                    PerformScanPass(rect, true);
                }
                catch (Exception ex)
                {
                    EmitDiag("Erro no scan manual: " + ex.Message);
                }
            });
        }

        private void ScanLoop()
        {
            while (_running)
            {
                try
                {
                    if (!_enabled || _ocrEngine == null)
                    {
                        Thread.Sleep(500);
                        continue;
                    }

                    Rectangle gameRect;
                    string winDesc;
                    if (!TryFindRoR2Window(out gameRect, out winDesc))
                    {
                        _gameDetected = false;
                        _blackFrameDetected = false;
                        _detectedWindowInfo = "Nao encontrada";
                        Thread.Sleep(1500);
                        continue;
                    }

                    _gameDetected = true;
                    _detectedWindowInfo = winDesc;
                    _tickCounter++;
                    PerformScanPass(gameRect, false);
                }
                catch { }

                // Fast 550ms cadence so short 3-second item pickup banners are caught reliably
                Thread.Sleep(550);
            }
        }

        private void PerformScanPass(Rectangle gameRect, bool fullDeepScan)
        {
            if (_ocrEngine == null || gameRect.Width < 320 || gameRect.Height < 200)
                return;

            // Capture a single full frame of the game client area (much faster than 4 separate CopyFromScreen calls!)
            using (Bitmap fullFrame = CaptureRegion(gameRect))
            {
                if (fullFrame == null)
                {
                    EmitDiag("Falha ao capturar tela do jogo.");
                    return;
                }

                // Detect Exclusive Fullscreen black frames immediately
                if (IsFrameAllBlack(fullFrame))
                {
                    _blackFrameDetected = true;
                    _lastRawOcrPreview = "FRAME PRETO DETECTADO (Exclusive Fullscreen bloqueou captura GDI)";
                    EmitDiag("CAPTURA PRETA: mude o Risk of Rain 2 para 'Janela sem Bordas (Borderless)' nas opcoes de video!");
                    return;
                }
                _blackFrameDetected = false;

                LiveRunSnapshot snap = new LiveRunSnapshot
                {
                    Source = "VanillaOCR",
                    FullInventoryReplace = false,
                    InRun = true,
                    TimestampUtc = DateTime.UtcNow
                };
                bool anyChange = false;
                List<string> notes = new List<string>();
                List<string> rawSnippets = new List<string>();

                // 1. Bottom-Center Item Pickup Banner (EVERY tick — Y: 72%..98%, X: 20%..80%)
                string pickupText = ReadCropText(fullFrame, 0.20, 0.72, 0.60, 0.26, true);
                if (!string.IsNullOrWhiteSpace(pickupText))
                {
                    rawSnippets.Add("[Banner] " + CleanOneLine(pickupText));
                    string detectedItemId = RoR2InternalMapper.MatchItemFromOcrText(pickupText);
                    if (detectedItemId != null)
                    {
                        DateTime lastSeen;
                        bool onCooldown = _recentPickups.TryGetValue(detectedItemId, out lastSeen)
                            && (DateTime.UtcNow - lastSeen).TotalSeconds < 5.5;
                        if (!onCooldown)
                        {
                            _recentPickups[detectedItemId] = DateTime.UtcNow;
                            snap.AddedItemId = detectedItemId;
                            anyChange = true;
                            notes.Add("+1 " + detectedItemId);
                        }
                    }
                }

                // 2. Top-Right Stage & Timer (every 2nd tick ~1.1s, or deep scan)
                if (fullDeepScan || (_tickCounter % 2 == 0))
                {
                    string trText = ReadCropText(fullFrame, 0.70, 0.00, 0.30, 0.32, true);
                    if (!string.IsNullOrWhiteSpace(trText))
                    {
                        rawSnippets.Add("[TopoDir] " + CleanOneLine(trText));
                        int parsedStage;
                        if (TryParseStage(trText, out parsedStage))
                        {
                            snap.Stage = parsedStage;
                            anyChange = true;
                            notes.Add("Stg " + parsedStage);
                        }

                        int parsedSec;
                        if (TryParseTimerSeconds(trText, out parsedSec))
                        {
                            snap.ElapsedSeconds = parsedSec;
                            anyChange = true;
                            notes.Add(string.Format("{0:00}:{1:00}", parsedSec / 60, parsedSec % 60));
                        }
                    }
                }

                // 3. Bottom-Left Level (every 3rd tick ~1.65s, or deep scan)
                if (fullDeepScan || (_tickCounter % 3 == 0))
                {
                    string blText = ReadCropText(fullFrame, 0.00, 0.72, 0.38, 0.28, true);
                    if (!string.IsNullOrWhiteSpace(blText))
                    {
                        rawSnippets.Add("[BaixoEsq] " + CleanOneLine(blText));
                        int parsedLvl;
                        if (TryParseLevel(blText, out parsedLvl))
                        {
                            snap.Level = parsedLvl;
                            anyChange = true;
                            notes.Add("Nv " + parsedLvl);
                        }
                    }
                }

                // 4. Character Select / Tab Survivor (every 4th tick ~2.2s, or deep scan)
                if (fullDeepScan || (_tickCounter % 4 == 0))
                {
                    string charText = ReadCropText(fullFrame, 0.00, 0.02, 0.48, 0.46, true);
                    if (!string.IsNullOrWhiteSpace(charText) && fullDeepScan)
                        rawSnippets.Add("[Sel] " + CleanOneLine(charText));

                    string svId = RoR2InternalMapper.MatchSurvivorFromOcrText(charText);

                    if (svId == null && fullDeepScan)
                    {
                        // Deep scan: also read center & bottom-right (Tab hover tooltip / skills)
                        string centerText = ReadCropText(fullFrame, 0.12, 0.12, 0.76, 0.60, true);
                        if (!string.IsNullOrWhiteSpace(centerText))
                        {
                            rawSnippets.Add("[Centro] " + CleanOneLine(centerText));
                            svId = RoR2InternalMapper.MatchSurvivorFromOcrText(centerText);
                            if (snap.AddedItemId == null)
                            {
                                string hoveredItem = RoR2InternalMapper.MatchItemFromOcrText(centerText);
                                if (hoveredItem != null)
                                {
                                    snap.AddedItemId = hoveredItem;
                                    anyChange = true;
                                    notes.Add("+1 " + hoveredItem + " (Tab/Hover)");
                                }
                            }
                        }
                    }

                    if (svId != null)
                    {
                        snap.SurvivorId = svId;
                        anyChange = true;
                        notes.Add("Boneco: " + svId);
                    }
                }

                if (rawSnippets.Count > 0)
                {
                    _lastRawOcrPreview = string.Join("  |  ", rawSnippets.ToArray());
                    if (_lastRawOcrPreview.Length > 260)
                        _lastRawOcrPreview = _lastRawOcrPreview.Substring(0, 260) + "...";
                }
                else if (fullDeepScan)
                {
                    _lastRawOcrPreview = "(nenhum texto legivel detectado na captura — verifique se o HUD esta visivel)";
                }

                if (anyChange)
                {
                    snap.StatusMessage = "OCR Vanilla: " + string.Join(" | ", notes.ToArray());
                    if (SnapshotDetected != null) SnapshotDetected(snap);
                }
                else if (fullDeepScan)
                {
                    EmitDiag("Scan manual concluido. Lido: " + _lastRawOcrPreview);
                }
            }
        }

        private string ReadCropText(Bitmap fullFrame, double xPct, double yPct, double wPct, double hPct, bool tryHighContrast)
        {
            int x = Math.Max(0, (int)(fullFrame.Width * xPct));
            int y = Math.Max(0, (int)(fullFrame.Height * yPct));
            int w = Math.Min(fullFrame.Width - x, Math.Max(16, (int)(fullFrame.Width * wPct)));
            int h = Math.Min(fullFrame.Height - y, Math.Max(16, (int)(fullFrame.Height * hPct)));
            if (w <= 8 || h <= 8) return "";

            using (Bitmap crop = fullFrame.Clone(new Rectangle(x, y, w, h), PixelFormat.Format32bppArgb))
            {
                string combined = "";
                if (tryHighContrast)
                {
                    // Pass 1: Isolate bright HUD text (white/yellow/bright rarity text) onto pure white background
                    using (Bitmap hc = BuildHighContrastTextBitmap(crop, 2))
                    {
                        combined = RecognizeBitmap(hc, false);
                    }
                }

                // Pass 2: Raw upscaled crop fallback (catches darker rarity colors or dark text)
                if (string.IsNullOrWhiteSpace(combined))
                {
                    combined = RecognizeBitmap(crop, true);
                }
                return combined;
            }
        }

        /// <summary>
        /// Isolates bright HUD typography (white, gold, bright rarity hues) onto crisp black-on-white
        /// for dramatically higher Windows OCR accuracy over noisy 3D Risk of Rain 2 backgrounds.
        /// </summary>
        public static Bitmap BuildHighContrastTextBitmap(Bitmap src, int scale)
        {
            int w = src.Width;
            int h = src.Height;
            Bitmap mask = new Bitmap(w, h, PixelFormat.Format32bppArgb);

            BitmapData srcData = src.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            BitmapData dstData = mask.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
            try
            {
                int bytes = Math.Abs(srcData.Stride) * h;
                byte[] srcBuf = new byte[bytes];
                byte[] dstBuf = new byte[bytes];
                Marshal.Copy(srcData.Scan0, srcBuf, 0, bytes);

                for (int i = 0; i < bytes; i += 4)
                {
                    byte b = srcBuf[i];
                    byte g = srcBuf[i + 1];
                    byte r = srcBuf[i + 2];
                    int maxC = Math.Max(r, Math.Max(g, b));
                    int lum = (r * 299 + g * 587 + b * 114) / 1000;

                    // Bright HUD text (white, yellow/amber, bright green/cyan/red/purple) -> black ink on white paper
                    bool isTextPixel = (lum >= 175) || (maxC >= 205);
                    byte val = isTextPixel ? (byte)0 : (byte)255;
                    dstBuf[i] = val;
                    dstBuf[i + 1] = val;
                    dstBuf[i + 2] = val;
                    dstBuf[i + 3] = 255;
                }

                Marshal.Copy(dstBuf, 0, dstData.Scan0, bytes);
            }
            finally
            {
                src.UnlockBits(srcData);
                mask.UnlockBits(dstData);
            }

            if (scale <= 1) return mask;

            Bitmap scaled = new Bitmap(w * scale, h * scale, PixelFormat.Format32bppArgb);
            using (Graphics g = Graphics.FromImage(scaled))
            {
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.DrawImage(mask, 0, 0, scaled.Width, scaled.Height);
            }
            mask.Dispose();
            return scaled;
        }

        private static bool IsFrameAllBlack(Bitmap bmp)
        {
            try
            {
                int samples = 0;
                int nonBlack = 0;
                int stepX = Math.Max(1, bmp.Width / 12);
                int stepY = Math.Max(1, bmp.Height / 12);
                for (int x = stepX / 2; x < bmp.Width; x += stepX)
                {
                    for (int y = stepY / 2; y < bmp.Height; y += stepY)
                    {
                        Color c = bmp.GetPixel(x, y);
                        samples++;
                        if (c.R > 6 || c.G > 6 || c.B > 6)
                            nonBlack++;
                    }
                }
                return samples > 0 && nonBlack == 0;
            }
            catch
            {
                return false;
            }
        }

        private static Bitmap CaptureRegion(Rectangle region)
        {
            if (region.Width <= 4 || region.Height <= 4) return null;
            try
            {
                Bitmap bmp = new Bitmap(region.Width, region.Height, PixelFormat.Format32bppArgb);
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    g.CopyFromScreen(region.Left, region.Top, 0, 0, region.Size, CopyPixelOperation.SourceCopy);
                }
                return bmp;
            }
            catch
            {
                return null;
            }
        }

        private static string CleanOneLine(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            return Regex.Replace(s.Trim(), @"\s+", " ");
        }

        public static bool TryParseStage(string text, out int stage)
        {
            stage = 0;
            if (string.IsNullOrEmpty(text)) return false;
            Match m = StageRegex.Match(text);
            if (m.Success && int.TryParse(m.Groups[1].Value, out stage) && stage >= 1 && stage <= 99)
                return true;
            return false;
        }

        public static bool TryParseLevel(string text, out int level)
        {
            level = 0;
            if (string.IsNullOrEmpty(text)) return false;
            Match m = LevelRegex.Match(text);
            if (m.Success && int.TryParse(m.Groups[1].Value, out level) && level >= 1 && level <= 99)
                return true;
            return false;
        }

        public static bool TryParseTimerSeconds(string text, out int seconds)
        {
            seconds = 0;
            if (string.IsNullOrEmpty(text)) return false;
            Match m = TimerRegex.Match(text);
            if (m.Success)
            {
                int mm, ss;
                if (int.TryParse(m.Groups[1].Value, out mm) && int.TryParse(m.Groups[2].Value, out ss))
                {
                    if (mm >= 0 && mm < 600 && ss >= 0 && ss < 60)
                    {
                        seconds = mm * 60 + ss;
                        return true;
                    }
                }
            }
            return false;
        }

        public string RecognizeBitmap(Bitmap bmp, bool upscale2x)
        {
            if (_ocrEngine == null || bmp == null) return "";

            Bitmap prepared = null;
            try
            {
                Bitmap sourceForOcr = bmp;
                if (upscale2x)
                {
                    prepared = new Bitmap(bmp.Width * 2, bmp.Height * 2, PixelFormat.Format32bppArgb);
                    using (Graphics g = Graphics.FromImage(prepared))
                    {
                        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                        g.DrawImage(bmp, 0, 0, prepared.Width, prepared.Height);
                    }
                    sourceForOcr = prepared;
                }

                byte[] pngBytes;
                using (MemoryStream ms = new MemoryStream())
                {
                    sourceForOcr.Save(ms, ImageFormat.Png);
                    pngBytes = ms.ToArray();
                }

                using (InMemoryRandomAccessStream ras = new InMemoryRandomAccessStream())
                {
                    using (DataWriter writer = new DataWriter(ras.GetOutputStreamAt(0)))
                    {
                        writer.WriteBytes(pngBytes);
                        WaitWinRtUint(writer.StoreAsync());
                        writer.DetachStream();
                    }

                    ras.Seek(0);
                    BitmapDecoder decoder = WaitWinRt(BitmapDecoder.CreateAsync(ras));
                    if (decoder == null) return "";

                    using (SoftwareBitmap softBmp = WaitWinRt(decoder.GetSoftwareBitmapAsync()))
                    {
                        if (softBmp == null) return "";
                        OcrResult res = WaitWinRt(_ocrEngine.RecognizeAsync(softBmp));
                        if (res == null) return "";

                        if (res.Lines != null && res.Lines.Count > 0)
                        {
                            List<string> lines = new List<string>();
                            for (int i = 0; i < res.Lines.Count; i++)
                                lines.Add(res.Lines[i].Text);
                            return string.Join("\n", lines.ToArray());
                        }
                        return res.Text ?? "";
                    }
                }
            }
            catch
            {
                return "";
            }
            finally
            {
                if (prepared != null) prepared.Dispose();
            }
        }

        public static bool TryFindRoR2Window(out Rectangle rect)
        {
            string unused;
            return TryFindRoR2Window(out rect, out unused);
        }

        public static bool TryFindRoR2Window(out Rectangle rect, out string windowDesc)
        {
            rect = Rectangle.Empty;
            windowDesc = "Nao encontrada";
            try
            {
                // Fast direct lookup first (avoids scanning 200+ OS processes!)
                Process[] procs = Process.GetProcessesByName("Risk of Rain 2");
                if (procs == null || procs.Length == 0)
                    return false;

                for (int i = 0; i < procs.Length; i++)
                {
                    Process p = procs[i];
                    try
                    {
                        IntPtr hwnd = p.MainWindowHandle;
                        if (hwnd == IntPtr.Zero || IsIconic(hwnd)) continue;

                        // Prefer exact Client Area (excludes titlebar/borders in windowed mode)
                        RECT cr;
                        POINT pt = new POINT { X = 0, Y = 0 };
                        if (GetClientRect(hwnd, out cr) && ClientToScreen(hwnd, ref pt))
                        {
                            int cw = cr.Right - cr.Left;
                            int ch = cr.Bottom - cr.Top;
                            if (cw >= 320 && ch >= 200)
                            {
                                rect = new Rectangle(pt.X, pt.Y, cw, ch);
                                windowDesc = string.Format("Detectada ({0}x{1} em {2},{3})", cw, ch, pt.X, pt.Y);
                                return true;
                            }
                        }

                        RECT wr;
                        if (GetWindowRect(hwnd, out wr))
                        {
                            int w = wr.Right - wr.Left;
                            int h = wr.Bottom - wr.Top;
                            if (w >= 320 && h >= 200)
                            {
                                rect = new Rectangle(wr.Left, wr.Top, w, h);
                                windowDesc = string.Format("Detectada ({0}x{1} em {2},{3})", w, h, wr.Left, wr.Top);
                                return true;
                            }
                        }
                    }
                    catch { }
                }
            }
            catch { }
            return false;
        }

        private static T WaitWinRt<T>(IAsyncOperation<T> op)
        {
            if (op == null) return default(T);
            using (ManualResetEventSlim ev = new ManualResetEventSlim(false))
            {
                op.Completed = delegate { ev.Set(); };
                if (op.Status == AsyncStatus.Started)
                    ev.Wait(1800);
                if (op.Status == AsyncStatus.Completed)
                    return op.GetResults();
                return default(T);
            }
        }

        private static uint WaitWinRtUint(DataWriterStoreOperation op)
        {
            if (op == null) return 0;
            using (ManualResetEventSlim ev = new ManualResetEventSlim(false))
            {
                op.Completed = delegate { ev.Set(); };
                if (op.Status == AsyncStatus.Started)
                    ev.Wait(1500);
                if (op.Status == AsyncStatus.Completed)
                    return op.GetResults();
                return 0;
            }
        }

        private void EmitDiag(string msg)
        {
            if (DiagnosticLog != null) DiagnosticLog(msg);
        }

        public void Dispose()
        {
            _running = false;
            _enabled = false;
        }
    }
}
