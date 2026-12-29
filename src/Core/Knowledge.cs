using System;
using System.Collections.Generic;
using System.Linq;

namespace VikingCoach.Core
{
    public enum Source { Unknown, Wild, Farm, Keep, Fish, Sea, Trade }

    /// <summary>
    /// Kiến thức viết tay, tức những gì KHÔNG có trong dữ liệu game: thứ tự vùng, vật liệu nào ở vùng nào, vùng nào cần kháng gì.
    /// Chỉ số món đồ, công thức, cấp bàn chế tạo không được chép vào đây, vì GameReader đọc thẳng từ game.
    /// Nguồn từng dòng và cách kiểm tra: docs/KNOWLEDGE.md.
    /// </summary>
    public static class Knowledge
    {
        /// <summary>Bản game làm gốc cho bảng này. Game khác số này thì mod báo, kèm lời nhắn nên cập nhật bảng. Cách làm: docs/KNOWLEDGE.md.</summary>
        public const string GameVersion = "1.0.21";

        public sealed class Stage { public string Biome = "", BossKey = "", Boss = "", Resist = ""; public string[] Potions = new string[0]; }

        /// <summary>Theo đúng thứ tự tiến trình. Biome là tên enum của game, BossKey là global key của thế giới.</summary>
        public static readonly Stage[] Stages =
        {
            new Stage { Biome = "Meadows", BossKey = "defeated_eikthyr", Boss = "Eikthyr" },
            new Stage { Biome = "BlackForest", BossKey = "defeated_gdking", Boss = "The Elder" },
            new Stage { Biome = "Swamp", BossKey = "defeated_bonemass", Boss = "Bonemass", Resist = "Poison", Potions = new[] { "poisonres" } },
            new Stage { Biome = "Mountain", BossKey = "defeated_dragon", Boss = "Moder", Resist = "Frost", Potions = new[] { "frostres" } },
            new Stage { Biome = "Plains", BossKey = "defeated_goblinking", Boss = "Yagluth" },
            new Stage { Biome = "Mistlands", BossKey = "defeated_queen", Boss = "The Queen" },
            new Stage { Biome = "AshLands", BossKey = "defeated_fader", Boss = "Fader", Resist = "Fire", Potions = new[] { "barleywine", "fireres" } },
            new Stage { Biome = "DeepNorth", Boss = "Kall Fimbulbringer", Resist = "Frost", Potions = new[] { "frostres" } },
        };

        /// <summary>Vật liệu đặc trưng của từng vùng, theo thứ tự của Stages. Vật liệu ở nhiều vùng ghi ở vùng sớm nhất.</summary>
        static readonly string[] Materials =
        {
            "wood stone flint deerhide leatherscraps resin feathers dandelion hardantler trophy_deer",
            "bronze copper tin trollhide bjornhide bjornpaw trophy_bjorn surtlingcore finewood roundlog bonefragments ancientseed blueberries trophy_skeleton trophy_greydwarfshaman trophy_troll amberpearl",
            "iron elderbark root chain guck ooze bloodclot witheredbone trophy_draugrelite trophy_leech trophy_blob",
            "silver wolfpelt wolffang wolfhairbundle wolfclaw freezegland crystal trophy_hatchling trophy_wolf trophy_cultist trophy_fenring trophy_sgolem",
            "blackmetal linenthread loxpelt needle tar UndeadBjornRibcage trophy_bjorn_undead trophy_lox trophy_goblinbrute trophy_growth",
            "eitr carapace scalehide mandible yggdrasilwood sap bilebag wisp trophy_gjall trophy_seeker",
            "flametal askhide askbladder charredbone blackwood morgensinew morgenheart gemstone_red gemstone_green gemstone_blue sulfurstone proustitepowder celestialfeather fiddleheadfern bonemawtooth trophy_morgen trophy_fallenvalkyrie",
            "gold frostwood moosehide moosesinew sealhide nornthread elakinghairbundle moleclaws barkabranch orbthunderblood orbfrostfire leatherstraps ice ooze_mork trophy_blob_morkhalla trophy_moose trophy_jotunwitch",
        };

        static readonly Dictionary<string, int> MaterialStage = Materials.SelectMany((line, i) => line.Split(' ').Select(m => new { m, i }))
            .ToDictionary(x => x.m, x => x.i, StringComparer.OrdinalIgnoreCase);

        /// <summary>-1 nếu không biết. Khuôn đúc của Deep North có hàng chục món nên nhận theo tiền tố.</summary>
        public static int StageOfMaterial(string token) => token.StartsWith("mold_", StringComparison.Ordinal) ? 7 : MaterialStage.TryGetValue(token, out var s) ? s : -1;

        // ---------- nguyên liệu nấu ăn ----------

        /// <summary>Mỗi dòng: nguồn, rồi "token:bậc". Tách khỏi Materials để việc lỡ nhặt một cây rau không đẩy tiến trình của nhóm lên.</summary>
        static readonly Dictionary<Source, string> Ingredients = new Dictionary<Source, string>
        {
            [Source.Farm] = "carrot:1 turnip:2 onion:3 barley:4 jotunpuffs:5 magecap:5 vineberry:6 kale:7 oat:7 oatseeds:7 poteitr:7",
            [Source.Wild] = "raspberries:0 mushroomcommon:0 dandelion:0 boar_meat:0 deer_meat:0 necktail:0 blueberries:1 mushroomyellow:1 thistle:1 bjorn_meat:1 greydwarfeye:1 entrails:2 bloodbag:2 ooze:2 bloodclot:2 wolf_meat:3 freezegland:3 "
                + "cloudberries:4 loxmeat:4 royaljelly:5 sap:5 hare_meat:5 bug_meat:5 fiddleheadfern:6 smokepuff:6 asksvin_meat:6 volture_meat:6 voltureegg:6 bonemawmeat:6 lingonberries:7 moose_meat:7 blubber:7 ice:7 glowworm:7 mushroomblue:1 pukeberries:1",
            [Source.Keep] = "honey:0 chicken_egg:4 chicken_meat:4",
            [Source.Fish] = "fish_raw:2 $animal_fish9:5",
            [Source.Sea] = "serpentmeat:2",
            // Bog Witch bán gia vị sau khi hạ boss tương ứng, nên bậc là vùng kế tiếp. Gia vị Deep North chỉ có sau boss cuối nên bậc 8, tức là ngoài tầm cho tới khi tự nhặt được.
            [Source.Trade] = "spiceforests:2 spiceoceans:2 spicemountains:4 spiceplains:5 spicemistlands:6 spiceashlands:7 spicedeepnorth:8",
        };

        static readonly Dictionary<string, KeyValuePair<Source, int>> IngredientStage = Ingredients.SelectMany(g => g.Value.Split(' ').Select(x => new { g.Key, p = x.Split(':') }))
            .ToDictionary(x => x.p[0], x => new KeyValuePair<Source, int>(x.Key, int.Parse(x.p[1])), StringComparer.OrdinalIgnoreCase);

        public static int StageOfIngredient(string token) => IngredientStage.TryGetValue(token, out var s) ? s.Value : StageOfMaterial(token);
        public static Source SourceOf(string token) => IngredientStage.TryGetValue(token, out var s) ? s.Key : StageOfMaterial(token) >= 0 ? Source.Wild : Source.Unknown;
        /// <summary>Có trong tầm nhưng khó gặp đều đặn.</summary>
        public static bool IsRare(string token) => SourceOf(token) == Source.Sea || token == "$animal_fish9";
        public static bool IsFeast(string token) => token.StartsWith("feast", StringComparison.OrdinalIgnoreCase);

        public static string BiomeName(int stage)
        {
            stage = Math.Min(stage, Stages.Length - 1);
            switch (Stages[stage].Biome) { case "BlackForest": return "Black Forest"; case "AshLands": return "Ashlands"; case "DeepNorth": return "Deep North"; default: return Stages[stage].Biome; }
        }

        /// <summary>Vùng nhóm đang nhắm tới: ngay sau boss xa nhất đã hạ. Thế giới có người hạ boss vượt thứ tự vẫn đúng.</summary>
        public static int StageOfWorld(ICollection<string> keys)
        {
            for (var i = Stages.Length - 2; i >= 0; i--)
                if (keys.Contains(Stages[i].BossKey, StringComparer.OrdinalIgnoreCase)) return i + 1;
            return 0;
        }
    }
}
