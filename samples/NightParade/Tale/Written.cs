namespace MantisProject.Tale;

/// <summary>How names are written with the brush: on the map, when one arrives somewhere, and on the scroll.</summary>
internal static class Written
{
    private static readonly Dictionary<string, string> Places = new()
    {
        ["litter"] = "花嫁石", ["den"] = "獣の巣", ["ridge"] = "百灯嶺", ["momiji"] = "紅葉", ["mill"] = "水車池", ["monastery"] = "長風寺", ["foxgate"] = "狐門", ["charcoal"] = "炭焼", ["bell"] = "一人鐘", ["northshore"] = "流木浜", ["lanterns"] = "灯籠道", ["smithy"] = "冷鍛冶",
        ["amagaura"] = "海女浦", ["temple"] = "沈寺", ["salt"] = "塩田", ["reeds"] = "葦渡", ["umbrellas"] = "傘屋", ["whale"] = "鯨社", ["fireflies"] = "蛍沼", ["wreck"] = "客人浜", ["nozuchi"] = "壊筧", ["ropeway"] = "二軒",
        ["tokowa"] = "常世", ["roots"] = "根堂", ["terraces"] = "千段", ["bamboo"] = "聞竹", ["silk"] = "絹屋", ["orchard"] = "無果園", ["graves"] = "空墓", ["dolls"] = "人形橋", ["tea"] = "茶庵",
        ["yunomori"] = "湯森", ["castle"] = "氷城", ["gatehouse"] = "閉門", ["snowmen"] = "雪四十人", ["bathhouse"] = "無人湯", ["wolves"] = "狼社", ["icefall"] = "氷琴", ["watch"] = "番人", ["tunnel"] = "春隧道",
        ["firstgate"] = "一門", ["hermit"] = "師匠庵", ["hall"] = "神殿"
    };
    private static readonly Dictionary<string, string> Beasts = new() { ["Hihi"] = "狒々", ["Satori"] = "覚", ["Sarugami"] = "猿神", ["Shojo"] = "猩々", ["Kappa"] = "河童", ["Kawauso"] = "川獺", ["Suiko"] = "水虎", ["Yuki-onna"] = "雪女", ["Tsurara-onna"] = "氷柱女", ["Yukinba"] = "雪婆", ["Tengu"] = "天狗", ["The lord"] = "氷城主" };
    /// <summary>Those whose name one writes only on the scroll, and never on a paper for a fight.</summary>
    private static readonly Dictionary<string, string> Kept = new() { ["Hanzaki"] = "鐘主", ["Tanuki"] = "狸", ["Zashiki-warashi"] = "座敷童", ["Mokumokuren"] = "目目連", ["The root woman"] = "根女" };
    private static readonly Dictionary<string, string> People = new() { ["Nagi"] = "凪", ["Sora"] = "空", ["Rin"] = "凛", ["Akira"] = "明", ["Kaoru"] = "薫", ["Haru"] = "春" };
    public static string Person(string name) => People.GetValueOrDefault(name, "");
    public static string Place(string id) => Places.GetValueOrDefault(id, "");
    /// <summary>All beasts that can stand on a paper.</summary>
    public static IEnumerable<string> Names => Beasts.Keys;
    public static string Beast(string name) => Beasts.GetValueOrDefault(name) ?? Kept.GetValueOrDefault(name) ?? Person(name);
}
