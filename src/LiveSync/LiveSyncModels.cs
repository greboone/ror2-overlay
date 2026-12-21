using System;
using System.Collections.Generic;
using System.Runtime.Serialization;

namespace RoR2Companion.LiveSync
{
    public enum SyncMode
    {
        Auto = 0,              // Usa BepInEx automaticamente quando conectado; senao usa Scanner Visual (Vanilla)
        BepInExOnly = 1,       // Somente mini-mod BepInEx (localhost:28942)
        ScreenScannerOnly = 2, // Somente Scanner Visual (100% sem mods / OCR + janela RoR2)
        ManualOnly = 3         // Somente controle manual
    }

    [DataContract]
    public class BridgeItemEntry
    {
        [DataMember(Name = "internalName")]
        public string InternalName { get; set; }

        [DataMember(Name = "displayName")]
        public string DisplayName { get; set; }

        [DataMember(Name = "englishName")]
        public string EnglishName { get; set; }

        [DataMember(Name = "nameToken")]
        public string NameToken { get; set; }

        [DataMember(Name = "count")]
        public int Count { get; set; }

        // Optional normalized [0..1] screen rect for on-screen Picker buttons (Command / Void Potential / Shipping Request)
        [DataMember(Name = "xPct")]
        public double XPct { get; set; }

        [DataMember(Name = "yPct")]
        public double YPct { get; set; }

        [DataMember(Name = "wPct")]
        public double WPct { get; set; }

        [DataMember(Name = "hPct")]
        public double HPct { get; set; }
    }

    [DataContract]
    public class BridgeWorldItemEntry
    {
        [DataMember(Name = "internalName")]
        public string InternalName { get; set; }

        [DataMember(Name = "displayName")]
        public string DisplayName { get; set; }

        [DataMember(Name = "englishName")]
        public string EnglishName { get; set; }

        [DataMember(Name = "nameToken")]
        public string NameToken { get; set; }

        [DataMember(Name = "sourceKind")]
        public string SourceKind { get; set; } // "Chao", "Multishop", "Printer", "Bazaar"

        [DataMember(Name = "distance")]
        public double DistanceMeters { get; set; }

        [DataMember(Name = "targeted")]
        public bool IsTargeted { get; set; }
    }

    [DataContract]
    public class BridgeSelectionPayload
    {
        [DataMember(Name = "isOpen")]
        public bool IsOpen { get; set; }

        [DataMember(Name = "title")]
        public string Title { get; set; }

        [DataMember(Name = "options")]
        public List<BridgeItemEntry> Options { get; set; }

        public BridgeSelectionPayload()
        {
            Options = new List<BridgeItemEntry>();
        }
    }

    [DataContract]
    public class BridgeLiveStats
    {
        [DataMember(Name = "hasBody")]
        public bool HasBody { get; set; }

        [DataMember(Name = "attackSpeedPct")]
        public double AttackSpeedPct { get; set; }

        [DataMember(Name = "moveSpeedPct")]
        public double MoveSpeedPct { get; set; }

        [DataMember(Name = "critChance")]
        public double CritChance { get; set; }

        [DataMember(Name = "critMultiplier")]
        public double CritMultiplier { get; set; }

        [DataMember(Name = "bleedChance")]
        public double BleedChance { get; set; }

        [DataMember(Name = "armor")]
        public double Armor { get; set; }

        [DataMember(Name = "maxHealth")]
        public double MaxHealth { get; set; }

        [DataMember(Name = "maxShield")]
        public double MaxShield { get; set; }

        [DataMember(Name = "damage")]
        public double Damage { get; set; }

        [DataMember(Name = "luck")]
        public int Luck { get; set; }

        [DataMember(Name = "extraJumps")]
        public int ExtraJumps { get; set; }
    }

    [DataContract]
    public class BridgeSnapshotPayload
    {
        [DataMember(Name = "inRun")]
        public bool InRun { get; set; }

        [DataMember(Name = "isPaused")]
        public bool IsPaused { get; set; }

        [DataMember(Name = "bodyName")]
        public string BodyName { get; set; }

        [DataMember(Name = "survivorDisplayName")]
        public string SurvivorDisplayName { get; set; }

        [DataMember(Name = "level")]
        public int Level { get; set; }

        [DataMember(Name = "stage")]
        public int Stage { get; set; }

        [DataMember(Name = "drones")]
        public int Drones { get; set; }

        [DataMember(Name = "elapsedSeconds")]
        public int ElapsedSeconds { get; set; }

        [DataMember(Name = "liveStats")]
        public BridgeLiveStats LiveStats { get; set; }

        [DataMember(Name = "items")]
        public List<BridgeItemEntry> Items { get; set; }

        [DataMember(Name = "groundItems")]
        public List<BridgeWorldItemEntry> GroundItems { get; set; }

        [DataMember(Name = "activeSelection")]
        public BridgeSelectionPayload ActiveSelection { get; set; }

        public BridgeSnapshotPayload()
        {
            Items = new List<BridgeItemEntry>();
            GroundItems = new List<BridgeWorldItemEntry>();
        }
    }

    public class WorldLootItem
    {
        public string ItemId { get; set; }
        public string RawName { get; set; }
        public string SourceKind { get; set; }
        public double DistanceMeters { get; set; }
        public bool IsTargeted { get; set; }
    }

    public class SelectionOptionSlot
    {
        public string ItemId { get; set; }
        public double XPct { get; set; }
        public double YPct { get; set; }
        public double WPct { get; set; }
        public double HPct { get; set; }

        public bool HasScreenRect
        {
            get { return WPct > 0.005 && HPct > 0.005; }
        }
    }

    public class ActiveSelectionState
    {
        public bool IsOpen { get; set; }
        public string Title { get; set; }
        public List<string> OptionItemIds { get; set; }
        public List<SelectionOptionSlot> OptionSlots { get; set; }

        public ActiveSelectionState()
        {
            OptionItemIds = new List<string>();
            OptionSlots = new List<SelectionOptionSlot>();
        }
    }

    public class LiveRunSnapshot
    {
        public string Source { get; set; } // "BepInEx" or "VanillaOCR"
        public bool FullInventoryReplace { get; set; } // True for BepInEx, False for incremental OCR pickup
        public bool InRun { get; set; }
        public bool IsPaused { get; set; }
        public string SurvivorId { get; set; }
        public int? Level { get; set; }
        public int? Stage { get; set; }
        public int? Drones { get; set; }
        public int? ElapsedSeconds { get; set; }
        public Dictionary<string, int> Inventory { get; set; }
        public string AddedItemId { get; set; }
        public BridgeLiveStats LiveStats { get; set; }
        public List<WorldLootItem> NearbyGroundItems { get; set; }
        public ActiveSelectionState ActiveSelection { get; set; }
        public string StatusMessage { get; set; }
        public DateTime TimestampUtc { get; set; }

        public LiveRunSnapshot()
        {
            Inventory = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            NearbyGroundItems = new List<WorldLootItem>();
            TimestampUtc = DateTime.UtcNow;
        }
    }

    public class LiveSyncStatus
    {
        public bool BepInExConnected { get; set; }
        public bool GameWindowDetected { get; set; }
        public bool IsInActiveMatch { get; set; }
        public bool ScannerActive { get; set; }
        public bool BlackFrameDetected { get; set; }
        public string DetectedWindowInfo { get; set; }
        public string LastRawOcrPreview { get; set; }
        public string ActiveSourceLabel { get; set; }
        public string LastEventText { get; set; }
        public DateTime LastUpdateUtc { get; set; }

        public LiveSyncStatus()
        {
            ActiveSourceLabel = "Manual";
            LastEventText = "Aguardando Risk of Rain 2...";
            DetectedWindowInfo = "Nao encontrada";
            LastRawOcrPreview = "(nenhum texto OCR capturado ainda)";
            LastUpdateUtc = DateTime.MinValue;
        }
    }
}
