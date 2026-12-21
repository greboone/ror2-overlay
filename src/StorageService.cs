using System;
using System.IO;
using System.Runtime.Serialization.Json;

namespace RoR2Companion
{
    public static class StorageService
    {
        private static readonly string AppDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "RoR2Companion");

        private static readonly string SettingsPath = Path.Combine(AppDir, "settings.json");
        private static readonly string RunStatePath = Path.Combine(AppDir, "run_state.json");

        public static AppSettings LoadSettings()
        {
            try
            {
                if (File.Exists(SettingsPath))
                {
                    using (FileStream fs = File.OpenRead(SettingsPath))
                    {
                        DataContractJsonSerializer ser = new DataContractJsonSerializer(typeof(AppSettings));
                        AppSettings loaded = ser.ReadObject(fs) as AppSettings;
                        if (loaded != null) return loaded;
                    }
                }
            }
            catch { }
            return new AppSettings();
        }

        public static void SaveSettings(AppSettings settings)
        {
            try
            {
                Directory.CreateDirectory(AppDir);
                using (FileStream fs = File.Create(SettingsPath))
                {
                    DataContractJsonSerializer ser = new DataContractJsonSerializer(typeof(AppSettings));
                    ser.WriteObject(fs, settings);
                }
            }
            catch { }
        }

        public static RunState LoadRunState()
        {
            try
            {
                if (File.Exists(RunStatePath))
                {
                    using (FileStream fs = File.OpenRead(RunStatePath))
                    {
                        DataContractJsonSerializer ser = new DataContractJsonSerializer(typeof(RunState));
                        RunState loaded = ser.ReadObject(fs) as RunState;
                        if (loaded != null)
                        {
                            if (loaded.Inventory == null)
                                loaded.Inventory = new System.Collections.Generic.Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
                            return loaded;
                        }
                    }
                }
            }
            catch { }
            return new RunState();
        }

        public static void SaveRunState(RunState state)
        {
            try
            {
                Directory.CreateDirectory(AppDir);
                using (FileStream fs = File.Create(RunStatePath))
                {
                    DataContractJsonSerializer ser = new DataContractJsonSerializer(typeof(RunState));
                    ser.WriteObject(fs, state);
                }
            }
            catch { }
        }
    }
}
