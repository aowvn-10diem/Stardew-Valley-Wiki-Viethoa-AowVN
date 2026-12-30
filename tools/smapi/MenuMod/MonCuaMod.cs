#nullable enable
using System;
using System.Linq;

namespace AowVN.MenuMod;

/// <summary>
/// Mỗi mod trong túi là một món đồ của game. Chọn theo từ khóa trong tên và mô tả, không khớp thì lấy theo mã mod
/// nên mod nào luôn ra đúng một món. Trình quản lý Android (UI/MonCuaMod.cs trong android/launcher.patch) dùng cùng bảng này: sửa thì sửa cả hai.
/// </summary>
internal static class MonCuaMod
{
    public const int MacDinh = 166; // rương kho báu

    static readonly (int Mon, string[] Tu)[] TheoTu =
    [
        (102, ["content patcher", "json assets", "spacecore", "generic mod config", "framework", "toolkit", "library", " api"]),
        (128, ["fish", "bait", "bobber", "crab pot"]),
        (176, ["chicken", "animal", "barn", "coop", "livestock", "ranch"]),
        (688, ["map", "warp", "teleport", "travel", "ladder", "desert"]),
        (428, ["outfit", "cloth", "fashion", "hat", "hair", "wardrobe", "glow", "ring"]),
        (93, ["light", "lamp", "torch", "night"]),
        (166, ["chest", "storage", "inventory", "backpack", "stack", "backup", "save"]),
        (458, ["romance", "marriage", "spouse", "dating", "kiss", "npc", "dialogue", "villager", "portrait"]),
        (194, ["cook", "recipe", "food", "kitchen", "restaurant"]),
        (74, ["cheat", "debug", "console", "command", "speed", "time"]),
        (787, ["machine", "automat", "craft", "sprinkler", "tractor"]),
        (388, ["build", "house", "farmhouse", "furniture", "decor", "interior", "fence"]),
        (72, ["mine", "cavern", "monster", "combat", "weapon", "sword"]),
        (24, ["crop", "seed", "farm", "garden", "plant", "harvest"]),
        (595, ["tree", "flower", "season", "forest", "nature", "grass"]),
        (373, ["texture", "retexture", "recolor", "visual", "interface", " ui", "hud", "menu"]),
        (79, ["expanded", "story", "quest", "event"]),
    ];

    static readonly int[] ConLai = [60, 62, 64, 66, 68, 70, 80, 82, 84, 86, 254, 256, 258, 260, 268, 270, 276, 282, 300, 376, 392, 394, 397, 398, 400, 402, 410, 416, 418, 420, 421, 434, 454, 591, 593, 597, 613, 634, 635, 636, 637, 638];

    public static int Chon(string ten, string? ma, string moTa)
    {
        // tên nói đúng việc của mod hơn mô tả, nên dò tên trước
        foreach (string s in new[] { " " + ten, " " + moTa })
        {
            string thuong = s.ToLowerInvariant();
            foreach (var (mon, tu) in TheoTu)
                if (tu.Any(thuong.Contains))
                    return mon;
        }
        uint bam = 2166136261;
        foreach (char k in (ma ?? ten ?? "").ToLowerInvariant())
            bam = (bam ^ k) * 16777619;
        return ConLai[bam % (uint)ConLai.Length];
    }
}
