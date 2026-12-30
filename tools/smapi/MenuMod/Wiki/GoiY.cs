#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using StardewValley;
using StardewValley.Buildings;
using StardewValley.Characters;
using StardewValley.Extensions;
using StardewValley.ItemTypeDefinitions;
using StardewValley.Locations;
using StardewValley.Menus;
using StardewValley.Monsters;
using StardewValley.Objects;
using StardewValley.TerrainFeatures;

namespace AowVN.MenuMod.Wiki
{
    /// <summary>Một trang được đề xuất và lý do, để người chơi hiểu vì sao trang đó hiện ra.</summary>
    /// <param name="Neo">Mục cần mở tới, trống thì từ đầu trang.</param>
    internal sealed record DeXuat(TrangWiki Trang, string LyDo, string Neo, double Diem);

    /// <summary>
    /// Đoán người chơi đang muốn biết gì: nhìn quanh nhân vật (người, vật, cây, máy, công trình, lối đi), món đang cầm, lời thoại vừa đọc,
    /// lễ hội, nhiệm vụ, mùa. Chỉ đọc trạng thái của game, không sửa gì.
    /// </summary>
    internal sealed class GoiY
    {
        private const int NhieuNhat = 26;
        private readonly KhoWiki Kho;
        private readonly Dictionary<TrangWiki, DeXuat> Ds = new();

        private GoiY(KhoWiki kho) => this.Kho = kho;

        // ===== Lời thoại vừa đọc =====

        private static readonly List<(string Ai, string Cau, int Luc)> VuaNghe = new();
        private static string CauCuoi = "";

        /// <summary>Gọi đều khi đang có menu: nhớ vài câu thoại, bức thư gần nhất.</summary>
        public static void Nghe()
        {
            string ai = "", cau = "";
            if (Game1.activeClickableMenu is DialogueBox d) (ai, cau) = (d.characterDialogue?.speaker?.displayName ?? "", d.getCurrentString() ?? "");
            else if (Game1.activeClickableMenu is LetterViewerMenu { mailMessage: { Count: > 0 } thu }) (ai, cau) = ("thư", string.Join(' ', thu));
            if (cau.Length < 3 || cau == CauCuoi) return;
            CauCuoi = cau;
            VuaNghe.Insert(0, (ai, cau, Luc()));
            if (VuaNghe.Count > 8) VuaNghe.RemoveAt(8);
        }

        public static void Quen() { VuaNghe.Clear(); CauCuoi = ""; }
        private static int Luc() => Game1.Date.TotalDays * 1440 + Utility.ConvertTimeToMinutes(Game1.timeOfDay);

        // ===== Lập danh sách =====

        /// <param name="tro">Ô đất người chơi đang trỏ chuột vào lúc mở, null nếu dùng cảm ứng hay tay cầm.</param>
        public static List<DeXuat> Lap(KhoWiki kho, bool trongVan, Vector2? tro, Action<string> nhatKy)
        {
            var g = new GoiY(kho);
            // một phần lỗi (mod khác thêm vật lạ) thì các phần còn lại vẫn chạy
            void Lam(string ten, Action a) { try { a(); } catch (Exception e) { nhatKy($"Đề xuất wiki, phần {ten} lỗi: {e}"); } }
            if (trongVan)
            {
                Lam("lễ hội", g.LeHoi);
                Lam("lời thoại", g.LoiThoai);
                Lam("đang cầm", g.DangCam);
                Lam("người", g.Nguoi);
                Lam("vật", () => g.Vat(tro));
                Lam("nơi", g.Noi);
                Lam("nhiệm vụ", g.NhiemVu);
                Lam("mùa", g.Mua);
            }
            Lam("người mới", () => g.NguoiMoi(trongVan));
            return g.Ds.Values.OrderByDescending(d => d.Diem).Take(NhieuNhat).ToList();
        }

        /// <summary>Thêm một trang theo tên tiếng Anh, có thể kèm "#mục". Trùng thì giữ lý do mạnh hơn, và nhích lên một chút.</summary>
        private bool Them(string? en, string lyDo, double diem)
        {
            if (string.IsNullOrEmpty(en)) return false;
            string[] o = en.Split('#', 2);
            return this.Kho.TheoEn(o[0]) is { } t && this.Them(t, lyDo, diem, o.Length > 1 ? o[1] : "");
        }

        private bool Them(TrangWiki t, string lyDo, double diem, string neo = "")
        {
            if (!this.Ds.TryGetValue(t, out DeXuat? cu)) this.Ds[t] = new(t, lyDo, neo, diem);
            else
            {
                double them = lyDo == cu.LyDo ? 0 : 3;      // hai lý do khác nhau thì đáng xem hơn; hai mươi khóm cỏ thì vẫn là một lý do
                this.Ds[t] = diem > cu.Diem ? new(t, lyDo, neo != "" ? neo : cu.Neo, diem + them) : cu with { Diem = cu.Diem + them };
            }
            return true;
        }

        private static string TenMon(Item i) => i is StardewValley.Object { preserve.Value: { } loai } ? loai switch      // rượu nho, mứt dâu... đều về trang chung của món
        {
            StardewValley.Object.PreserveType.Wine => "Wine", StardewValley.Object.PreserveType.Jelly => "Jelly", StardewValley.Object.PreserveType.Pickle => "Pickles", StardewValley.Object.PreserveType.Juice => "Juice",
            StardewValley.Object.PreserveType.Roe => "Roe", StardewValley.Object.PreserveType.AgedRoe => "Aged Roe", StardewValley.Object.PreserveType.Honey => "Honey", StardewValley.Object.PreserveType.Bait => "Targeted Bait",
            StardewValley.Object.PreserveType.DriedFruit => "Dried Fruit", StardewValley.Object.PreserveType.DriedMushroom => "Dried Mushrooms", StardewValley.Object.PreserveType.SmokedFish => "Smoked Fish", _ => i.Name,
        } : ItemRegistry.GetData(i.QualifiedItemId)?.InternalName ?? i.Name;

        /// <summary>Trang của một món đồ. Món không có trang riêng thì về trang của cả nhóm.</summary>
        public static (TrangWiki Trang, string Neo)? CuaMon(KhoWiki kho, Item i)
        {
            string ten = TenMon(i);
            if (kho.TheoEn(ten) is { } t) return (t, "");
            string? nhom = MonLe.GetValueOrDefault(ten) ?? (ten.StartsWith("GreenRainWeeds", StringComparison.Ordinal) ? "Weeds" : ten.EndsWith(" Slime Egg", StringComparison.Ordinal) ? "Slime Egg" : null) ?? i switch
            {
                StardewValley.Objects.Trinkets.Trinket => "Trinkets", Mannequin => "Mannequins",
                StardewValley.Tools.MeleeWeapon or StardewValley.Tools.Slingshot => "Weapons",
                StardewValley.Tools.FishingRod => "Tools#Fishing_Poles", StardewValley.Tools.WateringCan => "Tools#Watering_Cans", StardewValley.Tools.Hoe => "Tools#Hoes",
                StardewValley.Tools.Axe => "Tools#Axes", StardewValley.Tools.Pickaxe => "Tools#Pickaxes", StardewValley.Tools.Pan => "Tools#Pans", Tool => "Tools",
                Boots => "Footwear", Ring => "Rings", Hat => "Hats", Clothing => "Tailoring", Furniture => "Furniture", Wallpaper => "Furniture",
                _ => i.Category switch
                {
                    StardewValley.Object.SeedsCategory => "Crops", StardewValley.Object.FishCategory => "Fish", StardewValley.Object.CookingCategory => "Cooking", StardewValley.Object.VegetableCategory => "Vegetables", StardewValley.Object.FruitsCategory => "Fruits",
                    StardewValley.Object.flowersCategory => "Flowers", StardewValley.Object.mineralsCategory or StardewValley.Object.GemCategory => "Minerals", StardewValley.Object.artisanGoodsCategory => "Artisan Goods", StardewValley.Object.fertilizerCategory => "Fertilizer",
                    StardewValley.Object.baitCategory => "Bait", StardewValley.Object.tackleCategory => "Tackle", StardewValley.Object.booksCategory => "Books", _ => null,
                },
            };
            if (nhom == null) return null;
            string[] o = nhom.Split('#');
            return kho.TheoEn(o[0]) is { } n ? (n, o.Length > 1 ? o[1] : "") : null;
        }

        /// <summary>Món có trang nhưng tên trên wiki khác tên trong dữ liệu game.</summary>
        private static readonly Dictionary<string, string> MonLe = new()
        {
            ["Secret Note"] = "Secret Notes", ["Lost Book"] = "Lost Books", ["Journal Scrap"] = "Journal Scraps", ["Twig"] = "Wood", ["Energy Tonic"] = "Harvey's Clinic", ["Muscle Remedy"] = "Harvey's Clinic", ["L. Goat Milk"] = "Large Goat Milk",
            ["Strange Doll"] = "Strange Doll (green)", ["Haley's Lost Bracelet"] = QuaNhiemVu, ["Lost Axe"] = QuaNhiemVu, ["Lucky Purple Shorts"] = QuaNhiemVu, ["Trimmed Lucky Purple Shorts"] = QuaNhiemVu, ["Berry Basket"] = QuaNhiemVu, ["War Memento"] = QuaNhiemVu,
            ["Gourmet Tomato Salt"] = QuaNhiemVu, ["Stardew Valley Rose"] = QuaNhiemVu, ["Advanced TV Remote"] = QuaNhiemVu, ["Arctic Shard"] = QuaNhiemVu, ["Wriggling Worm"] = QuaNhiemVu, ["Pirate's Locket"] = QuaNhiemVu,
            ["Barrel"] = "The Mines#Crates_and_Barrels", ["Crate"] = "The Mines#Crates_and_Barrels", ["Rarecrow"] = "Scarecrow", ["Mushroom Box"] = "The Cave", ["Feed Hopper"] = "Hay Hopper",
        };
        private const string QuaNhiemVu = "Quests#List_of_Quest_Items";

        private void Mon(Item? i, string lyDo, double diem)
        {
            if (i != null && CuaMon(this.Kho, i) is { } t) this.Them(t.Trang, lyDo, diem, t.Neo);
        }

        // ----- Lễ hội -----

        private static readonly (Season Mua, int Tu, int Den, string Trang)[] CacLe =
        {
            (Season.Spring, 13, 13, "Egg Festival"), (Season.Spring, 15, 17, "Desert Festival"), (Season.Spring, 24, 24, "Flower Dance"),
            (Season.Summer, 11, 11, "Luau"), (Season.Summer, 20, 21, "Trout Derby"), (Season.Summer, 28, 28, "Dance of the Moonlight Jellies"),
            (Season.Fall, 16, 16, "Stardew Valley Fair"), (Season.Fall, 27, 27, "Spirit's Eve"),
            (Season.Winter, 8, 8, "Festival of Ice"), (Season.Winter, 12, 13, "SquidFest"), (Season.Winter, 15, 17, "Night Market"), (Season.Winter, 25, 25, "Feast of the Winter Star"),
        };

        private void LeHoi()
        {
            foreach (var (mua, tu, den, trang) in CacLe)
            {
                if (mua != Game1.season) continue;
                int con = tu - Game1.dayOfMonth;
                if (con <= 0 && Game1.dayOfMonth <= den) this.Them(trang, "Lễ hội hôm nay", Game1.isFestival() ? 130 : 96);
                else if (con == 1) this.Them(trang, "Lễ hội ngày mai", 78);
                else if (con is > 1 and <= 3) this.Them(trang, $"Lễ hội, còn {con} ngày nữa", 50);
            }
        }

        // ----- Lời thoại -----

        private void LoiThoai()
        {
            int nay = Luc(), dem = 0;
            foreach (var (ai, cau, luc) in VuaNghe)
            {
                int cu = nay - luc;
                if (cu > 240) continue;      // quá 4 giờ trong game thì người chơi đã quên
                foreach (TrangWiki t in this.Kho.Nhac(cau))
                {
                    if (dem++ >= 8) return;
                    if (t.Ten == ai) continue;
                    this.Them(t, ai == "" ? "Vừa nhắc tới trong lời thoại" : ai == "thư" ? "Nhắc tới trong thư vừa đọc" : $"{ai} vừa nhắc tới", 100 - cu / 10.0 - dem);
                }
            }
        }

        // ----- Quanh nhân vật -----

        private void DangCam() => this.Mon(Game1.player.CurrentItem, "Đang cầm " + Game1.player.CurrentItem?.DisplayName, Game1.player.CurrentItem is Tool and not StardewValley.Tools.MeleeWeapon ? 62 : 88);

        private static double Xa(Vector2 a) => Vector2.Distance(a, Game1.player.Tile);

        private static readonly Dictionary<string, string> Quai = new()
        {
            ["Green Slime"] = "Slimes", ["Frost Jelly"] = "Slimes", ["Sludge"] = "Slimes", ["Tiger Slime"] = "Slimes", ["Big Slime"] = "Slimes", ["Prismatic Slime"] = "Slimes", ["Dust Spirit"] = "Dust Sprite",
            ["Bat"] = "Bats", ["Frost Bat"] = "Bats", ["Lava Bat"] = "Bats", ["Iridium Bat"] = "Bats", ["Shadow Guy"] = "Shadow Brute", ["Fly"] = "Cave Fly", ["Spiker"] = "Volcano Dungeon", ["Skeleton Warrior"] = "Skeleton",
        };

        private void Nguoi()
        {
            GameLocation noi = Game1.currentLocation;
            IEnumerable<NPC> ds = noi.currentEvent?.actors.Count > 0 ? noi.currentEvent.actors : noi.characters;
            foreach (NPC n in ds.Where(n => !n.IsInvisible).OrderBy(n => Xa(n.Tile)).Take(14))
            {
                double xa = Xa(n.Tile);
                if (xa > 12) continue;
                if (n is Monster q)
                {
                    string ten = q.Name.Replace(" (dangerous)", "");
                    this.Them(Quai.GetValueOrDefault(ten, ten), xa < 4 ? "Quái ngay bên cạnh" : "Quái ở gần đây", 92 - 2 * xa);
                }
                else if (n is Pet p) this.Them(p.petType.Value switch { "Turtle" => "Animals#Turtle", _ => "Animals#Pets" }, $"{p.displayName} ở gần đây", 60 - 2 * xa);
                else if (n is Horse) this.Them("Animals#Horse", "Ngựa ở gần đây", 46 - xa);
                else if (n is Child) this.Them("Children", "Con của bạn ở gần đây", 60 - xa);
                else if (n is Junimo or JunimoHarvester) this.Them("Junimos", "Junimo ở gần đây", 80 - xa);
                else
                {
                    string en = n.Name switch { "Mister Qi" or "MrQi" => "Mr. Qi", "ParrotBoy" => "Leo", string s => s };
                    this.Them(en, n.isBirthday() ? "Hôm nay sinh nhật, đang ở gần đây" : xa < 3 ? "Đang đứng cạnh bạn" : "Đang ở gần đây", (n.isBirthday() ? 104 : 90) - 2 * xa);
                }
            }
            foreach (FarmAnimal a in noi.animals.Values.OrderBy(a => Xa(a.Tile)).Take(6))
            {
                double xa = Xa(a.Tile);
                if (xa > 10) continue;
                string loai = a.type.Value;
                string muc = loai.Contains("Chicken") ? "Chickens" : loai.Contains("Cow") ? "Cows" : loai switch { "Duck" => "Ducks", "Rabbit" => "Rabbits", "Dinosaur" => "Dinosaurs", "Goat" => "Goats", "Pig" => "Pigs", "Ostrich" => "Ostriches", "Sheep" => "Sheep", _ => "" };
                // có trang riêng của con vật thì mở trang đó, không thì mở đúng mục trong trang chung
                if (!this.Them(loai.Contains("Cow") ? "Cow" : loai is "White Chicken" or "Brown Chicken" or "Blue Chicken" ? "Chicken" : loai, $"{a.displayName} ở gần đây", 76 - 2 * xa)) this.Them("Animals#" + muc, $"{a.displayName} ở gần đây", 76 - 2 * xa);
            }
        }

        private static readonly Dictionary<string, string> CayRung = new()
        {
            ["1"] = "Oak Tree", ["2"] = "Maple Tree", ["3"] = "Pine Tree", ["6"] = "Palm Tree", ["7"] = "Mushroom Tree", ["8"] = "Mahogany Tree", ["9"] = "Palm Tree", ["10"] = "Green Rain Trees", ["11"] = "Green Rain Trees", ["12"] = "Green Rain Trees", ["13"] = "Mystic Tree",
        };

        /// <summary>Những thứ bấm vào được trên bản đồ, theo tên hành động của ô.</summary>
        private static readonly Dictionary<string, (string Trang, string LyDo)> HanhDong = new()
        {
            ["Garbage"] = ("Garbage Can", "Thùng rác ở gần đây"), ["Minecart"] = ("Minecart", "Xe goòng ở gần đây"), ["MinecartTransport"] = ("Minecart", "Xe goòng ở gần đây"), ["Forge"] = ("Forge", "Lò rèn ở gần đây"),
            ["MineElevator"] = ("The Mines#Floors", "Thang máy ở gần đây"), ["Mine"] = ("The Mines", "Lối vào hầm mỏ ở gần đây"), ["SkullDoor"] = ("Skull Cavern", "Cửa hang ở gần đây"), ["Billboard"] = ("Quests", "Bảng tin ở gần đây"),
            ["SpecialOrders"] = ("Quests#List_of_Special_Orders", "Bảng đơn đặt hàng ở gần đây"), ["QiChallengeBoard"] = ("Qi's Walnut Room", "Bảng thử thách ở gần đây"), ["Blacksmith"] = ("Blacksmith", "Quầy hàng ở gần đây"), ["Carpenter"] = ("Carpenter's Shop", "Quầy hàng ở gần đây"),
            ["AnimalShop"] = ("Marnie's Ranch", "Quầy hàng ở gần đây"), ["AdventureShop"] = ("Adventurer's Guild", "Quầy hàng ở gần đây"), ["HospitalShop"] = ("Harvey's Clinic", "Quầy hàng ở gần đây"), ["Saloon"] = ("The Stardrop Saloon", "Quầy hàng ở gần đây"),
            ["JojaShop"] = ("JojaMart", "Quầy hàng ở gần đây"), ["ClubShop"] = ("Casino", "Quầy hàng ở gần đây"), ["IceCreamStand"] = ("Ice Cream Stand", "Quầy kem ở gần đây"), ["Bookseller"] = ("Bookseller", "Quầy sách ở gần đây"),
            ["Tailoring"] = ("Tailoring", "Máy may ở gần đây"), ["DyePot"] = ("Dyeing", "Chậu nhuộm ở gần đây"), ["Arcade_Prairie"] = ("Journey of the Prairie King", "Máy trò chơi ở gần đây"), ["Arcade_Minecart"] = ("Junimo Kart", "Máy trò chơi ở gần đây"),
            ["DogStatue"] = ("Skills#Changing_Professions", "Tượng ở gần đây"), ["DwarfGrave"] = ("Dwarf", "Bia mộ ở gần đây"), ["Notes"] = ("Lost Books", "Sách ở gần đây"), ["PrizeMachine"] = ("Quests#Prize_Tickets", "Máy đổi thưởng ở gần đây"),
            ["ClubSlots"] = ("Casino", "Máy đánh bạc ở gần đây"), ["ClubCards"] = ("Casino", "Bàn bài ở gần đây"), ["GoldenScythe"] = ("Golden Scythe", "Ngay gần đây"), ["kitchen"] = ("Cooking", "Bếp ở gần đây"), ["Kitchen"] = ("Cooking", "Bếp ở gần đây"),
            ["EvilShrineLeft"] = ("Witch's Hut", "Bàn thờ ở gần đây"), ["EvilShrineCenter"] = ("Witch's Hut", "Bàn thờ ở gần đây"), ["EvilShrineRight"] = ("Witch's Hut", "Bàn thờ ở gần đây"), ["Theater_BoxOffice"] = ("Movie Theater", "Quầy vé ở gần đây"),
            ["SquidFestBooth"] = ("SquidFest", "Quầy lễ hội ở gần đây"), ["TroutDerbyBooth"] = ("Trout Derby", "Quầy lễ hội ở gần đây"), ["GrandpaMasteryNote"] = ("Skills#Mastery", "Thư của ông ở gần đây"), ["MasteryRoom"] = ("Skills#Mastery", "Cửa phòng ở gần đây"),
            ["WizardBook"] = ("Wizard's Tower", "Sách phép ở gần đây"), ["Bobbers"] = ("Fishing", "Máy đổi phao ở gần đây"), ["BuildingSilo"] = ("Silo", "Ở gần đây"), ["QiGemShop"] = ("Qi's Walnut Room", "Quầy hàng ở gần đây"),
        };

        private void Vat(Vector2? tro)
        {
            GameLocation noi = Game1.currentLocation;
            // chuột đang trỏ vào vật nào trong tầm thấy thì chắc là muốn hỏi vật đó
            if (tro is { } o && this.TrangCuaO(noi, o) is { } m) this.Them(m.Trang, "Vật bạn đang trỏ vào", 112);

            Vector2 toi = Game1.player.Tile, truoc = toi + Game1.player.FacingDirection switch { 0 => new Vector2(0, -1), 1 => new Vector2(1, 0), 2 => new Vector2(0, 1), _ => new Vector2(-1, 0) };
            if (this.TrangCuaO(noi, truoc) is { } dt) this.Them(dt.Trang, "Ngay trước mặt", 108);
            const int tam = 7;
            for (int y = -tam; y <= tam; y++)
                for (int x = -tam; x <= tam; x++)
                {
                    var v = new Vector2(toi.X + x, toi.Y + y);
                    double xa = Xa(v);
                    if (xa <= tam && this.TrangCuaO(noi, v) is { } t) this.Them(t.Trang, t.LyDo, t.Diem - 2 * xa);
                    if (xa <= tam + 1 && noi.doesTileHaveProperty((int)v.X, (int)v.Y, "Action", "Buildings") is { } hd && HanhDong.TryGetValue(hd.Split(' ')[0], out var h)) this.Them(h.Trang, h.LyDo, 84 - 2 * xa);
                }
            foreach (Building b in noi.buildings)
            {
                var giua = new Vector2(b.tileX.Value + b.tilesWide.Value / 2f, b.tileY.Value + b.tilesHigh.Value / 2f);
                double xa = Xa(giua);
                if (xa < 10) this.Them(b.buildingType.Value switch { "Farmhouse" => "Farmhouse", "Pet Bowl" => "Pet Bowl", string s when s.EndsWith("Cabin") => "Cabin", string s => s.Replace("Big ", "").Replace("Deluxe ", "") }, "Công trình ở gần đây", 66 - 2 * xa);
            }
            foreach (Warp w in noi.warps.OrderBy(w => Xa(new(w.X, w.Y))).Take(3))
                if (Xa(new(w.X, w.Y)) < 8 && TenNoi(w.TargetName) is { } ke) this.Them(ke, "Lối sang ở gần đây", 48 - Xa(new(w.X, w.Y)));
        }

        /// <summary>Vật nằm trên một ô đất: đồ đặt, cây trồng, cây rừng, bụi, gốc to, đồ nội thất.</summary>
        private (string Trang, string LyDo, double Diem)? TrangCuaO(GameLocation noi, Vector2 o)
        {
            (string, string, double)? Ra(string? en, string lyDo, double diem) => en != null && this.Kho.TheoEn(en.Split('#')[0]) != null ? (en, lyDo, diem) : null;
            if (noi.objects.TryGetValue(o, out StardewValley.Object v))
            {
                if (v.IsSpawnedObject) return Ra(TenMon(v), "Nhặt được ở gần đây", 86);
                if (v.IsBreakableStone() && v.Name == "Stone") return Ra(QuangTrong(v.ItemId) ?? "Mining", QuangTrong(v.ItemId) != null ? "Mạch quặng ở gần đây" : "Đá ở gần đây", QuangTrong(v.ItemId) != null ? 82 : 34);
                if (v.IsWeeds()) return Ra("Weeds", "Cỏ dại ở gần đây", 30);
                if (v.IsTwig()) return Ra("Wood", "Cành cây ở gần đây", 30);
                if (v.QualifiedItemId is "(O)590") return Ra("Artifact Spot", "Chỗ đào ở gần đây", 86);
                if (v.QualifiedItemId is "(O)SeedSpot") return Ra("Seed Spot", "Chỗ đào ở gần đây", 86);
                return CuaMon(this.Kho, v) is { } t ? (t.Trang.En, v.heldObject.Value != null ? "Máy đang chạy ở gần đây" : v.bigCraftable.Value ? "Đặt ở gần đây" : "Ở gần đây", v.bigCraftable.Value ? 74 : 70) : null;
            }
            if (noi.terrainFeatures.TryGetValue(o, out TerrainFeature f))
                switch (f)
                {
                    case HoeDirt { crop: { } c }:
                        string? ten = c.whichForageCrop.Value switch { "1" => "Spring Onion", "2" => "Ginger", _ => ItemRegistry.GetData(c.indexOfHarvest.Value)?.InternalName };
                        return Ra(ten, "Đang trồng ở gần đây", 80) ?? Ra("Crops", "Cây trồng ở gần đây", 60);
                    case HoeDirt: return Ra("Crops", "Đất trồng ở gần đây", 44);
                    case Tree t: return Ra(CayRung.GetValueOrDefault(t.treeType.Value, "Trees"), "Cây ở gần đây", 42);
                    case FruitTree qt: return Ra(ItemRegistry.GetData(qt.treeId.Value)?.InternalName.Replace(" Sapling", " Tree"), "Cây ăn quả ở gần đây", 72) ?? Ra("Fruit Trees", "Cây ăn quả ở gần đây", 68);
                    case Grass: return Ra("Grass", "Cỏ ở gần đây", 36);
                    case GiantCrop: return Ra("Crops#Giant_Crops", "Cây khổng lồ ở gần đây", 78);
                }
            var diem = new Rectangle((int)o.X * 64 + 16, (int)o.Y * 64 + 16, 32, 32);
            foreach (ResourceClump r in noi.resourceClumps)
                if (r.getBoundingBox().Intersects(diem))
                    return r is GiantCrop ? Ra("Crops#Giant_Crops", "Cây khổng lồ ở gần đây", 80)
                        : r.parentSheetIndex.Value switch { ResourceClump.stumpIndex => Ra("Large Stump", "Gốc cây to ở gần đây", 78), ResourceClump.hollowLogIndex => Ra("Large Log", "Khúc gỗ to ở gần đây", 78), ResourceClump.meteoriteIndex => Ra("Iridium Ore", "Thiên thạch ở gần đây", 84), _ => Ra("Boulder", "Tảng đá to ở gần đây", 74) };
            foreach (Furniture n in noi.furniture)
                if (n.GetBoundingBox().Intersects(diem)) return n is TV ? Ra("Television", "Tivi ở gần đây", 74) : Ra(TenMon(n), "Đồ trong nhà ở gần đây", 40);
            foreach (LargeTerrainFeature l in noi.largeTerrainFeatures)
                if (l is Bush b && b.getBoundingBox().Intersects(diem))
                {
                    if (b.size.Value == Bush.greenTeaBush) return Ra("Tea Bush", "Ở gần đây", 74);
                    if (b.size.Value == Bush.walnutBush) return Ra("Golden Walnut", "Bụi cây ở gần đây", 76);
                    bool raQua = !b.townBush.Value && b.inBloom();
                    return raQua ? Ra(Game1.season == Season.Spring ? "Salmonberry" : "Blackberry", "Bụi đang ra quả ở gần đây", 84) : null;
                }
            return null;
        }

        /// <summary>Đá trong hầm chứa gì, theo số hiệu của game.</summary>
        private static string? QuangTrong(string id) => id switch
        {
            "751" or "849" => "Copper Ore", "290" or "850" => "Iron Ore", "764" => "Gold Ore", "765" => "Iridium Ore", "95" => "Radioactive Ore", "843" or "844" => "Cinder Shard", "BasicCoalNode0" or "BasicCoalNode1" or "VolcanoCoalNode0" or "VolcanoCoalNode1" => "Coal",
            "75" => "Geode", "76" => "Frozen Geode", "77" => "Magma Geode", "819" => "Omni Geode", "2" => "Diamond", "4" => "Ruby", "6" => "Jade", "8" => "Amethyst", "10" => "Topaz", "12" => "Emerald", "14" => "Aquamarine", "46" => "Mystic Stone", "25" => "Mussel Node", "816" or "817" or "818" => "Bone Fragment", _ => null,
        };

        // ----- Nơi đang đứng -----

        private static readonly Dictionary<string, string> CacNoi = new()
        {
            ["Farm"] = "The Farm", ["FarmHouse"] = "Farmhouse", ["Cellar"] = "Farmhouse", ["FarmCave"] = "The Cave", ["Greenhouse"] = "Greenhouse", ["Town"] = "Pelican Town", ["Beach"] = "The Beach", ["Mountain"] = "The Mountain", ["Forest"] = "Cindersap Forest",
            ["Backwoods"] = "Backwoods", ["Railroad"] = "Railroad", ["BusStop"] = "Bus Stop", ["Desert"] = "The Desert", ["SkullCave"] = "Skull Cavern", ["Mine"] = "The Mines", ["Sewer"] = "The Sewers", ["BugLand"] = "Mutant Bug Lair", ["WitchSwamp"] = "Witch's Swamp",
            ["WitchWarpCave"] = "Witch's Swamp", ["WitchHut"] = "Witch's Hut", ["WizardHouse"] = "Wizard's Tower", ["WizardHouseBasement"] = "Wizard's Tower", ["Woods"] = "Secret Woods", ["CommunityCenter"] = "Community Center", ["JojaMart"] = "JojaMart", ["AbandonedJojaMart"] = "JojaMart",
            ["MovieTheater"] = "Movie Theater", ["ArchaeologyHouse"] = "Museum", ["Blacksmith"] = "Blacksmith", ["Saloon"] = "The Stardrop Saloon", ["Hospital"] = "Harvey's Clinic", ["HarveyRoom"] = "Harvey's Clinic", ["SeedShop"] = "Pierre's General Store", ["Sunroom"] = "Pierre's General Store",
            ["ScienceHouse"] = "Carpenter's Shop", ["SebastianRoom"] = "Carpenter's Shop", ["AnimalShop"] = "Marnie's Ranch", ["LeahHouse"] = "Leah's Cottage", ["ElliottHouse"] = "Elliott's Cabin", ["ManorHouse"] = "Mayor's Manor", ["LewisBasement"] = "Mayor's Manor",
            ["Trailer"] = "Trailer", ["Trailer_Big"] = "Trailer", ["Tent"] = "Tent", ["BathHouse_Entry"] = "Spa", ["BathHouse_MensLocker"] = "Spa", ["BathHouse_WomensLocker"] = "Spa", ["BathHouse_Pool"] = "Spa", ["AdventureGuild"] = "Adventurer's Guild", ["FishShop"] = "Fish Shop",
            ["HaleyHouse"] = "2 Willow Lane", ["SamHouse"] = "1 Willow Lane", ["JoshHouse"] = "1 River Road", ["IslandFarmHouse"] = "Island Farmhouse", ["IslandFieldOffice"] = "Island Field Office", ["QiNutRoom"] = "Qi's Walnut Room", ["Caldera"] = "Volcano Dungeon", ["VolcanoEntrance"] = "Volcano Dungeon",
            ["MasteryCave"] = "Mastery Cave", ["Club"] = "Casino", ["SandyHouse"] = "Oasis", ["Summit"] = "The Summit", ["Submarine"] = "Night Market", ["BeachNightMarket"] = "Night Market", ["MermaidHouse"] = "Night Market", ["LeoTreeHouse"] = "Treehouse", ["DesertFestival"] = "Desert Festival",
            ["Tunnel"] = "Bus Stop", ["SlimeHutch"] = "Slime Hutch", ["Shed"] = "Shed", ["Big Shed"] = "Shed", ["Coop"] = "Coop", ["Barn"] = "Barn", ["Cabin"] = "Cabin",
        };

        /// <summary>Trang của một bản đồ, theo tên bên trong game.</summary>
        public static string? TenNoi(string? ten)
        {
            if (string.IsNullOrEmpty(ten)) return null;
            if (CacNoi.TryGetValue(ten, out string? t)) return t;
            if (ten.StartsWith("UndergroundMine", StringComparison.Ordinal) && int.TryParse(ten[15..], out int tang)) return tang == 77377 ? "Quarry Mine" : tang > 120 ? "Skull Cavern" : "The Mines";
            return ten.StartsWith("VolcanoDungeon", StringComparison.Ordinal) ? "Volcano Dungeon" : ten.StartsWith("Island", StringComparison.Ordinal) ? "Ginger Island" : ten.StartsWith("Cellar", StringComparison.Ordinal) ? "Farmhouse" : null;
        }

        /// <summary>Người chơi tới nơi đó thường cần gì tiếp theo.</summary>
        private static readonly Dictionary<string, string[]> HayCan = new()
        {
            ["The Farm"] = new[] { "Crops", "Carpenter's Shop", "Farm Maps" }, ["Farmhouse"] = new[] { "Cooking", "Television" }, ["Pelican Town"] = new[] { "Villagers", "Pierre's General Store", "List of All Gifts" }, ["The Beach"] = new[] { "Fishing", "Crab Pot" },
            ["The Mountain"] = new[] { "Fishing", "The Mines" }, ["Cindersap Forest"] = new[] { "Traveling Cart", "Foraging", "Fishing" }, ["The Mines"] = new[] { "Mining", "Monsters", "Combat" }, ["Skull Cavern"] = new[] { "Iridium Ore", "Monsters", "Bomb" },
            ["The Desert"] = new[] { "Skull Cavern", "Desert Trader" }, ["Community Center"] = new[] { "Bundles", "Junimos", "Remixed Bundles" }, ["Museum"] = new[] { "Artifacts", "Minerals", "Lost Books" }, ["Blacksmith"] = new[] { "Tools", "Geode" }, ["Pierre's General Store"] = new[] { "Crops", "Speed-Gro" },
            ["Carpenter's Shop"] = new[] { "Coop", "Barn", "Silo" }, ["Marnie's Ranch"] = new[] { "Animals", "Hay" }, ["Fish Shop"] = new[] { "Fish", "Bait", "Fishing Strategy" }, ["Adventurer's Guild"] = new[] { "Weapons", "Rings", "Monsters" }, ["Ginger Island"] = new[] { "Golden Walnut", "Island Trader" },
            ["Volcano Dungeon"] = new[] { "Forge", "Cinder Shard", "Monsters" }, ["The Stardrop Saloon"] = new[] { "Friendship", "Cooking" }, ["Greenhouse"] = new[] { "Fruit Trees", "Crops", "Sprinkler" }, ["Coop"] = new[] { "Animals" }, ["Barn"] = new[] { "Animals" }, ["The Sewers"] = new[] { "Krobus" }, ["Railroad"] = new[] { "Spa" },
            ["Harvey's Clinic"] = new[] { "Energy", "Health" }, ["Casino"] = new[] { "Mr. Qi" }, ["Secret Woods"] = new[] { "Hardwood", "Slimes" },
        };

        private void Noi()
        {
            if (TenNoi(Game1.currentLocation.Name) is not { } en && TenNoi(Game1.currentLocation.NameOrUniqueName) is null && Game1.currentLocation.ParentBuilding?.buildingType.Value is null) return;
            en = TenNoi(Game1.currentLocation.Name) ?? TenNoi(Game1.currentLocation.NameOrUniqueName) ?? Game1.currentLocation.ParentBuilding!.buildingType.Value.Replace("Big ", "").Replace("Deluxe ", "");
            this.Them(en, "Nơi bạn đang đứng", 94);
            string? ten = this.Kho.TheoEn(en)?.Ten;
            int i = 0;
            foreach (string s in HayCan.GetValueOrDefault(en) ?? Array.Empty<string>()) this.Them(s, $"Hay cần ở {ten}", 64 - 3 * i++);
        }

        // ----- Nhiệm vụ, mùa, người mới -----

        private void NhiemVu()
        {
            int dem = 0;
            foreach (var q in Game1.player.questLog.Reverse().Where(q => !q.completed.Value).Take(4))
            {
                string cau = q.questTitle + ". " + q.questDescription + ". " + q.currentObjective;
                foreach (TrangWiki t in this.Kho.Nhac(cau).Take(3)) this.Them(t, "Nhiệm vụ: " + q.questTitle, 70 - 2 * dem++);
            }
            foreach (var d in Game1.player.team.specialOrders.Take(2))
                foreach (TrangWiki t in this.Kho.Nhac(d.GetName() + ". " + d.GetDescription()).Take(2)) this.Them(t, "Đơn đặt hàng: " + d.GetName(), 66 - 2 * dem++);
            if (dem > 0) this.Them("Quests", "Bạn đang có nhiệm vụ", 40);
        }

        private void Mua()
        {
            if (Utility.getTodaysBirthdayNPC() is { } sn) this.Them(sn.Name == "ParrotBoy" ? "Leo" : sn.Name, "Hôm nay là sinh nhật", 91);
            this.Them(Game1.season.ToString(), "Mùa này có gì", 58);
            if (Game1.currentLocation.IsLightningHere() || Game1.currentLocation.IsRainingHere() || Game1.currentLocation.IsSnowingHere() || Game1.currentLocation.IsGreenRainingHere()) this.Them("Weather", "Thời tiết hôm nay", 46);
            if (Game1.player.Stamina < Game1.player.MaxStamina * 0.25f) this.Them("Energy", "Bạn sắp hết năng lượng", 82);
            if (Game1.player.health < Game1.player.maxHealth * 0.35f) this.Them("Health", "Bạn sắp hết máu", 84);
        }

        private static readonly string[] BaiDau = { "Getting Started", "Crops", "Fishing", "Energy", "Villagers", "Friendship", "The Mines", "Tools", "Bundles", "Skills", "Festivals", "Cooking", "Crafting", "Animals" };

        private void NguoiMoi(bool trongVan)
        {
            bool moi = !trongVan || Game1.Date.TotalDays < 28;
            for (int i = 0; i < BaiDau.Length; i++) this.Them(BaiDau[i], moi ? "Nên đọc khi mới chơi" : "Hay được tra", (moi ? 45 : 25) - i);
        }

        // ===== Mục lục theo chủ đề =====

        private static readonly string[] CacChuDe =
        {
            "Crops", "Vegetables", "Fruits", "Flowers", "Fruit Trees", "Trees", "Foraging", "Fish", "Fishing Strategy", "Mining", "Minerals", "Artifacts", "Monsters", "Weapons", "Rings", "Tools", "Animals", "Artisan Goods", "Cooking", "Crafting", "Villagers", "List of All Gifts", "Marriage",
            "Festivals", "Quests", "Bundles", "Skills", "Books", "Secret Notes", "Collections", "Achievements", "Shipping", "Hats", "Footwear", "Tailoring", "Furniture", "Farm Maps", "Pelican Town", "Ginger Island", "Weather", "Television", "Perfection",
        };

        public static List<DeXuat> ChuDe(KhoWiki kho) => CacChuDe.Select(kho.TheoEn).Where(t => t != null).Select(t => new DeXuat(t!, "", "", 0)).ToList();

        // ===== Tự kiểm (bộ thử trong game gọi) =====

        /// <summary>Tên trong các bảng trên mà gói wiki không có, để phát hiện khi wiki đổi tên trang.</summary>
        internal static List<string> TenHong(KhoWiki kho) =>
            CacNoi.Values.Concat(HayCan.Values.SelectMany(x => x)).Concat(HayCan.Keys).Concat(Quai.Values).Concat(CayRung.Values).Concat(MonLe.Values).Concat(HanhDong.Values.Select(h => h.Trang)).Concat(CacLe.Select(l => l.Trang)).Concat(BaiDau).Concat(CacChuDe)
                .Distinct().Where(t => { string[] o = t.Split('#'); return kho.TheoEn(o[0]) is not { } w || o.Length > 1 && !kho.NoiDung(w).Any(d => d.Split('\x07').Skip(1).Contains(o[1])); }).ToList();
    }
}
