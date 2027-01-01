// Bosses.cs: таблица боёв. Одна строка = одна статуя в Зале.
// Статуи в Зале: Statue_1..26 — левая колонка снизу вверх, Statue_27..52 — правая колонка снизу вверх.
// С 0.9.29 расстановка снова как в 0.9.27 (как в Зале богов Gods of Pharloom), но боссы DLC стоят ниже: ряд за рядом снизу вверх
// идут боссы первых двух актов, потом DLC (ряды 13 и 14), третий акт, битвы (ряд 22), Captain Blueblood и Plasmidia, наверху Grand Mother Silk и Lost Lace.
// Заняты ряды 1..24 (статуи 1..24 и 27..50). Заметки ниже про ряды и номера статуй описывают прежнюю расстановку.
// Строки ниже идут в порядке списка боссов GoP; первое число — номер нашей статуи.
// Ряд 23: слева (23) свободно под «Coral Tower Battle», справа (49) «Forum Battle», как у GoP.
// Ряды 24–26 (статуи 24–26 и 50–52): боссы DLC Sea of Sorrow, в GoP их нет. Задумано так:
//   24 Plasmalax | 50 Dreadclaw;  25 Captain Blueblood | 51 Abersham the Insatiable;  26 Plasmidia | 52 свободно.
//   Английские названия боссов DLC взяты из гайда; в подсказке у статуи показывается название из самой игры
//   (ключ в последнем параметре), на языке игрока. Откуда известно, кто есть кто:
//     Abersham          ключ BAY_GULL_BOSS, игра показала «Абершам Ненасытный»
//     Dreadclaw         FSM босса шлёт событие DREADCLAW WAKE
//     Plasmidia         звуки босса называются plasmidia_scream_*
//     Captain Blueblood голос босса лежит в таблице Pirate_Captain_roar_finalintro
//     Plasmalax         оставшееся имя из пяти; в журнале игры этот босс записан как Blueblood Whale
//
// Несколько строк с одним номером статуи = варианты этой статуи (рычажок у статуи, StatueVariants.cs); первая — по умолчанию.
//   Статуя 10: Garmond & Zaza / Lost Garmond; статуя 43: Summoned Saviour (была Lost Garmond).
//   С 0.0.81 ещё четыре: статуя 2 Great Conchflies / Raging Conchfly; 3 Lace (Deep Docks) / Lace (Cradle);
//   5 Savage Beastfly (Chapel) / (Far Fields); 25 Captain Blueblood / Captain Blueblood (Bay). Статуи 12, 37, 38, 52 пустые.
//   С 0.0.82 пустых мест в Зале нет: статуи выше пустых сдвинуты вниз (левая колонка 13..25 -> 12..24, правая 39..51 -> 37..49,
//   Plasmidia с 26 на 50). Заняты 1..24 и 27..50; ряды 25 и 26 (статуи 25, 26, 51, 52) из сцены убраны. Номера в строках выше
//   этой заметки (в комментариях) — прежние.
//   Moss Mother x2 рычажком больше не выбирается: это бой статуи 1 на сложности Radiant (StatueVariants.cs, RadiantFight);
//   номер статуи у него прежний (1), чтобы после боя героиня возвращалась к этой статуе.
// Хп боссов: таблица «HP/Порядок боссов» (там и хп по фазам). Пороги фаз у боссов DLC — доли от хп в момент GetHP; где доли игры не совпадают с таблицей, их ставит PhaseAt (BossPatches.cs).
// B(номер статуи, название, комната, вход X, вход Y, объект босса, здоровье)
//   объект босса: имя объекта в комнате, по его здоровью мод видит победу.
//                 Два босса пишутся через «|». Пусто ("") = победа сама не ловится, выход из боя клавишей «[».
//   здоровье:     0 = как в обычной игре.
//   true в конце: босс третьего акта (комната грузится в «чёрном» состоянии мира).
//   title:        ключ названия босса в игре (лист Titles), если есть: по нему берётся название для подсказки.
using System.Collections.Generic;

namespace SymphonyLoader
{
    public partial class Plugin
    {
        static Fight B(int statue, string name, string scene, float x, float y, string boss, int hp, bool act3 = false, string title = null)
        {
            return new Fight
            {
                Statue = "Statue_" + statue, Name = name, Scene = scene,
                Entry = new UnityEngine.Vector2(x, y), Boss = boss, Hp = hp, Act3 = act3, Title = title
            };
        }

        // Подписи к названиям из игры там, где у двух боёв имя одно: хвост названия в таблице -> как написать по-русски.
        static readonly string[,] TitleNotes =
        {
            { "(Bay)", "(бухта)" }, { "(Deep Docks)", "(Глубокие доки)" }, { "(Cradle)", "(Колыбель)" },
            { "(Chapel)", "(капелла)" }, { "(Far Fields)", "(Дальние поля)" }, { "x2", "x2" },
        };

        // Битвы с волнами врагов: в игре у них нет названия, поэтому русское своё.
        static readonly Dictionary<string, string> OwnTitlesRu = new Dictionary<string, string>
        {
            { "Forum Battle", "Форум (битва)" }, { "Coral Tower Battle", "Коралловая башня (битва)" },
        };

        static readonly Fight[] Fights =
        {
            B( 1, "Moss Mother",                   "Tut_03",                  58.41f,  17.57f, "Mossbone Mother", 450, title: "MOSSBONE_MOTHER"),
            B(27, "Bell Beast",                    "Bone_05",                 86.48f,   3.57f, "Bone Beast", 650, title: "BELLBEAST"),
            B(28, "Fourth Chorus",                 "Bone_East_08",            76.89f,   8.08f, "SG_head", 1000, title: "SONG_GOLEM"),
            B( 2, "Great Conchflies",              "Coral_11",                52.60f,  14.57f, "Driller A|Driller B", 0, title: "DRILLERS"),
            B( 3, "Lace (Deep Docks)",             "Bone_East_12",            92.00f,   7.57f, "Lace Boss1", 900, title: "LACE"),
            B(29, "The Last Judge",                "Coral_Judge_Arena",       34.19f,  24.57f, "Last Judge", 1400, title: "LAST_JUDGE"),
            B(30, "Moorwing",                      "Greymoor_08",             27.30f,   4.57f, "Vampire Gnat", 1000, title: "VAMPIRE_GNAT"),
            B( 4, "Phantom",                       "Organ_01",                84.36f, 104.57f, "Phantom", 1000, title: "PHANTOM"),
            B( 5, "Savage Beastfly (Chapel)",      "Ant_19",                  54.80f,  34.57f, "Bone Flyer Giant", 1100, title: "GIANT_BONE_FLYER"),
            B(31, "Sister Splinter",               "Shellwood_18",            42.49f,   8.57f, "Splinter Queen", 1200, title: "SPLINTER_QUEEN"),
            B( 6, "Skull Tyrant",                  "Bone_15",                 83.75f,  14.57f, "Skull King", 800, title: "SKULL_KING"),
            B(32, "Widow",                         "Belltown_Shrine",         52.86f,   8.57f, "Spinner Boss", 1250, title: "SPINNER"),
            B( 7, "Broodmother",                   "Slab_16b",                56.95f,   5.57f, "Slab Fly Broodmother", 850, title: "BROODMOTHER"),
            B(33, "Cogwork Dancers",               "Cog_Dancers",             39.96f,   4.60f, "", 0, title: "COGWORK_DANCERS"),
            B( 8, "Disgraced Chef Lugoli",         "Dust_Chef",               36.67f,  35.59f, "Roachkeeper Chef (1)", 750, title: "CHEF"),
            B(34, "Father of the Flame",           "Belltown_08",             53.11f,  11.57f, "", 0, title: "WICKER_BUG"),
            B( 9, "First Sinner",                  "Slab_10b",                41.00f,   9.57f, "First Weaver", 1300, title: "FIRST_WEAVER"),
            B(35, "Forebrothers Signis & Gron",    "Dock_09",                 30.00f,   7.57f, "Dock Guard Slasher|Dock Guard Thrower", 0, title: "DOCK_GUARD_DUO"),
            B(10, "Garmond & Zaza",                "Library_09",              75.39f,  15.57f, "Garmond Fighter", 0, title: "GARMOND"),
            B(24, "Grand Mother Silk",             "Cradle_03",               39.70f, 133.57f, "", 0, title: "SILK"),
            B(11, "Groal the Great",               "Shadow_18",               56.52f,  11.44f, "Swamp Shaman", 800, title: "SWAMP_SHAMAN"),
            B( 3, "Lace (Cradle)",                 "Song_Tower_01",           49.27f, 100.01f, "Lace Boss2 New", 1100, title: "LACE"),
            B( 2, "Raging Conchfly",               "Coral_27",                12.00f,  33.57f, "Coral Conch Driller Giant Solo", 1100, title: "DRILLER_SOLO"),
            B( 5, "Savage Beastfly (Far Fields)",  "Bone_East_08",            76.89f,   8.08f, "Bone Flyer Giant", 1300, title: "GIANT_BONE_FLYER"),
            B(12, "Second Sentinel",               "Hang_17b",                36.40f,   4.57f, "Song Knight", 1300, title: "SONG_KNIGHT"),
            B(37, "Shakra",                        "Greymoor_08",             27.30f,   4.57f, "Mapper Spar NPC", 0, title: "MAPPER"),
            B(13, "The Unravelled",                "Ward_02",                 51.26f,   6.57f, "Conductor Boss", 1000, title: "WARD_BOSS"),
            B(38, "Trobbio",                       "Library_13",              69.50f,  14.57f, "Trobbio", 1200, title: "TROBBIO"),
            B(36, "Voltvyrm",                      "Coral_29",               172.76f,  24.57f, "Zap Core Enemy", 700, title: "ZAPNEST_BOSS"),
            B(41, "Bell Eater",                    "Bellway_Centipede_Arena",136.35f,   7.57f, "", 0, true, title: "BIG_CENTIPEDE"),
            B(21, "Clover Dancers",                "Clover_10",               88.55f,  37.57f, "", 0, true, title: "CLOVER_DANCERS"),
            B(16, "Crawfather",                    "Room_CrowCourt_02",       33.50f,  21.57f, "Crawfather", 1600, true, title: "CROWFATHER"),
            // первая арена башни в воспоминании Ханна (Battle Scene Chamber 1, зона y 252…272). Вход как у GoP (start_battle_entry2)
            B(22, "Coral Tower Battle",            "Memory_Coral_Tower",      54.62f, 256.60f, "", 0, true),
            B(42, "Crust King Khann",              "Memory_Coral_Tower",      54.93f, 550.70f, "Coral King", 1650, true, title: "CORAL_KING"),
            B(17, "Gurr the Outcast",              "Bone_East_18b",          172.70f,   6.33f, "Bone Hunter Trapper", 1200, true, title: "HUNTER_TRAPPER"),
            B(10, "Lost Garmond",                  "Coral_33",                30.00f,  61.57f, "Garmond Black Threaded Fighter", 900, true, title: "GARMOND_BT"),
            B(50, "Lost Lace",                     "Abyss_Cocoon",            29.16f,   5.65f, "Lost Lace Boss", 0, true, title: "LOST_LACE"),
            B(18, "Nyleth",                        "Shellwood_11b_Memory",    18.00f,  96.00f, "Flower Queen Boss", 1250, true, title: "FLOWER_QUEEN"),
            B(15, "Palestag",                      "Clover_19",               25.64f,  12.57f, "Cloverstag White Boss", 600, true, title: "WHITE_CLOVERSTAG"),
            B(19, "Pinstress",                     "Peak_07",                 34.65f,  88.57f, "Pinstress Boss", 1000, true, title: "PINSTRESS"),
            B(45, "Plasmified Zango",              "Crawl_10",                19.66f,   7.57f, "Blue Assistant", 0, true, title: "BLUE_ASSISTANT"),
            B(20, "Shrine Guardian Seth",          "Shellwood_22",           101.35f,   6.57f, "Seth", 0, true, title: "SETH"),
            B(46, "Skarrsinger Karmelita",         "Memory_Ant_Queen",       148.40f,  19.57f, "Hunter Queen Boss", 1600, true, title: "HUNTER_QUEEN"),
            B(47, "Tormented Trobbio",             "Library_13",              69.50f,  14.57f, "Tormented Trobbio", 1500, true, title: "TORMENTED_TROBBIO"),
            B(44, "Watcher at the Edge",           "Coral_39",               131.00f,   7.57f, "Coral Warrior Grey", 900, true, title: "GREY_CORAL_WARRIOR"),
            // ---- «битвы» из Зала GoP (волны врагов) ----
            B(48, "Forum Battle",                  "Hang_04",                 30.67f,   5.00f, "", 0),
            // ---- DLC Sea of Sorrow (своя логика запуска, записи рекордера) ----
            B(14, "Plasmalax",                     "Bay_Island_Basement",    309.50f,   5.58f, "Head", 950, false, "BAY_BLUE_WHALE"),
            B(23, "Captain Blueblood",             "Bay_Treasure_Island",    284.99f,  56.57f, "Bay Pirate Boss", 2000, false, "BAY_PIRATE_BOSS"),
            B(49, "Plasmidia",                     "Bay_Cave_10",             45.79f,  12.58f, "Blue Angel", 1750, false, "BAY_BLUE_ANGEL"),
            B(39, "Dreadclaw",                     "Bay_Cave_11",            160.00f,  52.68f, "Bay Pirate Hulk Kelp Variant", 1300, false, "BAY_PIRATE_KELP"),
            B(40, "Abersham the Insatiable",       "Bay_Island_Pillars",     101.00f, 175.56f, "Bay Gull Huge", 1000, false, "BAY_GULL_BOSS"),
            // первый бой с капитаном: нападение пиратов на город в бухте (Bay_01, арена Bay_01_boss).
            // две Моховые матери сразу (Weave_03), победа только когда мертвы обе (до 1.0.1 запасной срок смотрел лишь на A). В GoP второй вариант статуи Моховой матери; вход и правки оттуда
            B( 1, "Moss Mother x2",                "Weave_03",                13.41f,  20.57f, "Mossbone Mother A|Mossbone Mother B", 0, title: "MOSSBONE_MOTHER"),
            // босс режима Стальной души (желание «A Vassal Lost»), комната к западу от Бонгрейва. Сама комната сейв не
            // проверяет (кроме задания STEEL_SERVANT: если оно выполнено, призыва нет), мод сразу запускает призыв
            B(43, "Summoned Saviour",              "Bone_Steel_Servant",      36.00f,   6.00f, "Abyss Mass", 600, title: "ABYSS_MASS"),
            B(23, "Captain Blueblood (Bay)",       "Bay_01",                 119.47f,  10.57f, "Bay Pirate Boss", 1100, false, "BAY_PIRATE_BOSS"),
        };
    }
}
