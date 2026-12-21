using System;
using System.Collections.Generic;
using RoR2Companion.Data;

namespace RoR2Companion.Engine
{
    public static class DecisionEngine
    {
        public static DecisionReport Evaluate(SurvivorInfo survivor, RunState run, CalculatedStats stats)
        {
            DecisionReport report = new DecisionReport();
            if (survivor == null) survivor = SurvivorsCatalog.All[0];
            if (run == null) run = new RunState();
            if (stats == null) stats = StatsCalculator.Calculate(survivor, run);

            BuildScrapRecommendations(survivor, run, stats, report);
            BuildPrinterAndMultishopPriorities(survivor, run, stats, report);
            BuildBazaarAndRunAdvice(survivor, run, stats, report);
            BuildMiniHudAlerts(survivor, run, stats, report);

            return report;
        }

        private static void BuildScrapRecommendations(SurvivorInfo survivor, RunState run, CalculatedStats stats, DecisionReport report)
        {
            // 1. Over-capped Glasses (except Railgunner)
            int glasses = run.GetCount("glasses");
            if (!survivor.ConvertsCritToCritDamage && !stats.LostSeerActive && glasses > 0)
            {
                int bonusCritFromGreens = (run.GetCount("predatory") > 0 ? 5 : 0)
                    + (run.GetCount("scythe") > 0 ? 5 : 0)
                    + (run.GetCount("shatterspleen") > 0 ? 5 : 0);
                int maxUsefulGlasses = (int)Math.Ceiling(Math.Max(0.0, 100.0 - survivor.BaseCritChance - bonusCritFromGreens) / 10.0);
                if (glasses > maxUsefulGlasses)
                {
                    int excess = glasses - maxUsefulGlasses;
                    report.ScrapRecommendations.Add(new DecisionItem("Scrap", "High",
                        string.Format("Dar Scrap em {0}x Lens-Maker's Glasses (excedente)", excess),
                        string.Format("Voce ja passou de 100% Crit! Acima de {0} Glasses nao da bonus adicional neste sobrevivente.", maxUsefulGlasses)));
                }
            }

            // 2. Redundant Tri-Tip Dagger if Shatterspleen + 100% Crit
            int tritip = run.GetCount("tritip");
            if (tritip > 0 && stats.ShatterspleenCritBleed && (stats.CritChance >= 99.5 || survivor.BackstabAutoCrit))
            {
                report.ScrapRecommendations.Add(new DecisionItem("Scrap", "High",
                    string.Format("Dar Scrap em {0}x Tri-Tip Dagger", tritip),
                    "Shatterspleen + 100% Crit ja aplicam Bleed garantido em todo golpe. Transforme as adagas em Scrap branco!"));
            }

            // 3. Prayer Beads cash-in tip!
            int prayerBeads = run.GetCount("prayerbeads");
            if (prayerBeads > 0 && run.Stage >= 2)
            {
                report.ScrapRecommendations.Add(new DecisionItem("Scrap", "Good",
                    string.Format("Dar Scrap em {0}x Prayer Beads apos acumular XP!", prayerBeads),
                    "Prayer Beads converte os stats acumulados em bonus PERMANENTES quando voce da Scrap nele (e ainda ganha Green Scrap pro Bazaar!)."));
            }

            // 4. Inspect each item in bag for survivor-specific scrap opportunities
            foreach (var kv in run.Inventory)
            {
                if (kv.Value <= 0) continue;
                ItemInfo item = ItemsCatalog.GetById(kv.Key);
                if (item == null) continue;
                if (item.HasTag("Scrap") || item.Rarity == ItemRarity.Equipment || item.Rarity == ItemRarity.Page || item.Rarity == ItemRarity.Void || item.Rarity == ItemRarity.Lunar || item.Rarity == ItemRarity.Hallowed || item.Rarity == ItemRarity.Hex)
                    continue;

                // False Son loves HP items — never scrap Bison Steak / Infusion / Knurl on False Son!
                if (survivor.ScalesWithMaxHealth && (item.Id == "steak" || item.Id == "infusion" || item.Id == "titanicknurl"))
                    continue;

                // Engineer stationary turrets love Bungus!
                if (survivor.UsesStationaryTurrets && item.Id == "bungus")
                    continue;

                // Explicitly avoided item for this survivor
                if (survivor.AvoidItemIds.Contains(item.Id))
                {
                    report.ScrapRecommendations.Add(new DecisionItem("Scrap", "High",
                        string.Format("Dar Scrap em {0}x {1} ({2})", kv.Value, item.Name, item.GetRarityLabelPt()),
                        string.Format("Baixa sinergia ou conflito com {0}. Melhor virar {1} Scrap.", survivor.Name, item.GetRarityLabelPt())));
                    continue;
                }

                // Bustling Fungus on non-Engineer
                if (item.Id == "bungus" && !survivor.UsesStationaryTurrets)
                {
                    report.ScrapRecommendations.Add(new DecisionItem("Scrap", "Medium",
                        string.Format("Scrap (ou segure p/ Wungus): {0}x Bustling Fungus", kv.Value),
                        "Ficar parado e perigoso neste boneco. De Scrap branco ou mantenha apenas se quiser transformar em Weeping Fungus (Void)."));
                    continue;
                }

                // Extra Chronobauble (>1)
                if (item.Id == "chronobauble" && kv.Value > 1)
                {
                    report.ScrapRecommendations.Add(new DecisionItem("Scrap", "Medium",
                        string.Format("Dar Scrap em {0}x Chronobauble (mantenha 1x)", kv.Value - 1),
                        "Apenas 1x Chronobauble ja basta para Slow + Death Mark. Os extras viram otimo Green Scrap!"));
                    continue;
                }

                // Roll of Pennies / Ghor's Tome late game
                if ((item.Id == "pennies" || item.Id == "ghorstome") && run.Stage >= 4)
                {
                    report.ScrapRecommendations.Add(new DecisionItem("Scrap", "High",
                        string.Format("Dar Scrap em {0}x {1} (Stage {2})", kv.Value, item.Name, run.Stage),
                        "Itens de ouro perdem valor no Stage 4-5 / chefe final. Converta em Scrap para Printers/Bazaar!"));
                    continue;
                }

                // Fireworks before Mithrix
                if (item.Id == "fireworks" && run.Stage >= 5)
                {
                    report.ScrapRecommendations.Add(new DecisionItem("Scrap", "Medium",
                        string.Format("Dar Scrap em {0}x Bundle of Fireworks (Stage {1})", kv.Value, run.Stage),
                        "Nao ha baus na arena do chefe final — aproveite para virar White Scrap antes do teleporte."));
                    continue;
                }

                // General high scrap score items (Steak, Squid Polyp, Monster Tooth, Warbanner, Stun Grenade, Leeching Seed)
                if (item.BaseScrapScore >= 4)
                {
                    string extra = survivor.ScrapGrantsPassiveBuffs
                        ? " Na Drifter, transformar em Scrap ainda te da BUFF PASSIVO permanente!"
                        : "";
                    report.ScrapRecommendations.Add(new DecisionItem("Scrap", item.BaseScrapScore == 5 ? "High" : "Medium",
                        string.Format("Candidato a Scrap: {0}x {1} ({2})", kv.Value, item.Name, item.GetRarityLabelPt()),
                        item.QuickTip + extra));
                }
            }

            if (report.ScrapRecommendations.Count == 0)
            {
                if (run.GetTotalItemCount() == 0)
                {
                    report.ScrapRecommendations.Add(new DecisionItem("Scrap", "Good",
                        "Adicione seus itens da run acima",
                        "Assim que voce registrar seus itens (digite 2-3 letras + Enter), eu sinalizo automaticamente o que vale virar Scrap para " + survivor.Name + "."));
                }
                else
                {
                    report.ScrapRecommendations.Add(new DecisionItem("Scrap", "Good",
                        "Inventario bem enxuto!",
                        "Nenhum item claramente ruim ou excedente detectado na sua build atual de " + survivor.Name + "."));
                }
            }
        }

        private static void BuildPrinterAndMultishopPriorities(SurvivorInfo survivor, RunState run, CalculatedStats stats, DecisionReport report)
        {
            // 1. Mobility check (critical in RoR2!)
            int mobilityCount = run.GetCount("hoof") + run.GetCount("energydrink") + run.GetCount("mocha") + run.GetCount("waxquail") + run.GetCount("feather");
            if (mobilityCount < 2)
            {
                report.PrinterAndMultishopPriorities.Add(new DecisionItem("Printer", "High",
                    "PRIORIDADE #1: Mobilidade (Hoof / Energy Drink / Mocha / Hopoo Feather)",
                    string.Format("Voce esta com pouca mobilidade ({0:0}% move speed, +{1} pulos). Em Multishops/Printers, priorize velocidade e pulo para esquivar de chefes!", stats.MoveSpeedMultiplier, stats.ExtraJumps)));
            }

            // 2. Crit breakpoint priority
            if (survivor.ConvertsCritToCritDamage)
            {
                report.PrinterAndMultishopPriorities.Add(new DecisionItem("Printer", "High",
                    "Printers Brancas: Lens-Maker's Glasses / Crowbar / Delicate Watch",
                    string.Format("Na Railgunner, Glasses nunca bate cap (cada uma da +10% Crit Damage! Atual: {0:0.00}x). Crowbar e Watch multiplicam o Weakpoint!", stats.CritDamageMultiplier)));
            }
            else if (!stats.LostSeerActive && stats.GlassesNeededForMaxCrit > 0 && !survivor.BackstabAutoCrit)
            {
                string greenTip = "";
                if (run.GetCount("scythe") == 0 || run.GetCount("predatory") == 0)
                {
                    greenTip = " Pegue 1x Harvester's Scythe e 1x Predatory Instincts (+5% Crit cada) para economizar Glasses!";
                }
                report.PrinterAndMultishopPriorities.Add(new DecisionItem("Printer", "High",
                    string.Format("Fechar 100% Crit: faltam {0}x Lens-Maker's Glasses (Atual: {1:0}%)", stats.GlassesNeededForMaxCrit, stats.CritChance),
                    "Printers de Glasses sao ouro puro." + greenTip));
            }

            // 3. Bleed / Proc priority for Proc-Heavy survivors
            if (survivor.IsProcHeavy && !stats.NeedletickActive && stats.DaggersNeededForMaxBleed > 0)
            {
                report.PrinterAndMultishopPriorities.Add(new DecisionItem("Printer", "High",
                    string.Format("Escalar Proc/Bleed: faltam {0}x Tri-Tip Dagger (Bleed M1: {1:0}%)", stats.DaggersNeededForMaxBleed, stats.BleedChanceEffectivePrimary),
                    "Em Printers Verdes, busque AtG Missile Mk. 1, Ukulele/Polylute ou Plasma Shrimp. Em Brancas, Tri-Tip e Soldier's Syringe."));
            }

            // 4. Burst / Bands priority for Burst-Heavy survivors
            if (survivor.IsBurstHeavy)
            {
                int bands = run.GetCount("runaldsband") + run.GetCount("kjarosband");
                if (bands == 0 && run.GetCount("singularityband") == 0)
                {
                    report.PrinterAndMultishopPriorities.Add(new DecisionItem("Printer", "High",
                        "Buscar Runald's Band e Kjaro's Band (Printers/Multishops Verdes)",
                        survivor.Name + " tem golpes >=400% dano que ativam Bands constantemente! (Dica: garanta os 2 botoes no Stage 2 Abandoned Aqueduct!)."));
                }
                if (run.GetCount("crowbar") == 0 && survivor.Id != "acrid")
                {
                    report.PrinterAndMultishopPriorities.Add(new DecisionItem("Printer", "Medium",
                        "Crowbar / Delicate Watch / Focus Crystal (Multiplicadores de Burst)",
                        "Empilhar multiplicadores de categorias diferentes (Watch x Crowbar x Bands) gera muito mais dano do que repetir um unico item."));
                }
            }

            // 5. Melee Focus Crystal check
            if (survivor.IsMelee && run.GetCount("focuscrystal") < 3)
            {
                report.PrinterAndMultishopPriorities.Add(new DecisionItem("Printer", "High",
                    string.Format("Priorizar Focus Crystal (Atual: {0}x)", run.GetCount("focuscrystal")),
                    survivor.Name + " luta dentro de 13m quase o tempo todo — cada Focus Crystal e +20% dano multiplicativo barato!"));
            }

            // 6. False Son Max Health Growth check
            if (survivor.ScalesWithMaxHealth)
            {
                report.PrinterAndMultishopPriorities.Add(new DecisionItem("Printer", "High",
                    "False Son Growth: Bison Steak / Infusion / Titanic Knurl / Prayer Beads",
                    "No False Son, qualquer Printer de Bison Steak ou Infusion aumenta suas cargas de Lunar Spikes, Armor, Atk Speed e Move Speed!"));
            }

            // 7. Operator Drones check
            if (survivor.ScalesWithDrones)
            {
                report.PrinterAndMultishopPriorities.Add(new DecisionItem("Printer", "High",
                    string.Format("Operator: Compre todos os Drones ({0} ativos) + Box of Dynamite", run.Drones),
                    "Priorize Drone Shops, Drone Combiners, Spare Drone Parts, Empathy Cores e itens on-hit (Proc 1.0 nas rajadas!)."));
            }

            // 8. AoE clear check (Stages 1-3)
            int aoeCount = run.GetCount("gasoline") + run.GetCount("wisp") + run.GetCount("ukulele") + run.GetCount("voidsent") + run.GetCount("ceremonialdagger");
            if (aoeCount == 0)
            {
                report.PrinterAndMultishopPriorities.Add(new DecisionItem("Printer", "Medium",
                    "Falta limpeza em area (AoE): Gasoline ou Will-o'-the-Wisp",
                    "1-2x Gasoline ou 1x Will-o'-the-Wisp aceleram drasticamente o ritmo de farm e evitam ser cercado por Wisps/Lesser enemies."));
            }

            // 9. Defense check (Stage 3+)
            int defCount = run.GetCount("opal") + run.GetCount("toughertimes") + run.GetCount("saferspaces") + run.GetCount("rap") + run.GetCount("rosebuckler");
            if (defCount < 2 && run.Stage >= 2)
            {
                report.PrinterAndMultishopPriorities.Add(new DecisionItem("Printer", "Medium",
                    "Reforcar Defesa: Oddly-shaped Opal / Tougher Times (ou Safer Spaces) / RAP",
                    "1x Opal (+100 armadura no 1o hit) e 1x Repulsion Armor Plate protegem muito sua run contra burst e DoTs."));
            }

            // 10. Core items still missing (compact list)
            List<string> missingCoreNames = new List<string>();
            for (int i = 0; i < survivor.CoreItemIds.Count && missingCoreNames.Count < 5; i++)
            {
                string cid = survivor.CoreItemIds[i];
                if (run.GetCount(cid) == 0)
                {
                    ItemInfo it = ItemsCatalog.GetById(cid);
                    if (it != null) missingCoreNames.Add(it.Name);
                }
            }
            if (missingCoreNames.Count > 0)
            {
                report.PrinterAndMultishopPriorities.Add(new DecisionItem("Printer", "Good",
                    "Itens S-Tier de " + survivor.Name + " que ainda nao estao na build:",
                    string.Join("  •  ", missingCoreNames.ToArray())));
            }
        }

        private static void BuildBazaarAndRunAdvice(SurvivorInfo survivor, RunState run, CalculatedStats stats, DecisionReport report)
        {
            // 1. Cauldron readiness (White -> Green, Green -> Red)
            int totalGreenFuel = stats.GreenScrapCount + stats.RegenScrapCount;
            if (totalGreenFuel >= 5)
            {
                report.BazaarAndRunAdvice.Add(new DecisionItem("Bazaar", "Good",
                    string.Format("CAULDRON VERMELHO PRONTO! ({0} Green Scrap + {1} Regen Scrap)", stats.GreenScrapCount, stats.RegenScrapCount),
                    "Visite o Bazaar Between Time (Newt Altar)! Voce ja pode trocar 5 verdes por 1 Item Lendario (Vermelho) escolhido!"));
            }
            else if (stats.RegenScrapCount > 0)
            {
                report.BazaarAndRunAdvice.Add(new DecisionItem("Bazaar", "Good",
                    string.Format("Regenerating Scrap ({0}x): visite o Bazaar toda fase!", stats.RegenScrapCount),
                    string.Format("Cada Regen Scrap conta como Green Scrap gratis todo stage. Faltam apenas {0} Green Scraps para 1 Vermelho no Cauldron!", Math.Max(0, 5 - totalGreenFuel))));
            }

            if (stats.WhiteScrapCount >= 3)
            {
                report.BazaarAndRunAdvice.Add(new DecisionItem("Bazaar", "Good",
                    string.Format("Cauldron Verde pronto no Bazaar ({0}x White Scrap)", stats.WhiteScrapCount),
                    "Voce pode trocar 3 White Scraps por 1 Verde forte no Bazaar (ex: AtG, Bands, Hopoo Feather, Scythe)."));
            }

            // 2. Sale Star reminder
            if (run.GetCount("salestar") > 0)
            {
                report.BazaarAndRunAdvice.Add(new DecisionItem("Alert", "Good",
                    "SALE STAR ATIVA: guarde para Bau Grande ou Bau Lendario!",
                    "No Stage 4 (Abyssal Depths / Sundered Grove / Siren's Call), abra o Bau Lendario primeiro para duplicar seu item Vermelho!"));
            }

            // 3. Death Mark progress
            if (stats.HasDeathMark)
            {
                if (stats.ActiveDebuffSources >= 4)
                {
                    report.BazaarAndRunAdvice.Add(new DecisionItem("Alert", "Good",
                        string.Format("DEATH MARK ATIVAVEL! ({0}/4 fontes de debuff)", stats.ActiveDebuffSources),
                        "Debuffs disponiveis: " + string.Join(", ", stats.ActiveDebuffNames.ToArray()) + ". (+50% de dano total!)"));
                }
                else
                {
                    report.BazaarAndRunAdvice.Add(new DecisionItem("Alert", "Warning",
                        string.Format("Death Mark incompleto: {0}/4 debuffs!", stats.ActiveDebuffSources),
                        string.Format("Faltam {0} fontes de debuff! Busque Chronobauble (Slow), Tri-Tip (Bleed), Gasoline (Burn), Runald's Band ou Shattering Justice.", 4 - stats.ActiveDebuffSources)));
                }
            }
            else if (stats.ActiveDebuffSources >= 3)
            {
                report.BazaarAndRunAdvice.Add(new DecisionItem("Alert", "Good",
                    string.Format("Voce ja tem {0} fontes de debuff — Death Mark vale MUITO!", stats.ActiveDebuffSources),
                    "Fontes atuais: " + string.Join(", ", stats.ActiveDebuffNames.ToArray()) + ". Se ver Death Mark em Multishop/Printer, pegue na hora!"));
            }

            // 4. Plasma Shrimp shield check
            if (run.GetCount("plasmashrimp") > 0 && stats.ShieldHp <= 0)
            {
                report.BazaarAndRunAdvice.Add(new DecisionItem("Alert", "Warning",
                    "Plasma Shrimp precisa de Escudo ativo!",
                    "Pegue 1-2x Personal Shield Generator ou Transcendence no Bazaar para manter 100% de uptime nos misseis de Plasma Shrimp."));
            }

            // 5. Active Hexes (Hallowed Concepts)
            if (stats.ActiveHexCount > 0)
            {
                report.BazaarAndRunAdvice.Add(new DecisionItem("Alert", "Warning",
                    string.Format("{0} Hex(es) ativo(s) — procure um Hallowed Shrine!", stats.ActiveHexCount),
                    "Purificar seus Hexes em um Hallowed Shrine converte as maldicoes em Hallowed Items poderosos (ex: Stained Scimitar, Sanguine Chalice, Dream Crucible)!"));
            }

            // 6. Void Fiend healing / void count warning
            if (survivor.Id == "voidfiend")
            {
                int voidItems = 0;
                foreach (var kv in run.Inventory)
                {
                    ItemInfo it = ItemsCatalog.GetById(kv.Key);
                    if (it != null && it.Rarity == ItemRarity.Void) voidItems += kv.Value;
                }
                int minCorr = Math.Min(100, voidItems * 2);
                report.BazaarAndRunAdvice.Add(new DecisionItem("Bazaar", minCorr >= 26 ? "Warning" : "Good",
                    string.Format("Void Fiend — Corrupcao minima atual: {0}% ({1} itens Void)", minCorr, voidItems),
                    minCorr >= 26
                        ? "Acima de 25% de corrupcao minima voce ja tem R disponivel com mais frequencia, mas cuidado ao chegar perto de 50+ Void (forma corrompida fixa sem cura do R)."
                        : "Cada item Void soma +2% de corrupcao minima. Evite empilhar cura (Wungus/Scythe) se quiser manter forma Corrompida!"));
            }

            // 7. Shaped Glass OSP warning
            if (!stats.HasOneShotProtection)
            {
                report.BazaarAndRunAdvice.Add(new DecisionItem("Alert", "Warning",
                    "ATENCAO: One-Shot Protection DESATIVADA (Shaped Glass)!",
                    "Qualquer projetil forte pode te matar instantaneamente. Priorize Safer Spaces, Oddly-shaped Opal e mobilidade extrema!"));
            }

            // 8. Lunar Trap Warnings for specific survivors
            if (survivor.IsProcHeavy && run.GetCount("purity") > 0)
            {
                report.BazaarAndRunAdvice.Add(new DecisionItem("Bazaar", "Warning",
                    "Alerta de Sorte: Purity esta reduzindo seus procs!",
                    string.Format("Sorte atual: {0}. Em {1}, Purity derruba a chance de Bleed, AtG e Crit — compense com 57 Leaf Clover ou evite mais stacks.", stats.Luck, survivor.Name)));
            }
            if ((survivor.Id == "rex" || survivor.HealingIsRecoverable) && run.GetCount("transcendence") > 0)
            {
                report.BazaarAndRunAdvice.Add(new DecisionItem("Bazaar", "Warning",
                    "CONFLITO CRITICO: Transcendence em " + survivor.Name + "!",
                    "Transcendence bloqueia mecanicas baseadas em HP/Cura direta. Evite em runs futuras com este sobrevivente!"));
            }

            // 9. Survivor-specific Bazaar tips
            for (int i = 0; i < survivor.RunAndBazaarTips.Count; i++)
            {
                report.BazaarAndRunAdvice.Add(new DecisionItem("Bazaar", "Good",
                    "Dica " + survivor.Name,
                    survivor.RunAndBazaarTips[i]));
            }
        }

        private static void BuildMiniHudAlerts(SurvivorInfo survivor, RunState run, CalculatedStats stats, DecisionReport report)
        {
            // Keep top 2-3 super crisp alerts for the compact Mini-HUD!
            if (stats.ActiveHexCount > 0)
            {
                report.MiniHudAlerts.Add(string.Format("HEX ({0}): Purifique no Hallowed Shrine!", stats.ActiveHexCount));
            }

            if (!stats.HasOneShotProtection)
            {
                report.MiniHudAlerts.Add("SEM OSP (Shaped Glass) — cuidado com burst!");
            }

            if (stats.GreenScrapCount + stats.RegenScrapCount >= 5)
            {
                report.MiniHudAlerts.Add("BAZAAR: 5+ Verdes prontos p/ Item Vermelho!");
            }
            else if (run.GetCount("salestar") > 0)
            {
                report.MiniHudAlerts.Add("Sale Star pronta: abra Bau Grande/Lendario!");
            }

            if (!survivor.ConvertsCritToCritDamage && !stats.LostSeerActive && stats.GlassesNeededForMaxCrit > 0 && stats.GlassesNeededForMaxCrit <= 10 && !survivor.BackstabAutoCrit)
            {
                report.MiniHudAlerts.Add(string.Format("Faltam {0}x Glasses p/ 100% Crit", stats.GlassesNeededForMaxCrit));
            }
            else if (survivor.ConvertsCritToCritDamage)
            {
                report.MiniHudAlerts.Add(string.Format("Weakpoint Crit: {0:0.00}x (empilhe Glasses!)", stats.CritDamageMultiplier));
            }

            if (report.ScrapRecommendations.Count > 0 && report.ScrapRecommendations[0].Severity == "High")
            {
                report.MiniHudAlerts.Add(report.ScrapRecommendations[0].Title);
            }

            if (stats.HasDeathMark)
            {
                report.MiniHudAlerts.Add(string.Format("Death Mark: {0}/4 debuffs", stats.ActiveDebuffSources));
            }

            if (report.MiniHudAlerts.Count == 0 && report.PrinterAndMultishopPriorities.Count > 0)
            {
                report.MiniHudAlerts.Add(report.PrinterAndMultishopPriorities[0].Title);
            }
        }
    }
}
