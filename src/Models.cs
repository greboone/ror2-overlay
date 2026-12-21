using System;
using System.Collections.Generic;
using System.Runtime.Serialization;

namespace RoR2Companion
{
    public enum DlcExpansion
    {
        Base,
        SurvivorsOfTheVoid,
        SeekersOfTheStorm,
        AlloyedCollective,
        HallowedConcepts
    }

    public enum ItemRarity
    {
        Common,
        Uncommon,
        Legendary,
        Boss,
        Void,
        Lunar,
        Hallowed,
        Hex,
        Equipment,
        Page
    }

    public enum DisplayMode
    {
        MiniHudAlwaysOn = 0,
        OnDemandOverlay = 1,
        SecondMonitorWindow = 2
    }

    public enum MiniHudAnchor
    {
        TopLeft = 0,
        TopRight = 1,
        BottomLeft = 2,
        BottomRight = 3,
        Custom = 4
    }

    public class SkillInfo
    {
        public string Slot { get; set; }
        public string Name { get; set; }
        public string ProcCoefficient { get; set; }
        public string Notes { get; set; }

        public SkillInfo(string slot, string name, string procCoeff, string notes)
        {
            Slot = slot;
            Name = name;
            ProcCoefficient = procCoeff;
            Notes = notes;
        }
    }

    public class SurvivorInfo
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public DlcExpansion Dlc { get; set; }
        public string Archetype { get; set; }
        public double BaseHp { get; set; }
        public double HpPerLevel { get; set; }
        public double BaseDamage { get; set; }
        public double DamagePerLevel { get; set; }
        public double BaseArmor { get; set; }
        public double BaseMoveSpeed { get; set; }
        public double BaseCritChance { get; set; }
        public double PrimaryProcCoefficient { get; set; }
        public bool IsMelee { get; set; }
        public bool IsProcHeavy { get; set; }
        public bool IsBurstHeavy { get; set; }
        public bool IsAttackSpeedHeavy { get; set; }
        public bool ConvertsCritToCritDamage { get; set; }
        public bool ScrapGrantsPassiveBuffs { get; set; }
        public bool HealingIsRecoverable { get; set; }
        public bool ScalesWithMaxHealth { get; set; }
        public bool UsesStationaryTurrets { get; set; }
        public bool ScalesWithDrones { get; set; }
        public bool BackstabAutoCrit { get; set; }
        public string Summary { get; set; }
        public List<SkillInfo> Skills { get; set; }
        public List<string> CoreItemIds { get; set; }
        public List<string> GreatItemIds { get; set; }
        public List<string> AvoidItemIds { get; set; }
        public List<string> BreakpointTips { get; set; }
        public List<string> RunAndBazaarTips { get; set; }

        public SurvivorInfo()
        {
            BaseMoveSpeed = 7.0;
            BaseCritChance = 1.0;
            PrimaryProcCoefficient = 1.0;
            Skills = new List<SkillInfo>();
            CoreItemIds = new List<string>();
            GreatItemIds = new List<string>();
            AvoidItemIds = new List<string>();
            BreakpointTips = new List<string>();
            RunAndBazaarTips = new List<string>();
        }

        public string GetDlcLabel()
        {
            switch (Dlc)
            {
                case DlcExpansion.SurvivorsOfTheVoid: return "SotV";
                case DlcExpansion.SeekersOfTheStorm: return "SotS";
                case DlcExpansion.AlloyedCollective: return "Alloyed";
                case DlcExpansion.HallowedConcepts: return "Hallowed";
                default: return "Base";
            }
        }
    }

    public class ItemInfo
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string Aliases { get; set; }
        public ItemRarity Rarity { get; set; }
        public DlcExpansion Dlc { get; set; }
        public string ShortEffect { get; set; }
        public string StackFormula { get; set; }
        public List<string> Tags { get; set; }
        public string CorruptsItemId { get; set; }
        public bool ProvidesDebuff { get; set; }
        public string DebuffName { get; set; }
        public int BaseScrapScore { get; set; } // 1 = never scrap, 5 = strong scrap candidate
        public string QuickTip { get; set; }

        public ItemInfo()
        {
            Tags = new List<string>();
            BaseScrapScore = 2;
            Aliases = "";
            QuickTip = "";
        }

        public bool HasTag(string tag)
        {
            for (int i = 0; i < Tags.Count; i++)
            {
                if (string.Equals(Tags[i], tag, StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }

        public string GetRarityLabelPt()
        {
            switch (Rarity)
            {
                case ItemRarity.Common: return "Branco";
                case ItemRarity.Uncommon: return "Verde";
                case ItemRarity.Legendary: return "Vermelho";
                case ItemRarity.Boss: return "Boss";
                case ItemRarity.Void: return "Void";
                case ItemRarity.Lunar: return "Lunar";
                case ItemRarity.Hallowed: return "Hallowed";
                case ItemRarity.Hex: return "Hex";
                case ItemRarity.Equipment: return "Equipamento";
                case ItemRarity.Page: return "Pagina";
                default: return "Item";
            }
        }
    }

    [DataContract]
    public class RunState
    {
        [DataMember]
        public string SelectedSurvivorId { get; set; }
        [DataMember]
        public int Level { get; set; }
        [DataMember]
        public int Stage { get; set; }
        [DataMember]
        public int Drones { get; set; }
        [DataMember]
        public int ElapsedSeconds { get; set; }
        [DataMember]
        public Dictionary<string, int> Inventory { get; set; }

        public RunState()
        {
            SelectedSurvivorId = "commando";
            Level = 1;
            Stage = 1;
            Drones = 0;
            ElapsedSeconds = 0;
            Inventory = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        }

        public int GetCount(string itemId)
        {
            int count;
            if (Inventory != null && Inventory.TryGetValue(itemId, out count))
                return count;
            return 0;
        }

        public void SetCount(string itemId, int count)
        {
            if (Inventory == null)
                Inventory = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

            if (count <= 0)
            {
                Inventory.Remove(itemId);
            }
            else
            {
                Inventory[itemId] = count;
            }
        }

        public void AddItem(string itemId, int delta)
        {
            int current = GetCount(itemId);
            SetCount(itemId, current + delta);
        }

        public int GetTotalItemCount()
        {
            int total = 0;
            if (Inventory != null)
            {
                foreach (var kv in Inventory)
                    total += kv.Value;
            }
            return total;
        }
    }

    [DataContract]
    public class AppSettings
    {
        [DataMember]
        public int DisplayModeValue { get; set; }
        [DataMember]
        public int MonitorIndex { get; set; }
        [DataMember]
        public double PanelOpacity { get; set; }
        [DataMember]
        public double MiniHudOpacity { get; set; }
        [DataMember]
        public int MiniHudAnchorValue { get; set; }
        [DataMember]
        public double MiniHudX { get; set; }
        [DataMember]
        public double MiniHudY { get; set; }
        [DataMember]
        public bool TopmostInSecondMonitor { get; set; }
        [DataMember]
        public bool MiniHudClickThrough { get; set; }
        [DataMember]
        public int SyncModeValue { get; set; }
        [DataMember]
        public bool ShowLiveLootPopup { get; set; }

        public AppSettings()
        {
            DisplayModeValue = (int)DisplayMode.MiniHudAlwaysOn;
            MonitorIndex = 0;
            PanelOpacity = 0.94;
            MiniHudOpacity = 0.88;
            MiniHudAnchorValue = (int)MiniHudAnchor.TopRight;
            MiniHudX = 24;
            MiniHudY = 24;
            TopmostInSecondMonitor = false;
            MiniHudClickThrough = true;
            SyncModeValue = 0; // Auto (BepInEx -> Vanilla OCR fallback)
            ShowLiveLootPopup = true;
        }

        public DisplayMode Mode
        {
            get { return (DisplayMode)DisplayModeValue; }
            set { DisplayModeValue = (int)value; }
        }

        public MiniHudAnchor Anchor
        {
            get { return (MiniHudAnchor)MiniHudAnchorValue; }
            set { MiniHudAnchorValue = (int)value; }
        }
    }

    public class CalculatedStats
    {
        public double MaxHp { get; set; }
        public double ShieldHp { get; set; }
        public double EffectiveHp { get; set; }
        public double BaseDamage { get; set; }
        public double CritChance { get; set; }
        public double CritDamageMultiplier { get; set; }
        public int GlassesNeededForMaxCrit { get; set; }
        public bool CritConvertedToDamage { get; set; }
        public bool LostSeerActive { get; set; }
        public double LostSeerInstantKillChance { get; set; }

        public double BleedChanceRaw { get; set; }
        public double BleedChanceEffectivePrimary { get; set; }
        public int DaggersNeededForMaxBleed { get; set; }
        public bool NeedletickActive { get; set; }
        public double CollapseChanceEffectivePrimary { get; set; }
        public bool ShatterspleenCritBleed { get; set; }

        public double AttackSpeedMultiplier { get; set; }
        public double MoveSpeedMultiplier { get; set; }
        public double SprintSpeedMultiplier { get; set; }
        public int ExtraJumps { get; set; }

        public double TotalArmor { get; set; }
        public double SprintArmor { get; set; }
        public double DamageReductionPercent { get; set; }
        public double SprintDamageReductionPercent { get; set; }
        public double BlockChancePercent { get; set; }
        public bool SaferSpacesActive { get; set; }
        public double SaferSpacesCooldown { get; set; }
        public int FlatDamageReduction { get; set; }
        public bool HasOneShotProtection { get; set; }
        public string OspWarning { get; set; }

        public double CooldownMultiplier { get; set; }
        public double FlatCooldownReductionSec { get; set; }
        public int Luck { get; set; }
        public double AtgEffectiveChance { get; set; }
        public double UkuleleOrPolyluteEffectiveChance { get; set; }

        public double ShapedGlassDamageMult { get; set; }
        public double WatchDamageMult { get; set; }
        public double CrowbarDamageMult { get; set; }
        public double FocusCrystalDamageMult { get; set; }
        public double ApRoundsDamageMult { get; set; }

        public int ActiveDebuffSources { get; set; }
        public List<string> ActiveDebuffNames { get; set; }
        public bool HasDeathMark { get; set; }

        public int WhiteScrapCount { get; set; }
        public int GreenScrapCount { get; set; }
        public int RedScrapCount { get; set; }
        public int YellowScrapCount { get; set; }
        public int RegenScrapCount { get; set; }
        public int ActiveHexCount { get; set; }

        public List<string> BreakpointHighlights { get; set; }

        public CalculatedStats()
        {
            ActiveDebuffNames = new List<string>();
            BreakpointHighlights = new List<string>();
            HasOneShotProtection = true;
            OspWarning = "";
        }
    }

    public class DecisionItem
    {
        public string Category { get; set; } // Scrap, Printer, Bazaar, Alert
        public string Severity { get; set; } // High, Medium, Good, Warning
        public string Title { get; set; }
        public string Reason { get; set; }

        public DecisionItem(string category, string severity, string title, string reason)
        {
            Category = category;
            Severity = severity;
            Title = title;
            Reason = reason;
        }
    }

    public class DecisionReport
    {
        public List<DecisionItem> ScrapRecommendations { get; set; }
        public List<DecisionItem> PrinterAndMultishopPriorities { get; set; }
        public List<DecisionItem> BazaarAndRunAdvice { get; set; }
        public List<string> MiniHudAlerts { get; set; }

        public DecisionReport()
        {
            ScrapRecommendations = new List<DecisionItem>();
            PrinterAndMultishopPriorities = new List<DecisionItem>();
            BazaarAndRunAdvice = new List<DecisionItem>();
            MiniHudAlerts = new List<string>();
        }
    }
}
