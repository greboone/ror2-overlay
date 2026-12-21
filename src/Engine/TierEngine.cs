using System;
using System.Collections.Generic;
using RoR2Companion.Data;

namespace RoR2Companion.Engine
{
    public enum ItemTierRank
    {
        SPlus = 6,
        S = 5,
        A = 4,
        B = 3,
        C = 2,
        Avoid = 1
    }

    public class TierEvaluation
    {
        public ItemInfo Item { get; set; }
        public ItemTierRank Rank { get; set; }
        public int Score { get; set; } // 0..100 for exact tie-breaking inside a selection menu
        public string TierLabel { get; set; }
        public string Reason { get; set; }
        public int CurrentStacks { get; set; }

        public static string RankToLabel(ItemTierRank r)
        {
            switch (r)
            {
                case ItemTierRank.SPlus: return "S+";
                case ItemTierRank.S: return "S";
                case ItemTierRank.A: return "A";
                case ItemTierRank.B: return "B";
                case ItemTierRank.C: return "C";
                case ItemTierRank.Avoid: return "EVITAR";
                default: return "B";
            }
        }
    }

    /// <summary>
    /// Dynamic RoR2 Community-Build Tier Engine.
    /// Evaluates every item (S+, S, A, B, C, EVITAR) specifically for the active survivor
    /// AND dynamically adjusts based on your current run inventory, caps, combos, and deficits.
    /// </summary>
    public static class TierEngine
    {
        public static TierEvaluation EvaluateItem(ItemInfo item, SurvivorInfo survivor, RunState run, CalculatedStats stats)
        {
            if (survivor == null) survivor = SurvivorsCatalog.All[0];
            if (run == null) run = new RunState();
            if (stats == null) stats = StatsCalculator.Calculate(survivor, run);

            if (item == null)
            {
                return new TierEvaluation
                {
                    Rank = ItemTierRank.B,
                    Score = 50,
                    TierLabel = "B",
                    Reason = "Item desconhecido."
                };
            }

            int owned = run.GetCount(item.Id);

            // 1. Hexes (Hallowed Concepts — ranked from least-punishing S+ down to run-ending EVITAR!)
            if (item.Rarity == ItemRarity.Hex)
            {
                return EvaluateHex(item, owned, survivor, run, stats);
            }

            // 1B. Equipments (Active / Usable Items)
            if (item.Rarity == ItemRarity.Equipment)
            {
                return EvaluateEquipment(item, owned, survivor, run, stats);
            }

            // 1C. N'Tormat Blue Pages (Hallowed Concepts)
            if (item.Rarity == ItemRarity.Page)
            {
                return EvaluatePage(item, owned, survivor, run, stats);
            }

            // 2. Hard Survivor-Specific Avoid / Trap Rules FIRST
            if (survivor.AvoidItemIds.Contains(item.Id))
            {
                string avoidReason = GetSpecificAvoidReason(item, survivor);
                return Build(item, owned, ItemTierRank.Avoid, 10, avoidReason);
            }

            // 3. Hard Dynamic Cap / Redundancy Rules
            if (item.Id == "glasses")
            {
                if (survivor.ConvertsCritToCritDamage)
                    return Build(item, owned, ItemTierRank.SPlus, 98, "S+ na Railgunner: sem cap! Cada Glasses soma +10% Dano Critico permanente.");
                if (stats.LostSeerActive)
                    return Build(item, owned, ItemTierRank.B, 52, "Lost Seer's ativo: vai virar +0.5% instakill em vez de Crit.");
                if (!survivor.BackstabAutoCrit && stats.GlassesNeededForMaxCrit <= 0)
                    return Build(item, owned, ItemTierRank.Avoid, 15, "Crit ja esta em 100%! Glasses extra nao da bonus — pegue outro item ou de Scrap.");
                if (!survivor.BackstabAutoCrit && stats.GlassesNeededForMaxCrit > 0)
                    return Build(item, owned, ItemTierRank.SPlus, 94, string.Format("Essencial: faltam {0}x Glasses para fechar 100% Crit!", stats.GlassesNeededForMaxCrit));
            }

            if (item.Id == "tritip")
            {
                if (stats.ShatterspleenCritBleed && (stats.CritChance >= 99.5 || survivor.BackstabAutoCrit))
                    return Build(item, owned, ItemTierRank.C, 28, "Redundante: Shatterspleen + 100% Crit ja aplicam 100% Bleed.");
                if (stats.NeedletickActive)
                    return Build(item, owned, ItemTierRank.B, 55, "Sera corrompido em Needletick (+10% Collapse).");
                if (survivor.IsProcHeavy && stats.DaggersNeededForMaxBleed > 0)
                    return Build(item, owned, ItemTierRank.SPlus, 93, string.Format("Core de Proc em {0}: faltam {1}x para 100% Bleed no M1!", survivor.Name, stats.DaggersNeededForMaxBleed));
            }

            // False Son Max-Health Growth meta
            if (survivor.ScalesWithMaxHealth)
            {
                if (item.Id == "steak" || item.Id == "infusion" || item.Id == "titanicknurl" || item.Id == "prayerbeads")
                    return Build(item, owned, ItemTierRank.SPlus, 95, "META False Son: HP Maximo escala Growth (+Lunar Spikes, Armor, Atk e Move Speed)!");
                if (item.Id == "stoneflux")
                {
                    bool hasMobility = stats.MoveSpeedMultiplier >= 140.0 || run.GetCount("waxquail") >= 1;
                    return Build(item, owned, hasMobility ? ItemTierRank.S : ItemTierRank.C, hasMobility ? 84 : 32,
                        hasMobility ? "Otimo no False Son com mobilidade alta (+100% HP = Growth absurdo!)." : "Cuidado: corta sua velocidade pela metade — garanta Hoof/Wax Quail antes.");
                }
            }

            // Drifter Scrap Hoarder meta
            if (survivor.ScrapGrantsPassiveBuffs && item.HasTag("Scrap"))
            {
                return Build(item, owned, ItemTierRank.SPlus, 92, "META Drifter: Scraps dao buffs passivos permanentes (Move/Regen/CDR/Atk Speed)!");
            }

            // Engineer Stationary Turrets meta
            if (survivor.UsesStationaryTurrets)
            {
                if (item.Id == "bungus")
                    return Build(item, owned, ItemTierRank.SPlus, 97, "META Engineer: cura infinita em area nas torres fixas (combo com N'kuhana/Aegis)!");
                if (item.Id == "lysatecell")
                    return Build(item, owned, ItemTierRank.SPlus, 99, "META Engineer: +1 TORRE ativa simultanea (+50% DPS total)!");
            }

            // Operator Drone Fleet meta
            if (survivor.ScalesWithDrones)
            {
                if (item.Id == "sparedroneparts" || item.Id == "empathycores" || item.Id == "boxofdynamite" || item.Id == "orphanedcore")
                    return Build(item, owned, ItemTierRank.SPlus, 97, "META Operator: sinergia absurda com sua frota de drones!");
            }

            // 4. Explosive Build Combos (Dynamic Synergies)
            if (item.Id == "icbm" && (run.GetCount("atg") > 0 || run.GetCount("plasmashrimp") > 0 || run.GetCount("fireworks") > 0))
                return Build(item, owned, ItemTierRank.SPlus, 99, "EXODIA: triplica todos os seus misseis (AtG / Plasma Shrimp)!");

            if ((item.Id == "atg" || item.Id == "plasmashrimp") && run.GetCount("icbm") > 0)
                return Build(item, owned, ItemTierRank.SPlus, 99, "EXODIA com Pocket I.C.B.M.: dispara 3x misseis por proc!");

            if (item.Id == "ignitiontank" && (run.GetCount("gasoline") > 0 || run.GetCount("moltenperf") > 0 || survivor.Id == "artificer" || survivor.Id == "chef"))
                return Build(item, owned, ItemTierRank.SPlus, 96, "COMBO NUCLEAR: +300% dano em todo o seu Burn!");

            if (item.Id == "gasoline" && run.GetCount("ignitiontank") > 0)
                return Build(item, owned, ItemTierRank.SPlus, 95, "COMBO NUCLEAR com Ignition Tank: explode o mapa inteiro em fogo!");

            if (item.Id == "deathmark" && stats.ActiveDebuffSources >= 3)
                return Build(item, owned, ItemTierRank.SPlus, 95, string.Format("Voce ja tem {0} fontes de debuff — Death Mark libera +50% dano total!", stats.ActiveDebuffSources));

            if (item.ProvidesDebuff && stats.HasDeathMark && stats.ActiveDebuffSources < 4 && owned == 0)
                return Build(item, owned, ItemTierRank.S, 88, string.Format("Fecha fonte de debuff ({0}/4) para ativar seu Death Mark (+50% dano)!", stats.ActiveDebuffSources + 1));

            if (item.Id == "laserscope" && (stats.CritChance >= 70.0 || survivor.ConvertsCritToCritDamage || survivor.BackstabAutoCrit))
                return Build(item, owned, ItemTierRank.SPlus, 97, "Crit alto/garantido: Laser Scope aumenta seu multiplicador critico em +100%!");

            if (item.Id == "psg" && run.GetCount("plasmashrimp") > 0 && owned < 2)
                return Build(item, owned, ItemTierRank.S, 85, "Essencial p/ manter o escudo do Plasma Shrimp ativo!");

            if (item.Id == "salestar")
            {
                if (owned == 0 && run.Stage <= 4)
                    return Build(item, owned, ItemTierRank.SPlus, 94, "1o stack OBRIGATORIO: garante +1 item gratis no 1o bau da fase (guarde p/ Bau Grande ou Lendario no Stage 4)!");
                if (owned == 0 && run.Stage >= 5)
                    return Build(item, owned, ItemTierRank.B, 54, "No Stage 5+ ha poucos baus — priorize dano/mobilidade para o chefe.");
                if (owned == 1)
                    return Build(item, owned, ItemTierRank.B, 56, "Voce ja tem 1x Sale Star (efeito garantido ja ativo!). Extras so adicionam ~5% chance de 3+ itens no 1o bau — priorize Bands/AtG/mobilidade.");
                return Build(item, owned, ItemTierRank.C, 38, string.Format("Retorno muito baixo apos 1x (voce ja tem x{0}). Priorize combate ou transforme extras em Green Scrap!", owned));
            }

            if (item.Id == "regenscrap")
            {
                if (run.Stage >= 5)
                    return Build(item, owned, ItemTierRank.C, 36, "Stage 5+: sem mais Red Cauldrons ate o chefe final (nao da status de combate!).");

                if (owned >= 10)
                    return Build(item, owned, ItemTierRank.B, 54, string.Format("Voce ja tem {0}x (2+ Itens Vermelhos gratis/fase no Bazaar!). Priorize itens de combate agora!", owned));

                if (owned >= 5)
                    return Build(item, owned, ItemTierRank.A, 70, string.Format("Breakpoint 5x fechado ({0}x = 1 Vermelho gratis/fase no Bazaar!). Priorize Bands/AtG/dano — so rende outro Vermelho ao chegar em 10x.", owned));

                // Check whether player already has at least 1 core combat/mobility green online before recommending economy scrap
                bool hasCoreGreen = (run.GetCount("kjarosband") + run.GetCount("runaldsband") + run.GetCount("atg")
                    + run.GetCount("ukulele") + run.GetCount("wisp") + run.GetCount("feather") + run.GetCount("waxquail")) >= 1;
                int missingFor5 = 5 - owned;
                if (hasCoreGreen)
                    return Build(item, owned, ItemTierRank.SPlus, 92, string.Format("Faltam {0}x p/ fechar 5x (= 1 Item Vermelho gratis TODA fase no Bazaar!).", missingFor5));
                return Build(item, owned, ItemTierRank.S, 88, string.Format("Otimo p/ Bazaar (faltam {0}x p/ 5x = 1 Vermelho/fase), mas garanta seu 1o Band/AtG/mobilidade antes!", missingFor5));
            }

            if (item.Id == "sonorouswhispers" && run.Stage <= 4)
                return Build(item, owned, ItemTierRank.SPlus, 96, "Snowball absurdo: elites e bosses passam a dropar itens extras!");

            // 5. Deficit Boosts (Mobility & AoE)
            int mobilityCount = run.GetCount("hoof") + run.GetCount("energydrink") + run.GetCount("mocha") + run.GetCount("waxquail") + run.GetCount("feather");
            if (mobilityCount < 2 && (item.Id == "hoof" || item.Id == "energydrink" || item.Id == "mocha" || item.Id == "feather" || item.Id == "waxquail"))
                return Build(item, owned, ItemTierRank.SPlus, 92, "PRIORIDADE DE RUN: voce esta com pouca mobilidade — pegue para esquivar de chefes!");

            int aoeCount = run.GetCount("gasoline") + run.GetCount("wisp") + run.GetCount("ukulele") + run.GetCount("voidsent") + run.GetCount("ceremonialdagger");
            if (aoeCount == 0 && (item.Id == "gasoline" || item.Id == "wisp" || item.Id == "ukulele"))
                return Build(item, owned, ItemTierRank.SPlus, 91, "PRIORIDADE DE RUN: falta limpeza em area (AoE) para controlar hordas!");

            // 6. Core S-Tier list from Survivor Meta Builds
            if (survivor.CoreItemIds.Contains(item.Id))
            {
                // Avoid stacking too many 1-stack wonders unnecessarily
                if (item.Id == "chronobauble" && owned >= 1)
                    return Build(item, owned, ItemTierRank.C, 30, "Voce ja tem 1x Chronobauble (so precisa de 1 p/ Slow + Death Mark).");
                return Build(item, owned, ItemTierRank.SPlus, 91, string.Format("Core S-Tier na build de {0}. {1}", survivor.Name, item.QuickTip));
            }

            // 7. Great A/S-Tier list from Survivor Meta Builds
            if (survivor.GreatItemIds.Contains(item.Id))
            {
                if (item.Id == "opal" && owned == 0)
                    return Build(item, owned, ItemTierRank.S, 86, "1o stack de Opal da +100 Armadura (50% DR) no 1o golpe pesado!");
                if ((item.Id == "scythe" || item.Id == "predatory") && owned == 0 && !survivor.ConvertsCritToCritDamage)
                    return Build(item, owned, ItemTierRank.S, 87, "1o stack da +5% Crit oculto + excelente efeito!");
                return Build(item, owned, ItemTierRank.S, 82, string.Format("Excelente sinergia com {0}. {1}", survivor.Name, item.QuickTip));
            }

            // 8. General High-Value First Stacks & Meta Universal Items
            if ((item.Id == "scythe" || item.Id == "predatory") && owned == 0)
                return Build(item, owned, ItemTierRank.S, 84, "1o stack da +5% Crit oculto (economiza Glasses) + cura/attack speed!");
            if (item.Id == "opal" && owned == 0)
                return Build(item, owned, ItemTierRank.S, 83, "1o stack = 50% DR no primeiro golpe recebido (protege Watch/OSP).");
            if (item.Id == "rap" && owned == 0)
                return Build(item, owned, ItemTierRank.A, 78, "1o stack de RAP e otimo contra DoTs (Burn/Bleed) e ataques rapidos.");
            if (item.Id == "chronobauble" && owned == 0)
                return Build(item, owned, ItemTierRank.A, 72, "1o stack aplica Slow confiavel (otimo para Death Mark).");
            if (item.Id == "chronobauble" && owned >= 1)
                return Build(item, owned, ItemTierRank.C, 28, "Voce ja tem 1x Chronobauble — extras valem mais como Green Scrap.");

            // Universal top-tier legendaries/voids/hallowed
            if (item.Id == "clover" || item.Id == "behemoth" || item.Id == "saferspaces" || item.Id == "polylute"
                || item.Id == "atg" || item.Id == "shatterspleen" || item.Id == "chargedperf" || item.Id == "dios"
                || item.Id == "headset" || item.Id == "alienhead" || item.Id == "dreamcrucible" || item.Id == "stainedscimitar")
            {
                return Build(item, owned, ItemTierRank.S, 84, "Item universalmente fortissimo no meta atual. " + item.QuickTip);
            }

            // Archetype-driven scoring for all other items
            int score = 58;
            List<string> reasons = new List<string>();

            if (survivor.IsMelee && item.HasTag("Melee")) { score += 20; reasons.Add("sinergia melee"); }
            if (survivor.IsProcHeavy && item.HasTag("Proc")) { score += 16; reasons.Add("escala com proc alto"); }
            if (survivor.IsBurstHeavy && item.HasTag("Burst")) { score += 18; reasons.Add("escala com burst"); }
            if (survivor.IsAttackSpeedHeavy && item.HasTag("AttackSpeed")) { score += 14; reasons.Add("escala com Attack Speed"); }
            if (item.HasTag("Mobility") || item.HasTag("MoveSpeed")) { score += 12; reasons.Add("mobilidade sempre util"); }
            if (item.HasTag("Damage") || item.HasTag("Crit")) { score += 10; }
            if (item.HasTag("Defense")) { score += 8; }
            if (item.Rarity == ItemRarity.Hallowed) { score += 16; reasons.Add("Hallowed Item poderoso"); }
            if (item.Rarity == ItemRarity.Legendary) { score += 10; }

            // Penalize known low-impact/scrap items
            if (item.BaseScrapScore >= 5) { score -= 30; }
            else if (item.BaseScrapScore == 4) { score -= 18; }
            else if (item.BaseScrapScore == 3) { score -= 6; }

            // Late-stage economy penalty
            if (item.HasTag("Economy") && run.Stage >= 5 && item.Id != "salestar" && item.Id != "sonorouswhispers")
            {
                score -= 22;
                reasons.Add("perde valor no Stage 5+");
            }

            // Risky Lunars fallback
            if (item.Rarity == ItemRarity.Lunar)
            {
                score = Math.Min(score, 58);
                reasons.Add("Lunar: avalie a penalidade antes de pegar");
            }

            ItemTierRank rank = ScoreToRank(score);
            string summaryReason = reasons.Count > 0
                ? string.Format("{0} ({1}).", item.QuickTip, string.Join(", ", reasons.ToArray()))
                : item.QuickTip;

            return Build(item, owned, rank, score, summaryReason);
        }

        private static TierEvaluation EvaluateEquipment(ItemInfo item, int owned, SurvivorInfo survivor, RunState run, CalculatedStats stats)
        {
            string id = item.Id;
            bool hasGesture = run.GetCount("gesture") > 0;
            int fuelCells = run.GetCount("fuelcell");
            bool hasBands = run.GetCount("runaldsband") > 0 || run.GetCount("kjarosband") > 0;

            // 1. Exodia / Run-Defining Equipment Combos
            if (id == "eq_missile" && run.GetCount("icbm") > 0)
                return Build(item, owned, ItemTierRank.SPlus, 99, "EXODIA com Pocket I.C.B.M.: dispara 36 misseis teleguiados por uso!");
            if (id == "eq_tonic" && ((hasGesture && fuelCells >= 3) || run.GetCount("gesture") >= 4))
                return Build(item, owned, ItemTierRank.SPlus, 99, "PERMA-TONIC: 100% uptime (+100% Dano, +70% Atk Speed, +50% HP) sem penalidade!");
            if (id == "eq_blastshower" && (hasBands || run.GetCount("saferspaces") > 0) && (hasGesture || fuelCells >= 2))
                return Build(item, owned, ItemTierRank.SPlus, 98, "COMBO INFINITO: reseta cooldown de Runald's/Kjaro's Band e Safer Spaces!");
            if (id == "eq_fmp" && (run.GetCount("gasoline") > 0 || run.GetCount("wisp") > 0 || run.GetCount("ceremonialdagger") > 0 || run.GetCount("soulbound") > 0))
                return Build(item, owned, ItemTierRank.SPlus, 97, "COMBO ON-KILL: ativa todos os seus efeitos On-Kill 8x seguidas!");
            if (id == "eq_molotov" && run.GetCount("ignitiontank") > 0)
                return Build(item, owned, ItemTierRank.SPlus, 95, "COMBO NUCLEAR com Ignition Tank: +300% dano em todo o fogo!");
            if (id == "eq_caffeinator" && run.GetCount("fireworks") > 0)
                return Build(item, owned, ItemTierRank.SPlus, 94, "COMBO INFINITO com Fireworks: dispara fogos sem parar!");
            if (id == "eq_backup" && (run.GetCount("sparedroneparts") > 0 || survivor.ScalesWithDrones))
                return Build(item, owned, ItemTierRank.SPlus, 94, "Sinergia absurda com Spare Drone Parts / build de Drones!");
            if (id == "eq_hellfire" && run.GetCount("razorwire") > 0 && (run.GetCount("rap") > 0 || run.GetCount("planula") > 0))
                return Build(item, owned, ItemTierRank.S, 88, "Combo Helfire + Razorwire + RAP/Planula: limpa o mapa automaticamente!");

            // 2. Top-Tier Universal & Stage-Aware Meta Equipments
            if (id == "eq_execcard")
                return run.Stage <= 4
                    ? Build(item, owned, ItemTierRank.SPlus, 97, "Melhor economia do jogo: abre TODOS os terminais de Multishop + 10% cashback!")
                    : Build(item, owned, ItemTierRank.A, 70, "Stage 5+: poucos baus restantes — troque por equipamento de combate antes do chefe.");

            if (id == "eq_recycler")
                return run.Stage <= 4
                    ? Build(item, owned, ItemTierRank.SPlus, 96, "Transforma itens medianos/ruins no chao em itens S-Tier da sua build!")
                    : Build(item, owned, ItemTierRank.A, 68, "Menos valor no Stage 5+ — troque por dano/defesa antes do chefe.");

            if (id == "eq_tricorn")
                return run.Stage <= 4
                    ? Build(item, owned, ItemTierRank.SPlus, 95, "Executa o chefe do teleporte instantaneamente + garante item de Boss (Shatterspleen/Perforator)!")
                    : Build(item, owned, ItemTierRank.S, 85, "Otimo para garantir 1 item de Boss extra antes do chefe final.");

            if (id == "eq_capacitor")
                return (survivor.IsBurstHeavy || hasBands)
                    ? Build(item, owned, ItemTierRank.SPlus, 93, "3000% dano instantaneo (CD 20s) — ativa Runald's/Kjaro's Band com perfeicao!")
                    : Build(item, owned, ItemTierRank.S, 88, "3000% dano instantaneo a cada 20s — derrete elites e chefes.");

            if (id == "eq_missile")
                return survivor.IsProcHeavy
                    ? Build(item, owned, ItemTierRank.SPlus, 92, "12 misseis teleguiados (Proc 1.0) — dispara toda sua cadeia de procs e Bleed!")
                    : Build(item, owned, ItemTierRank.S, 87, "Excelente DPS teleguiado e otimo com Soulbound / I.C.B.M.");

            if (id == "eq_ocular")
            {
                if (survivor.ConvertsCritToCritDamage)
                    return Build(item, owned, ItemTierRank.SPlus, 96, "S+ na Railgunner: +100% Dano Critico explosivo por 8s!");
                if (stats.CritChance >= 99.5 || survivor.BackstabAutoCrit)
                    return Build(item, owned, ItemTierRank.C, 32, "Voce ja tem 100% Crit — Ocular HUD nao da bonus adicional.");
                return Build(item, owned, ItemTierRank.S, 86, "+100% Crit por 8s — excelente enquanto voce ainda nao fechou 10x Glasses.");
            }

            if (id == "eq_cube")
                return (survivor.IsMelee || survivor.IsBurstHeavy)
                    ? Build(item, owned, ItemTierRank.SPlus, 91, "Agrupa todos os inimigos para burst/AoE insano em " + survivor.Name + "!")
                    : Build(item, owned, ItemTierRank.S, 83, "Excelente controle de grupo + combo com Gasoline/Wisp/Kjaro's Band.");

            if (id == "eq_goobo")
                return (survivor.UsesStationaryTurrets || survivor.IsBurstHeavy || survivor.Id == "captain" || survivor.Id == "drifter")
                    ? Build(item, owned, ItemTierRank.SPlus, 91, "Clone com +300% Dano/HP herdando todos os seus itens — derrete chefes!")
                    : Build(item, owned, ItemTierRank.S, 85, "Clone +300% Dano/HP que tira aggro e explode chefes.");

            if (id == "eq_gorag")
                return Build(item, owned, ItemTierRank.S, 86, "+100% Attack Speed e +50% Move Speed para voce e aliados/drones!");

            if (id == "eq_elephant")
                return Build(item, owned, ItemTierRank.S, 85, "+500 Armadura (~83% DR) por 5s — melhor equipamento defensivo contra chefes!");

            if (id == "eq_seedoflife")
                return Build(item, owned, ItemTierRank.S, 86, "Revive automatico ao morrer — seguro de vida igual a um Dio's Best Friend!");

            if (id == "eq_vase")
                return run.Stage >= 5
                    ? Build(item, owned, ItemTierRank.S, 87, "Stage 5+: excelente para Pillar Skip direto ate a arena do Mithrix!")
                    : Build(item, owned, ItemTierRank.B, 56, "Util para mobilidade/Pillar Skip no Stage 6, mas sem valor em combate agora.");

            if (id == "eq_crowdfunder")
                return (run.Stage >= 4 || survivor.IsProcHeavy)
                    ? Build(item, owned, ItemTierRank.S, 82, "Rajada continua (Proc 1.0) — derrete chefes no mid/late game com ouro sobrando!")
                    : Build(item, owned, ItemTierRank.A, 70, "Forte com procs, mas consome muito ouro nos Stages 1-2.");

            if (id == "eq_preon")
                return Build(item, owned, ItemTierRank.A, 78, "4000% dano explosivo (ativa Bands!), mas cooldown longo de 140s.");
            if (id == "eq_blastshower")
                return Build(item, owned, ItemTierRank.A, 77, "Limpa debuffs e reseta cooldown de Bands/Safer Spaces (fica S+ com Gesture/Fuel Cells).");
            if (id == "eq_fmp")
                return Build(item, owned, ItemTierRank.A, 76, "Fica S+ assim que voce tiver Gasoline, Wisp, Ceremonial Dagger ou Soulbound.");
            if (id == "eq_deusex")
                return Build(item, owned, ItemTierRank.A, 76, "Bloqueia golpe pesado + contra-ataque critico forte contra chefes.");
            if (id == "eq_saw")
                return Build(item, owned, survivor.IsMelee ? ItemTierRank.S : ItemTierRank.A, survivor.IsMelee ? 82 : 74,
                    "3 serras (400% dano + Bleed) — excelente a curta distancia e p/ Death Mark.");
            if (id == "eq_egg")
                return Build(item, owned, ItemTierRank.A, 73, "Otimo para esquivar, explorar rapido e pular pilares no Stage 6.");
            if (id == "eq_fruit")
                return Build(item, owned, ItemTierRank.B, 63, "Cura 50% HP imediata — bom quebra-galho defensivo no early game.");
            if (id == "eq_woodsprite")
                return Build(item, owned, ItemTierRank.B, 61, "Cura passiva confortavel no inicio, mas perde para dano/economia depois.");
            if (id == "eq_leech")
                return Build(item, owned, ItemTierRank.B, 60, "Bom lifesteal em builds de DPS alto, mas inferior a Jade Elephant.");
            if (id == "eq_molotov")
                return Build(item, owned, ItemTierRank.B, 60, "Mediano sozinho, mas vira S+ se voce pegar Ignition Tank.");
            if (id == "eq_chrysalis")
                return Build(item, owned, ItemTierRank.B, 58, "Util para voar e fazer Pillar Skip em bonecos lentos.");
            if (id == "eq_backup")
                return Build(item, owned, ItemTierRank.B, 58, "4 Strike Drones (fica S+ com Spare Drone Parts ou Operator).");
            if (id == "eq_caffeinator")
                return Build(item, owned, ItemTierRank.B, 56, "Cura moderada — vira S+ se voce tiver Bundle of Fireworks!");
            if (id == "eq_tonic")
                return Build(item, owned, ItemTierRank.B, 52, "ATENCAO: sem 1x Gesture + 3x Fuel Cell, deixa debuff permanente de Affliction!");
            if (id == "eq_radar")
                return Build(item, owned, ItemTierRank.C, 38, "Apenas revela baus na fase — sem utilidade em combate.");
            if (id == "eq_effigy")
                return Build(item, owned, ItemTierRank.C, 36, "Aplica Cripple em inimigos E voce — util apenas p/ Death Mark ou botoes do Aqueduct.");
            if (id == "eq_hellfire")
                return Build(item, owned, ItemTierRank.C, 32, "Queima voce mesmo! Pegue apenas com Razorwire + Repulsion Armor Plate / Planula.");
            if (id == "eq_meteor")
                return Build(item, owned, ItemTierRank.Avoid, 20, "PERIGOSO: meteoros acertam voce e aliados (facil dar one-shot em si mesmo!).");

            return Build(item, owned, ItemTierRank.B, 55, item.QuickTip);
        }

        private static TierEvaluation EvaluateHex(ItemInfo item, int owned, SurvivorInfo survivor, RunState run, CalculatedStats stats)
        {
            // Higher rank = LESS harmful curse (best pick when forced to choose a Hex!)
            // Lower rank (C / EVITAR) = WORST curse (run-ending!)
            string id = item.Id;

            if (id == "hex_strife")
                return Build(item, owned, ItemTierRank.SPlus, 95, "MENOS PIOR (S+): adiciona +1 Mountain Shrine no teleporte (zero penalidade durante a fase!).");

            if (id == "hex_blindness")
            {
                if (owned == 0)
                    return Build(item, owned, ItemTierRank.SPlus, 92, "1o stack muito leve: visao cai p/ 100m (quase nao atrapalha lutas a media distancia!).");
                return Build(item, owned, ItemTierRank.C, 34, string.Format("Voce ja tem {0}x Blindness — empilhar corta visao pela metade a cada stack!", owned));
            }

            if (id == "hex_leaping")
            {
                if (survivor.Id == "loader" || survivor.Id == "artificer" || survivor.Id == "mercenary" || run.GetCount("headset") > 0)
                    return Build(item, owned, ItemTierRank.S, 88, "Quase irrelevante em " + survivor.Name + " (imune a queda / mobilidade aerea!).");
                return Build(item, owned, ItemTierRank.B, 58, "Reduz altura de pulos repetidos (-25%) e aumenta risco de dano de queda.");
            }

            if (id == "hex_haunting")
                return Build(item, owned, ItemTierRank.S, 86, "Efeito leve: a cada 60s um Poltergeist arremessa um objeto — facil de desviar em movimento.");

            if (id == "hex_mimicry")
                return Build(item, owned, ItemTierRank.S, 83, "Efeito controlavel: cria bau mimico lento que voce pode evitar ou matar facil.");

            if (id == "hex_patience")
            {
                if (survivor.UsesStationaryTurrets)
                    return Build(item, owned, ItemTierRank.C, 36, "Ruim no Engineer estacionario — atrapalha ficar parado nas torres.");
                return Build(item, owned, ItemTierRank.A, 76, "Efeito moderado: penaliza ficar parado — facil de contornar se voce joga em movimento.");
            }

            if (id == "hex_ossification")
                return Build(item, owned, ItemTierRank.A, 73, "Da barreira extra aos inimigos ao tomarem dano — tranquilo quando sua build ja tem DPS.");

            if (id == "hex_famine")
            {
                if (survivor.Id == "rex" || survivor.UsesStationaryTurrets)
                    return Build(item, owned, ItemTierRank.Avoid, 16, "PERIGOSO em " + survivor.Name + ": corta -40% de TODA sua cura!");
                if (survivor.Id == "loader" || run.GetCount("transcendence") > 0)
                    return Build(item, owned, ItemTierRank.A, 71, "Toleravel em " + survivor.Name + " (voce depende mais de Barreira/Escudo do que cura!).");
                return Build(item, owned, ItemTierRank.C, 38, "Pesado: reduz toda cura recebida em -40% (+40%/stack)!");
            }

            if (id == "hex_acceleration")
            {
                if (survivor.Id == "loader" || survivor.Id == "artificer")
                    return Build(item, owned, ItemTierRank.A, 70, "Chao escorregadio (-40% aceleracao) — bem menos irritante no ar com " + survivor.Name + ".");
                return Build(item, owned, ItemTierRank.B, 56, "Chao fica escorregadio (-40% aceleracao) — incomoda em esquivas e plataformas.");
            }

            if (id == "hex_misfortune")
                return Build(item, owned, ItemTierRank.B, 52, "Adiciona armadilhas e eventos ruins em baus/interagiveis — cuidado com vida baixa.");

            if (id == "hex_rain")
                return Build(item, owned, ItemTierRank.C, 38, "Ruim: acelera a dificuldade/agressividade de inimigos e elites!");

            if (id == "hex_pain")
                return Build(item, owned, ItemTierRank.C, 30, "Muito perigosa: aumenta a letalidade do dano e debuffs recebidos!");

            if (id == "hex_loss")
                return Build(item, owned, ItemTierRank.Avoid, 18, "PIOR MALDICAO: desativa 10% do seu inventario a cada 30s — pode desligar sua build no meio da luta!");

            if (id == "hex_greed")
                return Build(item, owned, ItemTierRank.Avoid, 10, "PERIGO EXTREMO: entrega copias dos SEUS itens para inimigos a cada 15s (pode dar Band/Tesla/Dio p/ inimigos)!");

            return Build(item, owned, ItemTierRank.B, 50, item.QuickTip);
        }

        private static TierEvaluation EvaluatePage(ItemInfo item, int owned, SurvivorInfo survivor, RunState run, CalculatedStats stats)
        {
            string id = item.Id;

            if (id == "page_clarity")
                return Build(item, owned, ItemTierRank.SPlus, 97, "MELHOR PAGINA: reseta TODOS os cooldowns (skills + equip) e da 75% CDR por 10s!");

            if (id == "page_purify")
                return Build(item, owned, ItemTierRank.SPlus, 94, "Corta 50% do HP maximo dos inimigos proximos — derrete hordas de elites e chefes!");

            if (id == "page_warpgate")
            {
                if (survivor.IsBurstHeavy || run.Stage >= 5)
                    return Build(item, owned, ItemTierRank.SPlus, 93, "Teleporte instantaneo + explosao de ate 15.000% dano (otimo burst + Pillar Skip no Stage 6!).");
                return Build(item, owned, ItemTierRank.S, 87, "Teleporte instantaneo para onde olhar + dano explosivo escalando com distancia!");
            }

            if (id == "page_shadowcloak")
                return Build(item, owned, ItemTierRank.S, 89, "30s de invisibilidade + 40% velocidade + 100 Armadura — tira aggro total de chefes!");

            if (id == "page_darkalchemy")
            {
                if (run.Stage <= 4)
                    return Build(item, owned, ItemTierRank.A, 76, "Transforma 1 item de raridade maior em 2 copias de raridade menor (ou recicla scrap) — boa economia nos Stages 1-4.");
                return Build(item, owned, ItemTierRank.B, 58, "Menos util no Stage 5+ — prefira Clarity, Purify, Warp Gate ou Shadow Cloak p/ combate.");
            }

            if (id == "page_fanatic")
            {
                if (run.Stage <= 2)
                    return Build(item, owned, ItemTierRank.A, 73, "Invoca 10 filhotes de Lince (100% dano) — otimo DPS e distracao no early game!");
                return Build(item, owned, ItemTierRank.B, 56, "10 filhotes de Lince perdem impacto no mid/late game frente a Clarity/Purify/Shadow Cloak.");
            }

            if (id == "page_reincarnation")
                return Build(item, owned, ItemTierRank.Avoid, 15, "CUIDADO: MATA seu personagem se usada normalmente! Pegue APENAS se estiver fazendo a rota secreta.");

            return Build(item, owned, ItemTierRank.B, 55, item.QuickTip);
        }

        public static List<TierEvaluation> RankOptions(IList<ItemInfo> options, SurvivorInfo survivor, RunState run, CalculatedStats stats)
        {
            List<TierEvaluation> list = new List<TierEvaluation>();
            if (options == null) return list;

            for (int i = 0; i < options.Count; i++)
            {
                if (options[i] != null)
                    list.Add(EvaluateItem(options[i], survivor, run, stats));
            }

            list.Sort(delegate(TierEvaluation a, TierEvaluation b)
            {
                int r = ((int)b.Rank).CompareTo((int)a.Rank);
                if (r != 0) return r;
                int sc = b.Score.CompareTo(a.Score);
                if (sc != 0) return sc;
                return string.Compare(a.Item.Name, b.Item.Name, StringComparison.OrdinalIgnoreCase);
            });

            return list;
        }

        private static string GetSpecificAvoidReason(ItemInfo item, SurvivorInfo survivor)
        {
            if (item.Id == "transcendence" && (survivor.Id == "rex" || survivor.HealingIsRecoverable))
                return "EVITAR: Transcendence quebra a mecanica de cura/HP de " + survivor.Name + "!";
            if (item.Id == "wungus" && survivor.UsesStationaryTurrets)
                return "EVITAR: Wungus corrompe o Bustling Fungus das torres fixas do Engineer!";
            if (item.Id == "lostseers" && (survivor.ConvertsCritToCritDamage || survivor.Id == "huntress" || survivor.Id == "bandit"))
                return "EVITAR: corrompe suas Glasses e destroi o escalamento de Crit de " + survivor.Name + "!";
            if (item.Id == "singularityband" && survivor.IsBurstHeavy)
                return "EVITAR: corrompe Runald/Kjaro's Band, dobrando CD p/ 20s e cortando seu burst!";
            if (item.Id == "purity" && survivor.IsProcHeavy)
                return "EVITAR: -1 Sorte destroi as proc chains (Bleed/AtG/Polylute) de " + survivor.Name + "!";
            if (item.Id == "shapedglass" && survivor.ScalesWithMaxHealth)
                return "EVITAR: corta seu HP pela metade e destrói o Growth do False Son!";
            if (item.Id == "stoneflux")
                return "EVITAR: corta sua velocidade pela metade (perigosissimo contra chefes!).";
            if (survivor.Id == "voidfiend" && item.HasTag("Healing"))
                return "CUIDADO: cura continua reduz sua Corrupcao no Void Fiend!";
            return string.Format("Baixa sinergia ou conflito com a build de {0}. {1}", survivor.Name, item.QuickTip);
        }

        private static ItemTierRank ScoreToRank(int score)
        {
            if (score >= 90) return ItemTierRank.SPlus;
            if (score >= 78) return ItemTierRank.S;
            if (score >= 65) return ItemTierRank.A;
            if (score >= 48) return ItemTierRank.B;
            if (score >= 25) return ItemTierRank.C;
            return ItemTierRank.Avoid;
        }

        private static TierEvaluation Build(ItemInfo item, int owned, ItemTierRank rank, int score, string reason)
        {
            return new TierEvaluation
            {
                Item = item,
                CurrentStacks = owned,
                Rank = rank,
                Score = score,
                TierLabel = TierEvaluation.RankToLabel(rank),
                Reason = reason
            };
        }
    }
}
