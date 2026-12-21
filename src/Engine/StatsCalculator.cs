using System;
using System.Collections.Generic;
using RoR2Companion.Data;

namespace RoR2Companion.Engine
{
    public static class StatsCalculator
    {
        public static CalculatedStats Calculate(SurvivorInfo survivor, RunState run)
        {
            CalculatedStats stats = new CalculatedStats();
            if (survivor == null) survivor = SurvivorsCatalog.All[0];
            if (run == null) run = new RunState();

            int lvl = Math.Max(1, run.Level);

            // Item counts
            int glasses = run.GetCount("glasses");
            int lostSeers = run.GetCount("lostseers");
            int predatory = run.GetCount("predatory");
            int scythe = run.GetCount("scythe");
            int shatterspleen = run.GetCount("shatterspleen");
            int laserScope = run.GetCount("laserscope");

            int tritip = run.GetCount("tritip");
            int needletick = run.GetCount("needletick");
            int sanguineChalice = run.GetCount("sanguinechalice");

            int syringe = run.GetCount("syringe");
            int mocha = run.GetCount("mocha");
            int lightFlux = run.GetCount("lightflux");
            int spinelTonic = run.GetCount("spineltonic");

            int hoof = run.GetCount("hoof");
            int energyDrink = run.GetCount("energydrink");
            int stoneFlux = run.GetCount("stoneflux");
            int feather = run.GetCount("feather");

            int steak = run.GetCount("steak");
            int knurl = run.GetCount("titanicknurl");
            int infusion = run.GetCount("infusion");
            int raincoat = run.GetCount("bensraincoat");
            int psg = run.GetCount("psg");
            int plasmaShrimp = run.GetCount("plasmashrimp");
            int transcendence = run.GetCount("transcendence");
            int shapedGlass = run.GetCount("shapedglass");

            int toughertimes = run.GetCount("toughertimes");
            int saferSpaces = run.GetCount("saferspaces");
            int rap = run.GetCount("rap");
            int roseBuckler = run.GetCount("rosebuckler");
            int opal = run.GetCount("opal");

            int alienHead = run.GetCount("alienhead");
            int purity = run.GetCount("purity");
            int clover = run.GetCount("clover");

            int watch = run.GetCount("delicatewatch");
            int crowbar = run.GetCount("crowbar");
            int focusCrystal = run.GetCount("focuscrystal");
            int apRounds = run.GetCount("aprounds");
            int deathMark = run.GetCount("deathmark");

            int atg = run.GetCount("atg");
            int ukulele = run.GetCount("ukulele");
            int polylute = run.GetCount("polylute");

            int scrapWhite = run.GetCount("scrap_white");
            int scrapGreen = run.GetCount("scrap_green");
            int scrapRed = run.GetCount("scrap_red");
            int scrapYellow = run.GetCount("scrap_yellow");
            int regenScrap = run.GetCount("regenscrap");

            stats.WhiteScrapCount = scrapWhite;
            stats.GreenScrapCount = scrapGreen;
            stats.RedScrapCount = scrapRed;
            stats.YellowScrapCount = scrapYellow;
            stats.RegenScrapCount = regenScrap;

            // Count active Hexes
            int hexCount = 0;
            foreach (var kv in run.Inventory)
            {
                ItemInfo it = ItemsCatalog.GetById(kv.Key);
                if (it != null && it.Rarity == ItemRarity.Hex && kv.Value > 0)
                    hexCount += kv.Value;
            }
            stats.ActiveHexCount = hexCount;

            // Luck calculation (Clover +1, Purity -1, Hex of Misfortune -1)
            int hexMisfortune = run.GetCount("hex_misfortune");
            stats.Luck = clover - purity - hexMisfortune;

            // ================= HP & SHIELD =================
            double baseHp = survivor.BaseHp + (lvl - 1) * survivor.HpPerLevel;
            double flatHpBonus = steak * 25.0 + knurl * 40.0 + infusion * 100.0 + raincoat * 100.0;
            double totalHpPool = baseHp + flatHpBonus;

            if (stoneFlux > 0)
                totalHpPool *= (1.0 + stoneFlux); // +100% per stack

            if (spinelTonic > 0)
                totalHpPool *= 1.5;

            if (shapedGlass > 0)
                totalHpPool /= Math.Pow(2.0, shapedGlass);

            double shieldRatio = psg * 0.08 + (plasmaShrimp > 0 ? 0.10 : 0.0);
            if (transcendence > 0)
            {
                double transcMult = 1.5 + (transcendence - 1) * 0.25 + shieldRatio;
                stats.MaxHp = 1.0;
                stats.ShieldHp = Math.Round(totalHpPool * transcMult);
            }
            else
            {
                stats.MaxHp = Math.Round(totalHpPool);
                stats.ShieldHp = Math.Round(totalHpPool * shieldRatio);
            }

            // ================= ARMOR & DR =================
            double armor = survivor.BaseArmor;
            if (spinelTonic > 0) armor += 20.0;
            stats.TotalArmor = armor;
            stats.SprintArmor = armor + roseBuckler * 30.0;
            stats.DamageReductionPercent = ArmorToDrPercent(stats.TotalArmor);
            stats.SprintDamageReductionPercent = ArmorToDrPercent(stats.SprintArmor);
            stats.FlatDamageReduction = rap * 5;

            // Effective HP considering armor
            double drFrac = stats.DamageReductionPercent / 100.0;
            double combinedHp = stats.MaxHp + stats.ShieldHp;
            stats.EffectiveHp = Math.Round(combinedHp / Math.Max(0.1, 1.0 - drFrac));

            // Block / Safer Spaces
            if (saferSpaces > 0)
            {
                stats.SaferSpacesActive = true;
                int totalVoidBlocks = saferSpaces + toughertimes; // Safer Spaces corrupts Tougher Times
                stats.SaferSpacesCooldown = Math.Round(15.0 * Math.Pow(0.9, Math.Max(0, totalVoidBlocks - 1)), 2);
                stats.BlockChancePercent = 100.0;
            }
            else
            {
                stats.SaferSpacesActive = false;
                if (toughertimes > 0)
                {
                    stats.BlockChancePercent = Math.Round((1.0 - 1.0 / (1.0 + 0.15 * toughertimes)) * 100.0, 1);
                }
            }

            // One-Shot Protection
            if (shapedGlass > 0)
            {
                stats.HasOneShotProtection = false;
                stats.OspWarning = "SEM OSP (Shaped Glass remove One-Shot Protection!)";
            }
            else if (transcendence > 0)
            {
                stats.HasOneShotProtection = true;
                stats.OspWarning = "OSP ativa no escudo (sem cura direta, regen apos 7s fora de combate).";
            }
            else
            {
                stats.HasOneShotProtection = true;
                stats.OspWarning = "OSP ativa (golpe unico nao tira mais de 90% HP cheio).";
            }

            // ================= BASE DAMAGE & MULTIPLIERS =================
            stats.BaseDamage = Math.Round(survivor.BaseDamage + (lvl - 1) * survivor.DamagePerLevel, 1);
            stats.ShapedGlassDamageMult = Math.Pow(2.0, shapedGlass) * (spinelTonic > 0 ? 2.0 : 1.0);
            stats.WatchDamageMult = 1.0 + watch * 0.20;
            stats.CrowbarDamageMult = 1.0 + crowbar * 0.75;
            stats.FocusCrystalDamageMult = 1.0 + focusCrystal * 0.20;
            stats.ApRoundsDamageMult = 1.0 + apRounds * 0.20;

            // ================= CRIT =================
            double critFromItems = 0.0;
            if (lostSeers > 0)
            {
                stats.LostSeerActive = true;
                int totalLenses = lostSeers + glasses;
                stats.LostSeerInstantKillChance = Math.Round(ApplyLuck(Math.Min(1.0, totalLenses * 0.005 * survivor.PrimaryProcCoefficient), stats.Luck) * 100.0, 2);
            }
            else
            {
                critFromItems += glasses * 10.0;
            }

            if (predatory > 0) critFromItems += 5.0;
            if (scythe > 0) critFromItems += 5.0;
            if (shatterspleen > 0) critFromItems += 5.0;

            double rawCrit = survivor.BaseCritChance + critFromItems;

            if (survivor.ConvertsCritToCritDamage)
            {
                // Railgunner converts ALL crit chance directly into bonus crit damage!
                stats.CritConvertedToDamage = true;
                stats.CritChance = 0.0; // Weakpoint = 100%
                stats.CritDamageMultiplier = 2.0 + (rawCrit / 100.0) + laserScope * 1.0;
                stats.GlassesNeededForMaxCrit = 0; // No cap!
            }
            else
            {
                stats.CritConvertedToDamage = false;
                double cappedCrit = Math.Min(100.0, rawCrit);
                stats.CritChance = Math.Round(ApplyLuck(cappedCrit / 100.0, stats.Luck) * 100.0, 1);
                stats.CritDamageMultiplier = 2.0 + laserScope * 1.0;
                if (lostSeers > 0)
                {
                    stats.GlassesNeededForMaxCrit = -1; // Corrupted
                }
                else
                {
                    double missingCrit = Math.Max(0.0, 100.0 - rawCrit);
                    stats.GlassesNeededForMaxCrit = (int)Math.Ceiling(missingCrit / 10.0);
                }
            }

            // ================= BLEED / COLLAPSE =================
            stats.ShatterspleenCritBleed = shatterspleen > 0;
            if (needletick > 0)
            {
                stats.NeedletickActive = true;
                int totalNeedles = needletick + tritip;
                double rawCollapse = Math.Min(1.0, totalNeedles * 0.10 * survivor.PrimaryProcCoefficient);
                stats.CollapseChanceEffectivePrimary = Math.Round(ApplyLuck(rawCollapse, stats.Luck) * 100.0, 1);
                stats.BleedChanceRaw = sanguineChalice > 0 ? 10.0 : 0.0;
                stats.BleedChanceEffectivePrimary = sanguineChalice > 0
                    ? Math.Round(ApplyLuck(Math.Min(1.0, 0.10 * survivor.PrimaryProcCoefficient), stats.Luck) * 100.0, 1)
                    : 0.0;
                stats.DaggersNeededForMaxBleed = 0;
            }
            else
            {
                double rawBleedPct = tritip * 10.0 + (sanguineChalice > 0 ? 10.0 : 0.0);
                stats.BleedChanceRaw = Math.Min(100.0, rawBleedPct);
                double effectiveBleedSingle = Math.Min(1.0, (rawBleedPct / 100.0) * survivor.PrimaryProcCoefficient);
                stats.BleedChanceEffectivePrimary = Math.Round(ApplyLuck(effectiveBleedSingle, stats.Luck) * 100.0, 1);

                if (stats.ShatterspleenCritBleed && (stats.CritChance >= 99.5 || survivor.BackstabAutoCrit))
                {
                    stats.BleedChanceEffectivePrimary = 100.0;
                    stats.DaggersNeededForMaxBleed = 0;
                }
                else
                {
                    double targetRaw = 100.0 / Math.Max(0.1, survivor.PrimaryProcCoefficient);
                    double missingBleed = Math.Max(0.0, targetRaw - rawBleedPct);
                    stats.DaggersNeededForMaxBleed = (int)Math.Ceiling(missingBleed / 10.0);
                }
            }

            // ================= ATTACK SPEED =================
            double atkSpeed = 1.0 + syringe * 0.15 + mocha * 0.075;
            if (spinelTonic > 0) atkSpeed += 0.70;
            if (survivor.ScrapGrantsPassiveBuffs && scrapRed > 0)
            {
                atkSpeed += scrapRed * 0.30; // Drifter Red Scrap passive (+30% each)
            }
            if (predatory > 0)
            {
                // Add potential Predatory max bonus note (not always active, so keep base accurate + highlight in notes)
            }
            if (lightFlux > 0)
            {
                atkSpeed /= Math.Pow(2.0, lightFlux);
            }
            stats.AttackSpeedMultiplier = Math.Round(atkSpeed * 100.0, 1);

            // ================= MOVE SPEED & JUMPS =================
            double moveMult = 1.0 + hoof * 0.14 + mocha * 0.07;
            if (spinelTonic > 0) moveMult += 0.30;
            if (survivor.ScrapGrantsPassiveBuffs && scrapWhite > 0)
            {
                moveMult += scrapWhite * 0.06; // Drifter White Scrap passive (+6% each)
            }
            if (stoneFlux > 0)
            {
                moveMult /= Math.Pow(2.0, stoneFlux);
            }
            stats.MoveSpeedMultiplier = Math.Round(moveMult * 100.0, 1);

            double sprintFactor = 1.45;
            double energyDrinkBonus = energyDrink > 0 ? (0.25 + (energyDrink - 1) * 0.15) : 0.0;
            stats.SprintSpeedMultiplier = Math.Round(moveMult * (sprintFactor + energyDrinkBonus) * 100.0, 1);

            int nativeExtraJumps = 0;
            if (survivor.Id == "mercenary") nativeExtraJumps = 1;
            else if (survivor.Id == "heretic") nativeExtraJumps = 2;
            stats.ExtraJumps = nativeExtraJumps + feather;

            // ================= COOLDOWN REDUCTION =================
            double cdMult = Math.Pow(0.75, alienHead) * Math.Pow(0.5, lightFlux);
            if (survivor.ScrapGrantsPassiveBuffs && scrapYellow > 0)
            {
                cdMult *= Math.Pow(0.85, scrapYellow); // Drifter Yellow Scrap (-15% each)
            }
            stats.CooldownMultiplier = Math.Round(cdMult * 100.0, 1);
            stats.FlatCooldownReductionSec = purity * 2.0;

            // ================= KEY PROC CHANCES =================
            if (plasmaShrimp > 0)
            {
                stats.AtgEffectiveChance = 100.0; // 100% while shielded
            }
            else if (atg > 0)
            {
                stats.AtgEffectiveChance = Math.Round(ApplyLuck(Math.Min(1.0, 0.10 * survivor.PrimaryProcCoefficient), stats.Luck) * 100.0, 1);
            }

            if (polylute > 0 || ukulele > 0)
            {
                stats.UkuleleOrPolyluteEffectiveChance = Math.Round(ApplyLuck(Math.Min(1.0, 0.25 * survivor.PrimaryProcCoefficient), stats.Luck) * 100.0, 1);
            }

            // ================= DEATH MARK TRACKER =================
            stats.HasDeathMark = deathMark > 0;
            HashSet<string> debuffs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            // Native survivor debuffs
            if (survivor.Id == "rex") { debuffs.Add("Weaken (REX)"); debuffs.Add("Root (REX)"); }
            else if (survivor.Id == "acrid") { debuffs.Add("Poison/Blight (Acrid)"); }
            else if (survivor.Id == "artificer") { debuffs.Add("Burn (Artificer)"); }
            else if (survivor.Id == "bandit") { debuffs.Add("Hemorrhage (Bandit)"); }
            else if (survivor.Id == "chef") { debuffs.Add("Oiled (CHEF)"); debuffs.Add("Burn (CHEF)"); }
            else if (survivor.Id == "falseson") { debuffs.Add("Lunar Ruin (False Son)"); }
            else if (survivor.Id == "voidfiend") { debuffs.Add("Slow (Void Fiend)"); }

            foreach (var kv in run.Inventory)
            {
                if (kv.Value <= 0) continue;
                ItemInfo it = ItemsCatalog.GetById(kv.Key);
                if (it != null && it.ProvidesDebuff && !string.IsNullOrEmpty(it.DebuffName))
                {
                    debuffs.Add(it.DebuffName);
                }
            }
            stats.ActiveDebuffNames = new List<string>(debuffs);
            stats.ActiveDebuffSources = stats.ActiveDebuffNames.Count;

            // ================= BREAKPOINT HIGHLIGHTS =================
            if (survivor.ConvertsCritToCritDamage)
            {
                stats.BreakpointHighlights.Add(string.Format("Railgunner Weakpoint Crit: {0:0.00}x de dano (Glasses nao tem cap!).", stats.CritDamageMultiplier));
            }
            else if (stats.LostSeerActive)
            {
                stats.BreakpointHighlights.Add(string.Format("Lost Seer's Lenses ativo ({0:0.00}% instakill) — Glasses de Crit foram corrompidas.", stats.LostSeerInstantKillChance));
            }
            else if (stats.GlassesNeededForMaxCrit > 0)
            {
                stats.BreakpointHighlights.Add(string.Format("Crit em {0:0.0}% — faltam {1}x Lens-Maker's Glasses para 100% Crit.", stats.CritChance, stats.GlassesNeededForMaxCrit));
            }
            else
            {
                stats.BreakpointHighlights.Add("Critico em 100%! Qualquer Lens-Maker's Glasses extra pode virar Scrap.");
            }

            if (survivor.IsProcHeavy && !stats.NeedletickActive)
            {
                if (stats.ShatterspleenCritBleed && stats.CritChance >= 99.5)
                {
                    stats.BreakpointHighlights.Add("Shatterspleen + 100% Crit = 100% Bleed garantido! Tri-Tip Dagger extra pode virar Scrap.");
                }
                else if (stats.DaggersNeededForMaxBleed > 0)
                {
                    stats.BreakpointHighlights.Add(string.Format("Bleed no M1 (proc {0:0.##}): {1:0.0}% — faltam {2}x Tri-Tip para 100%.", survivor.PrimaryProcCoefficient, stats.BleedChanceEffectivePrimary, stats.DaggersNeededForMaxBleed));
                }
                else
                {
                    stats.BreakpointHighlights.Add("Bleed em 100% no ataque primario!");
                }
            }

            if (predatory > 0)
            {
                int maxPredBonus = 36 + (predatory - 1) * 24;
                stats.BreakpointHighlights.Add(string.Format("Predatory Instincts: ate +{0}% Attack Speed extra no pico de Crits (total {1:0}%).", maxPredBonus, stats.AttackSpeedMultiplier + maxPredBonus));
            }

            if (opal > 0)
            {
                double opalDr = ArmorToDrPercent(stats.TotalArmor + opal * 100.0);
                stats.BreakpointHighlights.Add(string.Format("Oddly-shaped Opal pronto: +{0} Armadura ({1:0.0}% DR no 1o golpe!).", opal * 100, opalDr));
            }

            if (survivor.ScrapGrantsPassiveBuffs)
            {
                stats.BreakpointHighlights.Add(string.Format("Passiva Drifter (Scraps): +{0}% Move (Branco), +{1} HP/s (Verde), -{2:0}% CD (Amarelo), +{3}% Atk Speed (Vermelho).",
                    scrapWhite * 6, scrapGreen, (1.0 - Math.Pow(0.85, scrapYellow)) * 100.0, scrapRed * 30));
            }

            if (survivor.ScalesWithDrones)
            {
                stats.BreakpointHighlights.Add(string.Format("Operator Drones ativos: {0} (cada drone aumenta cargas de comando e escala Empathy Cores).", run.Drones));
            }

            return stats;
        }

        /// <summary>
        /// Overlays exact real-time CharacterBody stats read directly from Unity/RoR2 memory
        /// (capturing all active buffs, temporary attack speed, Predatory Instincts, Warbanner, Bolstering Lantern, Opal, etc.)
        /// while preserving our breakpoint, scrap, and Death Mark calculations!
        /// </summary>
        public static void ApplyLiveBodyStats(CalculatedStats stats, SurvivorInfo survivor, RoR2Companion.LiveSync.BridgeLiveStats live)
        {
            if (stats == null || live == null || !live.HasBody) return;

            if (live.MaxHealth > 0.5) stats.MaxHp = Math.Round(live.MaxHealth);
            if (live.MaxShield >= 0.0) stats.ShieldHp = Math.Round(live.MaxShield);
            if (live.Damage > 0.1) stats.BaseDamage = Math.Round(live.Damage, 1);

            if (live.AttackSpeedPct > 1.0)
                stats.AttackSpeedMultiplier = Math.Round(live.AttackSpeedPct, 1);

            if (live.MoveSpeedPct > 1.0)
                stats.MoveSpeedMultiplier = Math.Round(live.MoveSpeedPct, 1);

            stats.TotalArmor = Math.Round(live.Armor, 1);
            stats.DamageReductionPercent = ArmorToDrPercent(stats.TotalArmor);

            double drFrac = stats.DamageReductionPercent / 100.0;
            stats.EffectiveHp = Math.Round((stats.MaxHp + stats.ShieldHp) / Math.Max(0.1, 1.0 - drFrac));

            if (survivor != null && !survivor.ConvertsCritToCritDamage && !stats.LostSeerActive)
            {
                stats.CritChance = Math.Round(Math.Max(0.0, Math.Min(100.0, live.CritChance)), 1);
            }
            if (live.CritMultiplier >= 1.5)
            {
                stats.CritDamageMultiplier = Math.Round(live.CritMultiplier, 2);
            }

            if (!stats.NeedletickActive && live.BleedChance >= 0.0 && survivor != null)
            {
                double effBleed = Math.Min(1.0, (live.BleedChance / 100.0) * survivor.PrimaryProcCoefficient);
                stats.BleedChanceRaw = Math.Round(live.BleedChance, 1);
                stats.BleedChanceEffectivePrimary = Math.Round(ApplyLuck(effBleed, live.Luck) * 100.0, 1);
            }

            stats.Luck = live.Luck;
            if (live.ExtraJumps >= 0)
                stats.ExtraJumps = live.ExtraJumps;
        }

        public static double ArmorToDrPercent(double armor)
        {
            if (armor >= 0)
            {
                return Math.Round((armor / (armor + 100.0)) * 100.0, 1);
            }
            else
            {
                return Math.Round(-(1.0 - (100.0 / (100.0 - armor))) * 100.0, 1);
            }
        }

        public static double ApplyLuck(double baseProb, int luck)
        {
            if (baseProb <= 0.0) return 0.0;
            if (baseProb >= 1.0) return 1.0;
            if (luck == 0) return baseProb;
            if (luck > 0)
            {
                return 1.0 - Math.Pow(1.0 - baseProb, 1 + luck);
            }
            else
            {
                return Math.Pow(baseProb, 1 - luck);
            }
        }
    }
}
