using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net.Sockets;
using System.Reflection;
using System.Text;
using System.Threading;
using BepInEx;
using UnityEngine;

namespace RoR2CompanionBridge
{
    /// <summary>
    /// RoR2 Companion Live Bridge v2.0 (Zero compile-time RoR2.dll dependency!).
    /// Compiles ONLY against BepInEx + UnityEngine.CoreModule so BepInEx Chainloader
    /// NEVER hits Newtonsoft.Json / patch assembly mismatch errors when loading.
    /// All RoR2 types are resolved cleanly from the already-loaded RoR2 assembly at runtime.
    /// </summary>
    [BepInPlugin("com.ror2companion.bridge", "RoR2 Companion Live Bridge", "2.8.0")]
    public class RoR2CompanionBridgePlugin : BaseUnityPlugin
    {
        private const string TargetHost = "127.0.0.1";
        private const int TargetPort = 28942;

        private static readonly string BridgeDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "RoR2Companion");
        private static readonly string BridgeFile = Path.Combine(BridgeDir, "live_bridge.json");
        private static readonly string BridgeTmpFile = Path.Combine(BridgeDir, "live_bridge.tmp");
        private static readonly string AssetsRootDir = Path.Combine(BridgeDir, "assets");

        private const BindingFlags AnyMember = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;

        private float _timer;
        private float _fastUiTimer;
        private float _groundScanTimer;
        private bool _lastPausedState;
        private bool _lastPickerOpenState;
        private string _lastPickerSig = "";
        private Component _cachedPickerPanel;
        private string _cachedItemsJson = "[]";
        private string _cachedGroundJson = "[]";
        private readonly HashSet<string> _knownIconFiles = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private static DateTime _lastDiskFallbackUtc = DateTime.MinValue;
        private static readonly Dictionary<Type, Dictionary<string, MemberInfo>> _memberCache = new Dictionary<Type, Dictionary<string, MemberInfo>>();
        private static readonly Dictionary<Type, Dictionary<string, MethodInfo>> _methodCache = new Dictionary<Type, Dictionary<string, MethodInfo>>();

        private class CachedItemMeta
        {
            public object Def;
            public object IndexObj;
            public string JsonPrefix;
        }
        private CachedItemMeta[] _itemMetaCache;
        private readonly object _sendLock = new object();
        private bool _workerRunning;
        private string _pendingJson;
        private bool _ror2Resolved;
        private bool _loggedFirstError;
        private bool _assetsQueued;
        private bool _assetsFinished;
        private readonly Queue<Action> _assetExportQueue = new Queue<Action>();

        // Cached RoR2 reflection handles (resolved once when RoR2 assembly is ready)
        private Assembly _ror2Asm;
        private Type _tRun;
        private Type _tLocalUserManager;
        private Type _tNetworkUser;
        private Type _tCharacterMaster;
        private Type _tCharacterBody;
        private Type _tInventory;
        private Type _tItemCatalog;
        private Type _tItemIndex;
        private Type _tItemDef;
        private Type _tEquipmentCatalog;
        private Type _tEquipmentIndex;
        private Type _tEquipmentDef;
        private Type _tPauseManager;
        private Type _tPauseScreenController;
        private Type _tSurvivorCatalog;
        private Type _tSurvivorIndex;
        private Type _tBodyCatalog;
        private Type _tBodyIndex;
        private Type _tLanguage;
        private Type _tSkillLocator;
        private Type _tGenericPickup;
        private Type _tShopTerminal;
        private Type _tPurchaseInteraction;
        private Type _tPickupPickerPanel;
        private Type _tPickupCatalog;
        private Type _tPickupIndex;
        private Type _tHud;
        private Type _tInstanceTracker;
        private Type _tEventSystem;
        private PropertyInfo _pHudInstances;
        private PropertyInfo _pEventSystemCurrent;
        private MethodInfo _mTrackGenericPickups;
        private MethodInfo _mTrackShopTerminals;
        private float _shopFallbackTimer;

        private MethodInfo _mEncodeToPng;
        private MethodInfo _mGetFirstLocalUser;
        private MethodInfo _mGetString;
        private PropertyInfo _pLanguageEnglish;
        private MethodInfo _mFindLanguageByName;
        private MethodInfo _mLangGetLocalized;
        private object _englishLangObj;
        private MethodInfo _mGetItemDef;
        private MethodInfo _mGetEquipmentDef;
        private MethodInfo _mGetSurvivorDef;
        private MethodInfo _mGetBodyPrefabByIdx;
        private MethodInfo _mFindBodyPrefab;
        private MethodInfo _mFindPickupIndexByItem;
        private MethodInfo _mFindPickupIndexByEquip;
        private MethodInfo _mGetPickupDef;
        private Type _tCanvas;
        private Type _tCanvasGroup;
        private Type _tRawImage;
        private Type _tUiImage;
        private Type _tAddressables;
        private MethodInfo _mAddrLoadSprite;
        private MethodInfo _mAddrLoadTexture2D;
        private MethodInfo _mAddrLoadTexture;
        private MethodInfo _mAddrLoadObject;
        private int _exportedItemIconsCount;
        private bool _loggedSampleItemDiag;
        private MethodInfo _mInvCountEffIdx;
        private MethodInfo _mInvCountEffDef;
        private MethodInfo _mInvCountIdx;
        private MethodInfo _mInvCountDef;
        private MethodInfo _mInvCountPermIdx;
        private PropertyInfo _pRunInstance;
        private PropertyInfo _pItemCount;
        private PropertyInfo _pEquipmentCount;
        private PropertyInfo _pPauseIsPaused;
        private FieldInfo _fPauseIsPaused;
        private FieldInfo _fPauseScreensList;
        private PropertyInfo _pPauseScreensList;
        private PropertyInfo _pSurvivorCount;
        private PropertyInfo _pLocalPlayers;
        private PropertyInfo _pMastersList;
        private object _itemIndexNone;
        private object _equipIndexNone;
        private object _bodyIndexNone;
        private object _pickupIndexNone;

        private struct GroundEntry
        {
            public string InternalName;
            public string DisplayName;
            public string EnglishName;
            public string NameToken;
            public string SourceKind;
            public float Distance;
            public bool Targeted;
        }

        private void Awake()
        {
            try { DontDestroyOnLoad(this.gameObject); } catch { }
            ResolveEncodeToPng();
            Logger.LogInfo("RoR2 Companion Live Bridge v2.0 carregado com sucesso (zero-dependency mode)!");
        }

        private void Update()
        {
            if (!_ror2Resolved)
            {
                TryResolveRoR2Types();
                if (!_ror2Resolved) return;
            }

            // Export official in-game item, equipment, survivor & skill PNGs (max 20 per frame, skips existing)
            ProcessAssetExportTick();

            float dt = Time.unscaledDeltaTime;
            _timer += dt;
            _fastUiTimer += dt;
            _groundScanTimer += dt;
            _shopFallbackTimer += dt;

            bool urgentPush = false;
            if (_fastUiTimer >= 0.05f)
            {
                _fastUiTimer = 0f;
                urgentPush = CheckFastUiStateChange();
            }

            if (!urgentPush && _timer < 0.50f) return;
            _timer = 0f;

            try
            {
                string json = BuildSnapshotJson(urgentPush);
                if (json != null)
                {
                    EnqueueSnapshotSend(json);
                }
            }
            catch (Exception ex)
            {
                if (!_loggedFirstError)
                {
                    _loggedFirstError = true;
                    Logger.LogError("RoR2 Companion Bridge erro no Update: " + ex);
                }
            }
        }

        private void EnqueueSnapshotSend(string json)
        {
            bool startWorker = false;
            lock (_sendLock)
            {
                // Always overwrite with the freshest state so urgent open/close/pause events are NEVER dropped!
                _pendingJson = json;
                if (!_workerRunning)
                {
                    _workerRunning = true;
                    startWorker = true;
                }
            }

            if (startWorker)
            {
                ThreadPool.QueueUserWorkItem(delegate
                {
                    while (true)
                    {
                        string nextJson;
                        lock (_sendLock)
                        {
                            nextJson = _pendingJson;
                            _pendingJson = null;
                            if (nextJson == null)
                            {
                                _workerRunning = false;
                                break;
                            }
                        }
                        try { PostSnapshot(nextJson); } catch { }
                    }
                });
            }
        }

        private bool CheckFastUiStateChange()
        {
            try
            {
                object run = _pRunInstance != null ? _pRunInstance.GetValue(null, null) : null;
                bool inRun = (run != null && !IsUnityNull(run));
                bool paused = IsGamePaused(inRun);

                bool pickerOpen = false;
                string pickerSig = "";

                if (inRun && !paused && _tPickupPickerPanel != null)
                {
                    Component activePanel = FindActivePickerPanel();
                    if (activePanel != null)
                    {
                        object ctrl = GetMemberValue(activePanel, "pickerController");
                        Array opts = (ctrl != null && !IsUnityNull(ctrl)) ? (GetMemberValue(ctrl, "options") as Array) : null;
                        if (opts != null && opts.Length > 0)
                        {
                            pickerOpen = true;
                            object firstIdx = ExtractPickupIndex(opts.GetValue(0));
                            object lastIdx = ExtractPickupIndex(opts.GetValue(opts.Length - 1));
                            pickerSig = opts.Length + ":" + (firstIdx != null ? firstIdx.ToString() : "") + ":" + (lastIdx != null ? lastIdx.ToString() : "");
                        }
                    }
                }

                if (paused != _lastPausedState || pickerOpen != _lastPickerOpenState || !string.Equals(pickerSig, _lastPickerSig, StringComparison.Ordinal))
                {
                    _lastPausedState = paused;
                    _lastPickerOpenState = pickerOpen;
                    _lastPickerSig = pickerSig;
                    return true;
                }
            }
            catch { }
            return false;
        }

        private bool IsGamePaused(bool inRun)
        {
            try
            {
                if (_pPauseIsPaused != null)
                {
                    object v = _pPauseIsPaused.GetValue(null, null);
                    if (v is bool && (bool)v) return true;
                }
                if (_fPauseIsPaused != null)
                {
                    object v = _fPauseIsPaused.GetValue(null);
                    if (v is bool && (bool)v) return true;
                }
                if (_pPauseScreensList != null)
                {
                    IList list = _pPauseScreensList.GetValue(null, null) as IList;
                    if (list != null && list.Count > 0) return true;
                }
                if (_fPauseScreensList != null)
                {
                    IList list = _fPauseScreensList.GetValue(null) as IList;
                    if (list != null && list.Count > 0) return true;
                }
                if (inRun && Time.timeScale <= 0.001f)
                {
                    return true;
                }
            }
            catch { }
            return false;
        }

        private Component FindActivePickerPanel()
        {
            if (_tPickupPickerPanel == null) return null;

            // 1. O(1) fast check on cached open panel (zero scene scan!)
            if (_cachedPickerPanel != null && !IsUnityNull(_cachedPickerPanel))
            {
                if (IsPanelVisible(_cachedPickerPanel))
                    return _cachedPickerPanel;
                _cachedPickerPanel = null;
            }

            // 2. O(1) check on currently selected UI element's parent chain (RoR2 auto-selects picker button on open!)
            try
            {
                if (_pEventSystemCurrent != null)
                {
                    object es = _pEventSystemCurrent.GetValue(null, null);
                    if (es != null && !IsUnityNull(es))
                    {
                        GameObject sel = GetMemberValue(es, "currentSelectedGameObject") as GameObject;
                        if (sel != null)
                        {
                            Component found = sel.GetComponentInParent(_tPickupPickerPanel);
                            if (found != null && IsPanelVisible(found))
                            {
                                _cachedPickerPanel = found;
                                return found;
                            }
                        }
                    }
                }
            }
            catch { }

            // 3. Tiny O(HUD) check inside RoR2.UI.HUD.readOnlyInstanceList (scans ~20 HUD children instead of 50,000 scene objects!)
            try
            {
                if (_pHudInstances != null)
                {
                    IList huds = _pHudInstances.GetValue(null, null) as IList;
                    if (huds != null)
                    {
                        for (int i = 0; i < huds.Count; i++)
                        {
                            Component hud = huds[i] as Component;
                            if (hud == null) continue;
                            GameObject mainUi = GetMemberValue(hud, "mainUIPanel") as GameObject;
                            Component found = mainUi != null
                                ? mainUi.GetComponentInChildren(_tPickupPickerPanel, false)
                                : hud.GetComponentInChildren(_tPickupPickerPanel, false);
                            if (found != null && IsPanelVisible(found))
                            {
                                _cachedPickerPanel = found;
                                return found;
                            }
                        }
                        return null;
                    }
                }
            }
            catch { }

            // 4. Last-resort fallback only if HUD type could not be resolved
            UnityEngine.Object[] panels = UnityEngine.Object.FindObjectsOfType(_tPickupPickerPanel);
            for (int i = 0; i < panels.Length; i++)
            {
                Component panel = panels[i] as Component;
                if (panel != null && IsPanelVisible(panel))
                {
                    _cachedPickerPanel = panel;
                    return panel;
                }
            }
            return null;
        }

        private bool IsPanelVisible(Component panel)
        {
            if (panel == null || !panel.gameObject.activeInHierarchy) return false;
            if (_tCanvasGroup != null)
            {
                Component cg = panel.GetComponentInParent(_tCanvasGroup);
                if (cg != null && GetFloat(cg, "alpha", 1f) <= 0.05f) return false;
            }
            return true;
        }

        private void TryResolveRoR2Types()
        {
            try
            {
                if (_ror2Asm == null)
                {
                    Assembly[] all = AppDomain.CurrentDomain.GetAssemblies();
                    for (int i = 0; i < all.Length; i++)
                    {
                        if (string.Equals(all[i].GetName().Name, "RoR2", StringComparison.OrdinalIgnoreCase))
                        {
                            _ror2Asm = all[i];
                            break;
                        }
                    }
                }
                if (_ror2Asm == null) return;

                _tRun = _ror2Asm.GetType("RoR2.Run");
                _tLocalUserManager = _ror2Asm.GetType("RoR2.LocalUserManager");
                _tNetworkUser = _ror2Asm.GetType("RoR2.NetworkUser");
                _tCharacterMaster = _ror2Asm.GetType("RoR2.CharacterMaster");
                _tCharacterBody = _ror2Asm.GetType("RoR2.CharacterBody");
                _tInventory = _ror2Asm.GetType("RoR2.Inventory");
                _tItemCatalog = _ror2Asm.GetType("RoR2.ItemCatalog");
                _tItemIndex = _ror2Asm.GetType("RoR2.ItemIndex");
                _tItemDef = _ror2Asm.GetType("RoR2.ItemDef");
                _tEquipmentCatalog = _ror2Asm.GetType("RoR2.EquipmentCatalog");
                _tEquipmentIndex = _ror2Asm.GetType("RoR2.EquipmentIndex");
                _tEquipmentDef = _ror2Asm.GetType("RoR2.EquipmentDef");
                _tPauseManager = _ror2Asm.GetType("RoR2.PauseManager");
                _tPauseScreenController = _ror2Asm.GetType("RoR2.UI.PauseScreenController");
                _tSurvivorCatalog = _ror2Asm.GetType("RoR2.SurvivorCatalog");
                _tSurvivorIndex = _ror2Asm.GetType("RoR2.SurvivorIndex");
                _tBodyCatalog = _ror2Asm.GetType("RoR2.BodyCatalog");
                _tBodyIndex = _ror2Asm.GetType("RoR2.BodyIndex");
                _tLanguage = _ror2Asm.GetType("RoR2.Language");
                _tSkillLocator = _ror2Asm.GetType("RoR2.SkillLocator");
                _tGenericPickup = _ror2Asm.GetType("RoR2.GenericPickupController");
                _tShopTerminal = _ror2Asm.GetType("RoR2.ShopTerminalBehavior");
                _tPurchaseInteraction = _ror2Asm.GetType("RoR2.PurchaseInteraction");
                _tPickupPickerPanel = _ror2Asm.GetType("RoR2.UI.PickupPickerPanel");
                _tPickupCatalog = _ror2Asm.GetType("RoR2.PickupCatalog");
                _tPickupIndex = _ror2Asm.GetType("RoR2.PickupIndex");
                _tHud = _ror2Asm.GetType("RoR2.UI.HUD");
                _tInstanceTracker = _ror2Asm.GetType("RoR2.InstanceTracker");
                _tEventSystem = Type.GetType("UnityEngine.EventSystems.EventSystem, UnityEngine.UI");

                if (_tHud != null)
                    _pHudInstances = _tHud.GetProperty("readOnlyInstanceList", AnyMember);
                if (_tEventSystem != null)
                    _pEventSystemCurrent = _tEventSystem.GetProperty("current", AnyMember);

                if (_tInstanceTracker != null)
                {
                    MethodInfo[] itMethods = _tInstanceTracker.GetMethods(BindingFlags.Public | BindingFlags.Static);
                    for (int i = 0; i < itMethods.Length; i++)
                    {
                        if (itMethods[i].Name == "GetInstancesList" && itMethods[i].IsGenericMethodDefinition && itMethods[i].GetParameters().Length == 0)
                        {
                            if (_tGenericPickup != null)
                                try { _mTrackGenericPickups = itMethods[i].MakeGenericMethod(_tGenericPickup); } catch { }
                            if (_tShopTerminal != null)
                                try { _mTrackShopTerminals = itMethods[i].MakeGenericMethod(_tShopTerminal); } catch { }
                            break;
                        }
                    }
                }

                if (_tRun == null || _tLocalUserManager == null || _tItemCatalog == null || _tInventory == null)
                    return;

                _pRunInstance = _tRun.GetProperty("instance", AnyMember);
                _mGetFirstLocalUser = _tLocalUserManager.GetMethod("GetFirstLocalUser", AnyMember, null, Type.EmptyTypes, null);
                _mGetString = _tLanguage != null ? _tLanguage.GetMethod("GetString", AnyMember, null, new Type[] { typeof(string) }, null) : null;
                if (_tLanguage != null)
                {
                    _pLanguageEnglish = _tLanguage.GetProperty("english", AnyMember);
                    _mFindLanguageByName = _tLanguage.GetMethod("FindLanguageByName", AnyMember, null, new Type[] { typeof(string) }, null);
                    _mLangGetLocalized = _tLanguage.GetMethod("GetLocalizedStringByToken", AnyMember, null, new Type[] { typeof(string) }, null);
                }

                _pItemCount = _tItemCatalog.GetProperty("itemCount", AnyMember);
                _mGetItemDef = _tItemIndex != null ? _tItemCatalog.GetMethod("GetItemDef", AnyMember, null, new Type[] { _tItemIndex }, null) : null;

                _pEquipmentCount = _tEquipmentCatalog != null ? _tEquipmentCatalog.GetProperty("equipmentCount", AnyMember) : null;
                _mGetEquipmentDef = (_tEquipmentCatalog != null && _tEquipmentIndex != null)
                    ? _tEquipmentCatalog.GetMethod("GetEquipmentDef", AnyMember, null, new Type[] { _tEquipmentIndex }, null) : null;

                if (_tPauseManager != null)
                {
                    _pPauseIsPaused = _tPauseManager.GetProperty("isPaused", AnyMember);
                    _fPauseIsPaused = _tPauseManager.GetField("isPaused", AnyMember);
                }
                if (_tPauseScreenController != null)
                {
                    _pPauseScreensList = _tPauseScreenController.GetProperty("instancesList", AnyMember);
                    _fPauseScreensList = _tPauseScreenController.GetField("instancesList", AnyMember);
                }

                _pSurvivorCount = _tSurvivorCatalog != null ? _tSurvivorCatalog.GetProperty("survivorCount", AnyMember) : null;
                _mGetSurvivorDef = (_tSurvivorCatalog != null && _tSurvivorIndex != null)
                    ? _tSurvivorCatalog.GetMethod("GetSurvivorDef", AnyMember, null, new Type[] { _tSurvivorIndex }, null) : null;

                _mGetBodyPrefabByIdx = (_tBodyCatalog != null && _tBodyIndex != null)
                    ? _tBodyCatalog.GetMethod("GetBodyPrefab", AnyMember, null, new Type[] { _tBodyIndex }, null) : null;
                _mFindBodyPrefab = _tBodyCatalog != null
                    ? _tBodyCatalog.GetMethod("FindBodyPrefab", AnyMember, null, new Type[] { typeof(string) }, null) : null;

                _mGetPickupDef = (_tPickupCatalog != null && _tPickupIndex != null)
                    ? _tPickupCatalog.GetMethod("GetPickupDef", AnyMember, null, new Type[] { _tPickupIndex }, null) : null;
                _mFindPickupIndexByItem = (_tPickupCatalog != null && _tItemIndex != null)
                    ? _tPickupCatalog.GetMethod("FindPickupIndex", AnyMember, null, new Type[] { _tItemIndex }, null) : null;
                _mFindPickupIndexByEquip = (_tPickupCatalog != null && _tEquipmentIndex != null)
                    ? _tPickupCatalog.GetMethod("FindPickupIndex", AnyMember, null, new Type[] { _tEquipmentIndex }, null) : null;

                _tCanvas = Type.GetType("UnityEngine.Canvas, UnityEngine.UIModule");
                _tCanvasGroup = Type.GetType("UnityEngine.CanvasGroup, UnityEngine.UIModule");
                _tRawImage = Type.GetType("UnityEngine.UI.RawImage, UnityEngine.UI");
                _tUiImage = Type.GetType("UnityEngine.UI.Image, UnityEngine.UI");
                ResolveAddressablesLoader();

                _pLocalPlayers = _tNetworkUser != null ? _tNetworkUser.GetProperty("readOnlyLocalPlayersList", AnyMember) : null;
                _pMastersList = _tCharacterMaster != null ? _tCharacterMaster.GetProperty("readOnlyInstancesList", AnyMember) : null;

                if (_tItemIndex != null)
                {
                    _mInvCountEffIdx = _tInventory.GetMethod("GetItemCountEffective", AnyMember, null, new Type[] { _tItemIndex }, null);
                    _mInvCountIdx = _tInventory.GetMethod("GetItemCount", AnyMember, null, new Type[] { _tItemIndex }, null);
                    _mInvCountPermIdx = _tInventory.GetMethod("GetItemCountPermanent", AnyMember, null, new Type[] { _tItemIndex }, null);
                    try { _itemIndexNone = Enum.Parse(_tItemIndex, "None"); } catch { _itemIndexNone = Enum.ToObject(_tItemIndex, -1); }
                }
                if (_tItemDef != null)
                {
                    _mInvCountEffDef = _tInventory.GetMethod("GetItemCountEffective", AnyMember, null, new Type[] { _tItemDef }, null);
                    _mInvCountDef = _tInventory.GetMethod("GetItemCount", AnyMember, null, new Type[] { _tItemDef }, null);
                }
                if (_tEquipmentIndex != null)
                {
                    try { _equipIndexNone = Enum.Parse(_tEquipmentIndex, "None"); } catch { _equipIndexNone = Enum.ToObject(_tEquipmentIndex, -1); }
                }
                if (_tBodyIndex != null)
                {
                    try { _bodyIndexNone = Enum.Parse(_tBodyIndex, "None"); } catch { _bodyIndexNone = Enum.ToObject(_tBodyIndex, -1); }
                }
                if (_tPickupIndex != null)
                {
                    FieldInfo fNone = _tPickupIndex.GetField("none", AnyMember);
                    if (fNone != null) _pickupIndexNone = fNone.GetValue(null);
                }

                _ror2Resolved = true;
                Logger.LogInfo(string.Format(
                    "RoR2 Companion Bridge v2.0 conectado ao RoR2.dll! (EffIdx={0}, CntIdx={1}, PNG={2})",
                    _mInvCountEffIdx != null, _mInvCountIdx != null, _mEncodeToPng != null));
            }
            catch (Exception ex)
            {
                if (!_loggedFirstError)
                {
                    _loggedFirstError = true;
                    Logger.LogError("RoR2 Companion Bridge erro ao resolver RoR2: " + ex);
                }
            }
        }

        private void EnsureItemMetaCache()
        {
            if (_itemMetaCache != null || _pItemCount == null || _mGetItemDef == null || _tItemIndex == null) return;
            try
            {
                int totalDefs = Convert.ToInt32(_pItemCount.GetValue(null, null));
                if (totalDefs <= 0) return;

                CachedItemMeta[] cache = new CachedItemMeta[totalDefs];
                for (int i = 0; i < totalDefs; i++)
                {
                    object idx = Enum.ToObject(_tItemIndex, i);
                    object def = _mGetItemDef.Invoke(null, new object[] { idx });
                    if (def == null || IsUnityNull(def)) continue;

                    string internalName = SafeInternalName(def);
                    string disp = SafeItemDisplayName(def, internalName);
                    string eng = SafeItemEnglishName(def);
                    string tok = SafeNameToken(def);

                    string prefix = "{\"internalName\":\"" + EscapeJson(internalName)
                        + "\",\"displayName\":\"" + EscapeJson(disp)
                        + "\",\"englishName\":\"" + EscapeJson(eng)
                        + "\",\"nameToken\":\"" + EscapeJson(tok)
                        + "\",\"count\":";

                    cache[i] = new CachedItemMeta
                    {
                        Def = def,
                        IndexObj = idx,
                        JsonPrefix = prefix
                    };
                }
                _itemMetaCache = cache;
            }
            catch { }
        }

        private string BuildSnapshotJson(bool isUrgentUiPush)
        {
            object run = _pRunInstance != null ? _pRunInstance.GetValue(null, null) : null;
            if (run == null || IsUnityNull(run))
            {
                _cachedItemsJson = "[]";
                _cachedGroundJson = "[]";
                _cachedPickerPanel = null;
                string lobbyBody, lobbyDisp;
                ReadLobbySelectedSurvivor(out lobbyBody, out lobbyDisp);
                return "{\"inRun\":false,\"isPaused\":false,\"bodyName\":\"" + EscapeJson(lobbyBody)
                    + "\",\"survivorDisplayName\":\"" + EscapeJson(lobbyDisp)
                    + "\",\"level\":1,\"stage\":1,\"drones\":0,\"elapsedSeconds\":0,\"liveStats\":{\"hasBody\":false},\"items\":[],\"groundItems\":[],\"activeSelection\":{\"isOpen\":false,\"title\":\"\",\"options\":[]}}";
            }

            object localUser = _mGetFirstLocalUser != null ? _mGetFirstLocalUser.Invoke(null, null) : null;
            if (localUser == null) return null;

            object master = GetMemberValue(localUser, "cachedMaster");
            if (master == null || IsUnityNull(master)) return null;

            object body = InvokeNoArg(master, "GetBody");
            if (IsUnityNull(body)) body = null;

            string bodyName = "";
            string displayName = "";
            int level = 1;

            if (body != null)
            {
                UnityEngine.Object uo = body as UnityEngine.Object;
                bodyName = uo != null ? (uo.name ?? "") : "";
                string token = GetMemberValue(body, "baseNameToken") as string;
                if (!string.IsNullOrEmpty(token)) displayName = TranslateToken(token);
                level = Mathf.Max(1, Mathf.FloorToInt(GetFloat(body, "level", 1f)));
            }
            else
            {
                GameObject bp = GetMemberValue(master, "bodyPrefab") as GameObject;
                if (bp != null) bodyName = bp.name ?? "";
            }

            int stage = Mathf.Max(1, GetInt(run, "stageClearCount", 0) + 1);
            int elapsed = Mathf.Max(0, Mathf.FloorToInt(InvokeFloat(run, "GetRunStopwatch", 0f)));
            int drones = CountOwnedMinions(master);
            bool paused = IsGamePaused(true);

            StringBuilder sb = new StringBuilder(2048);
            sb.Append("{");
            sb.Append("\"inRun\":true,");
            sb.Append("\"isPaused\":").Append(paused ? "true" : "false").Append(",");
            sb.Append("\"bodyName\":\"").Append(EscapeJson(bodyName)).Append("\",");
            sb.Append("\"survivorDisplayName\":\"").Append(EscapeJson(displayName)).Append("\",");
            sb.Append("\"level\":").Append(level).Append(",");
            sb.Append("\"stage\":").Append(stage).Append(",");
            sb.Append("\"drones\":").Append(drones).Append(",");
            sb.Append("\"elapsedSeconds\":").Append(elapsed).Append(",");

            // 0. Exact Real-Time CharacterBody Stats
            AppendLiveStatsJson(sb, body, master);
            sb.Append(",");

            // 1. Inventory items (zero-allocation cached metadata + O(owned) itemAcquisitionOrder; skipped on urgent Command push!)
            if (!isUrgentUiPush)
            {
                EnsureItemMetaCache();
                object inv = GetMemberValue(master, "inventory");
                if (inv != null && !IsUnityNull(inv) && _itemMetaCache != null)
                {
                    StringBuilder isb = new StringBuilder(512);
                    isb.Append("[");
                    bool first = true;

                    IList acqOrder = GetMemberValue(inv, "itemAcquisitionOrder") as IList;
                    if (acqOrder != null)
                    {
                        for (int i = 0; i < acqOrder.Count; i++)
                        {
                            int idxInt = Convert.ToInt32(acqOrder[i]);
                            if (idxInt < 0 || idxInt >= _itemMetaCache.Length) continue;
                            CachedItemMeta meta = _itemMetaCache[idxInt];
                            if (meta == null) continue;
                            int count = ReadItemCount(inv, meta.Def, meta.IndexObj);
                            if (count <= 0) continue;

                            if (!first) isb.Append(",");
                            first = false;
                            isb.Append(meta.JsonPrefix).Append(count).Append("}");
                        }
                    }
                    else
                    {
                        for (int i = 0; i < _itemMetaCache.Length; i++)
                        {
                            CachedItemMeta meta = _itemMetaCache[i];
                            if (meta == null) continue;
                            int count = ReadItemCount(inv, meta.Def, meta.IndexObj);
                            if (count <= 0) continue;

                            if (!first) isb.Append(",");
                            first = false;
                            isb.Append(meta.JsonPrefix).Append(count).Append("}");
                        }
                    }
                    isb.Append("]");
                    _cachedItemsJson = isb.ToString();
                }
            }
            sb.Append("\"items\":").Append(_cachedItemsJson).Append(",");

            // 2. Nearby ground items, Multishops, Printers (throttled to 1.25s + skipped while picker is open/paused!)
            if (!isUrgentUiPush && !paused && !_lastPickerOpenState && _groundScanTimer >= 1.25f)
            {
                _groundScanTimer = 0f;
                List<GroundEntry> ground = CollectNearbyWorldItems(body);
                StringBuilder gsb = new StringBuilder(256);
                gsb.Append("[");
                for (int i = 0; i < ground.Count; i++)
                {
                    GroundEntry ge = ground[i];
                    if (i > 0) gsb.Append(",");
                    gsb.Append("{\"internalName\":\"").Append(EscapeJson(ge.InternalName)).Append("\",");
                    gsb.Append("\"displayName\":\"").Append(EscapeJson(ge.DisplayName)).Append("\",");
                    gsb.Append("\"englishName\":\"").Append(EscapeJson(ge.EnglishName)).Append("\",");
                    gsb.Append("\"nameToken\":\"").Append(EscapeJson(ge.NameToken)).Append("\",");
                    gsb.Append("\"sourceKind\":\"").Append(EscapeJson(ge.SourceKind)).Append("\",");
                    gsb.Append("\"distance\":").Append(ge.Distance.ToString("0.0", CultureInfo.InvariantCulture)).Append(",");
                    gsb.Append("\"targeted\":").Append(ge.Targeted ? "true" : "false").Append("}");
                }
                gsb.Append("]");
                _cachedGroundJson = gsb.ToString();
            }
            sb.Append("\"groundItems\":").Append(_cachedGroundJson).Append(",");

            // 3. Active Item Selection UI (Void Potential, Command, Shipping Request — hidden immediately when paused!)
            AppendActiveSelectionJson(sb, paused);

            sb.Append("}");
            return sb.ToString();
        }

        private void ReadLobbySelectedSurvivor(out string bodyName, out string displayName)
        {
            bodyName = "";
            displayName = "";
            try
            {
                if (_pLocalPlayers == null || _mGetBodyPrefabByIdx == null) return;
                IList list = _pLocalPlayers.GetValue(null, null) as IList;
                if (list == null || list.Count == 0 || list[0] == null) return;

                object bidx = GetMemberValue(list[0], "bodyIndexPreference");
                if (bidx == null || bidx.Equals(_bodyIndexNone)) return;

                GameObject prefab = _mGetBodyPrefabByIdx.Invoke(null, new object[] { bidx }) as GameObject;
                if (prefab != null)
                {
                    bodyName = prefab.name ?? "";
                    Component cb = _tCharacterBody != null ? prefab.GetComponent(_tCharacterBody) : null;
                    if (cb != null)
                    {
                        string token = GetMemberValue(cb, "baseNameToken") as string;
                        if (!string.IsNullOrEmpty(token)) displayName = TranslateToken(token);
                    }
                }
            }
            catch { }
        }

        private void AppendLiveStatsJson(StringBuilder sb, object body, object master)
        {
            sb.Append("\"liveStats\":{");
            if (body == null)
            {
                sb.Append("\"hasBody\":false}");
                return;
            }

            float baseAtk = GetFloat(body, "baseAttackSpeed", 1.0f);
            if (baseAtk < 0.01f) baseAtk = 1.0f;
            float atkPct = (GetFloat(body, "attackSpeed", baseAtk) / baseAtk) * 100.0f;

            float baseMov = GetFloat(body, "baseMoveSpeed", 7.0f);
            if (baseMov < 0.01f) baseMov = 7.0f;
            float movPct = (GetFloat(body, "moveSpeed", baseMov) / baseMov) * 100.0f;

            float crit = GetFloat(body, "crit", 1.0f);
            float critMult = GetFloat(body, "critMultiplier", 2.0f);
            if (critMult < 0.5f) critMult = 2.0f;
            float bleed = GetFloat(body, "bleedChance", 0.0f);
            float armor = GetFloat(body, "armor", 0.0f);
            float maxHp = GetFloat(body, "maxHealth", 110.0f);
            float maxShield = GetFloat(body, "maxShield", 0.0f);
            float dmg = GetFloat(body, "damage", 12.0f);
            int luck = master != null ? Mathf.RoundToInt(GetFloat(master, "luck", 0.0f)) : 0;
            int extraJumps = Mathf.Max(0, GetInt(body, "maxJumpCount", 1) - 1);

            CultureInfo invC = CultureInfo.InvariantCulture;
            sb.Append("\"hasBody\":true,");
            sb.Append("\"attackSpeedPct\":").Append(atkPct.ToString("0.0", invC)).Append(",");
            sb.Append("\"moveSpeedPct\":").Append(movPct.ToString("0.0", invC)).Append(",");
            sb.Append("\"critChance\":").Append(crit.ToString("0.0", invC)).Append(",");
            sb.Append("\"critMultiplier\":").Append(critMult.ToString("0.00", invC)).Append(",");
            sb.Append("\"bleedChance\":").Append(bleed.ToString("0.0", invC)).Append(",");
            sb.Append("\"armor\":").Append(armor.ToString("0.0", invC)).Append(",");
            sb.Append("\"maxHealth\":").Append(maxHp.ToString("0.0", invC)).Append(",");
            sb.Append("\"maxShield\":").Append(maxShield.ToString("0.0", invC)).Append(",");
            sb.Append("\"damage\":").Append(dmg.ToString("0.0", invC)).Append(",");
            sb.Append("\"luck\":").Append(luck).Append(",");
            sb.Append("\"extraJumps\":").Append(extraJumps);
            sb.Append("}");
        }

        private List<GroundEntry> CollectNearbyWorldItems(object body)
        {
            List<GroundEntry> results = new List<GroundEntry>();
            if (body == null) return results;

            Vector3 playerPos = GetVector3(body, "corePosition", Vector3.zero);
            Ray aimRay = new Ray(playerPos, Vector3.forward);
            bool hasAimRay = false;
            try
            {
                object ib = GetMemberValue(body, "inputBank");
                if (ib != null && !IsUnityNull(ib))
                {
                    object r = InvokeNoArg(ib, "GetAimRay");
                    if (r is Ray) { aimRay = (Ray)r; hasAimRay = true; }
                }
                else if (Camera.main != null)
                {
                    aimRay = new Ray(Camera.main.transform.position, Camera.main.transform.forward);
                    hasAimRay = true;
                }
            }
            catch { }

            float bestTargetDot = 0.94f;
            int bestTargetIndex = -1;

            // A) Dropped items on ground (O(K) via InstanceTracker — NEVER full-scene FindObjectsOfType!)
            if (_tGenericPickup != null)
            {
                try
                {
                    IList pickups = _mTrackGenericPickups != null
                        ? (_mTrackGenericPickups.Invoke(null, null) as IList)
                        : null;
                    if (pickups != null)
                    {
                        for (int i = 0; i < pickups.Count; i++)
                        {
                            Component c = pickups[i] as Component;
                            if (c == null) continue;
                            float dist = Vector3.Distance(playerPos, c.transform.position);
                            if (dist > 22f) continue;

                            object def = ResolveItemDefFromPickup(ExtractPickupIndex(c));
                            if (def == null) continue;

                            string iname = SafeInternalName(def);
                            results.Add(new GroundEntry
                            {
                                InternalName = iname,
                                DisplayName = SafeItemDisplayName(def, iname),
                                EnglishName = SafeItemEnglishName(def),
                                NameToken = SafeNameToken(def),
                                SourceKind = "Chao",
                                Distance = dist,
                                Targeted = false
                            });

                            if (hasAimRay && dist <= 18f)
                            {
                                Vector3 dir = (c.transform.position - aimRay.origin).normalized;
                                float dot = Vector3.Dot(aimRay.direction.normalized, dir);
                                if (dot > bestTargetDot) { bestTargetDot = dot; bestTargetIndex = results.Count - 1; }
                            }
                        }
                    }
                }
                catch { }
            }

            // B) Multishops, Printers, Cauldrons (O(K) via InstanceTracker; ultra-rare fallback only if untracked)
            if (_tShopTerminal != null)
            {
                try
                {
                    IList shops = _mTrackShopTerminals != null
                        ? (_mTrackShopTerminals.Invoke(null, null) as IList)
                        : null;
                    if ((shops == null || shops.Count == 0) && _shopFallbackTimer >= 3.0f)
                    {
                        _shopFallbackTimer = 0f;
                        shops = UnityEngine.Object.FindObjectsOfType(_tShopTerminal);
                    }

                    if (shops != null)
                    {
                        for (int i = 0; i < shops.Count; i++)
                        {
                            Component shop = shops[i] as Component;
                            if (shop == null) continue;
                            if (IsShopPurchased(shop) || GetBool(shop, "pickupIndexIsHidden", false)) continue;

                            float dist = Vector3.Distance(playerPos, shop.transform.position);
                            if (dist > 18f) continue;

                            object pidx = InvokeNoArg(shop, "CurrentPickupIndex");
                            if (pidx == null) pidx = ExtractPickupIndex(InvokeNoArg(shop, "CurrentPickup"));
                            if (pidx == null) pidx = ExtractPickupIndex(shop);

                            object def = ResolveItemDefFromPickup(pidx);
                            if (def == null) continue;

                            string kind = "Multishop";
                            string sname = (shop.name ?? "").ToLowerInvariant();
                            if (sname.Contains("duplicator") || sname.Contains("printer")) kind = "Printer";
                            else if (sname.Contains("cauldron") || sname.Contains("lunar")) kind = "Bazaar";

                            string iname = SafeInternalName(def);
                            results.Add(new GroundEntry
                            {
                                InternalName = iname,
                                DisplayName = SafeItemDisplayName(def, iname),
                                EnglishName = SafeItemEnglishName(def),
                                NameToken = SafeNameToken(def),
                                SourceKind = kind,
                                Distance = dist,
                                Targeted = false
                            });

                            if (hasAimRay && dist <= 15f)
                            {
                                Vector3 dir = (shop.transform.position + Vector3.up * 1.2f - aimRay.origin).normalized;
                                float dot = Vector3.Dot(aimRay.direction.normalized, dir);
                                if (dot > bestTargetDot) { bestTargetDot = dot; bestTargetIndex = results.Count - 1; }
                            }
                        }
                    }
                }
                catch { }
            }

            if (bestTargetIndex >= 0 && bestTargetIndex < results.Count)
            {
                GroundEntry t = results[bestTargetIndex];
                t.Targeted = true;
                results[bestTargetIndex] = t;
            }

            results.Sort(delegate(GroundEntry a, GroundEntry b)
            {
                if (a.Targeted != b.Targeted) return a.Targeted ? -1 : 1;
                return a.Distance.CompareTo(b.Distance);
            });
            if (results.Count > 8) results.RemoveRange(8, results.Count - 8);
            return results;
        }

        private void AppendActiveSelectionJson(StringBuilder sb, bool isPaused)
        {
            sb.Append("\"activeSelection\":{");
            if (!isPaused && _tPickupPickerPanel != null)
            {
                try
                {
                    Component panel = FindActivePickerPanel();
                    if (panel != null)
                    {
                        object ctrl = GetMemberValue(panel, "pickerController");
                        if (ctrl != null && !IsUnityNull(ctrl))
                        {
                            Array opts = GetMemberValue(ctrl, "options") as Array;
                            if (opts != null && opts.Length > 0)
                            {
                                List<Component> uiButtons = ExtractPickerButtons(panel);
                                Camera uiCam = FindCanvasCamera(panel);
                                float scrW = Screen.width > 0 ? (float)Screen.width : 1920f;
                                float scrH = Screen.height > 0 ? (float)Screen.height : 1080f;

                                List<object> defs = new List<object>();
                                List<Rect> rects = new List<Rect>();
                                int visibleBtnIdx = 0;
                                bool hasEquipments = false;

                                for (int i = 0; i < opts.Length; i++)
                                {
                                    object opt = opts.GetValue(i);
                                    if (opt == null) continue;
                                    bool avail = GetBool(opt, "available", true);
                                    Component btn = (visibleBtnIdx < uiButtons.Count) ? uiButtons[visibleBtnIdx] : null;
                                    if (btn != null) visibleBtnIdx++;
                                    if (!avail) continue;

                                    bool isEquip;
                                    object def = ResolvePickupDefObject(ExtractPickupIndex(opt), out isEquip);
                                    if (def == null) continue;
                                    if (isEquip) hasEquipments = true;

                                    Rect normRect = ComputeNormalizedScreenRect(btn, uiCam, scrW, scrH);
                                    defs.Add(def);
                                    rects.Add(normRect);

                                    // Bonus: if this item/equipment PNG isn't exported yet, harvest it straight from the button UI!
                                    TryHarvestIconFromButton(btn, def);
                                }

                                if (defs.Count > 0)
                                {
                                    UnityEngine.Object uctrl = ctrl as UnityEngine.Object;
                                    string cname = uctrl != null ? (uctrl.name ?? "").ToLowerInvariant() : "";
                                    string title = hasEquipments ? "Artifact of Command (Equip)" : "Selecao de Itens";
                                    if (!hasEquipments)
                                    {
                                        if (defs.Count > 6 || cname.Contains("command")) title = "Artifact of Command";
                                        else if (cname.Contains("void") || cname.Contains("option")) title = "Void Potential / Escolha";
                                        else if (cname.Contains("scrap")) title = "Scrapper";
                                    }

                                    CultureInfo invC = CultureInfo.InvariantCulture;
                                    sb.Append("\"isOpen\":true,");
                                    sb.Append("\"title\":\"").Append(EscapeJson(title)).Append("\",");
                                    sb.Append("\"options\":[");
                                    for (int i = 0; i < defs.Count; i++)
                                    {
                                        string iname = SafeInternalName(defs[i]);
                                        string disp = SafeItemDisplayName(defs[i], iname);
                                        string eng = SafeItemEnglishName(defs[i]);
                                        string tok = SafeNameToken(defs[i]);
                                        Rect nr = rects[i];
                                        if (i > 0) sb.Append(",");
                                        sb.Append("{\"internalName\":\"").Append(EscapeJson(iname)).Append("\",");
                                        sb.Append("\"displayName\":\"").Append(EscapeJson(disp)).Append("\",");
                                        sb.Append("\"englishName\":\"").Append(EscapeJson(eng)).Append("\",");
                                        sb.Append("\"nameToken\":\"").Append(EscapeJson(tok)).Append("\",");
                                        sb.Append("\"count\":1,");
                                        sb.Append("\"xPct\":").Append(nr.x.ToString("0.0000", invC)).Append(",");
                                        sb.Append("\"yPct\":").Append(nr.y.ToString("0.0000", invC)).Append(",");
                                        sb.Append("\"wPct\":").Append(nr.width.ToString("0.0000", invC)).Append(",");
                                        sb.Append("\"hPct\":").Append(nr.height.ToString("0.0000", invC)).Append("}");
                                    }
                                    sb.Append("]}");
                                    return;
                                }
                            }
                        }
                    }
                }
                catch { }
            }
            sb.Append("\"isOpen\":false,\"title\":\"\",\"options\":[]}");
        }

        // ================= OFFICIAL IN-GAME TEXTURE EXPORTER =================
        private void ResolveEncodeToPng()
        {
            try
            {
                Type ic = Type.GetType("UnityEngine.ImageConversion, UnityEngine.ImageConversionModule");
                if (ic != null) _mEncodeToPng = ic.GetMethod("EncodeToPNG", new Type[] { typeof(Texture2D) });
                if (_mEncodeToPng == null) _mEncodeToPng = typeof(Texture2D).GetMethod("EncodeToPNG", Type.EmptyTypes);
            }
            catch { }
        }

        private void ProcessAssetExportTick()
        {
            if (_assetsFinished || _mEncodeToPng == null || !_ror2Resolved) return;

            if (!_assetsQueued)
            {
                int ic = _pItemCount != null ? Convert.ToInt32(_pItemCount.GetValue(null, null)) : 0;
                int sc = _pSurvivorCount != null ? Convert.ToInt32(_pSurvivorCount.GetValue(null, null)) : 0;
                if (ic <= 0 || sc <= 0) return;
                _assetsQueued = true;
                EnqueueAllAssetExports(ic, sc);
                return;
            }

            int budget = 20;
            while (budget > 0 && _assetExportQueue.Count > 0)
            {
                Action job = _assetExportQueue.Dequeue();
                try { job(); } catch { }
                budget--;
            }

            if (_assetExportQueue.Count == 0)
            {
                _assetsFinished = true;
                TouchExportDoneMarker();
                Logger.LogInfo(string.Format("RoR2 Companion: exportacao concluida ({0} itens exportados) em {1}", _exportedItemIconsCount, AssetsRootDir));
            }
        }

        private static readonly string AssetsVersionTag = "v2.5";

        private void TouchExportDoneMarker()
        {
            try
            {
                if (!Directory.Exists(AssetsRootDir)) Directory.CreateDirectory(AssetsRootDir);
                File.WriteAllText(Path.Combine(AssetsRootDir, "export_done.txt"), AssetsVersionTag + "|" + DateTime.UtcNow.ToString("O"));
            }
            catch { }
        }

        private void EnqueueAllAssetExports(int itemCount, int svCount)
        {
            string itemsDir = Path.Combine(AssetsRootDir, "items");
            string survivorsDir = Path.Combine(AssetsRootDir, "survivors");
            string skillsDir = Path.Combine(AssetsRootDir, "skills");
            try
            {
                Directory.CreateDirectory(itemsDir);
                Directory.CreateDirectory(survivorsDir);
                Directory.CreateDirectory(skillsDir);
            }
            catch { return; }

            // If upgrading from pre-v2.5 (which exported bgIconTexture on white items), force re-export of items once!
            bool forceReexport = true;
            try
            {
                string markerFile = Path.Combine(AssetsRootDir, "export_done.txt");
                if (File.Exists(markerFile))
                {
                    string txt = File.ReadAllText(markerFile);
                    if (txt != null && txt.StartsWith(AssetsVersionTag + "|"))
                        forceReexport = false;
                }
            }
            catch { }

            // 1. Items (save under BOTH internal def.name AND sanitized localized display name so DLC items like Ritual Helmet always match!)
            for (int i = 0; i < itemCount; i++)
            {
                object idx = Enum.ToObject(_tItemIndex, i);
                object def = _mGetItemDef.Invoke(null, new object[] { idx });
                UnityEngine.Object udef = def as UnityEngine.Object;
                if (udef == null || string.IsNullOrEmpty(udef.name)) continue;

                string internalTarget = Path.Combine(itemsDir, SanitizeFileName(udef.name) + ".png");
                string engName = SafeItemEnglishName(def);
                string dispName = !string.IsNullOrEmpty(engName) ? engName : SafeItemDisplayName(def, "");
                string compactDisp = string.IsNullOrEmpty(dispName) ? "" : SanitizeFileName(dispName.Replace(" ", "").Replace("'", "").Replace("-", "").Replace(".", "").Replace(",", ""));
                string dispTarget = (!string.IsNullOrEmpty(compactDisp) && !string.Equals(compactDisp, SanitizeFileName(udef.name), StringComparison.OrdinalIgnoreCase))
                    ? Path.Combine(itemsDir, compactDisp + ".png")
                    : null;

                if (!forceReexport && File.Exists(internalTarget) && (dispTarget == null || File.Exists(dispTarget)))
                    continue;

                object capDef = def;
                object capIdx = idx;
                string capPath1 = internalTarget;
                string capPath2 = dispTarget;
                _assetExportQueue.Enqueue(delegate
                {
                    if (ExportItemIcon(capDef, capIdx, capPath1) && File.Exists(capPath1))
                    {
                        _exportedItemIconsCount++;
                        if (capPath2 != null)
                        {
                            try { File.Copy(capPath1, capPath2, true); } catch { }
                        }
                    }
                });
            }

            // 1B. Equipments (export official in-game PNGs for Command/Catalog equipment cards!)
            if (_pEquipmentCount != null && _mGetEquipmentDef != null && _tEquipmentIndex != null)
            {
                try
                {
                    int eqCount = Convert.ToInt32(_pEquipmentCount.GetValue(null, null));
                    for (int i = 0; i < eqCount; i++)
                    {
                        object eidx = Enum.ToObject(_tEquipmentIndex, i);
                        object edef = _mGetEquipmentDef.Invoke(null, new object[] { eidx });
                        UnityEngine.Object udef = edef as UnityEngine.Object;
                        if (udef == null || string.IsNullOrEmpty(udef.name)) continue;

                        string internalTarget = Path.Combine(itemsDir, SanitizeFileName(udef.name) + ".png");
                        string dispName = SafeItemDisplayName(edef, "");
                        string compactDisp = string.IsNullOrEmpty(dispName) ? "" : SanitizeFileName(dispName.Replace(" ", "").Replace("'", "").Replace("-", "").Replace(".", "").Replace(",", ""));
                        string dispTarget = (!string.IsNullOrEmpty(compactDisp) && !string.Equals(compactDisp, SanitizeFileName(udef.name), StringComparison.OrdinalIgnoreCase))
                            ? Path.Combine(itemsDir, compactDisp + ".png")
                            : null;

                        if (File.Exists(internalTarget) && (dispTarget == null || File.Exists(dispTarget)))
                            continue;

                        object capDef = edef;
                        object capIdx = eidx;
                        string capPath1 = internalTarget;
                        string capPath2 = dispTarget;
                        _assetExportQueue.Enqueue(delegate
                        {
                            if (ExportEquipmentIcon(capDef, capIdx, capPath1) && File.Exists(capPath1))
                            {
                                _exportedItemIconsCount++;
                                if (capPath2 != null)
                                {
                                    try { File.Copy(capPath1, capPath2, true); } catch { }
                                }
                            }
                        });
                    }
                }
                catch { }
            }

            // 2. Survivors + Skills
            if (_mGetSurvivorDef != null && _tSurvivorIndex != null)
            {
                for (int i = 0; i < svCount; i++)
                {
                    object sidx = Enum.ToObject(_tSurvivorIndex, i);
                    object sdef = _mGetSurvivorDef.Invoke(null, new object[] { sidx });
                    if (sdef == null || IsUnityNull(sdef)) continue;
                    GameObject prefab = GetMemberValue(sdef, "bodyPrefab") as GameObject;
                    string cachedName = GetMemberValue(sdef, "cachedName") as string;
                    EnqueueBodyAssets(prefab, cachedName, survivorsDir, skillsDir);
                }
            }

            // 3. Heretic
            if (_mFindBodyPrefab != null)
            {
                try
                {
                    GameObject h = _mFindBodyPrefab.Invoke(null, new object[] { "HereticBody" }) as GameObject;
                    if (h != null) EnqueueBodyAssets(h, "Heretic", survivorsDir, skillsDir);
                }
                catch { }
            }
        }

        private void EnqueueBodyAssets(GameObject bodyPrefab, string cachedName, string survivorsDir, string skillsDir)
        {
            if (bodyPrefab == null || _tCharacterBody == null) return;
            Component body = bodyPrefab.GetComponent(_tCharacterBody);
            if (body == null) return;

            string bodyKey = SanitizeFileName(bodyPrefab.name ?? cachedName ?? "Body");
            string cachedKey = !string.IsNullOrEmpty(cachedName) ? SanitizeFileName(cachedName) : null;
            string dispKey = null;
            try
            {
                string tok = GetMemberValue(body, "baseNameToken") as string;
                if (!string.IsNullOrEmpty(tok))
                {
                    string tr = TranslateToken(tok);
                    if (!string.IsNullOrEmpty(tr)) dispKey = SanitizeFileName(tr);
                }
            }
            catch { }

            string portraitPath = Path.Combine(survivorsDir, bodyKey + ".png");
            Texture pTex = GetMemberValue(body, "portraitIcon") as Texture;
            if (pTex != null)
            {
                Texture capTex = pTex;
                _assetExportQueue.Enqueue(delegate
                {
                    if (!File.Exists(portraitPath)) ExportTextureToPng(capTex, portraitPath, 128);
                    if (File.Exists(portraitPath))
                    {
                        if (!string.IsNullOrEmpty(cachedKey))
                        {
                            string p2 = Path.Combine(survivorsDir, cachedKey + ".png");
                            if (!File.Exists(p2)) try { File.Copy(portraitPath, p2, true); } catch { }
                        }
                        if (!string.IsNullOrEmpty(dispKey))
                        {
                            string p3 = Path.Combine(survivorsDir, dispKey + ".png");
                            if (!File.Exists(p3)) try { File.Copy(portraitPath, p3, true); } catch { }
                        }
                    }
                });
            }

            if (_tSkillLocator != null)
            {
                Component loc = bodyPrefab.GetComponent(_tSkillLocator);
                if (loc != null)
                {
                    EnqueueSkillSlot(GetMemberValue(loc, "primary"), bodyKey, cachedKey, dispKey, "M1", skillsDir);
                    EnqueueSkillSlot(GetMemberValue(loc, "secondary"), bodyKey, cachedKey, dispKey, "M2", skillsDir);
                    EnqueueSkillSlot(GetMemberValue(loc, "utility"), bodyKey, cachedKey, dispKey, "Shift", skillsDir);
                    EnqueueSkillSlot(GetMemberValue(loc, "special"), bodyKey, cachedKey, dispKey, "R", skillsDir);
                }
            }
        }

        private void EnqueueSkillSlot(object slot, string bodyKey, string cachedKey, string dispKey, string slotLabel, string skillsDir)
        {
            if (slot == null || IsUnityNull(slot)) return;
            object fam = GetMemberValue(slot, "skillFamily");
            if (fam == null || IsUnityNull(fam)) return;
            Array variants = GetMemberValue(fam, "variants") as Array;
            if (variants == null || variants.Length == 0) return;

            object firstVar = variants.GetValue(0);
            object sdef = GetMemberValue(firstVar, "skillDef");
            if (sdef == null || IsUnityNull(sdef)) return;
            Sprite sp = GetMemberValue(sdef, "icon") as Sprite;
            if (sp == null || sp.texture == null) return;

            string target = Path.Combine(skillsDir, bodyKey + "_" + slotLabel + ".png");
            Sprite capSp = sp;
            _assetExportQueue.Enqueue(delegate
            {
                if (!File.Exists(target)) ExportSpriteToPng(capSp, target, 96);
                if (File.Exists(target))
                {
                    if (!string.IsNullOrEmpty(cachedKey))
                    {
                        string t2 = Path.Combine(skillsDir, cachedKey + "_" + slotLabel + ".png");
                        if (!File.Exists(t2)) try { File.Copy(target, t2, true); } catch { }
                    }
                    if (!string.IsNullOrEmpty(dispKey))
                    {
                        string t3 = Path.Combine(skillsDir, dispKey + "_" + slotLabel + ".png");
                        if (!File.Exists(t3)) try { File.Copy(target, t3, true); } catch { }
                    }
                }
            });
        }

        private List<Component> ExtractPickerButtons(Component panel)
        {
            List<Component> buttons = new List<Component>();
            try
            {
                object alloc = GetMemberValue(panel, "buttonAllocator");
                if (alloc != null)
                {
                    IList elems = GetMemberValue(alloc, "elements") as IList;
                    if (elems != null && elems.Count > 0)
                    {
                        for (int i = 0; i < elems.Count; i++)
                        {
                            Component c = elems[i] as Component;
                            if (c != null && c.gameObject.activeInHierarchy) buttons.Add(c);
                        }
                        if (buttons.Count > 0) return buttons;
                    }
                }

                Transform container = GetMemberValue(panel, "buttonContainer") as Transform;
                if (container != null)
                {
                    for (int i = 0; i < container.childCount; i++)
                    {
                        Transform ch = container.GetChild(i);
                        if (ch != null && ch.gameObject.activeInHierarchy) buttons.Add(ch);
                    }
                }
            }
            catch { }
            return buttons;
        }

        private Camera FindCanvasCamera(Component panel)
        {
            try
            {
                if (_tCanvas == null || panel == null) return null;
                Component canvas = panel.GetComponentInParent(_tCanvas);
                if (canvas == null) return null;
                object rm = GetMemberValue(canvas, "renderMode");
                // RenderMode.ScreenSpaceOverlay == 0 -> camera is null (world space == screen space)
                if (rm != null && Convert.ToInt32(rm) == 0) return null;
                Camera cam = GetMemberValue(canvas, "worldCamera") as Camera;
                return cam != null ? cam : Camera.main;
            }
            catch { return null; }
        }

        private static Rect ComputeNormalizedScreenRect(Component btn, Camera uiCam, float scrW, float scrH)
        {
            if (btn == null || scrW <= 1f || scrH <= 1f) return new Rect(0, 0, 0, 0);
            try
            {
                RectTransform rt = btn.transform as RectTransform;
                if (rt == null) return new Rect(0, 0, 0, 0);

                Vector3[] corners = new Vector3[4];
                rt.GetWorldCorners(corners);

                float minX = float.MaxValue, minY = float.MaxValue;
                float maxX = float.MinValue, maxY = float.MinValue;
                for (int i = 0; i < 4; i++)
                {
                    Vector3 sp = uiCam != null ? uiCam.WorldToScreenPoint(corners[i]) : corners[i];
                    if (sp.x < minX) minX = sp.x;
                    if (sp.x > maxX) maxX = sp.x;
                    if (sp.y < minY) minY = sp.y;
                    if (sp.y > maxY) maxY = sp.y;
                }

                float w = maxX - minX;
                float h = maxY - minY;
                if (w < 8f || h < 8f) return new Rect(0, 0, 0, 0);

                // Flip Unity bottom-left Y to Windows top-left normalized [0..1]
                float nx = Mathf.Clamp01(minX / scrW);
                float ny = Mathf.Clamp01((scrH - maxY) / scrH);
                float nw = Mathf.Clamp01(w / scrW);
                float nh = Mathf.Clamp01(h / scrH);
                return new Rect(nx, ny, nw, nh);
            }
            catch { return new Rect(0, 0, 0, 0); }
        }

        private void TryHarvestIconFromButton(Component btn, object def)
        {
            if (btn == null || def == null || _mEncodeToPng == null) return;
            try
            {
                string iname = SafeInternalName(def);
                if (string.IsNullOrEmpty(iname)) return;
                if (_knownIconFiles.Contains(iname)) return;

                string itemsDir = Path.Combine(AssetsRootDir, "items");
                string target = Path.Combine(itemsDir, SanitizeFileName(iname) + ".png");
                string engName = SafeItemEnglishName(def);
                string compactEng = string.IsNullOrEmpty(engName) ? "" : SanitizeFileName(engName.Replace(" ", "").Replace("'", "").Replace("-", "").Replace(".", "").Replace(",", ""));
                string target2 = (!string.IsNullOrEmpty(compactEng) && !string.Equals(compactEng, SanitizeFileName(iname), StringComparison.OrdinalIgnoreCase))
                    ? Path.Combine(itemsDir, compactEng + ".png")
                    : null;
                if (File.Exists(target) && (target2 == null || File.Exists(target2)))
                {
                    _knownIconFiles.Add(iname);
                    return;
                }

                if (!Directory.Exists(itemsDir)) Directory.CreateDirectory(itemsDir);

                Texture foundTex = null;
                if (_tRawImage != null)
                {
                    Component[] raws = btn.GetComponentsInChildren(_tRawImage, false);
                    for (int i = 0; i < raws.Length; i++)
                    {
                        Texture t = GetMemberValue(raws[i], "texture") as Texture;
                        if (t != null && t.width >= 32) { foundTex = t; break; }
                    }
                }
                if (foundTex == null && _tUiImage != null)
                {
                    Component[] imgs = btn.GetComponentsInChildren(_tUiImage, false);
                    for (int i = 0; i < imgs.Length; i++)
                    {
                        Sprite sp = GetMemberValue(imgs[i], "sprite") as Sprite;
                        if (sp != null && sp.texture != null && sp.texture.width >= 32)
                        {
                            ExportSpriteToPng(sp, target, 128);
                            if (File.Exists(target))
                            {
                                if (target2 != null) try { File.Copy(target, target2, true); } catch { }
                                _exportedItemIconsCount++;
                                TouchExportDoneMarker();
                            }
                            return;
                        }
                    }
                }
                if (foundTex != null)
                {
                    ExportTextureToPng(foundTex, target, 128);
                    if (File.Exists(target))
                    {
                        if (target2 != null) try { File.Copy(target, target2, true); } catch { }
                        _exportedItemIconsCount++;
                        TouchExportDoneMarker();
                    }
                }
            }
            catch { }
        }

        private void ResolveAddressablesLoader()
        {
            try
            {
                _tAddressables = Type.GetType("UnityEngine.AddressableAssets.Addressables, Unity.Addressables");
                if (_tAddressables == null)
                {
                    Assembly[] all = AppDomain.CurrentDomain.GetAssemblies();
                    for (int i = 0; i < all.Length; i++)
                    {
                        Type found = all[i].GetType("UnityEngine.AddressableAssets.Addressables");
                        if (found != null) { _tAddressables = found; break; }
                    }
                }
                if (_tAddressables != null)
                {
                    MethodInfo[] methods = _tAddressables.GetMethods(BindingFlags.Public | BindingFlags.Static);
                    for (int i = 0; i < methods.Length; i++)
                    {
                        MethodInfo m = methods[i];
                        if (m.Name == "LoadAssetAsync" && m.IsGenericMethodDefinition)
                        {
                            ParameterInfo[] ps = m.GetParameters();
                            if (ps.Length == 1 && ps[0].ParameterType == typeof(object))
                            {
                                _mAddrLoadSprite = m.MakeGenericMethod(typeof(Sprite));
                                _mAddrLoadTexture2D = m.MakeGenericMethod(typeof(Texture2D));
                                _mAddrLoadTexture = m.MakeGenericMethod(typeof(Texture));
                                _mAddrLoadObject = m.MakeGenericMethod(typeof(UnityEngine.Object));
                                break;
                            }
                        }
                    }
                }
            }
            catch { }
        }

        private bool ExportEquipmentIcon(object edef, object equipIdx, string filePath)
        {
            try
            {
                if (TryExportAnyIconMember(edef, filePath)) return true;
                if (_mFindPickupIndexByEquip != null && _mGetPickupDef != null && equipIdx != null)
                {
                    object pidx = _mFindPickupIndexByEquip.Invoke(null, new object[] { equipIdx });
                    if (pidx != null && (_pickupIndexNone == null || !pidx.Equals(_pickupIndexNone)))
                    {
                        object pdef = _mGetPickupDef.Invoke(null, new object[] { pidx });
                        if (pdef != null && TryExportAnyIconMember(pdef, filePath)) return true;
                    }
                }
            }
            catch { }
            return false;
        }

        private bool ExportItemIcon(object def, object itemIdx, string filePath)
        {
            try
            {
                // 1. Scan EVERY field & property on ItemDef whose name contains "icon" (catches _pickupIconReference, pickupIconSpriteReference, pickupIconSprite, etc.)
                if (TryExportAnyIconMember(def, filePath)) return true;

                // 2. Scan EVERY field & property on PickupDef whose name contains "icon"
                if (_mFindPickupIndexByItem != null && _mGetPickupDef != null && itemIdx != null)
                {
                    object pidx = _mFindPickupIndexByItem.Invoke(null, new object[] { itemIdx });
                    if (pidx != null && (_pickupIndexNone == null || !pidx.Equals(_pickupIndexNone)))
                    {
                        object pdef = _mGetPickupDef.Invoke(null, new object[] { pidx });
                        if (pdef != null && TryExportAnyIconMember(pdef, filePath)) return true;
                    }
                }

                // 3. Log full list of icon-related members on CritGlasses if still unresolved
                if (!_loggedSampleItemDiag)
                {
                    UnityEngine.Object uo = def as UnityEngine.Object;
                    string nm = uo != null ? uo.name : "";
                    if (nm == "CritGlasses" || nm == "Syringe" || nm == "Hoof")
                    {
                        _loggedSampleItemDiag = true;
                        Logger.LogWarning("RoR2 Companion diag " + nm + " members: " + DumpIconMembers(def));
                    }
                }
            }
            catch { }
            return false;
        }

        private bool TryExportAnyIconMember(object obj, string filePath)
        {
            if (obj == null) return false;

            // Two passes: Pass 0 = strictly "pickup" + "icon" members first; Pass 1 = other icon members (NEVER bg/back/frame/outline/dark!)
            for (int pass = 0; pass < 2; pass++)
            {
                Type t = obj.GetType();
                while (t != null && t != typeof(object))
                {
                    FieldInfo[] fields = t.GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly);
                    for (int i = 0; i < fields.Length; i++)
                    {
                        if (!IsGoodIconMemberName(fields[i].Name, pass == 0)) continue;
                        try
                        {
                            object val = fields[i].GetValue(obj);
                            if (TryExportIconValue(val, filePath)) return true;
                        }
                        catch { }
                    }

                    PropertyInfo[] props = t.GetProperties(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly);
                    for (int i = 0; i < props.Length; i++)
                    {
                        if (props[i].GetIndexParameters().Length != 0) continue;
                        if (!IsGoodIconMemberName(props[i].Name, pass == 0)) continue;
                        try
                        {
                            object val = props[i].GetValue(obj, null);
                            if (TryExportIconValue(val, filePath)) return true;
                        }
                        catch { }
                    }
                    t = t.BaseType;
                }
            }
            return false;
        }

        private static bool IsGoodIconMemberName(string name, bool requirePickup)
        {
            if (string.IsNullOrEmpty(name)) return false;
            if (name.IndexOf("icon", StringComparison.OrdinalIgnoreCase) < 0) return false;
            // Exclude background/frame/outline/dark card textures (e.g. bgIconTexture -> white square!)
            if (name.IndexOf("bg", StringComparison.OrdinalIgnoreCase) >= 0) return false;
            if (name.IndexOf("back", StringComparison.OrdinalIgnoreCase) >= 0) return false;
            if (name.IndexOf("frame", StringComparison.OrdinalIgnoreCase) >= 0) return false;
            if (name.IndexOf("outline", StringComparison.OrdinalIgnoreCase) >= 0) return false;
            if (name.IndexOf("dark", StringComparison.OrdinalIgnoreCase) >= 0) return false;
            if (requirePickup && name.IndexOf("pickup", StringComparison.OrdinalIgnoreCase) < 0) return false;
            return true;
        }

        private bool TryExportIconValue(object val, string filePath)
        {
            if (val == null) return false;
            if (TryExportUnityVisual(val, filePath)) return true;

            string strKey = val as string;
            if (!string.IsNullOrEmpty(strKey))
            {
                try
                {
                    Sprite rsp = Resources.Load<Sprite>(strKey);
                    if (rsp != null && rsp.texture != null) { ExportSpriteToPng(rsp, filePath, 128); return true; }
                    Texture rtex = Resources.Load<Texture>(strKey);
                    if (rtex != null) { ExportTextureToPng(rtex, filePath, 128); return true; }
                }
                catch { }
                return TryExportByAddressableKey(strKey, filePath);
            }

            return TryExportFromAddressableRef(val, filePath);
        }

        private bool TryExportByAddressableKey(object key, string filePath)
        {
            if (key == null) return false;
            MethodInfo[] loaders = new MethodInfo[] { _mAddrLoadSprite, _mAddrLoadTexture2D, _mAddrLoadTexture, _mAddrLoadObject };
            for (int l = 0; l < loaders.Length; l++)
            {
                if (loaders[l] == null) continue;
                try
                {
                    object handle = loaders[l].Invoke(null, new object[] { key });
                    if (handle != null)
                    {
                        object res = InvokeNoArg(handle, "WaitForCompletion");
                        if (TryExportUnityVisual(res, filePath)) return true;
                    }
                }
                catch { }
            }
            return false;
        }

        private static string DumpIconMembers(object obj)
        {
            if (obj == null) return "null";
            List<string> items = new List<string>();
            Type t = obj.GetType();
            while (t != null && t != typeof(object))
            {
                FieldInfo[] fields = t.GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly);
                for (int i = 0; i < fields.Length; i++)
                {
                    if (fields[i].Name.IndexOf("icon", StringComparison.OrdinalIgnoreCase) < 0 &&
                        fields[i].Name.IndexOf("sprite", StringComparison.OrdinalIgnoreCase) < 0 &&
                        fields[i].Name.IndexOf("tex", StringComparison.OrdinalIgnoreCase) < 0) continue;
                    object v = null;
                    try { v = fields[i].GetValue(obj); } catch { }
                    items.Add(fields[i].Name + ":" + fields[i].FieldType.Name + "=" + (v != null ? v.ToString() : "null"));
                }
                PropertyInfo[] props = t.GetProperties(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly);
                for (int i = 0; i < props.Length; i++)
                {
                    if (props[i].GetIndexParameters().Length != 0) continue;
                    if (props[i].Name.IndexOf("icon", StringComparison.OrdinalIgnoreCase) < 0 &&
                        props[i].Name.IndexOf("sprite", StringComparison.OrdinalIgnoreCase) < 0 &&
                        props[i].Name.IndexOf("tex", StringComparison.OrdinalIgnoreCase) < 0) continue;
                    object v = null;
                    try { v = props[i].GetValue(obj, null); } catch { }
                    items.Add("P:" + props[i].Name + ":" + props[i].PropertyType.Name + "=" + (v != null ? v.ToString() : "null"));
                }
                t = t.BaseType;
            }
            return string.Join(" | ", items.ToArray());
        }

        private bool TryExportFromAddressableRef(object assetRef, string filePath)
        {
            if (assetRef == null) return false;
            try
            {
                // A) Already loaded asset on AssetReference
                if (TryExportUnityVisual(GetMemberValue(assetRef, "Asset"), filePath)) return true;

                // B) Already completed OperationHandle
                object opHandle = GetMemberValue(assetRef, "OperationHandle");
                if (opHandle != null)
                {
                    object isValid = InvokeNoArg(opHandle, "IsValid");
                    if (isValid is bool && (bool)isValid)
                    {
                        if (TryExportUnityVisual(GetMemberValue(opHandle, "Result"), filePath)) return true;
                    }
                }

                object keyValid = InvokeNoArg(assetRef, "RuntimeKeyIsValid");
                if (keyValid is bool && !(bool)keyValid) return false;

                // C) Try Addressables.LoadAssetAsync with Sprite, Texture2D, Texture AND UnityEngine.Object!
                object runtimeKey = GetMemberValue(assetRef, "RuntimeKey");
                object[] keys = runtimeKey != null ? new object[] { assetRef, runtimeKey } : new object[] { assetRef };
                MethodInfo[] loaders = new MethodInfo[] { _mAddrLoadSprite, _mAddrLoadTexture2D, _mAddrLoadTexture, _mAddrLoadObject };

                for (int k = 0; k < keys.Length; k++)
                {
                    for (int l = 0; l < loaders.Length; l++)
                    {
                        if (loaders[l] == null) continue;
                        try
                        {
                            object handle = loaders[l].Invoke(null, new object[] { keys[k] });
                            if (handle != null)
                            {
                                object res = InvokeNoArg(handle, "WaitForCompletion");
                                if (TryExportUnityVisual(res, filePath)) return true;
                            }
                        }
                        catch { }
                    }
                }

                // D) Instance LoadAssetAsync fallback (Sprite & Texture2D)
                MethodInfo[] methods = assetRef.GetType().GetMethods(AnyMember);
                Type[] tryTypes = new Type[] { typeof(Sprite), typeof(Texture2D), typeof(Texture) };
                for (int i = 0; i < methods.Length; i++)
                {
                    MethodInfo m = methods[i];
                    if (m.Name != "LoadAssetAsync" || m.GetParameters().Length != 0) continue;
                    if (!m.IsGenericMethodDefinition)
                    {
                        try
                        {
                            object handle = m.Invoke(assetRef, null);
                            if (handle != null && TryExportUnityVisual(InvokeNoArg(handle, "WaitForCompletion"), filePath))
                                return true;
                        }
                        catch { }
                    }
                    else
                    {
                        for (int tt = 0; tt < tryTypes.Length; tt++)
                        {
                            try
                            {
                                MethodInfo gen = m.MakeGenericMethod(tryTypes[tt]);
                                object handle = gen.Invoke(assetRef, null);
                                if (handle != null && TryExportUnityVisual(InvokeNoArg(handle, "WaitForCompletion"), filePath))
                                    return true;
                            }
                            catch { }
                        }
                    }
                }
            }
            catch { }
            return false;
        }

        private bool TryExportUnityVisual(object obj, string filePath)
        {
            if (obj == null) return false;
            Sprite sp = obj as Sprite;
            if (sp != null && sp.texture != null)
            {
                ExportSpriteToPng(sp, filePath, 128);
                return true;
            }
            Texture tex = obj as Texture;
            if (tex != null)
            {
                ExportTextureToPng(tex, filePath, 128);
                return true;
            }
            return false;
        }

        private void ExportSpriteToPng(Sprite sprite, string filePath, int maxDim)
        {
            if (sprite == null || sprite.texture == null || _mEncodeToPng == null) return;
            Texture tex = sprite.texture;
            Rect r = sprite.textureRect;
            if (r.width <= 1 || r.height <= 1 || tex.width <= 1 || tex.height <= 1 ||
                (Math.Abs(r.width - tex.width) < 2 && Math.Abs(r.height - tex.height) < 2))
            {
                ExportTextureToPng(tex, filePath, maxDim);
                return;
            }

            int w = Math.Min(maxDim, Mathf.RoundToInt(r.width));
            int h = Math.Min(maxDim, Mathf.RoundToInt(r.height));
            RenderTexture rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            RenderTexture prev = RenderTexture.active;
            Texture2D readable = null;
            try
            {
                Graphics.Blit(tex, rt, new Vector2(r.width / tex.width, r.height / tex.height), new Vector2(r.x / tex.width, r.y / tex.height));
                RenderTexture.active = rt;
                readable = new Texture2D(w, h, TextureFormat.RGBA32, false);
                readable.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                readable.Apply();
                SaveReadablePng(readable, filePath);
            }
            catch { }
            finally
            {
                RenderTexture.active = prev;
                RenderTexture.ReleaseTemporary(rt);
                if (readable != null) UnityEngine.Object.Destroy(readable);
            }
        }

        private void ExportTextureToPng(Texture src, string filePath, int maxDim)
        {
            if (src == null || src.width <= 0 || src.height <= 0 || _mEncodeToPng == null) return;
            int w = Math.Min(maxDim, src.width);
            int h = Math.Min(maxDim, src.height);
            RenderTexture rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            RenderTexture prev = RenderTexture.active;
            Texture2D readable = null;
            try
            {
                Graphics.Blit(src, rt);
                RenderTexture.active = rt;
                readable = new Texture2D(w, h, TextureFormat.RGBA32, false);
                readable.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                readable.Apply();
                SaveReadablePng(readable, filePath);
            }
            catch { }
            finally
            {
                RenderTexture.active = prev;
                RenderTexture.ReleaseTemporary(rt);
                if (readable != null) UnityEngine.Object.Destroy(readable);
            }
        }

        private void SaveReadablePng(Texture2D readable, string filePath)
        {
            byte[] png = _mEncodeToPng.IsStatic
                ? _mEncodeToPng.Invoke(null, new object[] { readable }) as byte[]
                : _mEncodeToPng.Invoke(readable, null) as byte[];
            if (png != null && png.Length > 64)
                File.WriteAllBytes(filePath, png);
        }

        // ================= LOW-LEVEL REFLECTION & NETWORK HELPERS =================
        private int ReadItemCount(object inv, object def, object idx)
        {
            try
            {
                if (_mInvCountEffIdx != null) return (int)_mInvCountEffIdx.Invoke(inv, new object[] { idx });
                if (_mInvCountEffDef != null) return (int)_mInvCountEffDef.Invoke(inv, new object[] { def });
                if (_mInvCountIdx != null) return (int)_mInvCountIdx.Invoke(inv, new object[] { idx });
                if (_mInvCountDef != null) return (int)_mInvCountDef.Invoke(inv, new object[] { def });
                if (_mInvCountPermIdx != null) return (int)_mInvCountPermIdx.Invoke(inv, new object[] { idx });
            }
            catch { }
            return 0;
        }

        private int CountOwnedMinions(object owner)
        {
            int count = 0;
            try
            {
                if (_pMastersList == null) return 0;
                IList list = _pMastersList.GetValue(null, null) as IList;
                if (list == null) return 0;
                for (int i = 0; i < list.Count; i++)
                {
                    object m = list[i];
                    if (m == null || ReferenceEquals(m, owner) || IsUnityNull(m)) continue;
                    object mo = GetMemberValue(m, "minionOwnership");
                    if (mo != null && ReferenceEquals(GetMemberValue(mo, "ownerMaster"), owner))
                        count++;
                }
            }
            catch { }
            return count;
        }

        private bool IsShopPurchased(Component shop)
        {
            try
            {
                if (_tPurchaseInteraction != null)
                {
                    Component pi = shop.GetComponent(_tPurchaseInteraction);
                    if (pi != null && !GetBool(pi, "available", true)) return true;
                }
                if (GetBool(shop, "hasBeenPurchased", false)) return true;
                object r = InvokeNoArg(shop, "HasBeenPurchased");
                if (r is bool && (bool)r) return true;
            }
            catch { }
            return false;
        }

        private object ExtractPickupIndex(object obj)
        {
            if (obj == null || _tPickupIndex == null) return null;
            if (obj.GetType() == _tPickupIndex) return obj;
            object direct = GetMemberValue(obj, "pickupIndex");
            if (direct != null && direct.GetType() == _tPickupIndex) return direct;
            object wrap = GetMemberValue(obj, "pickup");
            if (wrap != null) return ExtractPickupIndex(wrap);
            return null;
        }

        private object ResolveItemDefFromPickup(object pidx)
        {
            bool isEquip;
            return ResolvePickupDefObject(pidx, out isEquip);
        }

        private object ResolvePickupDefObject(object pidx, out bool isEquipment)
        {
            isEquipment = false;
            if (pidx == null || _mGetPickupDef == null) return null;
            if (_pickupIndexNone != null && pidx.Equals(_pickupIndexNone)) return null;
            try
            {
                object pdef = _mGetPickupDef.Invoke(null, new object[] { pidx });
                if (pdef == null) return null;

                if (_mGetItemDef != null)
                {
                    object iidx = GetMemberValue(pdef, "itemIndex");
                    if (iidx != null && (_itemIndexNone == null || !iidx.Equals(_itemIndexNone)))
                    {
                        object idef = _mGetItemDef.Invoke(null, new object[] { iidx });
                        if (idef != null && !IsUnityNull(idef)) return idef;
                    }
                }

                if (_mGetEquipmentDef != null)
                {
                    object eidx = GetMemberValue(pdef, "equipmentIndex");
                    if (eidx != null && (_equipIndexNone == null || !eidx.Equals(_equipIndexNone)))
                    {
                        object edef = _mGetEquipmentDef.Invoke(null, new object[] { eidx });
                        if (edef != null && !IsUnityNull(edef))
                        {
                            isEquipment = true;
                            return edef;
                        }
                    }
                }

                // Fallback for MiscPickups / Hallowed Concepts Pages / Hexes stored directly on PickupDef!
                string pToken = GetMemberValue(pdef, "nameToken") as string;
                string pName = GetMemberValue(pdef, "internalName") as string;
                if (!string.IsNullOrEmpty(pToken) || !string.IsNullOrEmpty(pName))
                {
                    return pdef;
                }
                return null;
            }
            catch { return null; }
        }

        private static string SafeInternalName(object def)
        {
            if (def == null) return "";
            UnityEngine.Object uo = def as UnityEngine.Object;
            if (uo != null && !string.IsNullOrEmpty(uo.name)) return uo.name;
            string iname = GetMemberValue(def, "internalName") as string;
            if (!string.IsNullOrEmpty(iname)) return iname;
            string cached = GetMemberValue(def, "cachedName") as string;
            return cached ?? "";
        }

        private static string SafeNameToken(object def)
        {
            if (def == null) return "";
            return (GetMemberValue(def, "nameToken") as string) ?? "";
        }

        private string SafeItemEnglishName(object def)
        {
            string token = SafeNameToken(def);
            if (!string.IsNullOrEmpty(token))
            {
                string en = TranslateTokenEnglish(token);
                if (!string.IsNullOrEmpty(en) && !string.Equals(en, token, StringComparison.Ordinal))
                    return en;
            }
            return "";
        }

        private string TranslateTokenEnglish(string token)
        {
            try
            {
                if (_mLangGetLocalized == null || string.IsNullOrEmpty(token)) return "";
                if (_englishLangObj == null)
                {
                    if (_pLanguageEnglish != null)
                        _englishLangObj = _pLanguageEnglish.GetValue(null, null);
                    if (_englishLangObj == null && _mFindLanguageByName != null)
                        _englishLangObj = _mFindLanguageByName.Invoke(null, new object[] { "en" });
                    if (_englishLangObj != null)
                    {
                        bool loaded = GetBool(_englishLangObj, "stringsLoaded", true);
                        if (!loaded) InvokeNoArg(_englishLangObj, "LoadStrings");
                    }
                }
                if (_englishLangObj != null)
                    return _mLangGetLocalized.Invoke(_englishLangObj, new object[] { token }) as string ?? "";
            }
            catch { }
            return "";
        }

        private string SafeItemDisplayName(object def, string fallback)
        {
            string token = GetMemberValue(def, "nameToken") as string;
            if (!string.IsNullOrEmpty(token))
            {
                string tr = TranslateToken(token);
                if (!string.IsNullOrEmpty(tr)) return tr;
            }
            return fallback;
        }

        private string TranslateToken(string token)
        {
            try
            {
                if (_mGetString != null)
                    return _mGetString.Invoke(null, new object[] { token }) as string ?? "";
            }
            catch { }
            return "";
        }

        private static bool IsUnityNull(object obj)
        {
            if (obj == null) return true;
            UnityEngine.Object uo = obj as UnityEngine.Object;
            return !ReferenceEquals(uo, null) && uo == null;
        }

        private static object GetMemberValue(object obj, string name)
        {
            if (obj == null) return null;
            Type t = obj.GetType();
            Dictionary<string, MemberInfo> typeMap;
            if (!_memberCache.TryGetValue(t, out typeMap))
            {
                typeMap = new Dictionary<string, MemberInfo>(StringComparer.Ordinal);
                _memberCache[t] = typeMap;
            }
            MemberInfo mi;
            if (!typeMap.TryGetValue(name, out mi))
            {
                PropertyInfo p = t.GetProperty(name, AnyMember);
                if (p != null && p.GetIndexParameters().Length == 0)
                    mi = p;
                else
                    mi = t.GetField(name, AnyMember);
                typeMap[name] = mi; // also caches null for misses!
            }
            if (mi == null) return null;
            PropertyInfo pi = mi as PropertyInfo;
            if (pi != null)
            {
                try { return pi.GetValue(obj, null); } catch { return null; }
            }
            FieldInfo fi = mi as FieldInfo;
            if (fi != null)
            {
                try { return fi.GetValue(obj); } catch { return null; }
            }
            return null;
        }

        private static object InvokeNoArg(object obj, string methodName)
        {
            if (obj == null) return null;
            Type t = obj.GetType();
            Dictionary<string, MethodInfo> typeMap;
            if (!_methodCache.TryGetValue(t, out typeMap))
            {
                typeMap = new Dictionary<string, MethodInfo>(StringComparer.Ordinal);
                _methodCache[t] = typeMap;
            }
            MethodInfo m;
            if (!typeMap.TryGetValue(methodName, out m))
            {
                m = t.GetMethod(methodName, AnyMember, null, Type.EmptyTypes, null);
                typeMap[methodName] = m;
            }
            if (m != null)
            {
                try { return m.Invoke(obj, null); } catch { }
            }
            return null;
        }

        private static float InvokeFloat(object obj, string methodName, float defVal)
        {
            object r = InvokeNoArg(obj, methodName);
            return r != null ? Convert.ToSingle(r) : defVal;
        }

        private static float GetFloat(object obj, string name, float defVal)
        {
            object v = GetMemberValue(obj, name);
            return v != null ? Convert.ToSingle(v) : defVal;
        }

        private static int GetInt(object obj, string name, int defVal)
        {
            object v = GetMemberValue(obj, name);
            return v != null ? Convert.ToInt32(v) : defVal;
        }

        private static bool GetBool(object obj, string name, bool defVal)
        {
            object v = GetMemberValue(obj, name);
            return v is bool ? (bool)v : defVal;
        }

        private static Vector3 GetVector3(object obj, string name, Vector3 defVal)
        {
            object v = GetMemberValue(obj, name);
            return v is Vector3 ? (Vector3)v : defVal;
        }

        private static void PostSnapshot(string json)
        {
            // 1. Instant TCP localhost push FIRST (<2ms latency, ZERO disk I/O!)
            bool tcpSent = false;
            try
            {
                using (TcpClient client = new TcpClient())
                {
                    IAsyncResult ar = client.BeginConnect(TargetHost, TargetPort, null, null);
                    if (ar.AsyncWaitHandle.WaitOne(80))
                    {
                        client.EndConnect(ar);
                        client.NoDelay = true;
                        client.SendTimeout = 150;
                        client.ReceiveTimeout = 150;

                        byte[] bodyBytes = Encoding.UTF8.GetBytes(json);
                        string req = "POST /snapshot HTTP/1.1\r\n"
                            + "Host: 127.0.0.1:28942\r\n"
                            + "Content-Type: application/json\r\n"
                            + "Content-Length: " + bodyBytes.Length + "\r\n"
                            + "Connection: close\r\n\r\n";
                        byte[] headerBytes = Encoding.ASCII.GetBytes(req);

                        using (NetworkStream ns = client.GetStream())
                        {
                            ns.Write(headerBytes, 0, headerBytes.Length);
                            ns.Write(bodyBytes, 0, bodyBytes.Length);
                            ns.Flush();
                            tcpSent = true;
                        }
                    }
                }
            }
            catch { }

            // 2. Atomic file fallback ONLY if TCP failed (or once every 8s as gentle backup — eliminates constant SSD writes!)
            if (!tcpSent || (DateTime.UtcNow - _lastDiskFallbackUtc).TotalSeconds >= 8.0)
            {
                _lastDiskFallbackUtc = DateTime.UtcNow;
                try
                {
                    if (!Directory.Exists(BridgeDir)) Directory.CreateDirectory(BridgeDir);
                    File.WriteAllText(BridgeTmpFile, json, Encoding.UTF8);
                    if (File.Exists(BridgeFile)) File.Delete(BridgeFile);
                    File.Move(BridgeTmpFile, BridgeFile);
                }
                catch { }
            }
        }

        private static string EscapeJson(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            StringBuilder sb = new StringBuilder(s.Length);
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if (c == '\\') sb.Append("\\\\");
                else if (c == '"') sb.Append("\\\"");
                else if (c == '\n') sb.Append("\\n");
                else if (c == '\r') sb.Append("\\r");
                else if (c == '\t') sb.Append("\\t");
                else sb.Append(c);
            }
            return sb.ToString();
        }

        private static string SanitizeFileName(string name)
        {
            if (string.IsNullOrEmpty(name)) return "asset";
            char[] invalid = Path.GetInvalidFileNameChars();
            string res = name.Trim();
            for (int i = 0; i < invalid.Length; i++)
                res = res.Replace(invalid[i], '_');
            return res;
        }
    }
}
