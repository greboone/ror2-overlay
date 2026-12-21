using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using RoR2Companion.Data;

namespace RoR2Companion.LiveSync
{
    public static class RoR2InternalMapper
    {
        private static readonly Dictionary<string, string> BodyNameToSurvivorId = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private static readonly Dictionary<string, List<string>> SurvivorIdToBodyNames = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
        private static readonly Dictionary<string, string> InternalItemToId = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private static readonly Dictionary<string, List<string>> ItemIdToInternalNames = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
        private static readonly List<KeyValuePair<string, string>> NormalizedSurvivorPatterns = new List<KeyValuePair<string, string>>();
        private static readonly List<KeyValuePair<string, string>> NormalizedItemPatterns = new List<KeyValuePair<string, string>>();

        static RoR2InternalMapper()
        {
            InitSurvivorMaps();
            InitItemMaps();
        }

        private static void InitSurvivorMaps()
        {
            // Internal Unity Body prefab names + EN/PT-BR names + signature skill names (for Character Select & Tab hover!)
            MapBody("commando", "CommandoBody", "Commando", "Comandante", "Double Tap", "Phase Round", "Phase Blast", "Suppressive Fire");
            MapBody("huntress", "HuntressBody", "Huntress", "Cacadora", "Laser Glaive", "Phase Blink", "Arrow Rain", "Ballista");
            MapBody("bandit", "Bandit2Body", "BanditBody", "Bandit", "Bandido", "Serrated Dagger", "Smoke Bomb", "Lights Out", "Desperado");
            MapBody("mult", "ToolbotBody", "MUL-T", "MULT", "Toolbot", "Auto-Nailgun", "Rebar Puncher", "Blast Canister", "Power Mode");
            MapBody("engineer", "EngiBody", "Engineer", "Engenheiro", "Bouncing Grenades", "Spider Mines", "Thermal Harpoons", "Gauss Turret", "Carbonizer Turret");
            MapBody("artificer", "MageBody", "Artificer", "Artifice", "Flame Bolt", "Plasma Bolt", "Nano-Bomb", "Snapfreeze", "Ion Surge");
            MapBody("mercenary", "MercBody", "Mercenary", "Mercenario", "Laser Sword", "Whirlwind", "Blinding Assault", "Eviscerate", "Slicing Winds");
            MapBody("rex", "TreebotBody", "REX", "Treebot", "Seed Barrage", "Tangling Growth", "Bramble Volley");
            MapBody("loader", "LoaderBody", "Loader", "Carregadora", "Knuckleboom", "Grapple Fist", "Charged Gauntlet", "Thunder Gauntlet", "Thunderslam");
            MapBody("acrid", "CrocoBody", "Acrid", "Croco", "Vicious Wounds", "Neurotoxin", "Caustic Leap", "Epidemic");
            MapBody("captain", "CaptainBody", "Captain", "Capitao", "Vulcan Shotgun", "Power Tazer", "DIABLO Strike", "Defensive Microbots");
            MapBody("heretic", "HereticBody", "Heretic", "Herege", "Hungering Gaze", "Slicing Maelstrom", "Shadowfade");
            MapBody("railgunner", "RailgunnerBody", "Railgunner", "Atiradora", "M99 Sniper", "Supercharge", "Cryocharge", "Magnetic Accelerator");
            MapBody("voidfiend", "VoidSurvivorBody", "Void Fiend", "Demônio do Vazio", "Demonio do Vazio", "VoidSurvivor", "Corrupted Drown", "Corrupted Flood", "Trespass");
            MapBody("seeker", "SeekerBody", "Seeker", "Buscadora", "Spirit Punch", "Soul Spiral", "Sojourn", "Meditate", "Unseen Hand");
            MapBody("falseson", "FalseSonBody", "False Son", "Falso Filho", "Club of the Forsaken", "Lunar Spikes", "Step of the Brothers", "Laser of the Father");
            MapBody("chef", "ChefBody", "CHEF", "Yes, CHEF", "Oil Spill", "Ice Box");
            MapBody("operator", "OperatorBody", "DroneTechBody", "Operator", "Operador", "Crosshairs", "CMD-Swarm");
            MapBody("drifter", "DrifterBody", "Drifter", "Andarilha", "Andarilho", "Junk Cube", "Repossess");
            MapBody("acolyte", "AcolyteBody", "Acolyte", "Acolita", "Acolito", "Blade Slice", "Bola Throw", "Blade Sling", "Anima Echo", "Anima Harvester");
            MapBody("enforcer", "EnforcerBody", "Enforcer", "Executor", "Trenchbroom", "Steel Protection", "Shield Tackle", "Rally Point", "Crash Point");
        }

        private static void MapBody(string survivorId, params string[] names)
        {
            List<string> rev;
            if (!SurvivorIdToBodyNames.TryGetValue(survivorId, out rev))
            {
                rev = new List<string> { survivorId };
                SurvivorIdToBodyNames[survivorId] = rev;
            }
            for (int i = 0; i < names.Length; i++)
            {
                string n = names[i];
                if (!rev.Contains(n)) rev.Add(n);
                BodyNameToSurvivorId[n] = survivorId;
                BodyNameToSurvivorId[n + "(Clone)"] = survivorId;
                string norm = NormalizeForMatch(n);
                if (norm.Length >= 3)
                {
                    NormalizedSurvivorPatterns.Add(new KeyValuePair<string, string>(norm, survivorId));
                }
            }
        }

        private static void InitItemMaps()
        {
            // Common (Base + SotV + SotS + Alloyed)
            MapItem("glasses", "CritGlasses", "Lens-Maker's Glasses", "Oculos de Fabricante de Lentes");
            MapItem("tritip", "BleedOnHit", "Tri-Tip Dagger", "Adaga de Tres Pontas");
            MapItem("syringe", "Syringe", "Soldier's Syringe", "Seringa de Soldado");
            MapItem("hoof", "Hoof", "Paul's Goat Hoof", "Casco de Cabra do Paul");
            MapItem("energydrink", "SprintBonus", "Energy Drink", "Energetico");
            MapItem("mocha", "AttackSpeedAndMoveSpeed", "Mocha");
            MapItem("crowbar", "Crowbar", "Pe de Cabra");
            MapItem("aprounds", "BossDamageBonus", "Armor-Piercing Rounds", "Municao Perfurante");
            MapItem("focuscrystal", "NearbyDamageBonus", "Focus Crystal", "Cristal de Foco");
            MapItem("delicatewatch", "FragileDamageBonus", "Delicate Watch", "Relogio Delicado");
            MapItem("toughertimes", "Bear", "Tougher Times", "Tempos Mais Dificeis");
            MapItem("rap", "ArmorPlate", "Repulsion Armor Plate", "Placa de Armadura de Repulsao");
            MapItem("opal", "OutOfCombatArmor", "Oddly-shaped Opal", "Opala de Formato Estranho");
            MapItem("gasoline", "IgniteOnKill", "Gasoline", "Gasolina");
            MapItem("backupmag", "SecondarySkillMagazine", "Backup Magazine", "Carregador Reserva");
            MapItem("stickybomb", "StickyBomb", "Sticky Bomb", "Bomba Adesiva");
            MapItem("stungrenade", "StunChanceOnHit", "Stun Grenade", "Granada de Atordoamento");
            MapItem("bungus", "Mushroom", "Bustling Fungus", "Fungo Agitado");
            MapItem("slug", "HealWhileSafe", "Cautious Slug", "Lesma Cautelosa");
            MapItem("medkit", "Medkit", "Kit Medico");
            MapItem("topaz", "BarrierOnKill", "Topaz Brooch", "Broche de Topazio");
            MapItem("steak", "FlatHealth", "Bison Steak", "Bife de Bisao");
            MapItem("monstertooth", "Tooth", "Monster Tooth", "Dente de Monstro");
            MapItem("psg", "PersonalShield", "Personal Shield Generator", "Gerador de Escudo Pessoal");
            MapItem("fireworks", "Firework", "Bundle of Fireworks", "Pacote de Fogos de Artificio");
            MapItem("powerelixir", "HealingPotion", "Power Elixir", "Elixir de Poder");
            MapItem("pennies", "GoldOnHurt", "Roll of Pennies", "Rolo de Moedas");
            MapItem("warbanner", "WardOnLevel", "Warbanner", "Estandarte de Guerra");
            MapItem("bolsteringlantern", "AttackSpeedPerNearbyAllyOrEnemy", "BolsteringLantern", "Bolstering Lantern");
            MapItem("chronicexpansion", "IncreaseDamageOnMultiKill", "ChronicExpansion", "Chronic Expansion");
            MapItem("elusiveantlers", "SpeedBoostPickup", "ElusiveAntlers", "Elusive Antlers", "AntlerShield");
            MapItem("warpedecho", "DelayedDamage", "WarpedEcho", "Warped Echo");
            MapItem("eclipselite", "EclipseLite", "Eclipse Lite");
            MapItem("hikersboots", "HikersBoots", "Hiker's Boots");

            // Uncommon
            MapItem("atg", "Missile", "AtG Missile Mk. 1", "Missil AtG Mk. 1");
            MapItem("ukulele", "ChainLightning", "Ukulele");
            MapItem("wisp", "ExplodeOnDeath", "Will-o'-the-Wisp", "Fogo-Fatuo");
            MapItem("runaldsband", "IceRing", "Runald's Band", "Anel de Runald");
            MapItem("kjarosband", "FireRing", "Kjaro's Band", "Anel de Kjaro");
            MapItem("predatory", "AttackSpeedOnCrit", "Predatory Instincts", "Instintos Predatorios");
            MapItem("scythe", "HealOnCrit", "Harvester's Scythe", "Foice do Ceifador");
            MapItem("feather", "Feather", "Hopoo Feather", "Pena de Hopoo");
            MapItem("waxquail", "JumpBoost", "Wax Quail", "Codorna de Cera");
            MapItem("rosebuckler", "SprintArmor", "Rose Buckler", "Broquel de Rosa");
            MapItem("infusion", "Infusion", "Infusao");
            MapItem("leechingseed", "Seed", "Leeching Seed", "Semente Sanguessuga");
            MapItem("bandolier", "Bandolier", "Bandoleira");
            MapItem("fuelcell", "EquipmentMagazine", "Fuel Cell", "Celula de Combustivel");
            MapItem("chronobauble", "SlowOnHit", "Chronobauble", "Cronobugiganga");
            MapItem("deathmark", "DeathMark", "Death Mark", "Marca da Morte");
            MapItem("guillotine", "ExecuteLowHealthElite", "Old Guillotine", "Guilhotina Velha");
            MapItem("razorwire", "Thorns", "Razorwire", "Arame Farpado");
            MapItem("berserker", "WarCryOnMultiKill", "Berzerker's Pauldron", "Ombreira do Berserker");
            MapItem("warhorn", "EnergizedOnEquipmentUse", "War Horn", "Corneta de Guerra");
            MapItem("redwhip", "SprintOutOfCombat", "Red Whip", "Chicote Vermelho");
            MapItem("ghorstome", "BonusGoldPackOnKill", "Ghor's Tome", "Tomo de Ghor");
            MapItem("squidpolyp", "Squid", "Squid Polyp", "Polipo de Lula");
            MapItem("ignitiontank", "StrengthenBurn", "Ignition Tank", "Tanque de Ignicao");
            MapItem("shippingform", "FreeChest", "Shipping Request Form", "Formulario de Envio");
            MapItem("shuriken", "PrimarySkillShuriken", "Shuriken");
            MapItem("regenscrap", "RegeneratingScrap", "Regenerating Scrap", "Sucata Regeneradora");
            MapItem("harpoon", "MoveSpeedOnKill", "Hunter's Harpoon", "Arpao do Cacador");
            MapItem("breachingfin", "KnockBackHitEnemies", "BreachingFin", "Breaching Fin", "Knockback Fin");
            MapItem("chancedoll", "ExtraShrineItem", "ChanceDoll", "Chance Doll");
            MapItem("luminousshot", "IncreasePrimaryDamage", "LuminousShot", "Luminous Shot");
            MapItem("noxiousthorn", "TriggerEnemyDebuffs", "NoxiousThorn", "Noxious Thorn");
            MapItem("prayerbeads", "ExtraStatsOnLevelUp", "PrayerBeads", "Prayer Beads");
            MapItem("salestar", "LowerPricedChests", "SaleStar", "Sale Star");
            MapItem("unstabletransmitter", "TeleportOnLowHealth", "UnstableTransmitter", "Unstable Transmitter");
            MapItem("boxofdynamite", "BoxOfDynamite", "Box of Dynamite");
            MapItem("collectorscompulsion", "CollectorsCompulsion", "Collector's Compulsion");
            MapItem("faradayspurs", "FaradaySpurs", "Faraday Spurs");
            MapItem("kineticdampener", "KineticDampener", "Kinetic Dampener");

            // Legendary
            MapItem("clover", "Clover", "57 Leaf Clover", "Trevo de 57 Folhas");
            MapItem("behemoth", "Behemoth", "Brilliant Behemoth", "Behemoth Brilhante");
            MapItem("ceremonialdagger", "Dagger", "Ceremonial Dagger", "Adaga Cerimonial");
            MapItem("shatteringjustice", "ArmorReductionOnHit", "Shattering Justice", "Justica Destruidora");
            MapItem("scorpion", "PermanentDebuffOnHit", "Symbiotic Scorpion", "Escorpiao Simbiotico");
            MapItem("meathook", "BounceNearby", "Sentient Meat Hook", "Gancho de Carne Senciente");
            MapItem("soulbound", "Talisman", "Soulbound Catalyst", "Catalisador Ligado a Alma");
            MapItem("alienhead", "AlienHead", "Alien Head", "Cabeca Alienigena");
            MapItem("afterburner", "UtilitySkillMagazine", "Hardlight Afterburner", "Pos-Queimador de Luz Solida");
            MapItem("brainstalks", "KillEliteFrenzy", "Brainstalks", "Talos Cerebrais");
            MapItem("dios", "ExtraLife", "Dio's Best Friend", "Melhor Amigo de Dio");
            MapItem("headset", "FallBoots", "H3AD-5T v2");
            MapItem("teslacoil", "ShockNearby", "Unstable Tesla Coil", "Bobina de Tesla Instavel");
            MapItem("aegis", "BarrierOnOverHeal", "Aegis", "Egide");
            MapItem("nkuhana", "NovaOnHeal", "N'kuhana's Opinion", "Opiniao de N'kuhana");
            MapItem("rejuvrack", "IncreaseHealing", "Rejuvenation Rack", "Suporte de Rejuvenescimento");
            MapItem("laserscope", "CritDamage", "Laser Scope", "Mira Laser");
            MapItem("icbm", "MoreMissile", "Pocket I.C.B.M.");
            MapItem("sparedroneparts", "DroneWeapons", "Spare Drone Parts", "Pecas de Drone Sobressalentes");
            MapItem("bensraincoat", "ImmuneToDebuff", "Ben's Raincoat", "Capa de Chuva do Ben");
            MapItem("electricboomerang", "StunAndPierce", "ElectricBoomerang", "Electric Boomerang");
            MapItem("growthnectar", "BoostAllStats", "GrowthNectar", "Growth Nectar");
            MapItem("runiclens", "MeteorAttackOnHighDamage", "RunicLens", "Runic Lens");
            MapItem("sonorouswhispers", "ItemDropChanceOnKill", "SonorousWhispers", "Sonorous Whispers");
            MapItem("warbonds", "GoldOnStageStart", "BarrageOnBoss", "WarBonds", "War Bonds");
            MapItem("substandardduplicator", "SubstandardDuplicator", "Substandard Duplicator");
            MapItem("orphanedcore", "OrphanedCore", "Orphaned Core");
            MapItem("networkedsuffering", "NetworkedSuffering", "Networked Suffering");

            // Void
            MapItem("saferspaces", "BearVoid", "Safer Spaces", "Espacos Mais Seguros");
            MapItem("polylute", "ChainLightningVoid", "Polylute", "Polialaude");
            MapItem("plasmashrimp", "MissileVoid", "Plasma Shrimp", "Camarao de Plasma");
            MapItem("wungus", "MushroomVoid", "Weeping Fungus", "Fungo Chorao");
            MapItem("needletick", "BleedOnHitVoid", "Needletick");
            MapItem("lostseers", "CritGlassesVoid", "Lost Seer's Lenses", "Lentes do Vidente Perdido");
            MapItem("singularityband", "ElementalRingVoid", "Singularity Band", "Anel de Singularidade");
            MapItem("lysatecell", "EquipmentMagazineVoid", "Lysate Cell", "Celula de Lisado");
            MapItem("pluripotent", "ExtraLifeVoid", "Pluripotent Larva", "Larva Pluripotente");
            MapItem("voidsent", "ExplodeOnDeathVoid", "Voidsent Flame", "Chama do Vazio");
            MapItem("tentabauble", "SlowOnHitVoid", "Tentabauble");

            // Boss
            MapItem("shatterspleen", "BleedOnHitAndExplode", "Shatterspleen");
            MapItem("littledisciple", "SprintWisp", "Little Disciple", "Pequeno Discipulo");
            MapItem("chargedperf", "LightningStrikeOnHit", "Charged Perforator", "Perfurador Carregado");
            MapItem("moltenperf", "FireballsOnHit", "Molten Perforator", "Perfurador Derretido");
            MapItem("empathycores", "RoboBallBuddy", "Empathy Cores", "Nucleos de Empatia");
            MapItem("titanicknurl", "Knurl", "Titanic Knurl", "No Titanico");
            MapItem("genesisloop", "NovaOnLowHealth", "Genesis Loop", "Loop do Genesis");
            MapItem("planula", "ParentEgg", "Planula");
            MapItem("faultyconductor", "FaultyConductor", "Faulty Conductor");
            MapItem("functionalcoupler", "FunctionalCoupler", "Functional Coupler");
            MapItem("myceliumcap", "MyceliumCap", "Mycelium Cap");
            MapItem("peaceflower", "PeaceFlower", "Peace Flower");
            MapItem("whisperingfragment", "WhisperingFragment", "Whispering Fragment");

            // Lunar
            MapItem("shapedglass", "LunarDagger", "Shaped Glass", "Vidro Moldado");
            MapItem("transcendence", "ShieldOnly", "Transcendence", "Transcendencia");
            MapItem("gesture", "AutoCastEquipment", "Gesture of the Drowned", "Gesto dos Afogados");
            MapItem("purity", "LunarBadLuck", "Purity", "Pureza");
            MapItem("lightflux", "HalfAttackSpeedHalfCooldowns", "Light Flux Pauldron");
            MapItem("stoneflux", "HalfSpeedDoubleHealth", "Stone Flux Pauldron");
            MapItem("neutroniumweight", "NeutroniumWeight", "Neutronium Weight");

            // Scrap
            MapItem("scrap_white", "ScrapWhite", "Item Scrap, White", "Sucata de Item, Branca");
            MapItem("scrap_green", "ScrapGreen", "Item Scrap, Green", "Sucata de Item, Verde");
            MapItem("scrap_red", "ScrapRed", "Item Scrap, Red", "Sucata de Item, Vermelha");
            MapItem("scrap_yellow", "ScrapYellow", "Item Scrap, Yellow", "Sucata de Item, Amarela");

            // Equipments (Active / Usable Items - exact RoR2 EquipmentDef internal names + EN/PT-BR)
            MapItem("eq_execcard", "MultiShopCard", "Executive Card", "Cartao Executivo");
            MapItem("eq_recycler", "Recycle", "Recycler", "Reciclador");
            MapItem("eq_tricorn", "BossHunter", "BossHunterConsumed", "Trophy Hunter's Tricorn", "Tricornio do Cacador de Trofeus");
            MapItem("eq_missile", "CommandMissile", "Disposable Missile Launcher", "Lancador de Misseis Descartavel");
            MapItem("eq_capacitor", "Lightning", "Royal Capacitor", "Capacitor Real");
            MapItem("eq_fmp", "DeathProjectile", "Forgive Me Please", "Perdoe-me, Por Favor");
            MapItem("eq_tonic", "Tonic", "Spinel Tonic", "Tonico de Espinela");
            MapItem("eq_blastshower", "Cleanse", "Blast Shower", "Chuveiro de Explosao");
            MapItem("eq_gorag", "TeamWarCry", "Gorag's Opus", "Obra de Gorag");
            MapItem("eq_ocular", "CritOnUse", "Ocular HUD", "HUD Ocular");
            MapItem("eq_cube", "Blackhole", "Primordial Cube", "Cubo Primordial");
            MapItem("eq_elephant", "GainArmor", "Jade Elephant", "Elefante de Jade");
            MapItem("eq_preon", "BFG", "Preon Accumulator", "Acumulador Preon");
            MapItem("eq_goobo", "GummyClone", "Goobo Jr.");
            MapItem("eq_saw", "Saw", "Sawmerang", "Serramerangue");
            MapItem("eq_molotov", "Molotov", "Molotov (6-Pack)", "Molotov");
            MapItem("eq_fruit", "Fruit", "Foreign Fruit", "Fruta Estrangeira");
            MapItem("eq_woodsprite", "PassiveHealing", "Gnarled Woodsprite", "Espirito da Madeira");
            MapItem("eq_leech", "LifestealOnHit", "Super Massive Leech", "Sanguessuga Super Massiva");
            MapItem("eq_egg", "FireBallDash", "Volcanic Egg", "Ovo Vulcanico");
            MapItem("eq_chrysalis", "Jetpack", "Milky Chrysalis", "Crisalida Leitosa");
            MapItem("eq_vase", "Gateway", "Eccentric Vase", "Vaso Excentrico");
            MapItem("eq_caffeinator", "VendingMachine", "Remote Caffeinator", "Cafeinador Remoto");
            MapItem("eq_crowdfunder", "GoldGat", "The Crowdfunder", "O Financiador");
            MapItem("eq_backup", "DroneBackup", "The Back-up", "O Reforco");
            MapItem("eq_radar", "Scanner", "Radar Scanner", "Scanner de Radar");
            MapItem("eq_seedoflife", "HealAndRevive", "HealAndReviveConsumed", "SeedOfLife", "Seed of Life", "Semente da Vida");
            MapItem("eq_deusex", "DeusExMachina", "Parry", "Deus Ex Machina");
            MapItem("eq_meteor", "Meteor", "Glowing Meteorite", "Meteorito Brilhante");
            MapItem("eq_effigy", "CrippleWard", "Effigy of Grief", "Efigie do Luto");
            MapItem("eq_hellfire", "BurnNearby", "Helfire Tincture", "Tintura Infernal");

            // Hexes (Hallowed Concepts - 14 Curses: EN + PT-BR + common internal names)
            MapItem("hex_acceleration", "HexAcceleration", "HexOfAcceleration", "Hex of Acceleration", "Maldicao da Aceleracao", "Feitico da Aceleracao");
            MapItem("hex_blindness", "HexBlindness", "HexOfBlindness", "Hex of Blindness", "Maldicao da Cegueira", "Feitico da Cegueira");
            MapItem("hex_famine", "HexFamine", "HexOfFamine", "Hex of Famine", "Maldicao da Fome", "Feitico da Fome");
            MapItem("hex_greed", "HexGreed", "HexOfGreed", "Hex of Greed", "Maldicao da Ganancia", "Maldicao da Avareza", "Feitico da Ganancia");
            MapItem("hex_haunting", "HexHaunting", "HexOfHaunting", "Hex of Haunting", "Maldicao da Assombracao", "Feitico da Assombracao");
            MapItem("hex_leaping", "HexLeaping", "HexOfLeaping", "Hex of Leaping", "Maldicao do Salto", "Maldicao do Pulo", "Feitico do Salto");
            MapItem("hex_loss", "HexLoss", "HexOfLoss", "Hex of Loss", "Maldicao da Perda", "Feitico da Perda");
            MapItem("hex_mimicry", "HexMimicry", "HexOfMimicry", "Hex of Mimicry", "Maldicao da Mimetizacao", "Maldicao da Mimica", "Maldicao da Imitacao");
            MapItem("hex_misfortune", "HexMisfortune", "HexOfMisfortune", "Hex of Misfortune", "Maldicao do Infortunio", "Maldicao do Azar", "Feitico do Infortunio");
            MapItem("hex_ossification", "HexOssification", "HexOfOssification", "Hex of Ossification", "Maldicao da Ossificacao", "Feitico da Ossificacao");
            MapItem("hex_pain", "HexPain", "HexOfPain", "Hex of Pain", "Maldicao da Dor", "Feitico da Dor");
            MapItem("hex_patience", "HexPatience", "HexOfPatience", "Hex of Patience", "Maldicao da Paciencia", "Feitico da Paciencia");
            MapItem("hex_rain", "HexRain", "HexOfRain", "Hex of Rain", "Maldicao da Chuva", "Feitico da Chuva");
            MapItem("hex_strife", "HexStrife", "HexOfStrife", "Hex of Strife", "Maldicao do Conflito", "Maldicao da Contenda", "Maldicao da Discordia", "Feitico do Conflito");

            // N'Tormat Blue Pages (Hallowed Concepts - 7 Pages: EN + PT-BR + internal names)
            MapItem("page_clarity", "PageClarity", "ClarityPage", "Clarity", "Page of Clarity", "Clarity Page", "Clareza", "Pagina da Clareza", "Pagina de Clareza");
            MapItem("page_purify", "PagePurify", "PurifyPage", "Purify", "Page of Purify", "Purify Page", "Purification", "Purificar", "Purificacao", "Pagina da Purificacao", "Pagina de Purificar");
            MapItem("page_shadowcloak", "PageShadowCloak", "ShadowCloakPage", "PageCloak", "Shadow Cloak", "Page of Shadow Cloak", "Shadow Cloak Page", "Manto Sombrio", "Capa Sombria", "Capa das Sombras", "Manto das Sombras");
            MapItem("page_warpgate", "PageWarpGate", "WarpGatePage", "PageWarp", "Warp Gate", "Page of Warp Gate", "Warp Gate Page", "Portao de Dobra", "Portal de Dobra", "Portao Dimensional", "Portal Dimensional", "Portao de Salto");
            MapItem("page_darkalchemy", "PageDarkAlchemy", "DarkAlchemyPage", "PageAlchemy", "Dark Alchemy", "Page of Dark Alchemy", "Dark Alchemy Page", "Alquimia Sombria", "Alquimia Negra", "Pagina da Alquimia Sombria");
            MapItem("page_fanatic", "PageSummonFeralToddlers", "PageFanatic", "PageFanaticSummons", "FanaticSummons", "Fanatic Summons", "Fanatic", "Page of Fanatic Summons", "Invocacao Fanatica", "Invocacoes Fanaticas", "Invocar Fanaticos");
            MapItem("page_reincarnation", "PageReincarnation", "ReincarnationPage", "PageDieCooldown", "Reincarnation", "Page of Reincarnation", "Reincarnation Page", "Reencarnacao", "Pagina da Reencarnacao");

            // Auto-register every item from ItemsCatalog (covers all Hallowed Items, Hexes, etc.!)
            IList<ItemInfo> all = ItemsCatalog.All;
            for (int i = 0; i < all.Count; i++)
            {
                ItemInfo it = all[i];
                string compact = it.Name.Replace(" ", "").Replace("'", "").Replace("-", "").Replace(".", "").Replace(",", "");
                if (!InternalItemToId.ContainsKey(compact))
                    InternalItemToId[compact] = it.Id;
                if (!InternalItemToId.ContainsKey(it.Id))
                    InternalItemToId[it.Id] = it.Id;
                if (!InternalItemToId.ContainsKey(it.Name))
                    InternalItemToId[it.Name] = it.Id;

                string norm = NormalizeForMatch(it.Name);
                if (norm.Length >= 4)
                    NormalizedItemPatterns.Add(new KeyValuePair<string, string>(norm, it.Id));
            }
        }

        private static void MapItem(string itemId, params string[] names)
        {
            List<string> rev;
            if (!ItemIdToInternalNames.TryGetValue(itemId, out rev))
            {
                rev = new List<string> { itemId };
                ItemIdToInternalNames[itemId] = rev;
            }
            for (int i = 0; i < names.Length; i++)
            {
                string n = names[i];
                if (!rev.Contains(n)) rev.Add(n);
                if (!InternalItemToId.ContainsKey(n))
                    InternalItemToId[n] = itemId;
                string norm = NormalizeForMatch(n);
                if (norm.Length >= 4)
                    NormalizedItemPatterns.Add(new KeyValuePair<string, string>(norm, itemId));
            }
        }

        public static IList<string> GetCandidateAssetNamesForItem(ItemInfo item)
        {
            List<string> res = new List<string>();
            if (item == null) return res;
            res.Add(item.Id);
            List<string> mapped;
            if (ItemIdToInternalNames.TryGetValue(item.Id, out mapped))
            {
                for (int i = 0; i < mapped.Count; i++)
                    if (!res.Contains(mapped[i])) res.Add(mapped[i]);
            }
            string compact = item.Name.Replace(" ", "").Replace("'", "").Replace("-", "").Replace(".", "").Replace(",", "");
            if (!res.Contains(compact)) res.Add(compact);
            return res;
        }

        public static IList<string> GetCandidateAssetNamesForSurvivor(SurvivorInfo sv)
        {
            List<string> res = new List<string>();
            if (sv == null) return res;
            res.Add(sv.Id);
            List<string> mapped;
            if (SurvivorIdToBodyNames.TryGetValue(sv.Id, out mapped))
            {
                for (int i = 0; i < mapped.Count; i++)
                    if (!res.Contains(mapped[i])) res.Add(mapped[i]);
            }
            if (!res.Contains(sv.Name)) res.Add(sv.Name);
            return res;
        }

        public static string MapSurvivor(string bodyName, string displayName)
        {
            string id;
            if (!string.IsNullOrEmpty(bodyName))
            {
                string cleaned = bodyName.Replace("(Clone)", "").Trim();
                if (BodyNameToSurvivorId.TryGetValue(cleaned, out id))
                    return id;
                string noBody = cleaned.EndsWith("Body", StringComparison.OrdinalIgnoreCase)
                    ? cleaned.Substring(0, cleaned.Length - 4)
                    : cleaned;
                if (BodyNameToSurvivorId.TryGetValue(noBody, out id))
                    return id;
            }

            if (!string.IsNullOrEmpty(displayName))
            {
                if (BodyNameToSurvivorId.TryGetValue(displayName.Trim(), out id))
                    return id;
                string ocrMatch = MatchSurvivorFromOcrText(displayName);
                if (ocrMatch != null) return ocrMatch;
            }

            if (!string.IsNullOrEmpty(bodyName))
            {
                string ocrMatch = MatchSurvivorFromOcrText(bodyName);
                if (ocrMatch != null) return ocrMatch;
            }

            return null;
        }

        public static string MapItem(string internalName, string displayName)
        {
            return MapItem(internalName, displayName, null, null);
        }

        public static string MapItem(string internalName, string displayName, string englishName, string nameToken)
        {
            string id;

            // 1. Official English name (most reliable across all languages & DLC internal names!)
            if (!string.IsNullOrEmpty(englishName))
            {
                string en = englishName.Trim();
                if (InternalItemToId.TryGetValue(en, out id)) return id;
                string enCompact = en.Replace(" ", "").Replace("'", "").Replace("-", "").Replace(".", "").Replace(",", "");
                if (InternalItemToId.TryGetValue(enCompact, out id)) return id;
                string enMatch = MatchItemFromOcrText(en);
                if (enMatch != null) return enMatch;
            }

            // 2. Internal Unity asset name
            if (!string.IsNullOrEmpty(internalName))
            {
                string c = internalName.Trim();
                if (InternalItemToId.TryGetValue(c, out id))
                    return id;
                string stripped = c.Replace("_", "").Replace(" ", "");
                if (InternalItemToId.TryGetValue(stripped, out id))
                    return id;
            }

            // 3. Localized display name (PT-BR / EN)
            if (!string.IsNullOrEmpty(displayName))
            {
                string d = displayName.Trim();
                if (InternalItemToId.TryGetValue(d, out id))
                    return id;
                string ocrMatch = MatchItemFromOcrText(d);
                if (ocrMatch != null) return ocrMatch;
            }

            // 4. Smart keyword-stem fallback for Hallowed Concepts Hexes & N'Tormat Pages (handles custom tokens/PT-BR variants!)
            string combined = NormalizeForMatch((englishName ?? "") + " " + (nameToken ?? "") + " " + (internalName ?? "") + " " + (displayName ?? ""));
            if (!string.IsNullOrEmpty(combined))
            {
                string hexOrPage = MatchHexOrPageByStems(combined);
                if (hexOrPage != null) return hexOrPage;
            }

            return null;
        }

        private static string MatchHexOrPageByStems(string norm)
        {
            bool looksHex = norm.Contains("hex") || norm.Contains("maldic") || norm.Contains("feitico") || norm.Contains("curse");
            if (looksHex)
            {
                if (norm.Contains("accel") || norm.Contains("aceler")) return "hex_acceleration";
                if (norm.Contains("blind") || norm.Contains("cegu")) return "hex_blindness";
                if (norm.Contains("famin") || norm.Contains("fome")) return "hex_famine";
                if (norm.Contains("greed") || norm.Contains("gananc") || norm.Contains("avarez")) return "hex_greed";
                if (norm.Contains("haunt") || norm.Contains("assombr") || norm.Contains("poltergeist")) return "hex_haunting";
                if (norm.Contains("leap") || norm.Contains("salt") || norm.Contains("pulo")) return "hex_leaping";
                if (norm.Contains("loss") || norm.Contains("perd")) return "hex_loss";
                if (norm.Contains("mimic") || norm.Contains("mimet") || norm.Contains("imit")) return "hex_mimicry";
                if (norm.Contains("misfort") || norm.Contains("infort") || norm.Contains("azar")) return "hex_misfortune";
                if (norm.Contains("ossif")) return "hex_ossification";
                if (norm.Contains("pain") || ContainsWholeWord(norm, "dor")) return "hex_pain";
                if (norm.Contains("patien") || norm.Contains("pacien")) return "hex_patience";
                if (norm.Contains("rain") || norm.Contains("chuv")) return "hex_rain";
                if (norm.Contains("strif") || norm.Contains("conflit") || norm.Contains("contend") || norm.Contains("discord")) return "hex_strife";
            }

            bool looksPage = norm.Contains("page") || norm.Contains("pagin") || norm.Contains("tormat");
            if (looksPage || norm.Contains("alchem") || norm.Contains("alquim") || norm.Contains("warpgate") || norm.Contains("warp gate") || norm.Contains("shadowcloak") || norm.Contains("shadow cloak") || norm.Contains("reincarn") || norm.Contains("reencarn"))
            {
                if (norm.Contains("clarit") || norm.Contains("clarez")) return "page_clarity";
                if (norm.Contains("purif")) return "page_purify";
                if (norm.Contains("cloak") || norm.Contains("manto") || norm.Contains("capa") || norm.Contains("shadow") || norm.Contains("sombr")) return "page_shadowcloak";
                if (norm.Contains("warp") || norm.Contains("gate") || norm.Contains("dobr") || norm.Contains("portal") || norm.Contains("portao")) return "page_warpgate";
                if (norm.Contains("alchem") || norm.Contains("alquim")) return "page_darkalchemy";
                if (norm.Contains("fanat") || norm.Contains("summon") || norm.Contains("lynx") || norm.Contains("lince") || norm.Contains("invoc") || norm.Contains("toddler")) return "page_fanatic";
                if (norm.Contains("reincarn") || norm.Contains("reencarn") || norm.Contains("diecooldown")) return "page_reincarnation";
            }

            return null;
        }

        public static string MatchSurvivorFromOcrText(string rawText)
        {
            string norm = NormalizeForMatch(rawText);
            if (norm.Length < 3) return null;

            string bestId = null;
            int bestLen = 0;
            for (int i = 0; i < NormalizedSurvivorPatterns.Count; i++)
            {
                string pat = NormalizedSurvivorPatterns[i].Key;
                if (pat.Length < 3) continue;
                // Require word-boundary-like match so short names like "rex" don't false-trigger inside words
                if (ContainsWholeWord(norm, pat) && pat.Length > bestLen)
                {
                    bestLen = pat.Length;
                    bestId = NormalizedSurvivorPatterns[i].Value;
                }
            }
            return bestId;
        }

        public static string MatchItemFromOcrText(string rawText)
        {
            string norm = NormalizeForMatch(rawText);
            if (norm.Length < 4) return null;

            // 1. Exact/substring whole-phrase match (prefer longest pattern)
            string bestId = null;
            int bestLen = 0;
            for (int i = 0; i < NormalizedItemPatterns.Count; i++)
            {
                string pat = NormalizedItemPatterns[i].Key;
                if (pat.Length < 5) continue;
                if (ContainsWholeWord(norm, pat) && pat.Length > bestLen)
                {
                    bestLen = pat.Length;
                    bestId = NormalizedItemPatterns[i].Value;
                }
            }
            if (bestId != null) return bestId;

            // 2. Fuzzy Levenshtein against lines (handles minor OCR glitches like "Lens-Maker's Giasses")
            string[] lines = (rawText ?? "").Split(new char[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            double bestScore = 0.80; // require >= 80% similarity to avoid false positives
            for (int l = 0; l < lines.Length; l++)
            {
                string lineNorm = NormalizeForMatch(lines[l]);
                if (lineNorm.Length < 5 || lineNorm.Length > 45) continue;

                for (int i = 0; i < NormalizedItemPatterns.Count; i++)
                {
                    string pat = NormalizedItemPatterns[i].Key;
                    if (pat.Length < 5) continue;
                    if (Math.Abs(pat.Length - lineNorm.Length) > 4) continue;

                    double sim = Similarity(lineNorm, pat);
                    if (sim > bestScore)
                    {
                        bestScore = sim;
                        bestId = NormalizedItemPatterns[i].Value;
                    }
                }
            }

            return bestId;
        }

        public static LiveRunSnapshot ConvertBridgePayload(BridgeSnapshotPayload payload)
        {
            LiveRunSnapshot snap = new LiveRunSnapshot
            {
                Source = "BepInEx",
                FullInventoryReplace = true,
                InRun = payload.InRun,
                IsPaused = payload.IsPaused,
                SurvivorId = MapSurvivor(payload.BodyName, payload.SurvivorDisplayName),
                Level = payload.Level > 0 ? (int?)payload.Level : null,
                Stage = payload.Stage > 0 ? (int?)payload.Stage : null,
                Drones = payload.Drones >= 0 ? (int?)payload.Drones : null,
                ElapsedSeconds = payload.ElapsedSeconds >= 0 ? (int?)payload.ElapsedSeconds : null,
                LiveStats = payload.LiveStats,
                TimestampUtc = DateTime.UtcNow
            };

            if (payload.Items != null)
            {
                for (int i = 0; i < payload.Items.Count; i++)
                {
                    BridgeItemEntry entry = payload.Items[i];
                    if (entry == null || entry.Count <= 0) continue;
                    string mappedId = MapItem(entry.InternalName, entry.DisplayName, entry.EnglishName, entry.NameToken);
                    if (mappedId != null)
                    {
                        int existing;
                        snap.Inventory.TryGetValue(mappedId, out existing);
                        snap.Inventory[mappedId] = existing + entry.Count;
                    }
                }
            }

            if (payload.GroundItems != null)
            {
                for (int i = 0; i < payload.GroundItems.Count; i++)
                {
                    BridgeWorldItemEntry gw = payload.GroundItems[i];
                    if (gw == null) continue;
                    string mappedId = MapItem(gw.InternalName, gw.DisplayName, gw.EnglishName, gw.NameToken);
                    if (mappedId != null)
                    {
                        snap.NearbyGroundItems.Add(new WorldLootItem
                        {
                            ItemId = mappedId,
                            RawName = gw.DisplayName ?? gw.InternalName,
                            SourceKind = string.IsNullOrEmpty(gw.SourceKind) ? "Chao" : gw.SourceKind,
                            DistanceMeters = gw.DistanceMeters,
                            IsTargeted = gw.IsTargeted
                        });
                    }
                }
            }

            if (!payload.IsPaused && payload.ActiveSelection != null && payload.ActiveSelection.IsOpen)
            {
                ActiveSelectionState sel = new ActiveSelectionState
                {
                    IsOpen = true,
                    Title = string.IsNullOrEmpty(payload.ActiveSelection.Title) ? "Selecao de Itens" : payload.ActiveSelection.Title
                };
                if (payload.ActiveSelection.Options != null)
                {
                    HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    for (int i = 0; i < payload.ActiveSelection.Options.Count; i++)
                    {
                        BridgeItemEntry opt = payload.ActiveSelection.Options[i];
                        if (opt == null) continue;
                        string mappedId = MapItem(opt.InternalName, opt.DisplayName, opt.EnglishName, opt.NameToken);
                        if (mappedId != null)
                        {
                            if (seen.Add(mappedId))
                                sel.OptionItemIds.Add(mappedId);

                            sel.OptionSlots.Add(new SelectionOptionSlot
                            {
                                ItemId = mappedId,
                                XPct = opt.XPct,
                                YPct = opt.YPct,
                                WPct = opt.WPct,
                                HPct = opt.HPct
                            });
                        }
                    }
                }
                if (sel.OptionItemIds.Count > 0)
                {
                    snap.ActiveSelection = sel;
                }
            }

            snap.StatusMessage = payload.InRun
                ? string.Format("BepInEx ao vivo: {0} | Nv {1} | Stg {2} | {3} itens{4}",
                    payload.SurvivorDisplayName ?? payload.BodyName ?? "?",
                    payload.Level,
                    payload.Stage,
                    snap.Inventory.Count,
                    snap.ActiveSelection != null ? " | SELECAO ABERTA!" : (snap.NearbyGroundItems.Count > 0 ? string.Format(" | {0} no chao", snap.NearbyGroundItems.Count) : ""))
                : "BepInEx conectado (no menu / fora de run)";

            return snap;
        }

        public static string NormalizeForMatch(string input)
        {
            if (string.IsNullOrEmpty(input)) return "";
            string decomposed = input.Normalize(NormalizationForm.FormD);
            StringBuilder sb = new StringBuilder(decomposed.Length);
            bool lastSpace = true;
            for (int i = 0; i < decomposed.Length; i++)
            {
                char ch = decomposed[i];
                UnicodeCategory cat = CharUnicodeInfo.GetUnicodeCategory(ch);
                if (cat == UnicodeCategory.NonSpacingMark) continue;

                if (char.IsLetterOrDigit(ch))
                {
                    sb.Append(char.ToLowerInvariant(ch));
                    lastSpace = false;
                }
                else if (!lastSpace)
                {
                    sb.Append(' ');
                    lastSpace = true;
                }
            }
            return sb.ToString().Trim();
        }

        private static bool ContainsWholeWord(string text, string word)
        {
            int idx = text.IndexOf(word, StringComparison.Ordinal);
            while (idx >= 0)
            {
                bool leftOk = (idx == 0 || text[idx - 1] == ' ');
                int end = idx + word.Length;
                bool rightOk = (end == text.Length || text[end] == ' ');
                if (leftOk && rightOk) return true;
                idx = text.IndexOf(word, idx + 1, StringComparison.Ordinal);
            }
            return false;
        }

        private static double Similarity(string a, string b)
        {
            int dist = Levenshtein(a, b);
            int maxLen = Math.Max(a.Length, b.Length);
            if (maxLen == 0) return 1.0;
            return 1.0 - ((double)dist / maxLen);
        }

        private static int Levenshtein(string a, string b)
        {
            int n = a.Length;
            int m = b.Length;
            int[,] d = new int[n + 1, m + 1];
            for (int i = 0; i <= n; i++) d[i, 0] = i;
            for (int j = 0; j <= m; j++) d[0, j] = j;

            for (int i = 1; i <= n; i++)
            {
                for (int j = 1; j <= m; j++)
                {
                    int cost = (a[i - 1] == b[j - 1]) ? 0 : 1;
                    int del = d[i - 1, j] + 1;
                    int ins = d[i, j - 1] + 1;
                    int sub = d[i - 1, j - 1] + cost;
                    d[i, j] = Math.Min(Math.Min(del, ins), sub);
                }
            }
            return d[n, m];
        }
    }
}
