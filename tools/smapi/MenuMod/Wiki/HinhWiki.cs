#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;
using StardewValley.ItemTypeDefinitions;

namespace AowVN.MenuMod.Wiki
{
    /// <summary>Tìm hình trong ảnh của game theo tên tiếng Anh trên wiki. Gói wiki không kèm hình nào.</summary>
    internal static class HinhWiki
    {
        private delegate (Texture2D Tam, Rectangle O) Lay();

        /// <summary>Hình giao diện trong Cursors. Tên phải khớp bảng GIAO_DIEN trong wiki_goi.py.</summary>
        private static readonly Dictionary<string, Rectangle> GiaoDienGame = new()
        {
            ["Energy"] = new(0, 428, 10, 10), ["Max Energy"] = new(0, 428, 10, 10), ["Health"] = new(0, 438, 10, 10), ["Gold"] = new(193, 373, 9, 9),
            ["Time Icon"] = new(434, 475, 9, 9), ["HeartIconLarge"] = new(211, 428, 7, 6),
            ["Silver Quality"] = new(338, 400, 8, 8), ["Gold Quality"] = new(346, 400, 8, 8), ["Iridium Quality"] = new(346, 392, 8, 8),
            ["Spring"] = new(406, 441, 12, 8), ["Summer"] = new(406, 449, 12, 8), ["Fall"] = new(406, 457, 12, 8), ["Winter"] = new(406, 465, 12, 8),
            ["Farming Skill Icon"] = new(10, 428, 10, 10), ["Fishing Skill Icon"] = new(20, 428, 10, 10), ["Mining Skill Icon"] = new(30, 428, 10, 10),
            ["Foraging Skill Icon"] = new(60, 428, 10, 10), ["Combat Skill Icon"] = new(120, 428, 10, 10),
        };

        /// <summary>Trang nói về cả nhóm hay một nơi thì mượn hình một món tiêu biểu.</summary>
        private static readonly Dictionary<string, string> MuonHinh = new()
        {
            ["Getting Started"] = "Parsnip Seeds", ["Crops"] = "Parsnip", ["Fish"] = "Largemouth Bass", ["Fishing"] = "Bamboo Pole", ["Fishing Strategy"] = "Bamboo Pole", ["Tools"] = "Pickaxe", ["Cooking"] = "Fried Egg",
            ["Crafting"] = "Chest", ["Minerals"] = "Amethyst", ["Artifacts"] = "Ancient Doll", ["Monsters"] = "Slime", ["Villagers"] = "Lewis Icon", ["Friendship"] = "HeartIconLarge", ["Marriage"] = "Bouquet",
            ["Festivals"] = "Strawberry", ["Bundles"] = "Junimo Kart Arcade System", ["Quests"] = "Lost Book", ["Fruit Trees"] = "Apple", ["Trees"] = "Acorn", ["Animals"] = "Egg", ["Skills"] = "Farming Skill Icon", ["Farming"] = "Farming Skill Icon",
            ["Mining"] = "Mining Skill Icon", ["Foraging"] = "Foraging Skill Icon", ["Combat"] = "Combat Skill Icon", ["Weapons"] = "Rusty Sword", ["Rings"] = "Small Glow Ring", ["Hats"] = "Cowboy Hat", ["Footwear"] = "Sneakers",
            ["Artisan Goods"] = "Cheese", ["Furniture"] = "Oak Chair", ["Vegetables"] = "Potato", ["Fruits"] = "Melon", ["Flowers"] = "Tulip", ["The Mines"] = "Copper Ore", ["Skull Cavern"] = "Iridium Ore", ["Quarry"] = "Stone",
            ["Slimes"] = "Slime", ["Bats"] = "Bat Wing", ["Spring"] = "Spring", ["List of All Gifts"] = "Bouquet", ["Weather"] = "Rain Totem", ["Luck"] = "Rabbit's Foot", ["Day Cycle"] = "Time Icon", ["Shipping"] = "Gold",
            ["Community Center"] = "Plush Bunny", ["Museum"] = "Ancient Doll", ["Blacksmith"] = "Copper Bar", ["Pierre's General Store"] = "Parsnip Seeds", ["Carpenter's Shop"] = "Wood", ["Fish Shop"] = "Bamboo Pole", ["Marnie's Ranch"] = "Hay",
            ["Harvey's Clinic"] = "Muscle Remedy", ["The Stardrop Saloon"] = "Beer", ["Adventurer's Guild"] = "Rusty Sword", ["Cindersap Forest"] = "Leek", ["The Beach"] = "Coral", ["The Mountain"] = "Carp", ["Pelican Town"] = "Daffodil",
            ["The Farm"] = "Scarecrow", ["Farmhouse"] = "House Plant", ["Secret Woods"] = "Hardwood", ["The Desert"] = "Cactus Fruit", ["Oasis"] = "Coconut", ["Ginger Island"] = "Ginger", ["Volcano Dungeon"] = "Cinder Shard", ["Casino"] = "Slot Machine",
            ["The Sewers"] = "Krobus Icon", ["Traveling Cart"] = "Rare Seed", ["Television"] = "Plasma TV", ["Secret Notes"] = "Secret Note", ["Lost Books"] = "Lost Book", ["Collections"] = "Lost Book",
            ["Achievements"] = "Gold Quality", ["Books"] = "Lost Book", ["Fertilizer"] = "Basic Fertilizer", ["Grass"] = "Fiber", ["Weeds"] = "Fiber", ["Farm Maps"] = "Scarecrow", ["Large Stump"] = "Hardwood", ["Large Log"] = "Hardwood", ["Boulder"] = "Stone",
            ["Railroad"] = "Coal", ["Bus Stop"] = "Joja Cola", ["Backwoods"] = "Pine Cone", ["Spa"] = "Energy", ["Garbage Can"] = "Trash", ["Garbage Cans"] = "Trash", ["Greenhouse"] = "Ancient Fruit", ["The Cave"] = "Red Mushroom",
            ["Remixed Bundles"] = "Junimo Kart Arcade System", ["Seasons"] = "Spring", ["Night Market"] = "Pearl", ["Movie Theater"] = "Movie Ticket", ["Forge"] = "Cinder Shard", ["Tailoring"] = "Sewing Machine", ["Junimos"] = "Junimo Icon",
            ["Oak Tree"] = "Acorn", ["Maple Tree"] = "Maple Seed", ["Pine Tree"] = "Pine Cone", ["Mahogany Tree"] = "Mahogany Seed", ["Palm Tree"] = "Coconut", ["Mushroom Tree"] = "Red Mushroom", ["Mystic Tree"] = "Mystic Tree Seed", ["Green Rain Trees"] = "Moss",
            ["Egg Festival"] = "Egg", ["Desert Festival"] = "Calico Egg", ["Flower Dance"] = "Tulip", ["Luau"] = "Tropical Curry", ["Trout Derby"] = "Rainbow Trout", ["Stardew Valley Fair"] = "Pumpkin", ["Spirit's Eve"] = "Jack-O-Lantern", ["Festival of Ice"] = "Snow Yam",
            ["SquidFest"] = "Squid", ["Feast of the Winter Star"] = "Holly", ["Tea Bush"] = "Tea Leaves", ["Journal Scraps"] = "Journal Scrap", ["Tackle"] = "Spinner", ["Hoes"] = "Hoe", ["Axes"] = "Axe", ["Pickaxes"] = "Pickaxe", ["Watering Cans"] = "Watering Can", ["Pans"] = "Copper Pan",
            ["JojaMart"] = "Joja Cola", ["Trinkets"] = "Magic Quiver", ["Trash Can"] = "Trash", ["Trash Cans"] = "Trash", ["Desert Trader"] = "Omni Geode", ["Island Trader"] = "Banana", ["Warp Totem"] = "Warp Totem: Farm", ["Slime Egg"] = "Green Slime Egg", ["Smoked Fish"] = "Smoked", ["Mastery Cave"] = "Gold Quality",
            ["Wizard's Tower"] = "Wizard Icon", ["Elliott's Cabin"] = "Elliott Icon", ["Leah's Cottage"] = "Leah Icon", ["Mayor's Manor"] = "Lewis Icon", ["Tent"] = "Linus Icon", ["Trailer"] = "Pam Icon", ["1 River Road"] = "George Icon", ["1 Willow Lane"] = "Sam Icon", ["2 Willow Lane"] = "Haley Icon",
        };

        private static Dictionary<string, ParsedItemData>? Mon;
        private static readonly Dictionary<string, Lay?> Nho = new();

        private static string Gon(string s) => string.Concat(s.Where(char.IsLetterOrDigit)).ToLowerInvariant();

        /// <summary>Tên trong dữ liệu game của mọi món. Tính một lần, trên máy tính mất vài chục mili giây.</summary>
        public static Dictionary<string, ParsedItemData> CacMon()
        {
            if (Mon != null) return Mon;
            var m = new Dictionary<string, ParsedItemData>();
            foreach (IItemDataDefinition loai in ItemRegistry.ItemTypes)
                foreach (string id in loai.GetAllIds())
                    try { if (loai.GetData(id) is { IsErrorItem: false, InternalName: { Length: > 0 } ten } d) m.TryAdd(Gon(ten), d); }
                    catch { }       // mod thêm món hỏng thì bỏ món đó
            return Mon = m;
        }

        /// <summary>Đổi ván, đổi mod nội dung: hình có thể khác.</summary>
        public static void Quen() { Mon = null; Nho.Clear(); MauCay.Clear(); }

        public static bool Co(string ten) => Tim(ten) != null;

        private static Lay? Tim(string ten)
        {
            if (Nho.TryGetValue(ten, out Lay? co)) return co;
            Lay? ra = null;
            try { ra = TimMoi(ten); } catch { }
            return Nho[ten] = ra;
        }

        /// <summary>Hình các loại nông trại trên bản đồ thế giới, theo số loại nông trại của game (Data/WorldMap). Đồng Cỏ có tệp riêng.</summary>
        private static readonly Rectangle[] NongTrai = { new(0, 43, 131, 61), new(0, 180, 131, 61), new(131, 180, 131, 61), new(0, 241, 131, 61), new(131, 241, 131, 61), new(0, 302, 131, 61), new(131, 302, 131, 61) };

        /// <summary>Cánh hoa của cây có nhiều màu: game vẽ chồng lên thân, tô một màu trong dữ liệu.</summary>
        private static readonly Dictionary<string, (Rectangle O, Color Mau)> MauCay = new();

        /// <summary>Tên hạt giống và nông sản của trang này nếu là trang của một cây trồng hay hạt giống, null nếu không phải.</summary>
        public static (string Hat, string Cay)? HatVaCay(string en)
        {
            try { return Cay(en) is { } c ? (c.Hat.InternalName, "Crop " + c.Qua.InternalName) : null; }
            catch { return null; }
        }

        private static (StardewValley.GameData.Crops.CropData Cay, ParsedItemData Hat, ParsedItemData Qua)? Cay(string en)
        {
            if (Game1.cropData == null || !CacMon().TryGetValue(Gon(en), out ParsedItemData? mon) || mon.ItemType.Identifier != "(O)") return null;
            foreach (var (hat, c) in Game1.cropData)
                if (c.HarvestItemId != null && ItemRegistry.GetData(c.HarvestItemId) is { } q && (hat == mon.ItemId || q.QualifiedItemId == mon.QualifiedItemId) && ItemRegistry.GetData("(O)" + hat) is { } h)
                    return (c, h, q);
            return null;
        }

        private static Lay? CayChin(string ten)
        {
            if (Cay(ten[5..]) is not { Cay: { DaysInPhase: { Count: > 0 } pha } c }) return null;
            // mỗi cây một dải 128 điểm: hai hình hạt, các giai đoạn, lúc chín, rồi cánh hoa nếu có
            Rectangle O(int cot) => new(Math.Min(240, cot * 16 + c.SpriteIndex % 2 * 128), c.SpriteIndex / 2 * 32, 16, 32);
            if (c.TintColors is { Count: > 0 } mau && Utility.StringToColor(mau[0]) is { } m) MauCay[ten] = (O(pha.Count + 2), m);
            return Tam(c.GetCustomTextureName("TileSheets\\crops") ?? "TileSheets\\crops", O(pha.Count + 1));
        }

        private static Lay? TimMoi(string ten)
        {
            if (ten.StartsWith("Crop ", StringComparison.Ordinal)) return CayChin(ten);
            if (ten.StartsWith("Farm ", StringComparison.Ordinal) && int.TryParse(ten[5..], out int loai))
                return loai < NongTrai.Length ? Tam("LooseSprites\\map", NongTrai[loai]) : Tam("LooseSprites\\Farm_ranching_map", new(0, 0, 131, 61));
            if (GiaoDienGame.TryGetValue(ten, out Rectangle g)) return () => (Game1.mouseCursors, g);
            if (ten.EndsWith(" Icon", StringComparison.Ordinal))
            {
                string ai = ten[..^5];
                if (ai == "Junimo") return Tam("Characters\\Junimo", new(0, 0, 16, 16));
                if (Nguoi(ai) is { } khoa && Game1.content.DoesAssetExist<Texture2D>("Characters\\" + khoa)) return Tam("Characters\\" + khoa, new(0, khoa is "Krobus" or "Dwarf" ? 6 : 3, 16, 16));
                ten = ai;
            }
            if (MuonHinh.TryGetValue(ten, out string? muon) && muon != ten) return Tim(muon);
            if (CacMon().TryGetValue(Gon(ten), out ParsedItemData? d)) return () => (d.GetTexture(), d.GetSourceRect());
            if (Nguoi(ten) is { } n && Game1.content.DoesAssetExist<Texture2D>("Portraits\\" + n)) return Tam("Portraits\\" + n, new(0, 0, 64, 64));
            if (ten.EndsWith(" Tree", StringComparison.Ordinal) && CacMon().TryGetValue(Gon(ten[..^5]), out ParsedItemData? qua)) return () => (qua.GetTexture(), qua.GetSourceRect());
            if (ten.EndsWith("/Skill", StringComparison.Ordinal)) return Tim(ten[..^6]);
            string quai = ten.Replace(" (dangerous)", "") switch { "Slimes" => "Green Slime", "Bats" => "Bat", "Dust Sprite" => "Dust Spirit", "Cave Fly" => "Fly", string s => s };
            if (Game1.content.DoesAssetExist<Texture2D>("Characters\\Monsters\\" + quai)) return Tam("Characters\\Monsters\\" + quai, quai is "Serpent" or "Royal Serpent" or "Pepper Rex" ? new(0, 0, 32, 32) : new(0, 4, 16, 20));
            if (Game1.buildingData?.TryGetValue(ten, out var bd) == true && bd.Texture is { } nha) return () => { Texture2D t = Game1.content.Load<Texture2D>(nha); return (t, bd.SourceRect == Rectangle.Empty ? t.Bounds : bd.SourceRect); };
            if (Game1.farmAnimalData?.FirstOrDefault(a => a.Key == ten || a.Key == "White " + ten) is { Value: { Texture: { } con } a } && a.SpriteWidth > 0) return Tam(con, new(0, 0, a.SpriteWidth, a.SpriteHeight));
            return null;
        }

        private static Lay Tam(string ten, Rectangle o) => () => (Game1.content.Load<Texture2D>(ten), o);

        /// <summary>Khóa trong dữ liệu nhân vật của người mang tên này, null nếu không phải nhân vật.</summary>
        public static string? Nguoi(string en) =>
            en == "Leo" ? "ParrotBoy" : en is "Marlon" or "Gil" or "Gunther" or "Morris" or "Bouncer" or "Governor" or "Birdie" ? en : en == "Mr. Qi" ? "MrQi" : Game1.characterData?.ContainsKey(en) == true ? en : null;

        /// <summary>Vẽ hình nằm giữa ô, phóng to số nguyên lần nếu được. Trả về false nếu không có hình.</summary>
        /// <param name="khung">Chỉ vẽ phần nằm trong khung này, để hình lớn cuộn qua mép không bị mất cả hình.</param>
        public static bool Ve(SpriteBatch b, string ten, Rectangle cho, float mo = 1f, Rectangle? khung = null)
        {
            if (Tim(ten) is not { } lay) return false;
            try
            {
                (Texture2D t, Rectangle o) = lay();
                if (o.Width <= 0 || o.Height <= 0) return false;
                float to = Math.Min(cho.Width / (float)o.Width, cho.Height / (float)o.Height);
                if (to > 1) to = MathF.Floor(to);
                var cho0 = new Vector2(cho.X + (cho.Width - (int)(o.Width * to)) / 2, cho.Y + (cho.Height - (int)(o.Height * to)) / 2);
                int tren = 0, cao = o.Height;
                if (khung is { } k)
                {
                    tren = Math.Clamp((int)MathF.Ceiling((k.Top - cho0.Y) / to), 0, o.Height);
                    cao = Math.Clamp((int)MathF.Floor((k.Bottom - cho0.Y) / to), tren, o.Height) - tren;
                    if (cao == 0) return true;
                    cho0.Y += tren * to;
                }
                void VeO(Rectangle r, Color mau) => b.Draw(t, cho0, new Rectangle(r.X, r.Y + tren, r.Width, cao), mau * mo, 0f, Vector2.Zero, to, SpriteEffects.None, 1f);
                VeO(o, Color.White);
                if (MauCay.TryGetValue(ten, out var hoa)) VeO(hoa.O, hoa.Mau);
                return true;
            }
            catch { Nho[ten] = null; return false; }
        }
    }
}
