using System;
using System.Collections.Generic;
using System.Linq;

namespace RoR2Companion.Data
{
    public static class ItemsCatalog
    {
        private static readonly List<ItemInfo> _items = new List<ItemInfo>();
        private static readonly Dictionary<string, ItemInfo> _byId = new Dictionary<string, ItemInfo>(StringComparer.OrdinalIgnoreCase);

        static ItemsCatalog()
        {
            BuildCatalog();
            for (int i = 0; i < _items.Count; i++)
            {
                _byId[_items[i].Id] = _items[i];
            }
        }

        public static IList<ItemInfo> All { get { return _items; } }

        public static ItemInfo GetById(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            ItemInfo item;
            if (_byId.TryGetValue(id, out item)) return item;
            return null;
        }

        public static List<ItemInfo> Search(string query, ItemRarity? rarityFilter)
        {
            string q = (query ?? "").Trim().ToLowerInvariant();
            List<ItemInfo> results = new List<ItemInfo>();
            for (int i = 0; i < _items.Count; i++)
            {
                ItemInfo it = _items[i];
                if (rarityFilter.HasValue && it.Rarity != rarityFilter.Value)
                    continue;

                if (q.Length == 0)
                {
                    results.Add(it);
                }
                else
                {
                    string nameL = it.Name.ToLowerInvariant();
                    string aliasL = (it.Aliases ?? "").ToLowerInvariant();
                    string idL = it.Id.ToLowerInvariant();
                    if (nameL.Contains(q) || aliasL.Contains(q) || idL.Contains(q))
                    {
                        results.Add(it);
                    }
                }
            }

            if (q.Length > 0)
            {
                results.Sort(delegate(ItemInfo a, ItemInfo b)
                {
                    int sa = ScoreMatch(a, q);
                    int sb = ScoreMatch(b, q);
                    if (sa != sb) return sb.CompareTo(sa);
                    return string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase);
                });
            }
            return results;
        }

        private static int ScoreMatch(ItemInfo item, string q)
        {
            string name = item.Name.ToLowerInvariant();
            string alias = (item.Aliases ?? "").ToLowerInvariant();
            if (name == q || item.Id == q) return 100;
            if (name.StartsWith(q)) return 80;
            if (alias.StartsWith(q) || alias.Contains(" " + q) || alias.Contains("," + q)) return 70;
            if (name.Contains(" " + q)) return 60;
            if (name.Contains(q)) return 40;
            return 20;
        }

        private static void Add(
            string id,
            string name,
            string aliases,
            ItemRarity rarity,
            DlcExpansion dlc,
            string shortEffect,
            string stackFormula,
            string tagsCsv,
            int baseScrapScore,
            string quickTip,
            string corruptsId = null,
            bool providesDebuff = false,
            string debuffName = null)
        {
            ItemInfo it = new ItemInfo
            {
                Id = id,
                Name = name,
                Aliases = aliases,
                Rarity = rarity,
                Dlc = dlc,
                ShortEffect = shortEffect,
                StackFormula = stackFormula,
                BaseScrapScore = baseScrapScore,
                QuickTip = quickTip,
                CorruptsItemId = corruptsId,
                ProvidesDebuff = providesDebuff,
                DebuffName = debuffName
            };

            if (!string.IsNullOrEmpty(tagsCsv))
            {
                string[] parts = tagsCsv.Split(',');
                for (int i = 0; i < parts.Length; i++)
                {
                    string t = parts[i].Trim();
                    if (t.Length > 0) it.Tags.Add(t);
                }
            }

            _items.Add(it);
        }

        private static void BuildCatalog()
        {
            // ================= COMMON (WHITE) - BASE =================
            Add("glasses", "Lens-Maker's Glasses", "crit, oculos, glasses, lmg", ItemRarity.Common, DlcExpansion.Base,
                "+10% chance de Acerto Critico (2x dano).",
                "Linear: +10%/stack (cap 100%; 9 stacks se tiver 1x Scythe + 1x Predatory).",
                "Crit,Damage", 1, "Core universal. Railgunner converte crit em dano critico sem cap!");

            Add("tritip", "Tri-Tip Dagger", "bleed, sangramento, adaga, dagger, tri", ItemRarity.Common, DlcExpansion.Base,
                "+10% chance de aplicar Bleed (240% dano base).",
                "Linear: +10%/stack x Proc Coeff (10 stacks = 100% em proc 1.0).",
                "Bleed,Proc,Damage", 2, "Excelente em alta cadencia/proc (Commando, MUL-T, Operator). Fraco em burst lento.",
                null, true, "Bleed");

            Add("syringe", "Soldier's Syringe", "atk, attack speed, seringa, velocidade ataque", ItemRarity.Common, DlcExpansion.Base,
                "+15% velocidade de ataque.",
                "Linear: +15%/stack.",
                "AttackSpeed,Damage", 1, "Um dos melhores brancos do jogo para quase todos os bonecos.");

            Add("hoof", "Paul's Goat Hoof", "speed, move, casco, velocidade, movimento", ItemRarity.Common, DlcExpansion.Base,
                "+14% velocidade de movimento constante.",
                "Linear: +14%/stack.",
                "MoveSpeed,Mobility", 1, "Mobilidade e sobrevivencia #1 no RoR2. Nunca de scrap cedo.");

            Add("energydrink", "Energy Drink", "sprint, correr, energetico, drink", ItemRarity.Common, DlcExpansion.Base,
                "+25% velocidade de corrida (sprint).",
                "Linear: +25% (+15%/stack) enquanto corre.",
                "MoveSpeed,Mobility", 1, "Otimo em Huntress, Mercenary, Loader e builds de sprint.");

            Add("mocha", "Mocha", "cafe, speed, atk, move", ItemRarity.Common, DlcExpansion.SurvivorsOfTheVoid,
                "+7.5% velocidade de ataque e +7% velocidade de movimento.",
                "Linear: +7.5% atk / +7% move por stack.",
                "AttackSpeed,MoveSpeed,Mobility", 1, "Hibrido incrivel de Hoof + Syringe. Sempre manter.");

            Add("crowbar", "Crowbar", "pe de cabra, burst, 90%, primeiro hit", ItemRarity.Common, DlcExpansion.Base,
                "+75% dano contra inimigos acima de 90% de vida.",
                "Linear: +75%/stack.",
                "Burst,Damage", 2, "S-tier em Loader, Railgunner, Bandit, Artificer e chains de AoE.");

            Add("aprounds", "Armor-Piercing Rounds", "boss, ap, chefe, dano boss", ItemRarity.Common, DlcExpansion.Base,
                "+20% dano contra Bosses (inclui Mithrix / Voidling / False Son).",
                "Linear: +20%/stack.",
                "Damage,Boss", 2, "Multiplicador proprio contra chefes. Excelente ter 2-5 stacks.");

            Add("focuscrystal", "Focus Crystal", "cristal, melee, perto, close", ItemRarity.Common, DlcExpansion.Base,
                "+20% dano a inimigos dentro de 13m.",
                "Linear: +20%/stack.",
                "Damage,Melee,Burst", 2, "Obrigatorio em Melee (Loader, Mercenary, Acrid, Drifter, Enforcer, Acolyte, False Son).");

            Add("delicatewatch", "Delicate Watch", "relogio, watch, 20% dano", ItemRarity.Common, DlcExpansion.SurvivorsOfTheVoid,
                "+20% dano total; quebra se HP cair abaixo de 25%.",
                "Linear: +20%/stack (multiplicativo).",
                "Damage,Burst", 1, "Um dos maiores multiplicadores brancos. Cuidado em REX/Acolyte ou sem defesa.");

            Add("toughertimes", "Tougher Times", "urso, teddy, block, bloqueio, defesa", ItemRarity.Common, DlcExpansion.Base,
                "Chance de bloquear todo o dano de um golpe.",
                "Hiperbolico: 1 - 1/(1 + 0.15n). 1=13%, 3=31%, 7=51%, 10=60%.",
                "Defense", 1, "Forte em stacks baixos/medios; nao precisa exagerar alem de 7-10.");

            Add("rap", "Repulsion Armor Plate", "placa, armor, flat, defesa, dot", ItemRarity.Common, DlcExpansion.Base,
                "Reduz todo dano recebido em 5 fixos (apos armadura).",
                "Linear: -5 dano fixo/stack (minimo 1 de dano).",
                "Defense", 2, "Absurdo contra DoTs (Burn/Bleed/Void Fog) e ataques rapidos. 1-2 sempre otimos.");

            Add("opal", "Oddly-shaped Opal", "opala, armadura, armor, primeiro golpe", ItemRarity.Common, DlcExpansion.SurvivorsOfTheVoid,
                "+100 Armadura (50% DR) quando fora de perigo por 7s (1 golpe).",
                "Linear: +100 armadura/stack (1=50% DR, 2=67% DR, 3=75% DR).",
                "Defense", 1, "1 stack ja da 50% de reducao contra o primeiro hit pesado (protege Watch/OSP).");

            Add("gasoline", "Gasoline", "gasolina, fogo, aoe, burn, queimar", ItemRarity.Common, DlcExpansion.Base,
                "Matar inimigos explode em fogo e aplica Burn em area.",
                "Raio +4m/stack, dano Burn +75%/stack.",
                "AoE,Damage", 1, "Melhor item branco de limpeza de mapa (e sinergia absurda com Ignition Tank).",
                null, true, "Burn");

            Add("backupmag", "Backup Magazine", "m2, secundario, carga, magazine", ItemRarity.Common, DlcExpansion.Base,
                "+1 carga na habilidade Secundaria (M2).",
                "Linear: +1 carga/stack.",
                "Cooldown,Utility", 2, "Otimo em Huntress, Artificer, Bandit, Mercenary, False Son, Operator.");

            Add("stickybomb", "Sticky Bomb", "bomba, sticky, proc", ItemRarity.Common, DlcExpansion.Base,
                "5% chance no hit de grudar bomba de 180% dano total.",
                "Chance +5%/stack (cap 100% em 20 stacks).",
                "Proc,Damage", 3, "Decente em builds de proc alto, mas geralmente inferior a Bleed/AtG.");

            Add("stungrenade", "Stun Grenade", "stun, granada, atordoar", ItemRarity.Common, DlcExpansion.Base,
                "5% chance (hiperbolica) de atordoar inimigos comuns.",
                "Hiperbolico: 1 - 1/(1 + 0.05n).",
                "Proc,Control", 4, "Nao funciona em Bosses. Candidato forte a Scrap em stages avancados.");

            Add("bungus", "Bustling Fungus", "fungo, cura, parado, bungus", ItemRarity.Common, DlcExpansion.Base,
                "Cura em area ao ficar parado por 1s.",
                "+4.5% HP/s (+2.25%/stack).",
                "Healing", 4, "S-tier em Engineer (torres fixas). Em outros bonecos: Scrap ou espere Weeping Fungus (Wungus).");

            Add("slug", "Cautious Slug", "lesma, regen, cura", ItemRarity.Common, DlcExpansion.Base,
                "+3 HP/s de regeneracao fora de combate (7s).",
                "Linear: +3 HP/s por stack.",
                "Healing", 2, "Cura passiva excelente e confiavel em Eclipse / Monsoon.");

            Add("medkit", "Medkit", "kit medico, cura, heal", ItemRarity.Common, DlcExpansion.Base,
                "2s apos levar dano, cura 20 HP + 5% HP maximo.",
                "+5% HP max/stack.",
                "Healing", 2, "Boa cura reativa no early/mid game.");

            Add("topaz", "Topaz Brooch", "broche, barreira, barrier, escudo", ItemRarity.Common, DlcExpansion.Base,
                "Matar inimigos concede 15 de Barreira temporaria.",
                "Linear: +15 barreira/stack.",
                "Defense,Healing", 3, "Bom no early game e com AoE; perde valor em lutas longas contra boss solo.");

            Add("steak", "Bison Steak", "bife, vida, hp, steak", ItemRarity.Common, DlcExpansion.Base,
                "+25 de Vida Maxima.",
                "Linear: +25 HP/stack.",
                "Health,Defense", 5, "Scrap #1 na maioria dos sobreviventes — EXCETO False Son (escala passiva com HP!).");

            Add("monstertooth", "Monster Tooth", "dente, orbe cura", ItemRarity.Common, DlcExpansion.Base,
                "Inimigos mortos dropam orbe que cura 8 + 2% HP.",
                "+2% HP/stack.",
                "Healing", 4, "Fraco em ranged e contra bosses sem adds. Geralmente vale dar Scrap.");

            Add("psg", "Personal Shield Generator", "escudo, shield, psg", ItemRarity.Common, DlcExpansion.Base,
                "+8% do HP maximo como Escudo recarregavel.",
                "Linear: +8%/stack.",
                "Defense,Shield", 3, "Excelente se tiver Plasma Shrimp (mantem escudo ativo!). Caso contrario, mediano.");

            Add("fireworks", "Bundle of Fireworks", "fogos, bau, interactable", ItemRarity.Common, DlcExpansion.Base,
                "Abrir baus/objetos dispara 8 misseis teleguiados.",
                "+4 misseis/stack.",
                "Proc,Damage", 3, "Divertido no mapa, inutil na arena do Mithrix (sem baus). Bom candidato a Scrap no Stage 5.");

            Add("powerelixir", "Power Elixir", "pocao, elixir, cura", ItemRarity.Common, DlcExpansion.SurvivorsOfTheVoid,
                "Abaixo de 25% HP, consome o item e cura 75% HP.",
                "Consumivel (1 uso por stack).",
                "Healing,Defense", 2, "Seguro contra burst letal, mas lembre que quebra junto do Watch.");

            Add("pennies", "Roll of Pennies", "moedas, ouro, gold, dinheiro", ItemRarity.Common, DlcExpansion.SurvivorsOfTheVoid,
                "Ganha ouro ao sofrer dano.",
                "+3 ouro base/stack (escala com tempo).",
                "Economy", 4, "Util nos Stages 1-2 (especialmente com Blood Shrine), depois Scrap imediato.");

            Add("warbanner", "Warbanner", "bandeira, banner, buff", ItemRarity.Common, DlcExpansion.Base,
                "Ao subir de nivel ou iniciar Teleporte, cria zona de +30% atk/move speed.",
                "Raio +8m/stack.",
                "Utility,AttackSpeed", 4, "1 stack ok no inicio; multiplos stacks sao Scrap facil.");

            // ================= COMMON (WHITE) - SEEKERS OF THE STORM =================
            Add("bolsteringlantern", "Bolstering Lantern", "lanterna, lantern, sots, dano", ItemRarity.Common, DlcExpansion.SeekersOfTheStorm,
                "Concede bonus de velocidade de ataque / dano conforme condicao de vida.",
                "Escala por stack.",
                "AttackSpeed,Damage", 3, "Bom em builds agressivas de curta/media distancia.");

            Add("chronicexpansion", "Chronic Expansion", "expansao, dano kills, sots", ItemRarity.Common, DlcExpansion.SeekersOfTheStorm,
                "Aumenta dano cumulativo enquanto elimina inimigos em combate.",
                "Escala dano por stack enquanto mantem kills.",
                "Damage", 2, "Excelente em fases com hordas densas e loops.");

            Add("elusiveantlers", "Elusive Antlers", "chifres, antlers, speed, armadura, sots", ItemRarity.Common, DlcExpansion.SeekersOfTheStorm,
                "Gera orbes que concedem bonus de velocidade de movimento (ou armadura/reflexo).",
                "Mais orbes e velocidade por stack.",
                "MoveSpeed,Defense", 2, "Otima mobilidade extra no mapa.");

            Add("warpedecho", "Warped Echo", "eco, echo, atraso dano, sots", ItemRarity.Common, DlcExpansion.SeekersOfTheStorm,
                "Divide o dano recebido em golpes parciais atrasados.",
                "Mais instâncias/tempo de divisao por stack.",
                "Defense", 2, "Sinergia muito forte com Repulsion Armor Plate (reduz cada tick separado!).");

            // ================= COMMON (WHITE) - ALLOYED COLLECTIVE =================
            Add("eclipselite", "Eclipse Lite", "barreira, cooldown, alloyed", ItemRarity.Common, DlcExpansion.AlloyedCollective,
                "Quando uma skill sai do cooldown, ganha 1% (+0.25%/stack) HP max de Barreira por segundo do CD base.",
                "Linear: +0.25%/stack.",
                "Defense,Cooldown", 2, "Excelente em bonecos que rotacionam skills com CD medio/alto (Artificer, Loader, Enforcer).");

            Add("hikersboots", "Hiker's Boots", "botas, hikers, alloyed, elevacao", ItemRarity.Common, DlcExpansion.AlloyedCollective,
                "Bonus de combate e mobilidade ao lutar em terreno elevado/movimento.",
                "Escala por stack.",
                "Mobility,Damage", 2, "Bom em personagens aereos (Artificer, Mercenary, Loader, Seeker).");

            // ================= UNCOMMON (GREEN) - BASE & SOTV =================
            Add("atg", "AtG Missile Mk. 1", "missil, atg, proc, verde", ItemRarity.Uncommon, DlcExpansion.Base,
                "10% chance no hit de disparar missil de 300% dano TOTAL.",
                "Dano +300%/stack (chance fixa 10% x Proc Coeff).",
                "Proc,Damage", 1, "Rei dos itens verdes. Escala com dano TOTAL (brutal em procs e burst).");

            Add("ukulele", "Ukulele", "raio, chain, aoe, uke", ItemRarity.Uncommon, DlcExpansion.Base,
                "25% chance no hit de disparar raios (80% dano total) em ate 3 alvos.",
                "+2 alvos e +2m alcance por stack.",
                "Proc,AoE,Damage", 1, "Incrivel para AoE e proc chains. 1-2 stacks ja mudam a run.");

            Add("wisp", "Will-o'-the-Wisp", "wisp, explosao, aoe, kill", ItemRarity.Uncommon, DlcExpansion.Base,
                "Inimigos mortos explodem em 350% dano base (12m).",
                "+280% dano e +4m raio por stack.",
                "AoE,Damage", 1, "Limpeza absurda em cadeia com Gasoline e Crowbar.");

            Add("runaldsband", "Runald's Band", "anel gelo, band, ice, burst, runald", ItemRarity.Uncommon, DlcExpansion.Base,
                "Golpes >=400% dano causam +250% dano TOTAL extra + Slow 80% (CD 10s).",
                "+250% dano total por stack.",
                "Burst,Damage", 1, "S-tier em Loader, Railgunner, Artificer, Bandit, False Son, Enforcer.",
                null, true, "Slow (Runald)");

            Add("kjarosband", "Kjaro's Band", "anel fogo, band, fire, tornado, kjaro", ItemRarity.Uncommon, DlcExpansion.Base,
                "Golpes >=400% dano criam tornado de fogo de 300% dano TOTAL (CD 10s).",
                "+300% dano total por stack.",
                "Burst,Damage,AoE", 1, "Junto com Runald's Band, define builds de burst/one-shot.");

            Add("predatory", "Predatory Instincts", "crit, attack speed, chapeu, pred", ItemRarity.Uncommon, DlcExpansion.Base,
                "+5% Crit no 1o stack; crits dao +12% atk speed (ate 3+2/stack acumulos).",
                "1o stack da +5% Crit + 36% atk speed max; +24% atk speed max/stack.",
                "Crit,AttackSpeed", 1, "1o stack e ouro puro (+5% crit oculto + ataque rapido!).");

            Add("scythe", "Harvester's Scythe", "foice, crit, cura, lifesteal, scythe", ItemRarity.Uncommon, DlcExpansion.Base,
                "+5% Crit no 1o stack; crits curam 8 (+4/stack) HP.",
                "1o stack da +5% Crit; +4 cura/stack.",
                "Crit,Healing", 1, "1o stack obrigatorio para fechar 100% crit + sustentacao constante.");

            Add("feather", "Hopoo Feather", "pena, pulo, jump, mobilidade", ItemRarity.Uncommon, DlcExpansion.Base,
                "+1 pulo extra no ar.",
                "Linear: +1 pulo/stack.",
                "Mobility", 1, "Um dos melhores itens defensivos do jogo (esquiva de ataques no chao e Mithrix).");

            Add("waxquail", "Wax Quail", "quail, codorna, pulo sprint", ItemRarity.Uncommon, DlcExpansion.Base,
                "Pular correndo impulsiona voce para frente.",
                "Impulso aumenta por stack.",
                "Mobility", 1, "1-2 stacks transformam sua movimentacao no mapa.");

            Add("rosebuckler", "Rose Buckler", "escudo, armadura, sprint, buckler", ItemRarity.Uncommon, DlcExpansion.Base,
                "+30 Armadura enquanto corre (sprint).",
                "Linear: +30 armadura/stack (1=23% DR, 2=38% DR, 3=47% DR).",
                "Defense", 2, "Excelente em Huntress, Mercenary, Loader e qualquer um que corra bastante.");

            Add("infusion", "Infusion", "infusao, vida, hp max", ItemRarity.Uncommon, DlcExpansion.Base,
                "Abater inimigos da +1 HP permanente ate 100 (+100/stack).",
                "Cap +100 HP por stack.",
                "Health,Defense", 3, "Forte em False Son (escala com HP) e cedo na run; Scrap no late game de outros bonecos.");

            Add("leechingseed", "Leeching Seed", "semente, lifesteal, cura", ItemRarity.Uncommon, DlcExpansion.Base,
                "Causar dano cura 1 HP (+1/stack) x Proc Coeff.",
                "+1 HP/hit por stack.",
                "Healing,Proc", 4, "Muito mais fraco que Harvester's Scythe. Geralmente Scrap.");

            Add("bandolier", "Bandolier", "municao, cooldown, reset", ItemRarity.Uncommon, DlcExpansion.Base,
                "Inimigos mortos podem dropar caixa que reseta todos os cooldowns.",
                "Chance hiperbolica (1=18%, 2=29%).",
                "Cooldown,Utility", 2, "Otimo para Loader, Artificer, Mercenary e Captain.");

            Add("fuelcell", "Fuel Cell", "celula, equipamento, carga, cell", ItemRarity.Uncommon, DlcExpansion.Base,
                "+1 carga de Equipamento e -15% cooldown do Equipamento.",
                "CD multiplicativo 0.85^n.",
                "Cooldown,Utility", 2, "Absurdo com Gesture of the Drowned ou equipamentos fortes (Missile/Card/Tonic).");

            Add("chronobauble", "Chronobauble", "slow, lentidao, debuff, chrono", ItemRarity.Uncommon, DlcExpansion.Base,
                "Ataques aplicam Slow de 60% por 2s (+2s/stack).",
                "Duracao +2s/stack.",
                "Control,Debuff", 3, "1 stack e otimo para ativar Death Mark! Stacks extras sao Scrap facil.",
                null, true, "Slow (Chronobauble)");

            Add("deathmark", "Death Mark", "marca morte, 4 debuffs, +50% dano", ItemRarity.Uncommon, DlcExpansion.Base,
                "Inimigos com 4+ debuffs recebem +50% de dano de TODAS as fontes.",
                "Duracao +7s/stack.",
                "Damage,Debuff", 2, "Insano se voce tiver 4 fontes de debuff (acompanhe o contador no painel!).");

            Add("guillotine", "Old Guillotine", "guilhotina, elite, executar", ItemRarity.Uncommon, DlcExpansion.Base,
                "Executa inimigos Elites abaixo de 13% HP.",
                "Hiperbolico: 1 - 1/(1 + 0.13n). 1=11.5%, 3=28%.",
                "Damage", 2, "Otimo em loops e contra elites Malachite/Celestine; nao afeta Mithrix.");

            Add("razorwire", "Razorwire", "arame, espinho, dano recebido", ItemRarity.Uncommon, DlcExpansion.Base,
                "Ao levar dano, dispara laminas (160% dano) em inimigos proximos.",
                "+2 alvos e +10m raio/stack.",
                "AoE,Proc", 3, "Insano em REX, Hellfire Tincture e Void Fog. Mediano em builds normais.");

            Add("berserker", "Berzerker's Pauldron", "berserker, frenesi, 3 kills", ItemRarity.Uncommon, DlcExpansion.Base,
                "Matar 3 inimigos em 1s entra em Frenesi (+50% move, +100% atk speed).",
                "Duracao +4s/stack.",
                "AttackSpeed,MoveSpeed", 3, "Muito forte em limpeza de mapa; nao ativa em luta solo de boss.");

            Add("warhorn", "War Horn", "corneta, equipamento, atk speed", ItemRarity.Uncommon, DlcExpansion.Base,
                "Ativar Equipamento da +70% velocidade de ataque por 8s (+4s/stack).",
                "Duracao +4s/stack.",
                "AttackSpeed", 3, "Incrivel se tiver Fuel Cell / Gesture ou equipamento de CD curto.");

            Add("redwhip", "Red Whip", "chicote, speed, fora combate", ItemRarity.Uncommon, DlcExpansion.Base,
                "+30% velocidade de movimento fora de combate.",
                "+30%/stack.",
                "MoveSpeed,Mobility", 3, "Acelera muito o tempo de loot por fase; inutil no meio da luta.");

            Add("ghorstome", "Ghor's Tome", "tomo, ouro, gold", ItemRarity.Uncommon, DlcExpansion.Base,
                "4% (+4%/stack) chance de inimigos droparem pepita de ouro.",
                "+4%/stack.",
                "Economy", 4, "Bom no early game para farmar rapido; Scrap no Stage 4-5.");

            Add("squidpolyp", "Squid Polyp", "polvo, torre, squid", ItemRarity.Uncommon, DlcExpansion.Base,
                "Ativar objetos invoca uma torre Lula temporaria.",
                "+100% atk speed da lula/stack.",
                "Minion", 5, "Scrap #1 verde na maioria das runs (cuidado: Void Infestors podem corromper suas lulas!).");

            Add("ignitiontank", "Ignition Tank", "tanque, fogo, burn, gasolina, artificer", ItemRarity.Uncommon, DlcExpansion.SurvivorsOfTheVoid,
                "Efeitos de Burn causam +300% de dano!",
                "+300% dano Burn por stack.",
                "Damage,AoE", 1, "Combo quebrado com Gasoline, Artificer (Fogo) e Molten Perforator.");

            Add("shippingform", "Shipping Request Form", "entrega, entrega gratis, item, sotv", ItemRarity.Uncommon, DlcExpansion.SurvivorsOfTheVoid,
                "Entrega 1 caixa com escolha de 2 itens por fase (chance de Verde/Vermelho escala com stacks).",
                "Mais stacks aumentam chance de itens Verdes e Vermelhos.",
                "Economy,Utility", 1, "Excelente economia de run! Mantenha ate o Stage 5.");

            Add("shuriken", "Shuriken", "estrela, ninja, m1, burst, band", ItemRarity.Uncommon, DlcExpansion.SurvivorsOfTheVoid,
                "Ataque primario dispara shuriken de 400% (+100%/stack) dano.",
                "+1 shuriken e +100% dano/stack.",
                "Burst,Damage", 2, "400% dano = ativa Runald's/Kjaro's Band sozinho! (Atencao: pode gastar seu Band em bonecos de burst).");

            Add("regenscrap", "Regenerating Scrap", "scrap verde, regenera, bazar, cauldron", ItemRarity.Uncommon, DlcExpansion.SurvivorsOfTheVoid,
                "Funciona como Green Scrap que se regenera todo inicio de fase!",
                "Multiplos de 5x (5, 10) = 1 ou 2 Itens Vermelhos gratis TODA fase no Bazaar!",
                "Scrap,Economy", 1, "Meta no Bazaar: 5x = 1 Vermelho gratis por fase (Stages 1-4). Depois de fechar 5x, priorize combate!");

            Add("harpoon", "Hunter's Harpoon", "arpao, speed kill", ItemRarity.Uncommon, DlcExpansion.SurvivorsOfTheVoid,
                "Matar inimigo da +125% move speed decaindo em 1s (+0.5s/stack).",
                "Duracao +0.5s/stack.",
                "MoveSpeed", 3, "Pode baguncar sua movimentacao em plataformas; muitos jogadores preferem dar Scrap.");

            // ================= UNCOMMON (GREEN) - SEEKERS OF THE STORM =================
            Add("breachingfin", "Breaching Fin", "barbatana, knockback, stun, sots", ItemRarity.Uncommon, DlcExpansion.SeekersOfTheStorm,
                "Inimigos atingidos por skills sofrem empurrao/stagger e tomam dano bonus no ar.",
                "Escala cargas/dano por stack.",
                "Control,Damage", 2, "Otimo controle contra inimigos perigosos e combo de dano bonus.");

            Add("chancedoll", "Chance Doll", "boneca, shrine, chance, sots", ItemRarity.Uncommon, DlcExpansion.SeekersOfTheStorm,
                "Aumenta a chance de itens de maior raridade em Shrines of Chance.",
                "+chance por stack.",
                "Economy", 3, "Bom cedo na run se achar Shrines of Chance; Scrap no Stage 5.");

            Add("luminousshot", "Luminous Shot", "tiro luminoso, m2, m1, sots", ItemRarity.Uncommon, DlcExpansion.SeekersOfTheStorm,
                "Usar Secundaria carrega o proximo Primario com raio explosivo de alto dano.",
                "+dano e cargas por stack.",
                "Burst,Damage", 2, "Muito forte em bonecos que alternam M2 e M1 (Bandit, Huntress, False Son, Operator).");

            Add("noxiousthorn", "Noxious Thorn", "espinho, debuff, espalha, bleed, sots", ItemRarity.Uncommon, DlcExpansion.SeekersOfTheStorm,
                "Chance de aplicar Bleed e espalhar TODOS os debuffs do alvo ao matar/atingir.",
                "+chance e raio por stack.",
                "Bleed,Debuff,AoE", 1, "Sinergia absurda com Death Mark, Bleed, Acrid (Poison) e Gasoline!",
                null, true, "Bleed (Thorn)");

            Add("prayerbeads", "Prayer Beads", "contas, stats, xp, scrap, sots", ItemRarity.Uncommon, DlcExpansion.SeekersOfTheStorm,
                "Acumula XP/stats ocultos e concede permanentemente ao dar Scrap ou perder o item!",
                "Escala bonus acumulado por stack.",
                "Health,Damage,Utility", 1, "DICA DE OURO: deixe acumular 1-2 fases e depois DE SCRAP nele para ganhar os stats permanentes!");

            Add("salestar", "Sale Star", "estrela, bau gratis, 2 itens, sots", ItemRarity.Uncommon, DlcExpansion.SeekersOfTheStorm,
                "1o stack garante +1 item gratis no primeiro bau aberto na fase (2 itens total).",
                "1x = +1 item garantido. Stacks extras dao apenas ~5% de chance crescente de 3+ itens (retorno baixo apos 1x).",
                "Economy", 1, "1x e obrigatorio (guarde p/ Bau Grande ou Lendario no Stage 4)! Nao precisa empilhar varios.");

            Add("unstabletransmitter", "Unstable Transmitter", "teleporte, emergencia, sots", ItemRarity.Uncommon, DlcExpansion.SeekersOfTheStorm,
                "Ao ficar com vida critica, teleporta voce para longe e protege brevemente.",
                "Recarrega por fase.",
                "Defense", 3, "Salva runs, mas as vezes o teleporte aleatorio atrapalha posicionamento.");

            // ================= UNCOMMON (GREEN) - ALLOYED COLLECTIVE =================
            Add("boxofdynamite", "Box of Dynamite", "dinamite, explosao, drones, alloyed", ItemRarity.Uncommon, DlcExpansion.AlloyedCollective,
                "Drones e aliados lancam dinamites explosivas periodicamente.",
                "Mais dano/frequencia por stack.",
                "Drone,AoE,Damage", 2, "Brilha muito em Operator, Engineer e runs com varios Drones.");

            Add("collectorscompulsion", "Collector's Compulsion", "colecionador, alloyed", ItemRarity.Uncommon, DlcExpansion.AlloyedCollective,
                "Beneficios baseados na variedade/coleta de itens durante a run.",
                "Escala por stack.",
                "Utility,Damage", 2, "Otimo em runs sem reciclar tudo para um unico item.");

            Add("faradayspurs", "Faraday Spurs", "esporas, choque, salto, alloyed", ItemRarity.Uncommon, DlcExpansion.AlloyedCollective,
                "Acumula carga ao se mover e libera explosao eletrica ao saltar/pousar.",
                "Mais dano/carga por stack.",
                "Mobility,AoE,Burst", 2, "Otimo em Loader, Mercenary, Huntress e builds de alta velocidade.");

            Add("kineticdampener", "Kinetic Dampener", "escudo, amortecedor, alloyed", ItemRarity.Uncommon, DlcExpansion.AlloyedCollective,
                "Aumenta armadura/mitigacao ligada ao escudo e gera pulso ao quebrar escudo.",
                "Escala por stack.",
                "Defense,Shield", 2, "Excelente com PSG, Transcendence e Plasma Shrimp.");

            // ================= LEGENDARY (RED) =================
            Add("clover", "57 Leaf Clover", "trevo, sorte, luck, clover", ItemRarity.Legendary, DlcExpansion.Base,
                "+1 Sorte: rola novamente todas as chances aleatorias para favoravel!",
                "+1 reroll por stack.",
                "Proc,Luck", 1, "Melhor item do jogo para qualquer build de proc/crit/bleed.");

            Add("behemoth", "Brilliant Behemoth", "behemoth, explosao, +60% dano", ItemRarity.Legendary, DlcExpansion.Base,
                "Todos os ataques explodem causando +60% dano TOTAL em area (4m).",
                "+2.5m raio/stack.",
                "Damage,AoE", 1, "Multiplicador puro de 1.6x em TUDO. 1 stack ja e deus.");

            Add("ceremonialdagger", "Ceremonial Dagger", "adagas, ceremonial, kill, teleguiado", ItemRarity.Legendary, DlcExpansion.Base,
                "Matar inimigos dispara 3 adagas teleguiadas (150% dano cada).",
                "+150% dano/stack.",
                "AoE,Proc,Damage", 1, "Limpa fases inteiras em efeito domino.");

            Add("shatteringjustice", "Shattering Justice", "martelo, armadura, -60 armor, debuff", ItemRarity.Legendary, DlcExpansion.Base,
                "5 acertos no mesmo alvo reduzem a Armadura dele em 60 (+37.5% a +60% dano recebido).",
                "Duracao +8s/stack.",
                "Proc,Debuff,Damage", 1, "Incrivel em ataques rapidos e excelente fonte de debuff para Death Mark.",
                null, true, "Pulverized (-60 Armor)");

            Add("scorpion", "Symbiotic Scorpion", "escorpiao, veneno, armadura, sotv", ItemRarity.Legendary, DlcExpansion.SurvivorsOfTheVoid,
                "100% chance no hit de reduzir permanentemente a armadura do inimigo em 2.",
                "+2 reducao por hit/stack.",
                "Proc,Debuff,Damage", 1, "Derrete Bosses (Mithrix/False Son/Solus) em bonecos de alta cadencia.",
                null, true, "Armor Shred");

            Add("meathook", "Sentient Meat Hook", "gancho, hook, proc, aoe", ItemRarity.Legendary, DlcExpansion.Base,
                "20% chance de puxar ate 10 inimigos com raios (100% dano total).",
                "Chance hiperbolica + alvos por stack.",
                "Proc,AoE", 1, "Peca central de proc chains (Proc Coeff 0.33 mas acerta varios alvos).");

            Add("soulbound", "Soulbound Catalyst", "catalisador, equipamento, kill", ItemRarity.Legendary, DlcExpansion.Base,
                "Matar inimigos reduz cooldown do Equipamento em 4s (+2s/stack).",
                "+2s reducao/stack.",
                "Cooldown,Utility", 2, "Quebrado com Disposable Missile Launcher / Forgive Me Please.");

            Add("alienhead", "Alien Head", "cabeca alien, cooldown, cdr", ItemRarity.Legendary, DlcExpansion.Base,
                "-25% cooldown em todas as habilidades.",
                "Multiplicativo: 0.75^n (1=25%, 2=44%, 3=58%).",
                "Cooldown", 1, "Excelente em praticamente todos os sobreviventes, principalmente casters/melee.");

            Add("afterburner", "Hardlight Afterburner", "shift, utilidade, 3 cargas", ItemRarity.Legendary, DlcExpansion.Base,
                "+2 cargas da habilidade de Utilidade (Shift) e -33% CD dela.",
                "+2 cargas/stack.",
                "Mobility,Cooldown", 1, "Absurdo em Loader, Mercenary, Huntress, Bandit, Enforcer e Acolyte.");

            Add("brainstalks", "Brainstalks", "elite, sem cooldown, spam", ItemRarity.Legendary, DlcExpansion.Base,
                "Matar um Elite deixa habilidades com CD 0.5s por 4s (+4s/stack).",
                "+4s/stack.",
                "Cooldown", 2, "Incrivel em Artificer, Bandit, Mercenary e Loader.");

            Add("dios", "Dio's Best Friend", "revive, vida extra, gato, dios", ItemRarity.Legendary, DlcExpansion.Base,
                "Revive voce 1 vez ao morrer com invulnerabilidade breve.",
                "1 uso por stack.",
                "Defense", 1, "Seguro de vida definitivo (tambem revive torres do Engineer!).");

            Add("headset", "H3AD-5T v2", "headset, queda, pulo, slam", ItemRarity.Legendary, DlcExpansion.Base,
                "Imunidade a dano de queda + pulo mais alto + Slam de ate 10.000% dano!",
                "CD do Slam reduz pela metade por stack.",
                "Mobility,Burst,Defense", 1, "Um dos melhores vermelhos do jogo (especialmente com Wax Quail / Bands).");

            Add("teslacoil", "Unstable Tesla Coil", "tesla, raio automatico", ItemRarity.Legendary, DlcExpansion.Base,
                "A cada 10s liga por 10s eletrocutando ate 3 inimigos proximos (200% dano).",
                "+2 alvos/stack.",
                "AoE,Proc,Damage", 1, "Dano passivo absurdo. CUIDADO: no Stage 6 Mithrix pode roubar isso e te matar!");

            Add("aegis", "Aegis", "egide, overheal, barreira", ItemRarity.Legendary, DlcExpansion.Base,
                "Excesso de cura vira Barreira (50%/stack).",
                "+50% conversao/stack.",
                "Defense,Healing", 3, "Forte com muita cura (Wungus, Scythe, Engineer); mediano sem cura forte.");

            Add("nkuhana", "N'kuhana's Opinion", "caveira, cura dano, nkuhana", ItemRarity.Legendary, DlcExpansion.Base,
                "Armazena cura e dispara cranios teleguiados de 250% da cura.",
                "Mais armazenamento por stack.",
                "Healing,Damage", 3, "Otimo em Engineer (Bungus), REX e builds de cura alta.");

            Add("rejuvrack", "Rejuvenation Rack", "chifre cura, 2x cura", ItemRarity.Legendary, DlcExpansion.Base,
                "+100% em TODA cura recebida.",
                "+100%/stack.",
                "Healing", 3, "Forte em REX, False Son e builds de cura.");

            Add("laserscope", "Laser Scope", "mira laser, +100% crit dano, sotv", ItemRarity.Legendary, DlcExpansion.SurvivorsOfTheVoid,
                "Acertos Criticos causam +100% de dano adicional (3x em vez de 2x)!",
                "+100% multiplicador critico por stack.",
                "Crit,Damage,Burst", 1, "S-tier em Railgunner, Bandit e qualquer build com 100% Crit.");

            Add("icbm", "Pocket I.C.B.M.", "icbm, 3x misseis, atg, shrimp, sotv", ItemRarity.Legendary, DlcExpansion.SurvivorsOfTheVoid,
                "Todos os misseis disparam 3x (AtG, Plasma Shrimp, Disposable Missile, Fireworks)!",
                "+50% dano de missil em stacks extras.",
                "Proc,Damage", 1, "Combo mais quebrado do jogo com AtG ou Plasma Shrimp!");

            Add("sparedroneparts", "Spare Drone Parts", "drones, chaingun, missil, operator, sotv", ItemRarity.Legendary, DlcExpansion.SurvivorsOfTheVoid,
                "Seus Drones ganham velocidade de ataque, metralhadora e misseis (inclui Col. Droneman).",
                "Escala stats dos drones por stack.",
                "Drone,Minion,Damage", 1, "S-tier absoluto em Operator e Engineer (turrets recebem o buff!).");

            Add("bensraincoat", "Ben's Raincoat", "capa chuva, imune debuff, sotv", ItemRarity.Legendary, DlcExpansion.SurvivorsOfTheVoid,
                "Bloqueia 1 debuff (+1/stack) a cada 5s e da +100 HP max.",
                "+1 bloqueio/stack.",
                "Defense,Health", 1, "Protege contra Collapse, Malachite, Burn e Frozen.");

            Add("electricboomerang", "Electric Boomerang", "bumerangue, stun, choque, sots", ItemRarity.Legendary, DlcExpansion.SeekersOfTheStorm,
                "Chance no hit de lancar bumerangue eletrico que atordoa e eletrocuta em linha.",
                "Escala dano/chance por stack.",
                "Proc,AoE,Control", 1, "Excelente em bonecos de proc alto e controle de multidões.");

            Add("growthnectar", "Growth Nectar", "nectar, buffs, +20% stats, sots", ItemRarity.Legendary, DlcExpansion.SeekersOfTheStorm,
                "Com 5 buffs ativos, aumenta TODOS os seus atributos em +20% (+20%/stack)!",
                "+20% todos os stats por stack.",
                "Damage,Defense,Utility", 1, "Incrivel no mid/late game com buffs de Warbanner, Opal, Predatory, etc.");

            Add("runiclens", "Runic Lens", "lente runica, meteoro, burst, sots", ItemRarity.Legendary, DlcExpansion.SeekersOfTheStorm,
                "Chance (escala com o dano do golpe!) de invocar meteoro runico massivo.",
                "Mais dano/chance por stack.",
                "Burst,Damage", 1, "S-tier em golpes pesados (Loader, Railgunner, Artificer, False Son).");

            Add("sonorouswhispers", "Sonorous Whispers", "sussurros, drop item, elite, boss, sots", ItemRarity.Legendary, DlcExpansion.SeekersOfTheStorm,
                "Bosses e Elites tem alta chance de dropar ITENS extras ao morrer!",
                "Aumenta muito a chance de drop.",
                "Economy", 1, "Bola de neve insana! Quanto mais cedo pegar, mais itens voce tem na run.");

            Add("warbonds", "War Bonds", "titulos guerra, ouro, boss, sots", ItemRarity.Legendary, DlcExpansion.SeekersOfTheStorm,
                "No evento de Boss, dispara bombardeio proporcional ao seu ouro / escala economia.",
                "Escala poder por stack.",
                "Economy,Burst", 2, "Forte em bosses e sinergia com Pocket I.C.B.M.");

            Add("substandardduplicator", "Substandard Duplicator", "duplicador, temporario, alloyed", ItemRarity.Legendary, DlcExpansion.AlloyedCollective,
                "Ao pegar itens, gera copias extras temporarias para picos de poder.",
                "Mais duracao/copias por stack.",
                "Utility,Economy", 1, "Explode seu poder durante a exploracao da fase.");

            Add("orphanedcore", "Orphaned Core", "nucleo, minion, buddy, alloyed", ItemRarity.Legendary, DlcExpansion.AlloyedCollective,
                "Invoca um aliado mecanico especial que escala com seus itens/drones.",
                "Escala poder por stack.",
                "Drone,Minion,Damage", 1, "Otima sinergia com Operator e Spare Drone Parts.");

            Add("networkedsuffering", "Networked Suffering", "sofrimento em rede, debuff, aoe, alloyed", ItemRarity.Legendary, DlcExpansion.AlloyedCollective,
                "Compartilha parte do dano causado entre inimigos conectados.",
                "Escala percentual/alcance por stack.",
                "AoE,Damage", 1, "Forte contra grupos de elites e hordas.");

            // ================= VOID (PURPLE) =================
            Add("saferspaces", "Safer Spaces", "void urso, block 100%, safer, sotv", ItemRarity.Void, DlcExpansion.SurvivorsOfTheVoid,
                "Bloqueia 100% do proximo golpe recebido. Recarrega em 15s (x0.9^(n-1)).",
                "CD: 1=15s, 2=13.5s, 5=9.8s, 10=5.8s. Corrompe Tougher Times.",
                "Defense", 1, "Um dos melhores itens defensivos do jogo (bloqueia hit letal e protege Watch!).",
                "toughertimes");

            Add("polylute", "Polylute", "void uke, single target, proc, sotv", ItemRarity.Void, DlcExpansion.SurvivorsOfTheVoid,
                "25% chance de disparar 3 (+3/stack) raios de 60% dano no MESMO alvo.",
                "+3 hits por stack. Corrompe Ukulele.",
                "Proc,Damage", 1, "Melhor item de dano single-target/Boss do jogo! Dispara multiplos procs.",
                "ukulele");

            Add("plasmashrimp", "Plasma Shrimp", "camarao, shrimp, void atg, escudo, sotv", ItemRarity.Void, DlcExpansion.SurvivorsOfTheVoid,
                "Da +10% escudo; enquanto tiver Escudo, 100% dos golpes disparam missil de 40% (+40%/stack) dano!",
                "100% proc com escudo! Corrompe AtG Missile.",
                "Proc,Damage,Shield", 1, "Quebrado em alta cadencia + Pocket I.C.B.M.! Requer manter escudo ativo (PSG/Transcendence).",
                "atg");

            Add("wungus", "Weeping Fungus", "wungus, void bungus, cura correndo, sotv", ItemRarity.Void, DlcExpansion.SurvivorsOfTheVoid,
                "Cura 2% (+2%/stack) HP/s enquanto corre (sprint)!",
                "+2% HP/s por stack. Corrompe Bustling Fungus.",
                "Healing,Mobility", 1, "Melhor cura do jogo para quase todos os bonecos — EVITE no Engineer de torre fixa!",
                "bungus");

            Add("needletick", "Needletick", "collapse, void dagger, sotv", ItemRarity.Void, DlcExpansion.SurvivorsOfTheVoid,
                "10% (+10%/stack) chance de aplicar Collapse (400% dano apos 3s).",
                "Corrompe Tri-Tip Dagger.",
                "Proc,Damage,Debuff", 2, "Melhor que Bleed em bonecos lentos/baixo proc; pior que Bleed em Commando/MUL-T se ja tiver alta cadencia.",
                "tritip", true, "Collapse");

            Add("lostseers", "Lost Seer's Lenses", "void glasses, instakill, sotv", ItemRarity.Void, DlcExpansion.SurvivorsOfTheVoid,
                "0.5% (+0.5%/stack) chance de matar instantaneamente inimigos nao-Boss.",
                "Corrompe Lens-Maker's Glasses!",
                "Proc", 4, "CUIDADO: corrompe suas Glasses de Crit! Geralmente EVITE em Railgunner, Bandit e builds de Crit/Shatterspleen.",
                "glasses");

            Add("singularityband", "Singularity Band", "void band, buraco negro, sotv", ItemRarity.Void, DlcExpansion.SurvivorsOfTheVoid,
                "Golpes >=400% criam buraco negro que puxa e explode (100%+100%/stack, CD 20s).",
                "Corrompe Runald's e Kjaro's Band!",
                "Control,Burst", 3, "ATENCAO: CD 20s e muito menos dano que Runald/Kjaro. Evite em Loader/Railgunner/Artificer!",
                "runaldsband");

            Add("lysatecell", "Lysate Cell", "void cell, +1 R, especial, sotv", ItemRarity.Void, DlcExpansion.SurvivorsOfTheVoid,
                "+1 carga na habilidade Especial (R) e -33% CD dela.",
                "Corrompe Fuel Cell.",
                "Cooldown,Utility", 1, "S-tier em Engineer (+1 torre!), Huntress, Mercenary, Acrid, False Son e Operator.",
                "fuelcell");

            Add("pluripotent", "Pluripotent Larva", "void dios, revive void, sotv", ItemRarity.Void, DlcExpansion.SurvivorsOfTheVoid,
                "Revive voce 1 vez e corrompe todos os itens possiveis para versao Void.",
                "Corrompe Dio's Best Friend.",
                "Defense", 1, "Cuidado se nao quiser corromper Bands/Glasses ao morrer!",
                "dios");

            Add("voidsent", "Voidsent Flame", "void wisp, 100% hp, sotv", ItemRarity.Void, DlcExpansion.SurvivorsOfTheVoid,
                "Primeiro golpe em inimigo com 100% HP explode em 260% (+156%/stack) dano.",
                "Corrompe Will-o'-the-Wisp.",
                "Burst,AoE", 1, "Incrivel com Crowbar em Loader/Railgunner/Artificer.",
                "wisp");

            Add("tentabauble", "Tentabauble", "void chrono, root, enraizar, sotv", ItemRarity.Void, DlcExpansion.SurvivorsOfTheVoid,
                "5% (+5%/stack) chance de enraizar inimigos no lugar.",
                "Corrompe Chronobauble.",
                "Control,Debuff", 2, "Otimo controle + conta como debuff para Death Mark.",
                "chronobauble", true, "Root (Tentabauble)");

            // ================= BOSS (YELLOW) =================
            Add("shatterspleen", "Shatterspleen", "crit bleed, explosao boss, spleen", ItemRarity.Boss, DlcExpansion.Base,
                "+5% Crit; TODOS os Crits aplicam Bleed e inimigos com Bleed explodem ao morrer!",
                "+dano explosao por stack.",
                "Crit,Bleed,AoE,Damage", 1, "Um dos melhores itens do jogo! Com 100% Crit dispensa Tri-Tip Dagger.",
                null, true, "Bleed (Shatterspleen)");

            Add("littledisciple", "Little Disciple", "discipulo, sprint, wisp automatico", ItemRarity.Boss, DlcExpansion.Base,
                "Dispara projeteis teleguiados (300% dano) automaticamente enquanto corre!",
                "+300% dano/stack.",
                "Proc,Mobility,Damage", 1, "S-tier em Huntress, Mercenary, Loader e builds de sprint.");

            Add("chargedperf", "Charged Perforator", "raio boss, perfurador, proc", ItemRarity.Boss, DlcExpansion.Base,
                "10% chance no hit de invocar raio de 500% (+500%/stack) dano TOTAL!",
                "+500% dano total/stack.",
                "Proc,Damage", 1, "Absurdo! Ativa Bands sozinho e escala insanamente com Clover.");

            Add("moltenperf", "Molten Perforator", "magma, fogo boss, proc", ItemRarity.Boss, DlcExpansion.Base,
                "10% chance no hit de lancar 3 bolas de magma (300% dano total cada).",
                "+300% dano/stack.",
                "Proc,AoE,Damage", 1, "Incrivel com Ignition Tank e alta cadencia.");

            Add("empathycores", "Empathy Cores", "sondas, drones, boss", ItemRarity.Boss, DlcExpansion.Base,
                "Invoca 2 Sondas Solus que ganham +100% dano por cada aliado/drone!",
                "+100% escalamento por stack.",
                "Drone,Minion", 1, "Brutal em Operator, Engineer e runs com muitos Drones.");

            Add("titanicknurl", "Titanic Knurl", "knurl, +40 hp, regen", ItemRarity.Boss, DlcExpansion.Base,
                "+40 HP maximo e +1.6 HP/s regeneracao base.",
                "Linear por stack.",
                "Health,Healing", 3, "Forte em False Son (escala HP!); mediano em outros.");

            Add("genesisloop", "Genesis Loop", "nova, 25% hp, explosao", ItemRarity.Boss, DlcExpansion.Base,
                "Abaixo de 25% HP carrega explosao massiva de 6000% dano.",
                "Reduz CD por stack.",
                "AoE,Burst", 3, "Muito forte em Engineer (torres explodem quando morrem!).");

            Add("planula", "Planula", "cura ao levar dano, boss", ItemRarity.Boss, DlcExpansion.Base,
                "Cura 15 (+15/stack) HP toda vez que recebe dano.",
                "+15 HP/hit por stack.",
                "Healing,Defense", 2, "Incrivel com REX e contra DoTs/dano multiplo.");

            Add("faultyconductor", "Faulty Conductor", "condutor, boss, alloyed", ItemRarity.Boss, DlcExpansion.AlloyedCollective,
                "Item Boss de Alloyed Collective focado em descarga eletrica/sinergia mecanica.",
                "Escala por stack.",
                "Proc,Drone,Damage", 2, "Otima sinergia com drones e ataques rapidos.");

            Add("functionalcoupler", "Functional Coupler", "acoplador, equipamento, alloyed", ItemRarity.Boss, DlcExpansion.AlloyedCollective,
                "Item Boss de Alloyed Collective voltado a acoplamento/utilidade de equipamento.",
                "Escala por stack.",
                "Utility,Cooldown", 2, "Otimo para builds centradas em equipamento.");

            Add("myceliumcap", "Mycelium Cap", "cogumelo, boss, hallowed", ItemRarity.Boss, DlcExpansion.HallowedConcepts,
                "Item Boss de Hallowed Concepts ligado a esporos e area.",
                "Escala por stack.",
                "AoE,Debuff", 2, "Bom controle de area em eventos de Teleporte.");

            Add("peaceflower", "Peace Flower", "flor paz, boss, hallowed", ItemRarity.Boss, DlcExpansion.HallowedConcepts,
                "Item Boss de Hallowed Concepts com foco defensivo/sustentacao.",
                "Escala por stack.",
                "Defense,Healing", 2, "Ajuda a estabilizar runs com Hexes ativos.");

            Add("whisperingfragment", "Whispering Fragment", "fragmento, boss, hallowed", ItemRarity.Boss, DlcExpansion.HallowedConcepts,
                "Item Boss de Hallowed Concepts ligado a N'Kuhana e dano espiritual.",
                "Escala por stack.",
                "Damage,Debuff", 2, "Sinergia com Acolyte e builds de debuff.");

            // ================= LUNAR (BLUE) =================
            Add("shapedglass", "Shaped Glass", "vidro, 2x dano, metade hp, glass", ItemRarity.Lunar, DlcExpansion.Base,
                "DOBRA seu dano (2^n), mas corta HP pela metade e REMOVE One-Shot Protection!",
                "Dano x2^n, HP / 2^n.",
                "Damage,Lunar,Curse", 1, "Risco extremo / recompensa extrema. Pegue apenas se tiver Safer Spaces / alta mobilidade.");

            Add("transcendence", "Transcendence", "besouro, escudo total, 1 hp, transc", ItemRarity.Lunar, DlcExpansion.Base,
                "Converte todo HP em Escudo (+50% +25%/stack). Cura nao funciona; regenera fora de combate.",
                "HP vira Shield 150% (+25%/stack).",
                "Defense,Shield,Lunar", 1, "QUEBRADO com Plasma Shrimp e em Eclipse 5+! NUNCA pegue em REX ou Acolyte.");

            Add("gesture", "Gesture of the Drowned", "gesto, equipamento auto, -50% cd", ItemRarity.Lunar, DlcExpansion.Base,
                "-50% (-15%/stack) CD do Equipamento, mas ativa automaticamente.",
                "0.5 x 0.85^(n-1).",
                "Cooldown,Lunar", 1, "Combo infinito com Spinel Tonic (4 stacks/Fuel Cells) ou Disposable Missile.");

            Add("purity", "Purity", "pureza, -2s cd, -1 sorte", ItemRarity.Lunar, DlcExpansion.Base,
                "-2s fixos no cooldown de TODAS as skills, mas -1 Sorte (piora procs!).",
                "-2s CD e -1 Luck por stack.",
                "Cooldown,Lunar", 2, "Incrivel em Mercenary, Artificer, Loader, Acrid. EVITE em Commando, MUL-T, Operator (mata procs!).");

            Add("spineltonic", "Spinel Tonic (Ativo)", "tonico, +100% tudo, lunar", ItemRarity.Lunar, DlcExpansion.Base,
                "Buff massivo (+100% dano, +70% atk speed, +30% move, +20 armor) enquanto ativo.",
                "Requer 100% uptime (Gesture + 3 Fuel Cells) para evitar Tonic Affliction.",
                "Damage,AttackSpeed,MoveSpeed,Lunar", 1, "Melhor buff do jogo SE tiver 100% uptime.");

            Add("lightflux", "Light Flux Pauldron", "ombreira leve, -50% cd, -50% atk speed", ItemRarity.Lunar, DlcExpansion.SurvivorsOfTheVoid,
                "-50% cooldown das skills, mas -50% velocidade de ataque!",
                "CD x0.5^n, Atk Speed -50%/stack.",
                "Cooldown,Lunar", 3, "Bom em Acrid e alguns casters; terrivel em quem depende de Attack Speed.");

            Add("stoneflux", "Stone Flux Pauldron", "ombreira pedra, +100% hp, -50% speed", ItemRarity.Lunar, DlcExpansion.SurvivorsOfTheVoid,
                "+100% HP maximo, mas -50% velocidade de movimento!",
                "HP +100%/stack, Move Speed /2.",
                "Health,Lunar", 4, "Armadilha na maioria dos bonecos — mas viavel em False Son se tiver muita mobilidade (Hoof/Wax Quail)!");

            Add("neutroniumweight", "Neutronium Weight", "peso, lunar, alloyed", ItemRarity.Lunar, DlcExpansion.AlloyedCollective,
                "Item Lunar de Alloyed Collective de alto risco/impacto.",
                "Escala efeitos e penalidade por stack.",
                "Lunar,Utility", 3, "Avalie mobilidade antes de empilhar.");

            // ================= HALLOWED ITEMS (HALLOWED CONCEPTS) =================
            Add("corpselily", "Corpse Lily", "lirio, blight, teleporte, hallowed", ItemRarity.Hallowed, DlcExpansion.HallowedConcepts,
                "Em eventos de Teleporte, gera nuvem expansiva que aplica Blight (180% +60%/stack DPS).",
                "+60% dano/stack e nuvem cresce mais rapido.",
                "AoE,Debuff,Damage", 1, "Derrete eventos de Teleporte e conta debuff (Blight) para Death Mark!",
                null, true, "Blight");

            Add("dreamcrucible", "Dream Crucible", "cadinho, protege watch, dios, hallowed", ItemRarity.Hallowed, DlcExpansion.HallowedConcepts,
                "10% (+10%/stack) chance de ser consumido/entrar em CD NO LUGAR de outro item (ex: Watch, Dio's).",
                "+10%/stack. Regenera toda fase.",
                "Defense,Utility", 1, "Sinergia incrivel para proteger Delicate Watch, Power Elixir e itens de uso unico.");

            Add("earthboundvessel", "Earthbound Vessel", "vaso, hallowed", ItemRarity.Hallowed, DlcExpansion.HallowedConcepts,
                "Item Hallowed voltado a resistencia e canalizacao de energia vital.",
                "Escala por stack.",
                "Defense,Health", 1, "Muito solido em Enforcer, False Son e runs de alta dificuldade.");

            Add("infernalmark", "Infernal Mark", "marca infernal, burn, hallowed", ItemRarity.Hallowed, DlcExpansion.HallowedConcepts,
                "Item Hallowed ofensivo ligado a marcacao e dano de fogo/explosao.",
                "Escala por stack.",
                "Damage,Debuff", 1, "Otimo com Ignition Tank e Death Mark.",
                null, true, "Infernal Mark");

            Add("nightmaredemon", "Nightmare Demon", "demonio pesadelo, hallowed", ItemRarity.Hallowed, DlcExpansion.HallowedConcepts,
                "Item Hallowed de alto impacto ofensivo/invocacao sombria.",
                "Escala por stack.",
                "Damage,Minion", 1, "Forte em escalamento de mid/late game.");

            Add("ritualhelmet", "Ritual Helmet", "elmo ritual, hallowed", ItemRarity.Hallowed, DlcExpansion.HallowedConcepts,
                "Item Hallowed de combate e mitigacao ritualistica.",
                "Escala por stack.",
                "Defense,Damage", 1, "Otimo em frontline (Enforcer, Loader, Mercenary, Acolyte).");

            Add("sanguinechalice", "Sanguine Chalice", "calice, bleed, cura, hallowed", ItemRarity.Hallowed, DlcExpansion.HallowedConcepts,
                "+10% chance de Bleed; cada tick de Bleed cura 0.5% (+0.5%/stack) do HP maximo!",
                "+0.5% cura/tick por stack.",
                "Bleed,Healing,Proc", 1, "Sustentacao absurda em builds de Bleed (Commando, MUL-T, Operator, Bandit, Acolyte)!",
                null, true, "Bleed (Chalice)");

            Add("stainedscimitar", "Stained Scimitar", "cimitarra, lifesteal, laminas, m2, hallowed", ItemRarity.Hallowed, DlcExpansion.HallowedConcepts,
                "+1% (+1%/stack) lifesteal; a cada 10% HP curado gera lamina orbital (ate 6+6/stack) de 100% + 240% bleed; M2 dispara todas!",
                "+1% lifesteal e +6 laminas max/stack.",
                "Healing,Bleed,Burst,Damage", 1, "Incrivel em Acolyte, REX, builds de Scythe/Wungus e M2 rapido!",
                null, true, "Bleed (Scimitar)");

            Add("totemofavarice", "Totem of Avarice", "totem, ouro, economia, hallowed", ItemRarity.Hallowed, DlcExpansion.HallowedConcepts,
                "Item Hallowed ligado a ganancia/economia e ganho de poder.",
                "Escala por stack.",
                "Economy,Damage", 1, "Acelera drasticamente o farm da run.");

            Add("vengefulspirit", "Vengeful Spirit", "espirito vingativo, hallowed", ItemRarity.Hallowed, DlcExpansion.HallowedConcepts,
                "Item Hallowed que pune inimigos e amplifica vinganca em combate.",
                "Escala por stack.",
                "Damage,Proc", 1, "Bom em lutas longas e hordas.");

            Add("vilecenser", "Vile Censer", "incensario, aura, debuff, hallowed", ItemRarity.Hallowed, DlcExpansion.HallowedConcepts,
                "Item Hallowed de aura/debuff continuo em area.",
                "Escala por stack.",
                "AoE,Debuff", 1, "Ajuda a fechar 4 debuffs para Death Mark em melee.",
                null, true, "Vile Aura");

            // ================= HEXES (HALLOWED CONCEPTS - 14 CURSES) =================
            Add("hex_acceleration", "Hex of Acceleration", "hex, maldicao, aceleracao, escorregadio, hallowed", ItemRarity.Hex, DlcExpansion.HallowedConcepts,
                "Chao fica escorregadio: sua aceleracao cai -40% (+30%/stack).",
                "Purifique no Hallowed Shrine para ganhar um Hallowed Item.",
                "Hex,Curse", 5, "Incomoda em plataformas/melee, mas controlavel em personagens aereos (Loader/Artificer).");

            Add("hex_blindness", "Hex of Blindness", "hex, maldicao, cegueira, visao, hallowed", ItemRarity.Hex, DlcExpansion.HallowedConcepts,
                "Reduz o alcance de visao para 100m (-50%/stack), escurecendo o resto da fase.",
                "1o stack (100m) e muito leve; 2+ stacks ficam perigosos!",
                "Hex,Curse", 5, "Uma das maldicoes MAIS LEVES no 1o stack — quase nao atrapalha lutas a media/curta distancia.");

            Add("hex_famine", "Hex of Famine", "hex, maldicao, fome, cura, hallowed", ItemRarity.Hex, DlcExpansion.HallowedConcepts,
                "Reduz TODA cura recebida em -40% (+40%/stack)!",
                "Muito perigoso em REX/Engineer; bem toleravel em Loader (Barreira) ou Transcendence.",
                "Hex,Curse", 5, "Evite se depende de cura; relativamente seguro em builds de Barreira/Escudo.");

            Add("hex_greed", "Hex of Greed", "hex, maldicao, ganancia, avareza, inimigos, hallowed", ItemRarity.Hex, DlcExpansion.HallowedConcepts,
                "A cada 15s entrega copias de 1 item do SEU inventario para 3 inimigos (+1 item/stack)!",
                "PERIGO EXTREMO: pode dar Crowbar, Bands, Tesla Coil ou Dio's para os inimigos!",
                "Hex,Curse", 5, "EVITAR A TODO CUSTO! Uma das piores maldicoes do jogo — pode acabar com sua run instantaneamente.");

            Add("hex_haunting", "Hex of Haunting", "hex, maldicao, assombracao, poltergeist, hallowed", ItemRarity.Hex, DlcExpansion.HallowedConcepts,
                "A cada 60s (-25%/stack) um Poltergeist arremessa um interagivel proximo contra voce.",
                "Facil de desviar mantendo movimento constante.",
                "Hex,Curse", 5, "Maldicao leve e previsivel — excelente escolha se precisar pegar um Hex.");

            Add("hex_leaping", "Hex of Leaping", "hex, maldicao, salto, pulo, queda, hallowed", ItemRarity.Hex, DlcExpansion.HallowedConcepts,
                "Pular reduz a altura do proximo salto em -25% (recupera em 6s) e aumenta risco de dano de queda.",
                "Quase irrelevante na Loader (imune a queda + gancho) e Artificer (voo)!",
                "Hex,Curse", 5, "Leve em Loader/Artificer/Mercenary; moderada em sobreviventes sem mobilidade aerea.");

            Add("hex_loss", "Hex of Loss", "hex, maldicao, perda, desativa, inventario, hallowed", ItemRarity.Hex, DlcExpansion.HallowedConcepts,
                "A cada 30s desativa 10% dos itens do SEU inventario (+10%/stack)!",
                "Pode desligar seus itens de Crit, mobilidade ou defesa no meio de uma luta!",
                "Hex,Curse", 5, "EVITAR! Quebra a consistencia da sua build — so pegue se nao houver alternativa.");

            Add("hex_mimicry", "Hex of Mimicry", "hex, maldicao, mimica, imitacao, bau, hallowed", ItemRarity.Hex, DlcExpansion.HallowedConcepts,
                "Invoca periodicamente um bau mimico lento que tenta roubar itens (recupere ao mata-lo).",
                "Facil de evitar ou eliminar rapidamente.",
                "Hex,Curse", 5, "Efeito bem controlavel — otima opcao segura entre as maldicoes.");

            Add("hex_misfortune", "Hex of Misfortune", "hex, maldicao, infortunio, azar, armadilha, hallowed", ItemRarity.Hex, DlcExpansion.HallowedConcepts,
                "Adiciona armadilhas/perigos e eventos desfavoraveis ao interagir com baus e shrines.",
                "Purifique no Hallowed Shrine.",
                "Hex,Curse", 5, "Moderadamente perigosa se voce abrir baus com vida baixa.");

            Add("hex_ossification", "Hex of Ossification", "hex, maldicao, ossificacao, barreira, hallowed", ItemRarity.Hex, DlcExpansion.HallowedConcepts,
                "Concede Barreira aos inimigos proximos ao sofrerem dano.",
                "Torna inimigos um pouco mais tanques, mas irrelevante com bom DPS.",
                "Hex,Curse", 5, "Efeito bem gerenciavel assim que sua build ja tem dano.");

            Add("hex_pain", "Hex of Pain", "hex, maldicao, dor, dano recebido, hallowed", ItemRarity.Hex, DlcExpansion.HallowedConcepts,
                "Aumenta a letalidade do dano e debuffs recebidos dos inimigos!",
                "Muito perigosa contra chefes e elites.",
                "Hex,Curse", 5, "Alta letalidade — prefira maldicoes mais leves como Strife, Blindness ou Haunting.");

            Add("hex_patience", "Hex of Patience", "hex, maldicao, paciencia, parado, hallowed", ItemRarity.Hex, DlcExpansion.HallowedConcepts,
                "Penaliza ritmo/ficar parado durante a exploracao e combate.",
                "Leve em bonecos moveis; pior em Engineer estacionario.",
                "Hex,Curse", 5, "Facil de contornar mantendo ritmo constante na fase.");

            Add("hex_rain", "Hex of Rain", "hex, maldicao, chuva, dificuldade, escala, hallowed", ItemRarity.Hex, DlcExpansion.HallowedConcepts,
                "Acelera a agressividade e o escalamento de inimigos e elites na run!",
                "Deixa fases e chefes bem mais duros se nao purificar rapido.",
                "Hex,Curse", 5, "Evite em runs longas ou Eclipse; prefira maldicoes pontuais.");

            Add("hex_strife", "Hex of Strife", "hex, maldicao, conflito, contenda, mountain, hallowed", ItemRarity.Hex, DlcExpansion.HallowedConcepts,
                "Aplica +1 efeito de Shrine of the Mountain no teleporte (sem drops extras).",
                "ZERO penalidade durante a fase inteira — so afeta o chefe do teleporte!",
                "Hex,Curse", 5, "MENOS PIOR (S+): nao atrapalha sua movimentacao, visao nem itens — facil se voce tem bom DPS!");

            // ================= N'TORMAT PAGES (HALLOWED CONCEPTS - 7 BLUE PAGES) =================
            Add("page_clarity", "Clarity", "pagina, clareza, cooldown, cdr, ntormat, hallowed", ItemRarity.Page, DlcExpansion.HallowedConcepts,
                "Reseta TODOS os cooldowns de skills e equipamento imediatamente + 75% CDR por 10 segundos!",
                "Pagina do N'Tormat (uso ativo).",
                "Cooldown,Burst,Utility", 1, "Absurda em TODOS os sobreviventes — spam infinito de Shift/R/Equipamento por 10s!");

            Add("page_purify", "Purify", "pagina, purificar, purificacao, 50% hp, ntormat, hallowed", ItemRarity.Page, DlcExpansion.HallowedConcepts,
                "Corta a vida maxima dos inimigos proximos em 50% instantaneamente!",
                "Pagina do N'Tormat (chefes tem resistencia parcial, mas ainda derrete ondas/elites!).",
                "Burst,AoE,Damage", 1, "Derrete hordas de elites e tira blocos enormes de HP de chefes!");

            Add("page_shadowcloak", "Shadow Cloak", "pagina, manto sombrio, capa sombras, invisivel, ntormat, hallowed", ItemRarity.Page, DlcExpansion.HallowedConcepts,
                "Concede 30s de INVISIBILIDADE, +40% velocidade de movimento e +100 Armadura para voce e aliados!",
                "Pagina do N'Tormat — tira totalmente o aggro de chefes!",
                "Defense,Mobility,Utility", 1, "Um dos melhores botoes defensivos do jogo (30s de seguranca total contra chefes!).");

            Add("page_warpgate", "Warp Gate", "pagina, portao dobra, portal, teleporte, explosao, ntormat, hallowed", ItemRarity.Page, DlcExpansion.HallowedConcepts,
                "Cria portal que teleporta instantaneamente para onde voce olha com explosao de 150% a 15.000% de dano!",
                "Dano escala com a distancia do teleporte + pula pilares no Stage 6!",
                "Mobility,Burst,AoE", 1, "Teleporte instantaneo + dano explosivo gigantesco (e otimo Pillar Skip no Mithrix!).");

            Add("page_darkalchemy", "Dark Alchemy", "pagina, alquimia sombria, duplicar, tier, ntormat, hallowed", ItemRarity.Page, DlcExpansion.HallowedConcepts,
                "Destroi 1 item de raridade maior e gera 2 copias de raridade menor (ou converte sucata em itens)!",
                "Pagina do N'Tormat de economia/transmutacao.",
                "Economy,Utility", 2, "Otimo para reciclar itens ruins nos Stages 1-4; menos util em combate direto.");

            Add("page_fanatic", "Fanatic Summons", "pagina, invocacao fanatica, lince, lynx, summons, ntormat, hallowed", ItemRarity.Page, DlcExpansion.HallowedConcepts,
                "Invoca 10 filhotes de Lince (Lynx Pups) que mordem inimigos causando 100% dano cada!",
                "Pagina do N'Tormat de invocacao.",
                "Damage,Utility", 2, "Otimo dano e distracao nos Stages 1-2, mas perde forca no late-game frente a Clarity/Purify.");

            Add("page_reincarnation", "Reincarnation", "pagina, reencarnacao, segredo, rota, morte, ntormat, hallowed", ItemRarity.Page, DlcExpansion.HallowedConcepts,
                "MATA seu personagem se usada normalmente! Usada apenas em altares secretos para rotas/chefes ocultos.",
                "Pagina especial de ritual do N'Tormat.",
                "Utility", 4, "CUIDADO: NAO pegue para combate! Serve apenas para abrir rotas/chefes secretos.");

            // ================= SCRAP ITEMS (IMPORTANT FOR BAZAAR & DRIFTER!) =================
            Add("scrap_white", "Item Scrap, White", "scrap branco, sucata branca, drifter", ItemRarity.Common, DlcExpansion.Base,
                "Usado primeiro em Printers Brancas e Cauldrons Verdes (3x no Bazaar). Drifter ganha +6% Move Speed cada!",
                "3x White Scrap = 1 Green no Bazaar.",
                "Scrap", 1, "Guarde para Printers boas (Glasses, Hoof, Syringe, Watch) ou Bazaar.");

            Add("scrap_green", "Item Scrap, Green", "scrap verde, sucata verde, drifter", ItemRarity.Uncommon, DlcExpansion.Base,
                "Usado primeiro em Printers Verdes e Cauldrons Vermelhos (5x no Bazaar). Drifter ganha +1 HP/s cada!",
                "5x Green Scrap = 1 Red no Bazaar!",
                "Scrap", 1, "5 Green Scraps no Bazaar = 1 Item Vermelho escolhido por voce!");

            Add("scrap_red", "Item Scrap, Red", "scrap vermelho, sucata vermelha, drifter", ItemRarity.Legendary, DlcExpansion.Base,
                "Usado em Printers Vermelhas ou Cauldron Branco. Drifter ganha +30% Attack Speed cada!",
                "Drifter: +30% Atk Speed por Red Scrap.",
                "Scrap", 1, "No Drifter, manter Red Scrap pode valer mais que itens vermelhos medianos!");

            Add("scrap_yellow", "Item Scrap, Yellow", "scrap amarelo, boss scrap, drifter", ItemRarity.Boss, DlcExpansion.Base,
                "Usado em Printers de Boss. Drifter ganha +15% Cooldown Reduction cada!",
                "Drifter: +15% CDR por Yellow Scrap.",
                "Scrap", 1, "Guarde se encontrar Printer de Shatterspleen / Perforator / Little Disciple.");

            // ================= EQUIPMENT (USABLE / ACTIVE ITEMS) =================
            Add("eq_execcard", "Executive Card", "cartao executivo, cashback, multishop, sotv", ItemRarity.Equipment, DlcExpansion.SurvivorsOfTheVoid,
                "Devolve 10% do ouro gasto e permite abrir TODOS os terminais de Multishop sem fechar!",
                "CD 0.1s (passivo em compras/baus/multishops).",
                "Economy,Utility", 1, "Melhor equipamento de economia do jogo nos Stages 1-4! Troque antes do chefe final.");

            Add("eq_recycler", "Recycler", "reciclador, reroll, transformar item", ItemRarity.Equipment, DlcExpansion.Base,
                "Transforma qualquer item ou equipamento no chao em outro aleatorio da mesma raridade!",
                "CD 45s (1 reroll por item).",
                "Economy,Utility", 1, "Absurdo para transformar verdes/vermelhos fracos em Bands, AtG, Clover ou I.C.B.M.!");

            Add("eq_tricorn", "Trophy Hunter's Tricorn", "chapeu, tricornio, boss, one shot, sotv", ItemRarity.Equipment, DlcExpansion.SurvivorsOfTheVoid,
                "Executa instantaneamente um Boss e garante o drop do item de Boss dele!",
                "Uso unico (consumido ao matar Boss).",
                "Burst,Economy", 1, "Use no chefe do teleporte para garantir Shatterspleen, Charged Perforator ou Little Disciple!");

            Add("eq_missile", "Disposable Missile Launcher", "misseis, lancador, icbm, proc", ItemRarity.Equipment, DlcExpansion.Base,
                "Dispara 12 misseis teleguiados de 300% dano cada (Proc Coeff 1.0!).",
                "CD 45s. Com Pocket I.C.B.M. dispara 36 misseis!",
                "Proc,Damage,AoE", 1, "Exodia com Pocket I.C.B.M. e Soulbound Catalyst / Gesture of the Drowned!");

            Add("eq_capacitor", "Royal Capacitor", "capacitor real, raio, 3000%, band", ItemRarity.Equipment, DlcExpansion.Base,
                "Invoca raio instantaneo de 3000% dano no alvo sob a mira!",
                "CD 20s (curtissimo!). Ativa Runald's/Kjaro's Band!",
                "Burst,Damage", 1, "Um dos melhores equipamentos de combate do jogo — derrete elites e ativa Bands no cooldown.");

            Add("eq_fmp", "Forgive Me Please", "boneca, vudu, on kill, gasolina, wisp", ItemRarity.Equipment, DlcExpansion.Base,
                "Lanca boneca que ativa TODOS os seus efeitos On-Kill 8 vezes seguidas!",
                "CD 45s (ate 3 bonecas ativas com Fuel Cell/Soulbound).",
                "AoE,Utility,Damage", 1, "Combo quebrado com Gasoline, Will-o'-the-Wisp, Ceremonial Dagger, Topaz Brooch e Soulbound!");

            Add("eq_tonic", "Spinel Tonic", "tonico, espinela, lunar, gesture, fuel cell", ItemRarity.Equipment, DlcExpansion.Base,
                "+100% Dano, +70% Atk Speed, +20 Armor, +50% HP, +30% Move Speed por 20s (risco de Affliction ao acabar).",
                "CD 60s. 100% uptime permanente com 1x Gesture + 3x Fuel Cell!",
                "Damage,AttackSpeed,Defense", 1, "Mais forte do jogo com 1x Gesture + 3x Fuel Cell (sem uptime permanente, cuidado com Affliction!).");

            Add("eq_blastshower", "Blast Shower", "chuveiro, limpa debuff, reseta band, safer spaces", ItemRarity.Equipment, DlcExpansion.Base,
                "Remove debuffs, apaga projeteis E reseta o cooldown de Runald's/Kjaro's Band e Safer Spaces!",
                "CD 20s. Com Gesture + Fuel Cells da invencibilidade/Bands infinitos!",
                "Defense,Utility,Burst", 1, "Reseta cooldown das Bands e Safer Spaces! Meta absurdo com Gesture of the Drowned.");

            Add("eq_gorag", "Gorag's Opus", "tambor, berrante, frenzy, atk speed", ItemRarity.Equipment, DlcExpansion.Base,
                "Ativa Frenzy (+100% Attack Speed e +50% Move Speed) para voce e todos os aliados/drones por 7s!",
                "CD 45s.",
                "AttackSpeed,MoveSpeed,Drone", 2, "Otimo pico de DPS em chefes e multiplica o dano de todos os seus drones/torres.");

            Add("eq_ocular", "Ocular HUD", "visor ocular, 100% crit, railgunner", ItemRarity.Equipment, DlcExpansion.Base,
                "Concede +100% Chance de Critico por 8 segundos!",
                "CD 60s.",
                "Crit,Damage", 2, "Incrivel no inicio da run (antes de 10 Glasses) e absurdo na Railgunner (+100% Dano Critico!).");

            Add("eq_cube", "Primordial Cube", "cubo primordial, buraco negro, agrupar", ItemRarity.Equipment, DlcExpansion.Base,
                "Dispara buraco negro que puxa todos os inimigos em 30m para um unico ponto por 10s!",
                "CD 60s.",
                "Control,AoE", 2, "Combo monstruoso com Loader, Artificer, Kjaro's Band, Gasoline e Will-o'-the-Wisp.");

            Add("eq_elephant", "Jade Elephant", "elefante de jade, 500 armadura, tanque", ItemRarity.Equipment, DlcExpansion.Base,
                "Concede +500 Armadura (~83% reducao de dano recebido!) por 5 segundos.",
                "CD 45s.",
                "Defense", 2, "Botao de panico mais forte do jogo para sobreviver a Mithrix/False Son/Eclipse.");

            Add("eq_preon", "Preon Accumulator", "acumulador preon, bfg, 4000%", ItemRarity.Equipment, DlcExpansion.Base,
                "Dispara esfera lenta que causa 600% DPS no caminho e explode por 4000% dano em area!",
                "CD 140s (muito longo, mas ativa Bands com dano nuclear).",
                "Burst,AoE,Damage", 2, "Derrete chefes instantaneamente com Bands/Crowbar, mas tem cooldown longo (140s).");

            Add("eq_goobo", "Goobo Jr.", "clone, goma, gosma, sotv", ItemRarity.Equipment, DlcExpansion.SurvivorsOfTheVoid,
                "Invoca um clone seu com +300% Dano e +300% HP por 30s que herda TODOS os seus itens!",
                "CD 100s.",
                "Damage,Utility", 2, "Excelente contra chefes (tira aggro e causa dano absurdo com seus itens!).");

            Add("eq_saw", "Sawmerang", "serra, bumerangue, bleed", ItemRarity.Equipment, DlcExpansion.Base,
                "Lanca 3 serras (400% dano na ida e volta + Bleed garantido!).",
                "CD 45s. Ativa Bands e ajuda a fechar Death Mark.",
                "Burst,Bleed,Melee", 2, "Otimo em bonecos melee (Loader/Mercenary/Acrid) — causa ate 2400% dano a queima-roupa!");

            Add("eq_molotov", "Molotov (6-Pack)", "molotov, fogo, burn, ignition tank, sotv", ItemRarity.Equipment, DlcExpansion.SurvivorsOfTheVoid,
                "Lanca 6 molotovs que incendiam o chao e aplicam Burn pesado!",
                "CD 45s. Multiplica por 4x com Ignition Tank!",
                "AoE,Damage", 2, "Fica S+ se voce tiver Ignition Tank (+300% dano Burn)! Sem Ignition e mediano.");

            Add("eq_fruit", "Foreign Fruit", "fruta estrangeira, cura 50%", ItemRarity.Equipment, DlcExpansion.Base,
                "Cura instantaneamente 50% da sua vida maxima.",
                "CD 45s.",
                "Healing,Defense", 3, "Bom seguro de cura no early game ou em bonecos sem cura propria.");

            Add("eq_woodsprite", "Gnarled Woodsprite", "espirito da madeira, cura passiva", ItemRarity.Equipment, DlcExpansion.Base,
                "Cura passiva continua (1.5% HP/s) e +10% HP instantaneo ao ativar.",
                "CD 15s.",
                "Healing", 3, "Confortavel no early game, mas inferior a equipamentos de dano/economia no mid/late.");

            Add("eq_leech", "Super Massive Leech", "sanguessuga, lifesteal, roubo de vida", ItemRarity.Equipment, DlcExpansion.Base,
                "Cura 20% de todo o dano que voce causar por 8 segundos.",
                "CD 60s.",
                "Healing", 3, "Bom em bonecos de DPS continuo (Commando/MUL-T), mas perde para Jade Elephant/Capacitor.");

            Add("eq_egg", "Volcanic Egg", "ovo vulcanico, voar, bola de fogo", ItemRarity.Equipment, DlcExpansion.Base,
                "Transforma voce em bola de fogo voadora (mobilidade extrema + 800% dano na explosao).",
                "CD 30s. Excelente para pular pilares no Stage 6!",
                "Mobility,Burst", 2, "Otimo para esquivar, explorar rapido e fazer Pillar Skip no Mithrix.");

            Add("eq_chrysalis", "Milky Chrysalis", "crisalida, asas, voar", ItemRarity.Equipment, DlcExpansion.Base,
                "Cria asas que permitem voar livremente por 15s (+20% velocidade).",
                "CD 60s.",
                "Mobility", 3, "Util para mobilidade/Pillar Skip em bonecos lentos (Captain/Engineer).");

            Add("eq_vase", "Eccentric Vase", "vaso excentrico, tunel, teleporte, pillar skip", ItemRarity.Equipment, DlcExpansion.Base,
                "Cria tunel quantico de ate 1000m (permite ir direto do chao ate a arena do Mithrix!).",
                "CD 45s.",
                "Mobility,Utility", 3, "Fraco em combate, mas e o melhor item do jogo no Stage 6 para pular todos os Pilares!");

            Add("eq_caffeinator", "Remote Caffeinator", "maquina de refrigerante, soda, fireworks, sotv", ItemRarity.Equipment, DlcExpansion.SurvivorsOfTheVoid,
                "Chama maquina de refrigerante que cura e conta como interagivel (ativa Fireworks sem parar!).",
                "CD 60s.",
                "Healing,Utility", 3, "Combo hilário e fortissimo com Bundle of Fireworks + Pocket I.C.B.M.!");

            Add("eq_crowdfunder", "The Crowdfunder", "metralhadora ouro, crowdfunder, proc", ItemRarity.Equipment, DlcExpansion.Base,
                "Dispara rajada continua (100% dano, Proc 1.0) gastando ouro por tiro!",
                "Sem CD (toggle). Absurdo com ouro sobrando + Bleed/AtG/Sticky Bomb!",
                "Proc,Damage,AttackSpeed", 2, "Fraco no Stage 1 por falta de ouro, mas derrete chefes no late-game com procs!");

            Add("eq_backup", "The Back-up", "reforco, drones, strike drone", ItemRarity.Equipment, DlcExpansion.Base,
                "Invoca 4 Strike Drones aliados por 25 segundos.",
                "CD 100s. Escala absurdamente com Spare Drone Parts e Operator!",
                "Drone,Utility", 3, "Mediano sozinho, mas vira S+ se voce tiver Spare Drone Parts ou jogar de Operator.");

            Add("eq_radar", "Radar Scanner", "radar, scanner, revelar baus", ItemRarity.Equipment, DlcExpansion.Base,
                "Revela todos os baus, shrines e interagiveis num raio de 500m por 10s.",
                "CD 45s.",
                "Utility", 4, "Ajuda a nao perder baus na fase, mas nao ajuda em combate — troque assim que achar algo melhor.");

            Add("eq_seedoflife", "Seed of Life", "semente da vida, revive, sots", ItemRarity.Equipment, DlcExpansion.SeekersOfTheStorm,
                "Revive voce automaticamente ao morrer (consumivel) e deixa broto que cura aliados!",
                "Uso unico (revive passivo enquanto equipado).",
                "Defense,Healing", 1, "Funciona como um Dio's Best Friend no slot de equipamento — excelente seguro de vida!");

            Add("eq_deusex", "Deus Ex Machina", "deus ex, parry, contra ataque, alloyed", ItemRarity.Equipment, DlcExpansion.AlloyedCollective,
                "Bloqueia o proximo golpe recebido e potencializa seu proximo ataque com critico devastador!",
                "CD curto ao acertar o parry.",
                "Defense,Burst,Crit", 2, "Excelente contra golpes telegrafados de chefes (Mithrix/False Son/Solus)!");

            Add("eq_meteor", "Glowing Meteorite", "meteorito, lunar, chuva meteoros", ItemRarity.Equipment, DlcExpansion.Base,
                "Chuva de meteoros de 600% dano por 20s que acerta inimigos E VOCE!",
                "CD 140s. Equipamento Lunar.",
                "AoE,Damage", 4, "Perigoso! Pode matar voce e seus aliados se nao ficar no ar/esquivando.");

            Add("eq_effigy", "Effigy of Grief", "efigie do luto, cripple, lunar", ItemRarity.Equipment, DlcExpansion.Base,
                "Cria zona que aplica Cripple (-20 Armor e -50% velocidade) em inimigos e aliados dentro.",
                "CD 15s. Equipamento Lunar.",
                "Debuff,Control", 4, "Bom apenas para ativar Death Mark ou apertar botoes do Aqueduct (Kjaro/Runald).");

            Add("eq_hellfire", "Helfire Tincture", "tintura infernal, fogo, razorwire, lunar", ItemRarity.Equipment, DlcExpansion.Base,
                "Incendeia voce e todos ao redor por 12s (ativa Razorwire sem parar!).",
                "CD 45s. Equipamento Lunar.",
                "AoE,Melee", 4, "Perigoso sozinho, mas vira combo absurdo com Razorwire + Repulsion Armor Plate + Planula!");
        }
    }
}
