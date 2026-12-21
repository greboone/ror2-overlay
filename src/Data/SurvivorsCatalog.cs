using System;
using System.Collections.Generic;

namespace RoR2Companion.Data
{
    public static class SurvivorsCatalog
    {
        private static readonly List<SurvivorInfo> _survivors = new List<SurvivorInfo>();
        private static readonly Dictionary<string, SurvivorInfo> _byId = new Dictionary<string, SurvivorInfo>(StringComparer.OrdinalIgnoreCase);

        static SurvivorsCatalog()
        {
            BuildCatalog();
            for (int i = 0; i < _survivors.Count; i++)
            {
                _byId[_survivors[i].Id] = _survivors[i];
            }
        }

        public static IList<SurvivorInfo> All { get { return _survivors; } }

        public static SurvivorInfo GetById(string id)
        {
            SurvivorInfo s;
            if (!string.IsNullOrEmpty(id) && _byId.TryGetValue(id, out s))
                return s;
            return _survivors[0];
        }

        private static void BuildCatalog()
        {
            // 1. COMMANDO
            _survivors.Add(new SurvivorInfo
            {
                Id = "commando",
                Name = "Commando",
                Dlc = DlcExpansion.Base,
                Archetype = "On-Hit / Proc Chain (Alta Cadencia)",
                BaseHp = 110, HpPerLevel = 33, BaseDamage = 12, DamagePerLevel = 2.4, BaseArmor = 0, BaseMoveSpeed = 7.0,
                PrimaryProcCoefficient = 1.0,
                IsProcHeavy = true, IsAttackSpeedHeavy = true,
                Summary = "Rei dos efeitos on-hit. Seu tiro primario (Double Tap) tem Proc Coeff 1.0 com alta cadencia, transformando Bleed, AtG, Ukulele/Polylute, Plasma Shrimp e Clover em uma maquina de derreter chefes.",
                Skills = new List<SkillInfo>
                {
                    new SkillInfo("M1", "Double Tap", "1.0", "2 tiros rapidos (100% dano cada). Proc 1.0 = escala absurdamente com Tri-Tip, Syringe e AtG."),
                    new SkillInfo("M2", "Phase Round / Phase Blast", "1.0 / 0.5x8", "Phase Blast dispara 8 pellets (proc 0.5 cada) — otimo de perto para estourar Bleed e procs."),
                    new SkillInfo("Shift", "Tactical Dive / Tactical Slide", "-", "Tactical Slide permite atirar enquanto desliza e da salto maior. Muito superior ao Dive."),
                    new SkillInfo("R", "Suppressive Fire / Frag / Sabotage", "1.0 / 1.0", "Suppressive Fire escala numero de tiros com Attack Speed! Frag Grenade ativa Runald/Kjaro's Band.")
                },
                CoreItemIds = new List<string> { "tritip", "syringe", "glasses", "atg", "polylute", "plasmashrimp", "clover", "shatterspleen", "icbm" },
                GreatItemIds = new List<string> { "hoof", "mocha", "ukulele", "gasoline", "predatory", "scythe", "scorpion", "shatteringjustice", "sanguinechalice" },
                AvoidItemIds = new List<string> { "purity", "lostseers", "crowbar", "lightflux" },
                BreakpointTips = new List<string>
                {
                    "10x Tri-Tip Dagger = 100% Bleed no M1 (Proc 1.0). Com 1x Clover, 7 Daggers ja dao ~91% efetivo!",
                    "9x Glasses + 1x Scythe + 1x Predatory = 100% Crit (economiza 1 branco).",
                    "Suppressive Fire dispara mais tiros conforme Attack Speed sobe — Syringe e Predatory dobram o valor do R.",
                    "Nao pegue Purity: -1 Luck destrói todas as suas proc chains."
                },
                RunAndBazaarTips = new List<string>
                {
                    "Commando sofre com AoE nos Stages 1-2: priorize 1-2 Gasoline ou Will-o'-the-Wisp cedo.",
                    "No Bazaar, evite Purity; Plasma Shrimp + PSG ou Transcendence vira exodia.",
                    "Sem Frag Grenade, Commando nao ativa Bands facilmente sem AtG/Charged Perforator."
                }
            });

            // 2. HUNTRESS
            _survivors.Add(new SurvivorInfo
            {
                Id = "huntress",
                Name = "Huntress",
                Dlc = DlcExpansion.Base,
                Archetype = "Mobilidade / Crit & Proc (Agilidade)",
                BaseHp = 90, HpPerLevel = 27, BaseDamage = 12, DamagePerLevel = 2.4, BaseArmor = 0, BaseMoveSpeed = 7.0,
                PrimaryProcCoefficient = 0.7,
                IsProcHeavy = true, IsAttackSpeedHeavy = true,
                Summary = "Altissima mobilidade (atira correndo com auto-aim) mas a menor vida base do jogo (90 HP). Flurry (M1 alt) dispara 6 flechas ao dar Crit — escalando absurdamente com 100% Crit!",
                Skills = new List<SkillInfo>
                {
                    new SkillInfo("Passiva", "Strafe Sprint", "-", "Pode disparar todas as habilidades enquanto corre — sinergia total com Energy Drink, Rose Buckler, Wungus e Little Disciple."),
                    new SkillInfo("M1", "Strafe / Flurry", "1.0 / 0.7", "Flurry dispara 3 flechas normais ou 6 flechas em Crit! Com 100% Crit e o maior DPS da Huntress."),
                    new SkillInfo("M2", "Laser Glaive", "0.8", "Ricocheteia em ate 6 alvos ganhando +10% dano por salto. Backup Mag e excelente."),
                    new SkillInfo("Shift", "Blink / Phase Blink", "-", "Phase Blink (3 cargas curtas) da mobilidade absurda em combate e protege seu HP baixo."),
                    new SkillInfo("R", "Arrow Rain / Ballista", "0.2 / 1.0x3", "Ballista dispara 3 tiros de 900% dano (proc 1.0) que ativam Runald/Kjaro's Band com facilidade!")
                },
                CoreItemIds = new List<string> { "glasses", "laserscope", "predatory", "scythe", "energydrink", "rosebuckler", "wungus", "littledisciple", "shatterspleen" },
                GreatItemIds = new List<string> { "syringe", "atg", "polylute", "crowbar", "runaldsband", "kjarosband", "backupmag", "saferspaces", "opal" },
                AvoidItemIds = new List<string> { "lostseers", "bungus", "stoneflux", "focuscrystal" },
                BreakpointTips = new List<string>
                {
                    "Com Flurry (M1): 100% Crit DOBRA o numero de flechas (3 -> 6). Prioridade #1 absoluta!",
                    "Com Flurry (Proc 0.7): precisa de 15x Tri-Tip para 100% Bleed (ou apenas 1x Shatterspleen + 100% Crit!).",
                    "HP base 90 = muito fragil. 1x Opal + Rose Buckler + Safer Spaces protegem contra one-shot.",
                    "Correndo o tempo todo: Energy Drink, Wungus e Little Disciple tem 100% de uptime."
                },
                RunAndBazaarTips = new List<string>
                {
                    "Ballista + Crowbar + Bands derrete chefes a distancia segura.",
                    "NUNCA pegue Lost Seer's Lenses se estiver usando Flurry (perde o dobro de flechas de Crit!).",
                    "Transcendence e muito bom na Huntress porque voce esquiva facil e tem pouco HP base."
                }
            });

            // 3. BANDIT
            _survivors.Add(new SurvivorInfo
            {
                Id = "bandit",
                Name = "Bandit",
                Dlc = DlcExpansion.Base,
                Archetype = "Crit Garantido / Burst & Reset",
                BaseHp = 110, HpPerLevel = 33, BaseDamage = 12, DamagePerLevel = 2.4, BaseArmor = 0, BaseMoveSpeed = 7.0,
                PrimaryProcCoefficient = 0.5,
                IsBurstHeavy = true, BackstabAutoCrit = true,
                Summary = "Passiva Backstab garante 100% de Acerto Critico pelas costas (incluindo Bleed/Hemorrhage e resets de cooldown no Lights Out / stacking infinito no Desperado).",
                Skills = new List<SkillInfo>
                {
                    new SkillInfo("Passiva", "Backstab", "-", "Ataques pelas costas causam 100% Crit garantido (dispensa 10 Glasses se jogar flanqueando!)."),
                    new SkillInfo("M1", "Burst / Blast", "0.5x5 / 1.0", "Burst (escopeta) aplica 5 pellets (proc 0.5) — forte de perto com Focus Crystal e Bleed."),
                    new SkillInfo("M2", "Serrated Dagger / Shiv", "1.0", "Aplica Hemorrhage (2000% dano ao longo de 15s) se for Crit/Backstab!"),
                    new SkillInfo("Shift", "Smoke Bomb", "1.0", "Invisibilidade + velocidade + Stun na entrada e saida. Facilita Backstab gratuito."),
                    new SkillInfo("R", "Lights Out / Desperado", "1.0", "Desperado ganha +10% dano permanente na fase por cada kill! Ativa Bands com facilidade.")
                },
                CoreItemIds = new List<string> { "laserscope", "crowbar", "runaldsband", "kjarosband", "delicatewatch", "shatterspleen", "predatory", "scythe", "afterburner" },
                GreatItemIds = new List<string> { "hoof", "backupmag", "focuscrystal", "purity", "alienhead", "atg", "luminousshot", "sanguinechalice" },
                AvoidItemIds = new List<string> { "lostseers", "bungus", "stoneflux" },
                BreakpointTips = new List<string>
                {
                    "Backstab ja da 100% Crit pelas costas — 1x Predatory + 1x Scythe + 1x Shatterspleen ativam mesmo com 0 Glasses!",
                    "Laser Scope (+100% Crit Damage) e o melhor Vermelho para Bandit (multiplica Backstab + Desperado!).",
                    "Com Burst (escopeta): Attack Speed acelera tanto os tiros quanto a recarga.",
                    "Desperado com 15+ stacks + Bands + Crowbar da one-shot em chefes de teleporte."
                },
                RunAndBazaarTips = new List<string>
                {
                    "Purity e surpreendentemente bom em Bandit (Smoke Bomb permanente + spam de Desperado), mas enfraquece AtG/Bleed.",
                    "Guarde inimigos fracos (Wisps/Beetles) no inicio da fase para empilhar Desperado rapidamente."
                }
            });

            // 4. MUL-T
            _survivors.Add(new SurvivorInfo
            {
                Id = "mult",
                Name = "MUL-T",
                Dlc = DlcExpansion.Base,
                Archetype = "Tank / Alta Cadencia & Proc",
                BaseHp = 200, HpPerLevel = 60, BaseDamage = 11, DamagePerLevel = 2.2, BaseArmor = 12, BaseMoveSpeed = 7.0,
                PrimaryProcCoefficient = 0.6,
                IsProcHeavy = true, IsAttackSpeedHeavy = true,
                Summary = "Tanque versatil com 200 HP base, 12 Armadura e modo Power Mode (+100 Armadura = 50% DR!) com duas armas simultaneas (Double Nailgun ou Double Rebar).",
                Skills = new List<SkillInfo>
                {
                    new SkillInfo("Passiva", "Multifunctional", "-", "Carrega 2 armas primarias e 2 Equipamentos (no Retool) ou atira ambas ao mesmo tempo (Power Mode)."),
                    new SkillInfo("M1", "Auto-Nailgun / Rebar / Saw", "0.6 / 1.0 / 1.0", "Double Nailgun = chuva absurda de procs (proc 0.6, 12 tiros/s cada!). Double Rebar = burst de Bands."),
                    new SkillInfo("M2", "Blast Canister", "1.0 / 0.3", "Bomba que atordoa e explode em bombas menores."),
                    new SkillInfo("Shift", "Transport Mode", "1.0", "Dash blindado (+200 Armadura durante o dash). Cancela lentidao do Power Mode."),
                    new SkillInfo("R", "Retool / Power Mode", "-", "Power Mode concede +100 Armadura (50%+ DR!) e dobra seu DPS com duas Nailguns/Saws.")
                },
                CoreItemIds = new List<string> { "tritip", "syringe", "glasses", "atg", "plasmashrimp", "polylute", "shatterspleen", "hoof", "feather" },
                GreatItemIds = new List<string> { "mocha", "predatory", "scythe", "scorpion", "shatteringjustice", "rap", "clover", "icbm", "sanguinechalice" },
                AvoidItemIds = new List<string> { "purity", "stoneflux", "lightflux" },
                BreakpointTips = new List<string>
                {
                    "Nailgun tem Proc Coeff 0.6: precisa de 17x Tri-Tip (ou 100% Crit + Shatterspleen) para 100% Bleed por bala.",
                    "Power Mode reduz sua velocidade de movimento — Paul's Goat Hoof e Hopoo Feather sao obrigatorios!",
                    "Com Power Mode (+100 Armor) + 12 Base Armor = 112 Armor (~53% DR nativa!). Repulsion Armor Plate fica absurdo junto.",
                    "Se usar Double Saw (Power-Saw): Focus Crystal + Bleed derrete qualquer chefe melee."
                },
                RunAndBazaarTips = new List<string>
                {
                    "Priorize mobilidade (Hoof/Mocha/Feather) nos Stages 1-2 por causa da lentidao do Power Mode.",
                    "Com Retool, voce pode carregar 2 Equipamentos — otimo com Fuel Cells."
                }
            });

            // 5. ENGINEER
            _survivors.Add(new SurvivorInfo
            {
                Id = "engineer",
                Name = "Engineer",
                Dlc = DlcExpansion.Base,
                Archetype = "Invocador / Torres (Herda TODOS os Itens)",
                BaseHp = 130, HpPerLevel = 39, BaseDamage = 14, DamagePerLevel = 2.8, BaseArmor = 0, BaseMoveSpeed = 7.0,
                PrimaryProcCoefficient = 1.0,
                IsProcHeavy = true, UsesStationaryTurrets = true,
                Summary = "Suas torres (TR12 Gauss fixas ou TR58 Carbonizer moveis) herdam TODOS os seus itens! Com torres fixas, Bustling Fungus vira cura infinita em area para voce e suas torres.",
                Skills = new List<SkillInfo>
                {
                    new SkillInfo("M1", "Bouncing Grenades", "1.0", "Ate 8 granadas carregaveis. Proc 1.0, mas foco principal sao as torres."),
                    new SkillInfo("M2", "Pressure / Spider Mines", "1.0", "Spider Mines correm atras dos inimigos e causam 600% dano (ativam Bands!)."),
                    new SkillInfo("Shift", "Bubble Shield / Thermal Harpoons", "- / 1.0", "Thermal Harpoons (4 misseis teleguiados de 500% dano) ativam Bands e limpam voadores!"),
                    new SkillInfo("R", "TR12 Gauss / TR58 Carbonizer Turret", "1.0 / 0.6", "TR12 fixa: Proc 1.0 + Bungus infinito. TR58 movel: anda/corre com voce + Wungus/Focus Crystal.")
                },
                CoreItemIds = new List<string> { "bungus", "lysatecell", "atg", "tritip", "glasses", "syringe", "sparedroneparts", "nkuhana", "dios" },
                GreatItemIds = new List<string> { "shatterspleen", "polylute", "plasmashrimp", "aegis", "genesisloop", "shatteringjustice", "scorpion", "boxofdynamite", "empathycores" },
                AvoidItemIds = new List<string> { "wungus", "purity", "shapedglass" },
                BreakpointTips = new List<string>
                {
                    "1x Lysate Cell = +1 TORRE ativa simultanea (3 torres em vez de 2 = +50% DPS total!). Prioridade absoluta!",
                    "Torres fixas + Bustling Fungus + N'kuhana's Opinion + Aegis = fortaleza imortal.",
                    "CUIDADO com Weeping Fungus (Wungus): se usar torres FIXAS, Wungus corrompe seu Bungus e tira a cura delas!",
                    "Dio's Best Friend revive cada torre individualmente quando colocadas de novo!"
                },
                RunAndBazaarTips = new List<string>
                {
                    "Spare Drone Parts tambem buffa suas torres (ganham metralhadora + misseis!).",
                    "Genesis Loop faz suas torres explodirem em 6000% dano antes de morrer.",
                    "Engineer tem zero skill de mobilidade — priorize Hoof, Energy Drink e Hopoo Feather para sobreviver."
                }
            });

            // 6. ARTIFICER
            _survivors.Add(new SurvivorInfo
            {
                Id = "artificer",
                Name = "Artificer",
                Dlc = DlcExpansion.Base,
                Archetype = "Maga / Burst Elemental & Controle Aereo",
                BaseHp = 110, HpPerLevel = 33, BaseDamage = 12, DamagePerLevel = 2.4, BaseArmor = 0, BaseMoveSpeed = 7.0,
                PrimaryProcCoefficient = 1.0,
                IsBurstHeavy = true,
                Summary = "Explosao elemental massiva e voo quase permanente com Ion Surge. Escala absurdamente com Ignition Tank (Burn), Runald/Kjaro's Band, Crowbar, Backup Mag e itens de cooldown.",
                Skills = new List<SkillInfo>
                {
                    new SkillInfo("Passiva", "ENV Suit", "-", "Segure Espaco no ar para planar (hover). Com Ion Surge voce joga quase o tempo todo fora do alcance melee."),
                    new SkillInfo("M1", "Flame Bolt / Plasma Bolt", "1.0", "Flame Bolt aplica Burn (combo nuclear com Ignition Tank!). Plasma Bolt da dano em area."),
                    new SkillInfo("M2", "Charged Nano-Bomb / Cast Nano-Spear", "1.0", "Nano-Bomb (ate 2000% dano) ativa Bands facil; Nano-Spear congela e executa abaixo de 30% HP!"),
                    new SkillInfo("Shift", "Snapfreeze", "1.0", "Parede de gelo que congela e executa inimigos (inclusive Elites!) abaixo de 30% HP."),
                    new SkillInfo("R", "Flamethrower / Ion Surge", "1.0 / 1.0", "Ion Surge lanca voce alto no ceu com 800% dano eletrico — mobilidade absurda e seguranca total.")
                },
                CoreItemIds = new List<string> { "ignitiontank", "runaldsband", "kjarosband", "crowbar", "backupmag", "gasoline", "delicatewatch", "alienhead", "runiclens" },
                GreatItemIds = new List<string> { "hoof", "energydrink", "waxquail", "atg", "wisp", "voidsent", "headset", "eclipselite", "hikersboots" },
                AvoidItemIds = new List<string> { "tritip", "singularityband", "focuscrystal", "stoneflux" },
                BreakpointTips = new List<string>
                {
                    "1x Ignition Tank quadruplica (+300%) o dano de Burn do Flame Bolt, Flamethrower e Gasoline!",
                    "Attack Speed NAO reduz o cooldown das cargas do M1 — priorize Backup Mag, Alien Head e Bandolier em vez de empilhar Syringe.",
                    "Snapfreeze e Nano-Spear executam qualquer inimigo congelado abaixo de 30% HP (excelente contra Elites).",
                    "Purity (-2s CD) funciona muito bem na Artificer se voce focar em spam de Nano-Bomb + Snapfreeze."
                },
                RunAndBazaarTips = new List<string>
                {
                    "NUNCA pegue Singularity Band na Artificer — voce perde o dano explosivo de Runald/Kjaro no Nano-Bomb/Ion Surge.",
                    "H3AD-5T v2 + Ion Surge permite slams de 10.000% dano a vontade!"
                }
            });

            // 7. MERCENARY
            _survivors.Add(new SurvivorInfo
            {
                Id = "mercenary",
                Name = "Mercenary",
                Dlc = DlcExpansion.Base,
                Archetype = "Melee / Invulnerabilidade (i-frames) & Mobilidade",
                BaseHp = 110, HpPerLevel = 33, BaseDamage = 12, DamagePerLevel = 2.4, BaseArmor = 20, BaseMoveSpeed = 7.0,
                PrimaryProcCoefficient = 1.0,
                IsMelee = true, IsBurstHeavy = true, IsAttackSpeedHeavy = true,
                Summary = "Assassino melee com 20 de Armadura base, pulo duplo nativo e mecanica de Expose (cada 3o golpe aplica Expose -> acertar reduz todos os cooldowns em 1s +350% dano!).",
                Skills = new List<SkillInfo>
                {
                    new SkillInfo("Passiva", "Cybernetic Enhancements", "-", "+1 pulo duplo nativo. 3o golpe do M1 aplica Expose (-1s CD em tudo + 350% dano bonus ao estourar!)."),
                    new SkillInfo("M1", "Laser Sword", "1.0", "Combo de 3 golpes. Dica pro: voce pode usar Shift/M2 durante o 3o golpe para estourar Expose na hora (Expose Transfer)."),
                    new SkillInfo("M2", "Whirlwind / Rising Thunder", "1.0", "Skills rapidas de alto DPS e mobilidade vertical. Excelente com Backup Mag."),
                    new SkillInfo("Shift", "Blinding Assault / Focused Assault", "1.0", "Blinding da ate 3 dashes com Stun; Focused aplica Expose instantaneo (otimo para burst + Bands!)."),
                    new SkillInfo("R", "Eviscerate / Slicing Winds", "1.0", "Eviscerate da i-frames completos (escala hits com Attack Speed!). Slicing Winds aplica Expose a distancia.")
                },
                CoreItemIds = new List<string> { "focuscrystal", "runaldsband", "kjarosband", "afterburner", "alienhead", "lysatecell", "syringe", "glasses", "purity" },
                GreatItemIds = new List<string> { "backupmag", "crowbar", "delicatewatch", "saferspaces", "opal", "wungus", "rosebuckler", "faradayspurs" },
                AvoidItemIds = new List<string> { "bungus", "stoneflux", "singularityband" },
                BreakpointTips = new List<string>
                {
                    "1x Purity + Expose deixa Eviscerate/Blinding Assault quase sem cooldown (invulnerabilidade constante!).",
                    "Focus Crystal (+20% dano <13m) esta ativo em 100% dos ataques melee — prioridade #1 branca!",
                    "Hardlight Afterburner (+2 cargas Shift) e Lysate Cell (+1 R) multiplicam seus i-frames.",
                    "20 Armadura base ja garante 16.7% de reducao de dano nativa."
                },
                RunAndBazaarTips = new List<string>
                {
                    "Com Focused Assault (700% dano), Runald's e Kjaro's Band ativam toda hora.",
                    "Se pegar Purity no Bazaar, pare de investir em itens de proc aleatorio e foque em Focus Crystal, Bands, Watch e CDR."
                }
            });

            // 8. REX
            _survivors.Add(new SurvivorInfo
            {
                Id = "rex",
                Name = "REX",
                Dlc = DlcExpansion.Base,
                Archetype = "Drain Tank / Auto-Dano & Cura Massiva",
                BaseHp = 130, HpPerLevel = 39, BaseDamage = 12, DamagePerLevel = 2.4, BaseArmor = 20, BaseMoveSpeed = 7.0,
                PrimaryProcCoefficient = 0.5,
                IsProcHeavy = true, IsAttackSpeedHeavy = true,
                Summary = "Hibrido planta-robo que gasta o proprio HP para causar dano massivo e se cura de volta com habilidades de drenagem e debuff Weaken (-30 Armadura nos inimigos!).",
                Skills = new List<SkillInfo>
                {
                    new SkillInfo("Passiva", "Natural Toxins", "-", "3a seringa do M1 aplica Weaken (-30 Armadura, -40% dano e -40% move speed no inimigo) — conta para Death Mark!"),
                    new SkillInfo("M1", "DIRECTIVE: Inject", "0.5", "3 tiros; o 3o aplica Weaken e cura voce por 60% do dano causado."),
                    new SkillInfo("M2", "Seed Barrage / DIRECTIVE: Drill", "1.0 / 0.5", "Seed Barrage custa 15% HP por 450% dano (ativa Bands e Razorwire!). Drill nao custa HP (otimo em Eclipse 8)."),
                    new SkillInfo("Shift", "Bramble Volley / Disperse", "0.5 / -", "Empurra inimigos e cura (versao planta) ou aplica Weaken em area."),
                    new SkillInfo("R", "Tangling Growth / Harvest", "1.0", "Tangling Growth agrupa inimigos (Root = debuff!) e cura continuamente com base nos alvos presos.")
                },
                CoreItemIds = new List<string> { "deathmark", "razorwire", "planula", "rejuvrack", "nkuhana", "backupmag", "syringe", "glasses", "scythe" },
                GreatItemIds = new List<string> { "hoof", "feather", "atg", "runaldsband", "kjarosband", "aegis", "medkit", "stainedscimitar", "noxiousthorn" },
                AvoidItemIds = new List<string> { "transcendence", "delicatewatch", "shapedglass", "powerelixir" },
                BreakpointTips = new List<string>
                {
                    "REX ja tem 2 debuffs nativos (Weaken + Root do R)! Apenas +2 fontes (ex: Bleed + Burn ou Chronobauble) ativam Death Mark (+50% dano)!",
                    "Auto-dano das skills ativa Razorwire e Planula — combo absurdo para limpar o mapa inteiro!",
                    "NUNCA pegue Transcendence no REX: desativa toda a sua cura e suas skills de planta viram suicidio.",
                    "Cuidado com Delicate Watch: se voce spamma Seed Barrage, pode quebrar o proprio relogio abaixo de 25% HP!"
                },
                RunAndBazaarTips = new List<string>
                {
                    "Em Eclipse 8 (dano permanente), considere usar habilidades DIRECTIVE (sem auto-dano).",
                    "Rejuvenation Rack e N'kuhana's Opinion transformam Tangling Growth em cura + dano explosivo."
                }
            });

            // 9. LOADER
            _survivors.Add(new SurvivorInfo
            {
                Id = "loader",
                Name = "Loader",
                Dlc = DlcExpansion.Base,
                Archetype = "One-Shot Burst / Velocidade = Dano",
                BaseHp = 160, HpPerLevel = 48, BaseDamage = 12, DamagePerLevel = 2.4, BaseArmor = 20, BaseMoveSpeed = 7.0,
                PrimaryProcCoefficient = 1.0,
                IsMelee = true, IsBurstHeavy = true,
                Summary = "O maior dano de burst do jogo. Imune a dano de queda, gera Barreira a cada soco melee e o dano do Charged Gauntlet escala diretamente com sua velocidade de movimento!",
                Skills = new List<SkillInfo>
                {
                    new SkillInfo("Passiva", "Scrap Barrier", "-", "Imunidade total a dano de queda! Todo ataque melee gera Barreira temporaria."),
                    new SkillInfo("M1", "Knuckleboom", "1.0", "Socos pesados que geram Barreira constante para tankar qualquer coisa."),
                    new SkillInfo("M2", "Grapple Fist / Spiked Fist", "- / 1.0", "Gancho de mobilidade absurda; Spiked Fist causa dano, stun e puxa inimigos leves."),
                    new SkillInfo("Shift", "Charged Gauntlet / Thunder Gauntlet", "1.0", "Soco carregado de ate 2700% dano escalando com velocidade! Ativa Bands, Crowbar e Runic Lens!"),
                    new SkillInfo("R", "M551 Pylon / Thunderslam", "0.5 / 1.0", "Pylon limpa voadores e serve de ponto de gancho. Thunderslam da 2000% dano em area.")
                },
                CoreItemIds = new List<string> { "runaldsband", "kjarosband", "crowbar", "focuscrystal", "delicatewatch", "afterburner", "hoof", "waxquail", "runiclens" },
                GreatItemIds = new List<string> { "backupmag", "alienhead", "bandolier", "voidsent", "headset", "laserscope", "glasses", "faradayspurs", "eclipselite" },
                AvoidItemIds = new List<string> { "singularityband", "tritip", "stoneflux", "bungus" },
                BreakpointTips = new List<string>
                {
                    "Runald's Band + Kjaro's Band + Crowbar + Focus Crystal multiplicam o soco do Shift para ONE-SHOT em chefes!",
                    "NUNCA pegue Singularity Band na Loader: ela destroi o dano de Runald/Kjaro e dobra o cooldown para 20s.",
                    "Velocidade = Dano no Shift! Paul's Goat Hoof, Energy Drink e Wax Quail aumentam tanto mobilidade quanto dano.",
                    "Hardlight Afterburner (+2 cargas Shift) e Backup Mag (+1 gancho) deixam voce voar o mapa inteiro."
                },
                RunAndBazaarTips = new List<string>
                {
                    "Cuidado com Shuriken na Loader: se o Shuriken sair antes do Shift, ele pode gastar o cooldown dos seus Bands!",
                    "Purity funciona bem se quiser spam de Shift/Gancho sem depender de procs."
                }
            });

            // 10. ACRID
            _survivors.Add(new SurvivorInfo
            {
                Id = "acrid",
                Name = "Acrid",
                Dlc = DlcExpansion.Base,
                Archetype = "DoT Percentual (% HP) / Kiting & Debuffs",
                BaseHp = 160, HpPerLevel = 48, BaseDamage = 15, DamagePerLevel = 3.0, BaseArmor = 20, BaseMoveSpeed = 7.0,
                PrimaryProcCoefficient = 1.0,
                IsMelee = true,
                Summary = "Unico sobrevivente com dano baseado em % da Vida Maxima dos inimigos (Poison tira 1% HP max/s por 10s, nunca cai no late game!). Precisa apenas de mobilidade, defesa e finalizadores.",
                Skills = new List<SkillInfo>
                {
                    new SkillInfo("Passiva", "Poison / Blight", "-", "Poison causa minimo de 1% HP max/s (nao mata, deixa com 1 HP -> Gasoline/Wisp/Tri-Tip finalizam!)."),
                    new SkillInfo("M1", "Vicious Wounds", "1.0", "3o golpe cura 10% HP max! Forte no early game; no late game jogue kiting a distancia."),
                    new SkillInfo("M2", "Neurotoxin / Ravenous Bite", "1.0", "Neurotoxin (2s CD) aplica Poison a distancia infinita. Bite cura e executa."),
                    new SkillInfo("Shift", "Caustic Leap / Frenzied Leap", "1.0", "Salto massivo de mobilidade + poça de acido/Poison. Frenzied reduz CD por inimigo atingido."),
                    new SkillInfo("R", "Epidemic", "1.0", "Espalha Poison em ate 20 inimigos simultaneos! Limpa mapas inteiros combinado com Gasoline/Death Mark.")
                },
                CoreItemIds = new List<string> { "gasoline", "wisp", "hoof", "feather", "lysatecell", "backupmag", "deathmark", "noxiousthorn", "purity" },
                GreatItemIds = new List<string> { "energydrink", "wungus", "opal", "saferspaces", "guillotine", "alienhead", "lightflux", "corpselily", "focuscrystal" },
                AvoidItemIds = new List<string> { "syringe", "crowbar", "stoneflux" },
                BreakpointTips = new List<string>
                {
                    "Poison NAO mata sozinho (para em 1 HP): 1x Gasoline, Will-o'-the-Wisp, Tri-Tip ou Epidemic finalizam tudo em cadeia!",
                    "Poison ignora sua Attack Speed e escala com a VIDA DO CHEFE — priorize Mobilidade, Defesa, CDR (Purity/Alien Head/Lysate Cell) e AoE!",
                    "Light Flux Pauldron (-50% CD) e Purity (-2s CD) sao excelentes no Acrid (voce spamma Epidemic e Leap sem parar).",
                    "Visions of Heresy no Bazaar e otimo no Acrid late-game para finalizar inimigos a distancia sem ir melee."
                },
                RunAndBazaarTips = new List<string>
                {
                    "Death Mark (+50% dano) amplifica o Poison em +50%! Noxious Thorn + Gasoline + Chronobauble + Poison = 4 debuffs facil.",
                    "Acrid pode matar Mithrix/chefes quase sem itens de dano se tiver velocidade + Hopoo Feather + Poison."
                }
            });

            // 11. CAPTAIN
            _survivors.Add(new SurvivorInfo
            {
                Id = "captain",
                Name = "Captain",
                Dlc = DlcExpansion.Base,
                Archetype = "Escopeta Multi-Proc / Suporte & Controle",
                BaseHp = 110, HpPerLevel = 33, BaseDamage = 12, DamagePerLevel = 2.4, BaseArmor = 0, BaseMoveSpeed = 7.0,
                PrimaryProcCoefficient = 0.75,
                IsProcHeavy = true, IsAttackSpeedHeavy = true,
                Summary = "Defensive Microbots apagam projeteis inimigos no ar (e sao herdados pelos seus Drones!). Sua escopeta dispara 8 pellets com Proc Coeff 0.75 cada — gerando procs absurdos por disparo!",
                Skills = new List<SkillInfo>
                {
                    new SkillInfo("Passiva", "Defensive Microbots", "-", "Item vermelho exclusivo que destroi projeteis inimigos! Todos os seus Drones tambem ganham Microbots!"),
                    new SkillInfo("M1", "Vulcan Shotgun", "0.75x8", "8 pellets x 0.75 proc = 6.0 de proc potencial por tiro! Segurar concentra o cone (sniper)."),
                    new SkillInfo("M2", "Power Tazer", "1.0", "Choque que interrompe inimigos (cancela animacao de recarga da escopeta!)."),
                    new SkillInfo("Shift", "Orbital Probe / OGM-72 DIABLO Strike", "1.0", "DIABLO Strike causa 40.000% dano apos 20s (one-shot em chefes + Bands!). Nao funciona em Hidden Realms."),
                    new SkillInfo("R", "Orbital Supply Beacons", "-", "Hacking Beacon abre baus GRATIS (inclui Bau Lendario do Stage 4 e Chance Shrines!).")
                },
                CoreItemIds = new List<string> { "tritip", "syringe", "glasses", "atg", "polylute", "plasmashrimp", "hoof", "feather", "sparedroneparts" },
                GreatItemIds = new List<string> { "mocha", "predatory", "scythe", "shatterspleen", "runaldsband", "kjarosband", "clover", "scorpion", "waxquail" },
                AvoidItemIds = new List<string> { "purity", "stoneflux", "afterburner", "lysatecell" },
                BreakpointTips = new List<string>
                {
                    "Vulcan Shotgun dispara 8 pellets (Proc 0.75 cada): 14x Tri-Tip (ou 100% Crit + Shatterspleen) aplica 8 stacks de Bleed EM UM TIRO!",
                    "Captain tem ZERO mobilidade nativa: Paul's Goat Hoof, Energy Drink, Wax Quail e Hopoo Feather sao vitais!",
                    "Hardlight Afterburner e Lysate Cell NAO funcionam bem (Shift/R sao bloqueados em Hidden Realms / limitados a 2 usos) — Scrap!",
                    "Attack Speed reduz tanto o tempo de carga quanto o intervalo entre tiros da escopeta."
                },
                RunAndBazaarTips = new List<string>
                {
                    "Use Hacking Beacon no Bau Lendario do Stage 4 (Abyssal Depths / Sundered Grove) ou em shrines caros!",
                    "Compre Drones: cada Drone recebe Defensive Microbots gratuitos!"
                }
            });

            // 12. HERETIC
            _survivors.Add(new SurvivorInfo
            {
                Id = "heretic",
                Name = "Heretic",
                Dlc = DlcExpansion.Base,
                Archetype = "Lunar Secreto / Alta Vida & Degeneracao",
                BaseHp = 440, HpPerLevel = 132, BaseDamage = 18, DamagePerLevel = 3.6, BaseArmor = 0, BaseMoveSpeed = 8.0,
                PrimaryProcCoefficient = 0.1,
                IsBurstHeavy = true,
                Summary = "Transformacao secreta ao coletar os 4 itens de Heresia (Visions, Hooks, Strides, Essence). Stats base gigantes (440 HP, 3 pulos!), mas sua regeneracao e NEGATIVA (-6 HP/s).",
                Skills = new List<SkillInfo>
                {
                    new SkillInfo("Passiva", "Triple Jump & Negative Regen", "-", "3 pulos nativos e 440 HP base, mas perde vida continuamente — precisa de cura constante ou Transcendence!"),
                    new SkillInfo("M1", "Hungering Gaze (Visions)", "0.1 / 1.0", "12 agulhas teleguiadas que explodem apos breve atraso (explosao tem proc 1.0!)."),
                    new SkillInfo("M2", "Slicing Maelstrom (Hooks)", "0.2 / 1.0", "Orbe giratorio que enraiza (Root) e explode em dano massivo."),
                    new SkillInfo("Shift", "Shadowfade (Strides)", "-", "Fica intangivel, voa e cura 18.2% HP maximo!"),
                    new SkillInfo("R", "Ruin (Essence)", "1.0", "Ataques empilham Ruin; apertar R detona todos os stacks com dano exponencial (ativa Bands!).")
                },
                CoreItemIds = new List<string> { "transcendence", "wungus", "slug", "scythe", "glasses", "runaldsband", "kjarosband", "crowbar", "atg" },
                GreatItemIds = new List<string> { "syringe", "delicatewatch", "plasmashrimp", "polylute", "alienhead", "rejuvrack", "titanicknurl" },
                AvoidItemIds = new List<string> { "shapedglass", "stoneflux" },
                BreakpointTips = new List<string>
                {
                    "Regeneracao negativa de -6 HP/s: 2x Cautious Slug, Wungus ou Transcendence neutralizam completamente o dreno!",
                    "Transcendence anula o dreno de vida E converte seus 440+ HP base em um escudo colossal.",
                    "Detonar Ruin (R) com varios stacks ativa Runald/Kjaro's Band com facilidade."
                },
                RunAndBazaarTips = new List<string>
                {
                    "Strides of Heresy sozinho ja consegue manter sua vida cheia entre combates.",
                    "Attack Speed acelera os tiros e recarga de Visions of Heresy."
                }
            });

            // 13. RAILGUNNER (SOTV)
            _survivors.Add(new SurvivorInfo
            {
                Id = "railgunner",
                Name = "Railgunner",
                Dlc = DlcExpansion.SurvivorsOfTheVoid,
                Archetype = "Sniper / One-Shot & Conversao de Critico",
                BaseHp = 110, HpPerLevel = 33, BaseDamage = 12, DamagePerLevel = 2.4, BaseArmor = 0, BaseMoveSpeed = 7.0,
                PrimaryProcCoefficient = 1.0,
                IsBurstHeavy = true, ConvertsCritToCritDamage = true,
                Summary = "A maior sniper do jogo. Nao tem Crit aleatorio — acertar Pontos Fracos garante Crit, e TODA Chance de Critico (Glasses, Scythe, Predatory) vira DANO CRITICO bonus SEM LIMITE!",
                Skills = new List<SkillInfo>
                {
                    new SkillInfo("Passiva", "Magnetic Accelerator", "-", "Critico aleatorio vira 0%; TODA % de Crit vira +Dano Critico! Recarga ativa perfeita da +500% dano base!"),
                    new SkillInfo("M1", "XQR Smart Round System", "1.0", "Projeteis teleguiados rapidos sem mirar (otimo para Wisps e empurrar a si mesmo no ar)."),
                    new SkillInfo("M2", "M99 Sniper / HH44 Marksman", "1.0", "M99 da 1000% dano (+500% recarga ativa) -> 3000%+ no Weakpoint! Ativa Bands/Crowbar todo tiro."),
                    new SkillInfo("Shift", "Concussion Device / Polar Field", "-", "Mina de impulso (pulo gigante e fuga) ou campo de slow de 80%."),
                    new SkillInfo("R", "Supercharge / Cryocharge", "3.0 / 1.5", "Supercharge: 4000% dano com PROC COEFF 3.0 (o maior do jogo!) — multiplica AtG, Bleed e Bands!")
                },
                CoreItemIds = new List<string> { "crowbar", "runaldsband", "kjarosband", "glasses", "laserscope", "delicatewatch", "gasoline", "wisp", "runiclens" },
                GreatItemIds = new List<string> { "syringe", "hoof", "feather", "atg", "voidsent", "aprounds", "opal", "saferspaces", "backupmag" },
                AvoidItemIds = new List<string> { "lostseers", "singularityband", "tritip", "focuscrystal" },
                BreakpointTips = new List<string>
                {
                    "Lens-Maker's Glasses NAO tem cap de 10 na Railgunner: cada Glasses da +10% de Dano Critico eternamente!",
                    "NUNCA pegue Lost Seer's Lenses: voce perde todo o bonus de dano critico das Glasses!",
                    "NUNCA pegue Singularity Band: Runald's + Kjaro's + Supercharge (4000% dano, Proc 3.0) da one-shot em qualquer chefe!",
                    "Attack Speed acelera a barra de recarga ativa e reduz o travamento pos-Supercharge."
                },
                RunAndBazaarTips = new List<string>
                {
                    "Railgunner sofre contra enxames (Wisps/Beetles): priorize Gasoline e Will-o'-the-Wisp cedo!",
                    "1x Backup Mag permite dar 2 tiros rapidos no M2 antes de recarregar (ou 100% foco no M99)."
                }
            });

            // 14. VOID FIEND (SOTV)
            _survivors.Add(new SurvivorInfo
            {
                Id = "voidfiend",
                Name = "Void Fiend",
                Dlc = DlcExpansion.SurvivorsOfTheVoid,
                Archetype = "Hibrido / Gestao de Corrupcao & Laser",
                BaseHp = 110, HpPerLevel = 33, BaseDamage = 12, DamagePerLevel = 2.4, BaseArmor = 0, BaseMoveSpeed = 7.0,
                PrimaryProcCoefficient = 1.0,
                IsProcHeavy = true, IsAttackSpeedHeavy = true,
                Summary = "Alterna entre forma Base (sniper precisa + cura infinita no R) e forma Corrompida (laser de 2000% DPS + mega bombas + +100 Armadura!). Itens Void aumentam sua Corrupcao minima em +2% cada!",
                Skills = new List<SkillInfo>
                {
                    new SkillInfo("Passiva", "Void Corruption", "-", "Ao chegar em 100% transforma (+100 Armadura!). CUIDADO: cada item Void aumenta a Corrupcao minima em +2% (50 itens Void = Corrompido permanente)."),
                    new SkillInfo("M1", "Drown / Corrupted Drown", "1.0 / 0.625", "Base: raio hitscan preciso que da Slow. Corrompido: feixe continuo de 2000% dano/s!"),
                    new SkillInfo("M2", "Flood / Corrupted Flood", "1.0", "Base: orb carregavel (1100% dano, ativa Bands!). Corrompido: tiro instantaneo de 1100% dano!"),
                    new SkillInfo("Shift", "Trespass", "-", "Intangivel + limpa TODOS os debuffs (ate Burn/Collapse/Malachite!)."),
                    new SkillInfo("R", "Suppress / Corrupted Suppress", "-", "Base: gasta 25% corrupcao para curar 25% HP! Corrompido: gasta 25% HP para ganhar +25% corrupcao.")
                },
                CoreItemIds = new List<string> { "glasses", "syringe", "atg", "polylute", "plasmashrimp", "runaldsband", "kjarosband", "hoof", "shatterspleen" },
                GreatItemIds = new List<string> { "tritip", "mocha", "predatory", "delicatewatch", "clover", "saferspaces", "icbm", "scorpion" },
                AvoidItemIds = new List<string> { "wungus", "scythe", "bungus", "medkit" },
                BreakpointTips = new List<string>
                {
                    "CURA REDUZ CORRUPCAO! Evite empilhar cura continua (Wungus, Scythe, Bungus) se quiser permanecer Corrompido — use o proprio R para curar!",
                    "CRITS AUMENTAM CORRUPCAO (+2% por crit)! 100% Crit permite manter forma Corrompida por muito mais tempo.",
                    "Apenas 1x Safer Spaces ou 1x Polylute (+2% min corrupcao) ja ajuda; se pegar 13+ itens Void voce perde acesso ao R de cura abaixo de 25%!",
                    "Corrupted Drown (Proc 0.625, 8 ticks/s) derrete chefes com Tri-Tip, Plasma Shrimp e Symbiotic Scorpion."
                },
                RunAndBazaarTips = new List<string>
                {
                    "Trespass (Shift) limpa debuffs letais e atravessa ataques de chefes.",
                    "Se quiser build 100% forma Base (sniper + cura infinita), pegue poucos itens Void e foque em Bands + Crowbar + Attack Speed."
                }
            });

            // 15. SEEKER (SOTS)
            _survivors.Add(new SurvivorInfo
            {
                Id = "seeker",
                Name = "Seeker",
                Dlc = DlcExpansion.SeekersOfTheStorm,
                Archetype = "Lutadora Espiritual / Tranquility & Escalonamento",
                BaseHp = 115, HpPerLevel = 34, BaseDamage = 12, DamagePerLevel = 2.4, BaseArmor = 20, BaseMoveSpeed = 7.0,
                PrimaryProcCoefficient = 1.0,
                IsBurstHeavy = true, IsProcHeavy = true,
                Summary = "Artista marcial versatil com 20 de Armadura base, mobilidade aerea fluida (Sojourn) e stacks de Tranquility (ate 7 stacks) que aumentam TODOS os seus atributos (HP, Dano, Armor, Regen, Atk Speed) e liberam Saving Grace (revive proprio/aliados!).",
                Skills = new List<SkillInfo>
                {
                    new SkillInfo("Passiva", "Inner Strength (Tranquility)", "-", "Cada Meditate completo da +1 stack de Tranquility (ate 7): +1% todos os stats/stack + amplifica skills + Saving Grace no 7o!"),
                    new SkillInfo("M1", "Spirit Punch", "1.0", "Combo de 3 golpes de media distancia; o 3o explode em area com bom proc."),
                    new SkillInfo("M2", "Unseen Hand / Soul Spiral", "1.0 / 0.5", "Soul Spiral cria orbes orbitais (geram Barreira e dano continuo melee — sinergia absurda com Focus Crystal e procs!)."),
                    new SkillInfo("Shift", "Sojourn", "1.0", "Voa invulneravel acumulando dano explosivo (custa HP apos alguns segundos — combina com Repulsion Armor Plate!)."),
                    new SkillInfo("R", "Meditate / Palm Blast", "1.0", "Meditate cura em area, explode inimigos, gera Tranquility e no 7o stack da Revive gratis (Saving Grace)!")
                },
                CoreItemIds = new List<string> { "rap", "focuscrystal", "runaldsband", "kjarosband", "glasses", "syringe", "atg", "hoof", "delicatewatch" },
                GreatItemIds = new List<string> { "backupmag", "alienhead", "opal", "wungus", "rosebuckler", "gasoline", "growthnectar", "eclipselite" },
                AvoidItemIds = new List<string> { "stoneflux", "shapedglass" },
                BreakpointTips = new List<string>
                {
                    "1-2x Repulsion Armor Plate reduz drasticamente o auto-dano do Sojourn (Shift), permitindo voar muito mais longe e carregar explosoes gigantes!",
                    "Empilhe 7 stacks de Tranquility no inicio de cada fase com Meditate: alem de buffs globais, voce ganha 1 revive gratis!",
                    "Com Soul Spiral (M2): Backup Mag + Focus Crystal + Bleed/Polylute transforma voce num liquidificador ambulante.",
                    "Sojourn carregado ativa Runald's e Kjaro's Band com facilidade."
                },
                RunAndBazaarTips = new List<string>
                {
                    "Growth Nectar e excelente na Seeker porque Tranquility + buffs de itens ativam facilmente os 5 buffs simultaneos.",
                    "Se usar Sojourn para dano alto, Planula + Repulsion Armor Plate deixa voce praticamente imortal voando."
                }
            });

            // 16. FALSE SON (SOTS)
            _survivors.Add(new SurvivorInfo
            {
                Id = "falseson",
                Name = "False Son",
                Dlc = DlcExpansion.SeekersOfTheStorm,
                Archetype = "Juggernaut / Escala com Vida Maxima (Growth)",
                BaseHp = 180, HpPerLevel = 54, BaseDamage = 12, DamagePerLevel = 2.4, BaseArmor = 20, BaseMoveSpeed = 7.0,
                PrimaryProcCoefficient = 1.0,
                IsMelee = true, IsBurstHeavy = true, ScalesWithMaxHealth = true,
                Summary = "Colosso melee cuja passiva (Lunar Tampering / Growth) converte VIDA MAXIMA em cargas extras de Lunar Spikes, mais Armadura, mais Attack Speed, mais Move Speed e mais Regen! Itens de HP como Bison Steak e Infusion sao S-TIER nele!",
                Skills = new List<SkillInfo>
                {
                    new SkillInfo("Passiva", "Lunar Tampering (Growth)", "-", "Ganha cargas extras de M2 conforme HP Maximo bonus! Spikes cheios = +Armor e +Atk Speed; Spikes gastos = +Move Speed e +Regen!"),
                    new SkillInfo("M1", "Club of the Forsaken", "1.0", "Golpes pesados melee; segurar carrega Slam massivo de alto dano (ativa Bands!)."),
                    new SkillInfo("M2", "Lunar Spikes / Lunar Stakes", "1.0", "Aplica Lunar Ruin (aumenta TODO dano recebido pelo alvo em +10% por stack!)."),
                    new SkillInfo("Shift", "Step of the Brothers", "1.0", "Dash rapido com explosao e gera Barreira/mobilidade."),
                    new SkillInfo("R", "Laser of the Father / Laser Burst", "0.35 / 1.0", "Feixe laser continuo devastador que recarrega seus Lunar Spikes automaticamente!")
                },
                CoreItemIds = new List<string> { "steak", "infusion", "titanicknurl", "stoneflux", "focuscrystal", "runaldsband", "kjarosband", "hoof", "luminousshot" },
                GreatItemIds = new List<string> { "prayerbeads", "bensraincoat", "glasses", "syringe", "atg", "rejuvrack", "waxquail", "feather", "earthboundvessel" },
                AvoidItemIds = new List<string> { "shapedglass", "singularityband" },
                BreakpointTips = new List<string>
                {
                    "UNICO sobrevivente onde Bison Steak, Infusion, Titanic Knurl e Prayer Beads sao S-TIER (aumentam Growth -> mais Spikes + stats)!",
                    "Stone Flux Pauldron (+100% HP!) gera cargas absurdas de Growth — pegue APENAS se ja tiver boa mobilidade (Hoof/Wax Quail/Feather)!",
                    "NUNCA pegue Shaped Glass no False Son: cortar seu HP pela metade destroi seu escalamento de Growth.",
                    "Luminous Shot tem sinergia insana alternando Lunar Spikes (M2) e golpes carregados do Club (M1)."
                },
                RunAndBazaarTips = new List<string>
                {
                    "NAO de Scrap em Bison Steak ou Infusion no False Son! Eles sao seu principal motor de escalamento.",
                    "Laser of the Father tem muitos ticks rapidos: Tri-Tip Dagger, Polylute e Symbiotic Scorpion derretem chefes durante o laser."
                }
            });

            // 17. CHEF (SOTS)
            _survivors.Add(new SurvivorInfo
            {
                Id = "chef",
                Name = "CHEF",
                Dlc = DlcExpansion.SeekersOfTheStorm,
                Archetype = "Brawler Elemental / Combos de Fogo & Gelo",
                BaseHp = 110, HpPerLevel = 33, BaseDamage = 12, DamagePerLevel = 2.4, BaseArmor = 0, BaseMoveSpeed = 7.0,
                PrimaryProcCoefficient = 1.0,
                IsProcHeavy = true, IsBurstHeavy = true,
                Summary = "Cozinheiro mecanico focado em combos de elementos: cubra inimigos com Oleo (Glaze) e acenda com Sear para dano massivo de Burn, ou amplifique qualquer skill com 'Yes, CHEF!'.",
                Skills = new List<SkillInfo>
                {
                    new SkillInfo("Passiva", "Chef's Kiss", "-", "Inimigos derrotados sob efeitos culinarios dropam petiscos que curam voce!"),
                    new SkillInfo("M1", "Dice", "1.0", "Lanca cutelos que vao e voltam (puxar de volta da dano dobrado + alto proc)."),
                    new SkillInfo("M2", "Sear / Ice Box", "1.0", "Sear joga chamas (combo explosivo com Oleo + Ignition Tank!). Ice Box congela e executa."),
                    new SkillInfo("Shift", "Roll", "1.0", "Rola em alta velocidade derrubando inimigos. Mobilidade solida."),
                    new SkillInfo("R", "Glaze / Yes, CHEF!", "1.0", "Glaze cobre inimigos em Oleo (Slow = debuff!). Yes, CHEF! turbina sua proxima habilidade.")
                },
                CoreItemIds = new List<string> { "ignitiontank", "gasoline", "glasses", "syringe", "atg", "focuscrystal", "deathmark", "runaldsband", "kjarosband" },
                GreatItemIds = new List<string> { "hoof", "backupmag", "polylute", "tritip", "wisp", "delicatewatch", "alienhead", "noxiousthorn" },
                AvoidItemIds = new List<string> { "stoneflux", "bungus" },
                BreakpointTips = new List<string>
                {
                    "Ignition Tank multiplica em 4x (+300%) o combo de Oleo + Sear! Melhor item verde do CHEF.",
                    "Glaze (Oleo) + Sear (Burn) ja fornecem 2 debuffs — com Bleed + Chronobauble voce ativa Death Mark (+50% dano) facil!",
                    "Attack Speed faz os cutelos (Dice) irem e voltarem muito mais rapido.",
                    "Focus Crystal funciona muito bem ja que Sear e Roll operam em curta distancia."
                },
                RunAndBazaarTips = new List<string>
                {
                    "Priorize Ignition Tank + Gasoline em Printers/Multishops verdes e brancos.",
                    "Backup Mag e Lysate Cell aumentam muito o ritmo de combos com Yes, CHEF!."
                }
            });

            // 18. OPERATOR (ALLOYED COLLECTIVE)
            _survivors.Add(new SurvivorInfo
            {
                Id = "operator",
                Name = "Operator",
                Dlc = DlcExpansion.AlloyedCollective,
                Archetype = "Comandante Tatico / Drones & On-Hit Proc",
                BaseHp = 110, HpPerLevel = 33, BaseDamage = 12, DamagePerLevel = 2.4, BaseArmor = 0, BaseMoveSpeed = 7.0,
                PrimaryProcCoefficient = 1.0,
                IsProcHeavy = true, IsAttackSpeedHeavy = true, ScalesWithDrones = true,
                Summary = "Sobrevivente agil de Alloyed Collective focado em comandar drones taticos e rajadas de alta cadencia com Proc Coeff 1.0. Comeca com 2 drones auto-reparaveis e ganha cargas extras de comando conforme o total de drones!",
                Skills = new List<SkillInfo>
                {
                    new SkillInfo("Passiva", "Drone Command Network", "-", "Comeca com 2 drones especializados que se auto-reparam! Total de Drones aumenta suas cargas de comando."),
                    new SkillInfo("M1", "Tactical Burst / Gunner Command", "1.0", "Rajadas rapidas (6 disparos com Proc Coeff 1.0 cada!) — escala como Commando em builds on-hit!"),
                    new SkillInfo("M2", "Crosshairs / CMD-Swarm", "1.0", "Ordena foco de fogo e golpe especial dos drones selecionados. Ganha cargas por numero de drones."),
                    new SkillInfo("Shift", "Tactical Reposition", "-", "Mobilidade tatica agil para manter linha de visao e coordenar drones."),
                    new SkillInfo("R", "Orbital / Drone Overdrive", "1.0", "Amplifica o poder de fogo combinado da sua frota de drones e ataques.")
                },
                CoreItemIds = new List<string> { "sparedroneparts", "empathycores", "boxofdynamite", "orphanedcore", "tritip", "glasses", "syringe", "atg", "polylute" },
                GreatItemIds = new List<string> { "plasmashrimp", "shatterspleen", "clover", "icbm", "hoof", "luminousshot", "faultyconductor", "sanguinechalice" },
                AvoidItemIds = new List<string> { "purity", "stoneflux", "lightflux", "bungus" },
                BreakpointTips = new List<string>
                {
                    "COMPRE TODOS OS DRONES NO MAPA! Cada drone aumenta diretamente suas cargas de comando e escala Empathy Cores!",
                    "Spare Drone Parts, Empathy Cores, Box of Dynamite e Orphaned Core sao S-TIER absolutos no Operator.",
                    "Seus tiros tem Proc Coeff 1.0: 10x Tri-Tip = 100% Bleed; AtG, Plasma Shrimp, Polylute e Clover derretem chefes.",
                    "Nao pegue Purity: destrói o potencial de proc das suas rajadas."
                },
                RunAndBazaarTips = new List<string>
                {
                    "Aproveite Drone Combiners e Drone Shops (Alloyed Collective) sempre que aparecerem na fase!",
                    "Registre a quantidade de Drones no topo do companion para acompanhar o escalamento da sua build."
                }
            });

            // 19. DRIFTER (ALLOYED COLLECTIVE)
            _survivors.Add(new SurvivorInfo
            {
                Id = "drifter",
                Name = "Drifter",
                Dlc = DlcExpansion.AlloyedCollective,
                Archetype = "Brawler Melee / Economia de Junk & Scrap",
                BaseHp = 150, HpPerLevel = 45, BaseDamage = 13, DamagePerLevel = 2.6, BaseArmor = 20, BaseMoveSpeed = 7.0,
                PrimaryProcCoefficient = 1.0,
                IsMelee = true, IsProcHeavy = true, ScrapGrantsPassiveBuffs = true,
                Summary = "Brawler-suporte de Alloyed Collective que gera Junk atacando e GANHA BUFFS PASSIVOS PERMANENTES POR CADA SCRAP NO INVENTARIO! (Branco: +6% Move, Verde: +1 HP/s, Amarelo: +15% CDR, Vermelho: +30% Atk Speed!).",
                Skills = new List<SkillInfo>
                {
                    new SkillInfo("Passiva", "Junk-Gauge & Scrap Hoarder", "-", "Gera Junk no M1. Scraps reais dao buffs: Branco +6% Move, Verde +1 HP/s, Amarelo +15% CDR, Vermelho +30% Atk Speed!"),
                    new SkillInfo("M1", "3-Hit Melee Combo", "1.0", "Combo de 3 golpes; o 3o atordoa e faz Drifter planar brevemente para atingir alvos aereos. Gera Junk."),
                    new SkillInfo("M2", "Cleanup / Junk Cube", "1.0", "Cleanup: escopeta de sucata (2 Junk pula CD). Junk Cube: slam de 3 hits otimo para procs (4 Junk pula CD)."),
                    new SkillInfo("Shift", "Repossess", "1.0", "Salto + engole inimigos ou objetos pesados na mochila para arremessar ou usar como arma!"),
                    new SkillInfo("R", "Salvage / Scrap Utility", "1.0", "Manipula sucata/recursos em combate para gerar itens temporarios ou poder explosivo.")
                },
                CoreItemIds = new List<string> { "focuscrystal", "scrap_white", "scrap_red", "scrap_yellow", "regenscrap", "syringe", "glasses", "atg", "hoof" },
                GreatItemIds = new List<string> { "runaldsband", "kjarosband", "tritip", "polylute", "delicatewatch", "opal", "saferspaces", "wungus", "faradayspurs" },
                AvoidItemIds = new List<string> { "stoneflux", "bungus" },
                BreakpointTips = new List<string>
                {
                    "DICA EXCLUSIVA DRIFTER: Nao tenha medo de dar Scrap em itens medianos — White Scrap (+6% Move) e Red Scrap (+30% Atk Speed) buffam voce diretamente!",
                    "1x Red Scrap = equivalente a 2x Soldier's Syringe (+30% Attack Speed)!",
                    "Objetos pesados na mochila (Repossess) deixam voce lento: Hoof, Mocha e Energy Drink compensam a penalidade.",
                    "Focus Crystal (+20% dano <13m) amplifica todo o combo M1, Junk Cube e arremessos."
                },
                RunAndBazaarTips = new List<string>
                {
                    "Regenerating Scrap e ainda melhor na Drifter: voce usa no Bazaar e recupera na fase seguinte.",
                    "Lembre de registrar seus Scraps (Item Scrap, White/Green/Red/Yellow) no inventario do companion — nossos calculos ja somam o buff passivo da Drifter automaticamente!"
                }
            });

            // 20. ACOLYTE (HALLOWED CONCEPTS)
            _survivors.Add(new SurvivorInfo
            {
                Id = "acolyte",
                Name = "Acolyte",
                Dlc = DlcExpansion.HallowedConcepts,
                Archetype = "Assassina Melee-Soul / Reserva de Vida & Transformacao",
                BaseHp = 110, HpPerLevel = 33, BaseDamage = 12, DamagePerLevel = 2.4, BaseArmor = 10, BaseMoveSpeed = 7.5,
                PrimaryProcCoefficient = 1.0,
                IsMelee = true, IsProcHeavy = true, IsAttackSpeedHeavy = true, HealingIsRecoverable = true,
                Summary = "Sobrevivente de alto teto de habilidade de Hallowed Concepts. Sua passiva (N'Kuhana's Grace) converte cura em Vida Recuperavel que aumenta sua Velocidade de Ataque e se converte em HP real ao causar dano!",
                Skills = new List<SkillInfo>
                {
                    new SkillInfo("Passiva", "N'Kuhana's Grace", "-", "Cura vira Vida Recuperavel (so converte em HP real ao causar dano!) e acelera sua Velocidade de Ataque dinamicamente."),
                    new SkillInfo("M1", "Blade Slice / Javelin", "1.0", "Golpes ageis de glaive que mudam ao pular/correr (ou Javelin a distancia como alternativa)."),
                    new SkillInfo("M2", "Bola Throw / Soul Jar", "1.0", "Agrupa inimigos e cria Almas atacaveis que disparam efeitos on-hit e on-kill!"),
                    new SkillInfo("Shift", "Blade Sling", "1.0", "Dano ao longo do tempo + teleporte agressivo para entrar e sair de lutas."),
                    new SkillInfo("R", "Dark Summons / Anima Echo", "1.0", "Acumula Convictions (Litany) para virar Anima Harvester (forma boss) ou invocar Anima Echo (golpes melee acertam 2x!).")
                },
                CoreItemIds = new List<string> { "focuscrystal", "stainedscimitar", "sanguinechalice", "glasses", "tritip", "scythe", "atg", "polylute", "afterburner" },
                GreatItemIds = new List<string> { "syringe", "hoof", "gasoline", "wisp", "shatterspleen", "runaldsband", "kjarosband", "opal", "saferspaces" },
                AvoidItemIds = new List<string> { "transcendence", "delicatewatch", "stoneflux", "bungus" },
                BreakpointTips = new List<string>
                {
                    "NUNCA pegue Transcendence na Acolyte: quebra sua mecanica de N'Kuhana's Grace (Vida Recuperavel -> Attack Speed)!",
                    "Bola Throw cria almas que disparam efeitos ON-KILL: Gasoline, Will-o'-the-Wisp e Ceremonial Dagger ficam absurdos mesmo em chefes solo!",
                    "Stained Scimitar + Sanguine Chalice (Hallowed) tem sinergia perfeita com o ritmo agressivo de lifesteal/M2 da Acolyte.",
                    "Com Anima Echo (golpes melee acertam 2x), efeitos on-hit (Bleed, Polylute, Focus Crystal) dobram de rendimento."
                },
                RunAndBazaarTips = new List<string>
                {
                    "Fique agressiva para converter sua Vida Recuperavel em HP real — itens defensivos preventivos (Opal, Safer Spaces, Rap) sao melhores que Power Elixir/Watch.",
                    "Aproveite Hallowed Shrines para transformar Hexes em Stained Scimitar, Sanguine Chalice ou Ritual Helmet."
                }
            });

            // 21. ENFORCER (HALLOWED CONCEPTS)
            _survivors.Add(new SurvivorInfo
            {
                Id = "enforcer",
                Name = "Enforcer",
                Dlc = DlcExpansion.HallowedConcepts,
                Archetype = "Tank Vanguard / Escudo Frontal & Escopeta Perfurante",
                BaseHp = 160, HpPerLevel = 48, BaseDamage = 13, DamagePerLevel = 2.6, BaseArmor = 20, BaseMoveSpeed = 7.0,
                PrimaryProcCoefficient = 0.6,
                IsMelee = true, IsProcHeavy = true, IsBurstHeavy = true,
                Summary = "Tank de linha de frente de Hallowed Concepts. Ancora o chao com Steel Protection para bloquear 100% do dano frontal (e dar Parry em projeteis!), enquanto perfura hordas com a escopeta Trenchbroom ou granadas.",
                Skills = new List<SkillInfo>
                {
                    new SkillInfo("Passiva", "Big Man", "-", "Reduz knockback recebido e causa 400% de dano ao aterrissar em alta velocidade!"),
                    new SkillInfo("M1", "Trenchbroom / Shrapnel Grenade", "0.6x / 1.0", "Escopeta pesada que PERFURA inimigos na postura de escudo! Shrapnel Grenade causa 500% (ou 3x300% em postura) -> ativa Bands!"),
                    new SkillInfo("M2", "Steel Protection / Surge Protection", "1.0", "Bloqueia todo dano frontal, da Parry em projeteis no timing certo e atordoa inimigos proximos."),
                    new SkillInfo("Shift", "Shield Tackle / Ripcord", "1.0", "2 cargas de investida com escudo (pode combinar ambas para distancia extra). Excelente para reposicionar!"),
                    new SkillInfo("R", "Rally Point / Crash Point", "1.0", "Rally Point gera zona de Barreira para a equipe. Crash Point da impacto massivo escalando com velocidade (combo com H3AD-5T/Bands!).")
                },
                CoreItemIds = new List<string> { "focuscrystal", "syringe", "glasses", "tritip", "atg", "runaldsband", "kjarosband", "hoof", "afterburner" },
                GreatItemIds = new List<string> { "polylute", "shatterspleen", "headset", "waxquail", "rap", "opal", "eclipselite", "ritualhelmet", "earthboundvessel" },
                AvoidItemIds = new List<string> { "stoneflux", "bungus" },
                BreakpointTips = new List<string>
                {
                    "Na postura de escudo voce fica mais lento, mas Trenchbroom PERFURA: empilhe Attack Speed (Syringe/Predatory) + Bleed/Polylute para varrer corredores!",
                    "Com Shrapnel Grenade ou Crash Point: Runald's Band + Kjaro's Band + Crowbar + H3AD-5T v2 viram nuke instantaneo.",
                    "Paul's Goat Hoof, Energy Drink e Hardlight Afterburner (+2 cargas Shield Tackle) resolvem a mobilidade na postura defensiva.",
                    "Focus Crystal (+20% <13m) e S-TIER: Enforcer luta sempre de perto na linha de frente."
                },
                RunAndBazaarTips = new List<string>
                {
                    "20 Armadura base + Steel Protection + Repulsion Armor Plate deixa voce quase indestrutivel pela frente — so proteja suas costas contra wisps/flancos.",
                    "Com Crash Point + Wax Quail + Hopoo Feather voce ativa Big Man (400% impacto) toda hora."
                }
            });
        }
    }
}
