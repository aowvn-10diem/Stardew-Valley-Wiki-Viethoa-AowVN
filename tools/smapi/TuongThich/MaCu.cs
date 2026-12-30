#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using HarmonyLib;
using Microsoft.Xna.Framework;
using Netcode;
using StardewModdingAPI.Utilities;
using StardewValley;
using StardewValley.Buffs;
using StardewValley.GameData.Crops;
using StardewValley.Menus;
using StardewValley.Network;
using StardewValley.Objects;
using StardewValley.TerrainFeatures;
using SObject = StardewValley.Object;

// Tên hàm ở đây trùng tên cũ trong game. Lớp phải công khai vì DLL của mod gọi thẳng vào.
namespace AowVN.TuongThich.MaCu
{
    /// <summary>Kiểu Net cũ dựng tạm quanh giá trị mới: mod đọc được, mod ghi vào thì chuyển tiếp sang chỗ thật.</summary>
    internal static class Bac
    {
        public static NetInt So(int v, Action<int>? ghi = null)
        {
            var n = new NetInt(v);
            if (ghi != null) n.fieldChangeEvent += (_, _, moi) => ghi(moi);
            return n;
        }

        /// <summary>Mã vật phẩm: số ở bản cũ, chữ ở bản 1.6. Mã chữ của mod mới không có số tương ứng thì trả -1.</summary>
        public static int Ma(string? s) => int.TryParse(s, out int v) ? v : -1;

        public static NetInt SoTuChu(NetString s) => So(Ma(s.Value), v => s.Value = v.ToString());

        public static NetIntList Ds(IEnumerable<int> goc, Action<int> them, Action<int> bo)
        {
            var l = new NetIntList();
            foreach (int v in goc) l.Add(v);
            int[] cu = l.ToArray();
            void Doi()
            {
                int[] nay = l.ToArray();
                foreach (int v in nay.Except(cu)) them(v);
                foreach (int v in cu.Except(nay)) bo(v);
                cu = nay;
            }
            l.OnElementChanged += (_, _, _, _) => Doi();
            l.OnArrayReplaced += (_, _, _) => Doi();
            return l;
        }

        public static NetIntList DsMa(ICollection<string> goc) => Ds(goc.Select(Ma).Where(v => v >= 0), v => goc.Add(v.ToString()), v => goc.Remove(v.ToString()));

        public static NetStringList DsChu(ICollection<string> goc)
        {
            var l = new NetStringList();
            foreach (string v in goc) l.Add(v);
            string[] cu = l.ToArray();
            void Doi()
            {
                string[] nay = l.Where(x => x != null).ToArray();
                foreach (string v in nay.Except(cu)) goc.Add(v);
                foreach (string v in cu.Except(nay)) goc.Remove(v);
                cu = nay;
            }
            l.OnElementChanged += (_, _, _, _) => Doi();
            l.OnArrayReplaced += (_, _, _) => Doi();
            return l;
        }

        private static readonly string[] Troi = { "Sun", "Rain", "Wind", "Storm", "Festival", "Snow", "Wedding", "GreenRain" };
        public static int SoTroi(string? s) => Math.Max(0, Array.IndexOf(Troi, s));
        public static string TenTroi(int v) => v >= 0 && v < Troi.Length ? Troi[v] : "Sun";
    }

    [Cu("StardewValley.Crop")]
    public static class CropCu
    {
        public static NetInt get_regrowAfterHarvest(Crop c) => Bac.So(c.GetData()?.RegrowDays ?? -1);
        public static NetInt get_harvestMethod(Crop c) => Bac.So(c.GetHarvestMethod() == HarvestMethod.Scythe ? 1 : 0);
        public static NetInt get_indexOfHarvest(Crop c) => Bac.SoTuChu(c.indexOfHarvest);
    }

    [Cu("StardewValley.FarmerSprite")]
    public static class FarmerSpriteCu { public static void setOwner(FarmerSprite s, Farmer f) => s.SetOwner(f); }

    [Cu("StardewValley.Fence")]
    public static class FenceCu { public static NetInt get_whichType(Fence f) => Bac.So(f.ItemId switch { "322" => 1, "323" => 2, "324" => 3, "325" => 4, "298" => 5, _ => 1 }); }

    [Cu("StardewValley.TerrainFeatures.Flooring")]
    public static class FlooringCu
    {
        public static NetInt get_whichFloor(Flooring f) => Bac.SoTuChu(f.whichFloor);
        public static Flooring TaoMoi(int loai) => new(loai.ToString());
    }

    [Cu("StardewValley.TerrainFeatures.HoeDirt")]
    public static class HoeDirtCu { public static NetInt get_fertilizer(HoeDirt h) => Bac.So(Math.Max(0, Bac.Ma(h.fertilizer.Value?.Replace("(O)", ""))), v => h.fertilizer.Value = v > 0 ? "(O)" + v : null); }

    [Cu("StardewValley.Torch")]
    public static class TorchCu { public static Torch TaoMoi(Vector2 o, int sl) => new(sl) { TileLocation = o }; }

    [Cu("StardewValley.Farm")]
    public static class FarmCu
    {
        public static Rectangle GetHouseRect(Farm f) { Point p = f.GetMainFarmHouseEntry(); return new Rectangle(p.X - 5, p.Y - 3, 9, 6); }
        public static NetCollection<Item> getShippingBin(Farm f, Farmer ai) => FarmerCu.Thung((IList<Item>)f.getShippingBin(ai));
    }

    [Cu("StardewValley.Farmer")]
    public static class FarmerCu
    {
        public static NetIntList get_professions(Farmer f) => Bac.Ds(f.professions, v => f.professions.Add(v), v => f.professions.Remove(v));
        public static NetIntList get_achievements(Farmer f) => Bac.Ds(f.achievements, v => f.achievements.Add(v), v => f.achievements.Remove(v));
        public static NetIntList get_eventsSeen(Farmer f) => Bac.DsMa(f.eventsSeen);
        public static NetIntList get_dialogueQuestionsAnswered(Farmer f) => Bac.DsMa(f.dialogueQuestionsAnswered);
        public static NetIntList get_songsHeard(Farmer f) => Bac.DsMa(f.songsHeard);
        public static NetStringList get_mailReceived(Farmer f) => Bac.DsChu(f.mailReceived);
        public static NetInt get_shirt(Farmer f) => Bac.SoTuChu(f.shirt);
        public static NetInt get_pants(Farmer f) => Bac.SoTuChu(f.pants);
        public static int get_whichPetBreed(Farmer f) => Math.Max(0, Bac.Ma(f.whichPetBreed));
        public static void set_whichPetBreed(Farmer f, int v) => f.whichPetBreed = v.ToString();
        public static bool get_catPerson(Farmer f) => f.whichPetType == "Cat";
        public static void set_catPerson(Farmer f, bool v) => f.whichPetType = v ? "Cat" : "Dog";

        public static NetIntIntArrayDictionary get_fishCaught(Farmer f)
        {
            var d = new NetIntIntArrayDictionary();
            foreach (var p in f.fishCaught.Pairs)
                if (int.TryParse(p.Key.Replace("(O)", ""), out int ma)) d.TryAdd(ma, p.Value);
            d.OnValueAdded += (k, v) => f.fishCaught["(O)" + k] = v;
            return d;
        }

        public static void shippedBasic(Farmer f, int ma, int sl) => f.shippedBasic(ma.ToString(), sl);

        public static Item? removeItemFromInventory(Farmer f, int o)
        {
            if (o < 0 || o >= f.Items.Count) return null;
            Item i = f.Items[o];
            f.Items[o] = null;
            return i;
        }

        public static bool checkForQuestComplete(Farmer f, NPC n, int so1, int so2, Item vat, string chu, int loai, int loaiThem, bool xem)
            => f.NotifyQuests(q => (loai < 0 || q.questType.Value == loai || q.questType.Value == loaiThem) && loai switch
            {
                1 or 4 when n != null && so1 != -1 => false,
                5 => n != null && q.OnNpcSocialized(n, xem),
                3 or 9 when n != null && vat != null => q.OnItemOfferedToNpc(n, vat, xem),
                3 or 9 or 10 when vat != null => q.OnItemReceived(vat, so2 > 0 ? so2 : vat.Stack, xem),
                7 => so1 >= 0 && q.OnFishCaught(so1.ToString(), Math.Max(1, so2), -1, xem),
                8 => chu != null && q.OnBuildingExists(chu, xem),
                _ => false,
            });

        internal static NetCollection<Item> Thung(IList<Item> goc)
        {
            var c = new NetCollection<Item>();
            foreach (Item i in goc) if (i != null) c.Add(i);
            c.OnValueAdded += i => goc.Add(i);
            c.OnValueRemoved += i => goc.Remove(i);
            return c;
        }

        public static NetCollection<Item> get_personalShippingBin(Farmer f) => Thung(f.personalShippingBin.Value);

        // Chỉ số cộng thêm: bản 1.6 tính lại từ bùa mỗi lần đọc, nên phần mod cộng vào được giữ trong một bùa ẩn.
        public static int get_immunity(Farmer f) => f.buffs.Immunity;
        public static void set_immunity(Farmer f, int v) => ChiSo.Cong(f, e => e.Immunity, v - f.buffs.Immunity);
        public static int get_resilience(Farmer f) => f.buffs.Defense;
        public static void set_resilience(Farmer f, int v) => ChiSo.Cong(f, e => e.Defense, v - f.buffs.Defense);
        public static int get_attack(Farmer f) => f.buffs.Attack;
        public static void set_attack(Farmer f, int v) => ChiSo.Cong(f, e => e.Attack, v - f.buffs.Attack);
        public static float get_attackIncreaseModifier(Farmer f) => f.buffs.AttackMultiplier;
        public static void set_attackIncreaseModifier(Farmer f, float v) => ChiSo.Cong(f, e => e.AttackMultiplier, v - f.buffs.AttackMultiplier);
        public static float get_critChanceModifier(Farmer f) => f.buffs.CriticalChanceMultiplier;
        public static void set_critChanceModifier(Farmer f, float v) => ChiSo.Cong(f, e => e.CriticalChanceMultiplier, v - f.buffs.CriticalChanceMultiplier);
        public static float get_critPowerModifier(Farmer f) => f.buffs.CriticalPowerMultiplier;
        public static void set_critPowerModifier(Farmer f, float v) => ChiSo.Cong(f, e => e.CriticalPowerMultiplier, v - f.buffs.CriticalPowerMultiplier);
        public static float get_knockbackModifier(Farmer f) => f.buffs.KnockbackMultiplier;
        public static void set_knockbackModifier(Farmer f, float v) => ChiSo.Cong(f, e => e.KnockbackMultiplier, v - f.buffs.KnockbackMultiplier);
        public static float get_weaponPrecisionModifier(Farmer f) => f.buffs.WeaponPrecisionMultiplier;
        public static void set_weaponPrecisionModifier(Farmer f, float v) => ChiSo.Cong(f, e => e.WeaponPrecisionMultiplier, v - f.buffs.WeaponPrecisionMultiplier);
        public static float get_weaponSpeedModifier(Farmer f) => f.buffs.WeaponSpeedMultiplier;
        public static void set_weaponSpeedModifier(Farmer f, float v) => ChiSo.Cong(f, e => e.WeaponSpeedMultiplier, v - f.buffs.WeaponSpeedMultiplier);
        public static void set_MagneticRadius(Farmer f, int v) => ChiSo.Cong(f, e => e.MagneticRadius, v - f.MagneticRadius);
        public static void set_MaxStamina(Farmer f, int v) => f.maxStamina.Value += v - f.MaxStamina;
        public static NetInt get_addedLuckLevel(Farmer f) => ChiSo.Cap(f, f.buffs.LuckLevel, e => e.LuckLevel);
        public static NetInt get_addedCombatLevel(Farmer f) => ChiSo.Cap(f, f.buffs.CombatLevel, e => e.CombatLevel);
        public static NetInt get_addedFarmingLevel(Farmer f) => ChiSo.Cap(f, f.buffs.FarmingLevel, e => e.FarmingLevel);
        public static NetInt get_addedFishingLevel(Farmer f) => ChiSo.Cap(f, f.buffs.FishingLevel, e => e.FishingLevel);
        public static NetInt get_addedForagingLevel(Farmer f) => ChiSo.Cap(f, f.buffs.ForagingLevel, e => e.ForagingLevel);
        public static NetInt get_addedMiningLevel(Farmer f) => ChiSo.Cap(f, f.buffs.MiningLevel, e => e.MiningLevel);
    }

    internal static class ChiSo
    {
        private const string Ma = "AowVN.TuongThich.ChiSoCu";
        private static readonly ConditionalWeakTable<Farmer, BuffEffects> Giu = new();

        public static NetInt Cap(Farmer f, int nay, Func<BuffEffects, NetFloat> o) => Bac.So(nay, v => { Cong(f, o, v - nay); nay = v; });

        public static void Cong(Farmer f, Func<BuffEffects, NetFloat> o, float them)
        {
            if (Math.Abs(them) < 0.0001f) return;
            BuffEffects e = Giu.GetOrCreateValue(f);
            o(e).Value += them;
            Dat(f);
        }

        /// <summary>Qua ngày game xóa hết bùa, trong khi mod cũ tưởng số mình cộng vẫn còn.</summary>
        public static void Dat(Farmer f)
        {
            if (!Giu.TryGetValue(f, out BuffEffects? e)) return;
            f.buffs.Remove(Ma);
            if (!e.HasAnyValue()) return;
            var cong = new BuffEffects();
            cong.Add(e);
            f.buffs.Apply(new Buff(Ma, duration: Buff.ENDLESS, effects: cong, displayName: "") { visible = false });
        }

        public static void Quen() => Giu.Clear();
    }

    [Cu("StardewValley.Objects.CombinedRing")]
    public static class CombinedRingCu { public static CombinedRing TaoMoi(int ma) => new(); }

    [Cu("StardewValley.Objects.Chest")]
    public static class ChestCu
    {
        public static NetObjectList<Item> GetItemsForPlayer(Chest c, long ai) => DsVat(c.GetItemsForPlayer(ai));

        private static NetObjectList<Item> DsVat(IList<Item> goc)
        {
            var l = new NetObjectList<Item>();
            foreach (Item i in goc) l.Add(i);
            void Doi()
            {
                for (int i = 0; i < l.Count; i++)
                    if (i >= goc.Count) goc.Add(l[i]);
                    else if (!ReferenceEquals(goc[i], l[i])) goc[i] = l[i];
                while (goc.Count > l.Count) goc.RemoveAt(goc.Count - 1);
            }
            l.OnElementChanged += (_, _, _, _) => Doi();
            l.OnArrayReplaced += (_, _, _) => Doi();
            return l;
        }
    }

    [Cu("StardewValley.Characters.Pet")]
    public static class PetCu { public static NetInt get_whichBreed(StardewValley.Characters.Pet p) => Bac.SoTuChu(p.whichBreed); }

    [Cu("StardewValley.Objects.Hat")]
    public static class HatCu { public static NetInt get_which(Hat h) => Bac.So(Bac.Ma(h.ItemId)); }

    [Cu("StardewValley.Objects.Clothing")]
    public static class ClothingCu { public static NetInt get_clothesType(Clothing c) => Bac.So((int)c.clothesType.Value, v => c.clothesType.Value = (Clothing.ClothesType)v); }

    [Cu("StardewValley.NPC")]
    public static class NpcCu
    {
        public static NetInt get_gender(NPC n) => Bac.So((int)n.Gender, v => n.Gender = (Gender)v);
        public static bool canReceiveThisItemAsGift(NPC n, Item i) => i is SObject o && n.CanReceiveGifts() && o.canBeGivenAsGift();
    }

    [Cu("StardewValley.Object")]
    public static class ObjectCu
    {
        public static bool canBePlacedHere(SObject o, GameLocation l, Vector2 cho) => o.canBePlacedHere(l, cho);
        public static bool isWildTreeSeed(int ma) => SObject.isWildTreeSeed(ma.ToString());
        public static int get_quality(SObject o) => o.Quality;
        public static void set_quality(SObject o, int v) => o.Quality = v;
        public static Vector2 get_tileLocation(SObject o) => o.TileLocation;
        public static void set_tileLocation(SObject o, Vector2 v) => o.TileLocation = v;
    }

    [Cu("StardewValley.Item")]
    public static class ItemCu
    {
        public static void set_DisplayName(Item i, string ten) { if (i is SObject o) o.displayName = ten; }
        public static void _GetOneFrom(Item i, Item tu) => AccessTools.Method(typeof(Item), "GetOneCopyFrom")?.Invoke(i, new object[] { tu });
    }

    [Cu("StardewValley.Objects.IndoorPot")]
    public static class IndoorPotCu
    {
        public static bool performToolAction(IndoorPot p, Tool t, GameLocation l) => p.performToolAction(t);
        public static void DayUpdate(IndoorPot p, GameLocation l) => p.DayUpdate();
        public static void updateWhenCurrentLocation(IndoorPot p, GameTime t, GameLocation l) => p.updateWhenCurrentLocation(t);
    }

    [Cu("StardewValley.TemporaryAnimatedSprite")]
    public static class TemporaryAnimatedSpriteCu
    {
        private static int Dem;
        public static bool get_light(TemporaryAnimatedSprite s) => s.lightId != null;
        public static void set_light(TemporaryAnimatedSprite s, bool v) => s.lightId = v ? s.lightId ?? "AowVN.TuongThich.Den" + ++Dem : null;
    }

    /// <summary>1.6 đổi danh sách hình động sang kiểu riêng. Mod cũ nhận một bản chép, phần nó thêm hay bớt được chuyển sang danh sách thật ở nhịp kế tiếp.</summary>
    internal static class HinhDong
    {
        private static readonly List<(GameLocation Cho, List<TemporaryAnimatedSprite> Ds, TemporaryAnimatedSprite[] Cu)> Doi = new();

        public static List<TemporaryAnimatedSprite> Lay(GameLocation l)
        {
            Chuyen();
            var ds = new List<TemporaryAnimatedSprite>();
            foreach (TemporaryAnimatedSprite s in l.temporarySprites) ds.Add(s);
            Doi.Add((l, ds, ds.ToArray()));
            return ds;
        }

        public static void Chuyen()
        {
            foreach (var (cho, ds, cu) in Doi)
            {
                foreach (TemporaryAnimatedSprite s in ds.Except(cu)) cho.temporarySprites.Add(s);
                foreach (TemporaryAnimatedSprite s in cu.Except(ds)) cho.temporarySprites.Remove(s);
            }
            Doi.Clear();
        }
    }

    [Cu("StardewValley.GameLocation")]
    public static class GameLocationCu
    {
        public static bool isTemp(GameLocation l) => l.IsTemporary;
        public static List<TemporaryAnimatedSprite> get_TemporarySprites(GameLocation l) => HinhDong.Lay(l);
        public static List<TemporaryAnimatedSprite> get_temporarySprites(GameLocation l) => HinhDong.Lay(l);
        public static int checkEventPrecondition(GameLocation l, string dk) => Bac.Ma(l.checkEventPrecondition(dk));
        /// <summary>Bản cũ trả số vùng nước, 1.6 đổi sang mã chữ. Mod cũ chỉ dùng để phân biệt sông với hồ ở Rừng Tuyết Tùng.</summary>
        public static int getFishingLocation(GameLocation l, Vector2 o) => l.TryGetFishAreaForTile(o, out string ma, out _) ? ma switch { "River" => 0, "Lake" => 1, _ => -1 } : -1;
        public static LocationContextCu GetLocationContext(GameLocation l) => l.InIslandContext() ? LocationContextCu.Island : LocationContextCu.Default;
    }

    public enum LocationContextCu { Default, Island }

    [Cu("StardewValley.Network.NetWorldState"), Cu("StardewValley.Network.IWorldState")]
    public static class NetWorldStateCu
    {
        public static int get_WeatherForTomorrow(NetWorldState s) => Bac.SoTroi(s.WeatherForTomorrow);
        public static LocationWeather GetWeatherForLocation(NetWorldState s, LocationContextCu c) => s.GetWeatherForLocation(c.ToString());
    }

    [Cu("StardewValley.Network.LocationWeather"), Cu("LocationWeather")]
    public static class LocationWeatherCu { public static NetInt get_weatherForTomorrow(LocationWeather w) => Bac.So(Bac.SoTroi(w.WeatherForTomorrow), v => w.WeatherForTomorrow = Bac.TenTroi(v)); }

    [Cu("StardewValley.Utility")]
    public static class UtilityCu
    {
        public static bool IsDesertLocation(GameLocation l) => l.InDesertContext();
        public static NPC getRandomTownNPC(Random r, int lech) => Utility.getRandomTownNPC(r);
    }

    [Cu("StardewValley.Game1")]
    public static class Game1Cu
    {
        public static int get_weatherForTomorrow() => Bac.SoTroi(Game1.weatherForTomorrow);
        public static void set_weatherForTomorrow(int v) => Game1.weatherForTomorrow = Bac.TenTroi(v);
        public static int getWeatherModificationsForDate(WorldDate d, int v) => Bac.SoTroi(Game1.getWeatherModificationsForDate(d, Bac.TenTroi(v)));
        public static double get_dailyLuck() => Game1.player.DailyLuck;
        public static int get_currentSongIndex() => -1;
        public static void set_currentSongIndex(int v) { }

        /// <summary>1.6 giữ đèn theo mã chữ. Mod cũ nhận một bản chép, đèn nó thêm hay bớt được chuyển sang danh sách thật.</summary>
        public static HashSet<LightSource> get_currentLightSources()
        {
            Den();
            DenCu = Game1.currentLightSources.Values.ToArray();
            return DenMoi = new HashSet<LightSource>(DenCu);
        }
        private static LightSource[] DenCu = Array.Empty<LightSource>();
        private static HashSet<LightSource>? DenMoi;
        internal static void Den()
        {
            if (DenMoi == null) return;
            foreach (LightSource d in DenMoi) if (!DenCu.Contains(d)) Game1.currentLightSources[d.Id ?? "AowVN.TuongThich.Den" + d.GetHashCode()] = d;
            foreach (LightSource d in DenCu) if (!DenMoi.Contains(d)) foreach (string k in Game1.currentLightSources.Where(p => p.Value == d).Select(p => p.Key).ToArray()) Game1.currentLightSources.Remove(k);
            DenMoi = null;
        }

        // Dữ liệu vật phẩm kiểu cũ, mỗi dòng một chuỗi ngăn bằng dấu gạch chéo. Chỉ đọc.
        public static IDictionary<int, string> get_objectInformation() => Nho(ref Vat, Game1.objectData, () => Game1.objectData.Where(p => int.TryParse(p.Key, out _)).ToDictionary(p => int.Parse(p.Key),
            p => $"{p.Value.Name}/{p.Value.Price}/{p.Value.Edibility}/{p.Value.Type}{(p.Value.Category != 0 ? " " + p.Value.Category : "")}/{Chu(p.Value.DisplayName)}/{Chu(p.Value.Description)}"));
        public static IDictionary<int, string> get_bigCraftablesInformation() => Nho(ref Lon, Game1.bigCraftableData, () => Game1.bigCraftableData.Where(p => int.TryParse(p.Key, out _)).ToDictionary(p => int.Parse(p.Key),
            p => $"{p.Value.Name}/{p.Value.Price}/-300/Crafting -9/{Chu(p.Value.Description)}/{(p.Value.CanBePlacedOutdoors ? "true" : "false")}/{(p.Value.CanBePlacedIndoors ? "true" : "false")}/{p.Value.Fragility}/{Chu(p.Value.DisplayName)}"));

        private static (object? Goc, IDictionary<int, string>? Ds) Vat, Lon;
        private static IDictionary<int, string> Nho(ref (object? Goc, IDictionary<int, string>? Ds) o, object goc, Func<IDictionary<int, string>> lam)
        {
            if (!ReferenceEquals(o.Goc, goc) || o.Ds == null) o = (goc, lam());
            return o.Ds;
        }
        private static string Chu(string s) => (StardewValley.TokenizableStrings.TokenParser.ParseText(s) ?? "").Replace('/', ' ');
    }

    [Cu("StardewModdingAPI.Utilities.SDate")]
    public static class SDateCu { public static string get_Season(SDate d) => d.SeasonKey; }

    [Cu("StardewValley.Menus.ShopMenu")]
    public static class ShopMenuCu
    {
        /// <summary>Bảng giá cũ: giá, số lượng, mã đồ đổi, số đồ đổi. Chỉ đọc: mod sửa bảng này thì cửa hàng không đổi theo.</summary>
        public static Dictionary<ISalable, int[]> get_itemPriceAndStock(ShopMenu m) => m.itemPriceAndStock.ToDictionary(p => p.Key, p => p.Value.TradeItem == null ? new[] { p.Value.Price, p.Value.Stock }
            : new[] { p.Value.Price, p.Value.Stock, Bac.Ma(p.Value.TradeItem.Replace("(O)", "")), p.Value.TradeItemCount ?? 5 });
        /// <summary>1.6 chỉ còn giữ tấm chân dung, tên tệp hình là tên nhân vật.</summary>
        public static NPC? get_portraitPerson(ShopMenu m) => m.portraitTexture?.Name?.Replace('\\', '/') is { } t && t.StartsWith("Portraits/", StringComparison.OrdinalIgnoreCase) ? Game1.getCharacterFromName(t[10..], false) : null;
    }

    [Cu("StardewValley.CraftingRecipe")]
    public static class CraftingRecipeCu { public static void consumeIngredients(CraftingRecipe r, List<Chest> ruong) => r.consumeIngredients(ruong?.Select(c => (StardewValley.Inventories.IInventory)c.Items).ToList()); }

#if !ANDROID
    [Cu("StardewValley.BluePrint"), Cu("StardewValley.Menus.CarpenterMenu/BlueprintEntry")]
    public static class BluePrintCu
    {
        public static int get_daysToConstruct(CarpenterMenu.BlueprintEntry b) => b.BuildDays;
        public static void set_daysToConstruct(CarpenterMenu.BlueprintEntry b, int v) { if (b.Skin != null) b.Skin.BuildDays = v; b.Data.BuildDays = v; }
        public static int get_moneyRequired(CarpenterMenu.BlueprintEntry b) => b.BuildCost;
        public static void set_moneyRequired(CarpenterMenu.BlueprintEntry b, int v) { if (b.Skin != null) b.Skin.BuildCost = v; b.Data.BuildCost = v; }
        public static string get_displayName(CarpenterMenu.BlueprintEntry b) => b.DisplayName;
        public static string get_name(CarpenterMenu.BlueprintEntry b) => b.Id;
        public static Dictionary<int, int> get_itemsRequired(CarpenterMenu.BlueprintEntry b) => (b.BuildMaterials ?? new()).Where(x => Bac.Ma(x.ItemId.Replace("(O)", "")) >= 0).ToDictionary(x => Bac.Ma(x.ItemId.Replace("(O)", "")), x => x.Amount);
    }

    [Cu("StardewValley.Menus.CarpenterMenu")]
    public static class CarpenterMenuCu
    {
        private static void Dat(CarpenterMenu m, CarpenterMenu.CarpentryAction a, bool v) { if (v) m.Action = a; else if (m.Action == a) m.Action = CarpenterMenu.CarpentryAction.None; }
        public static bool get_demolishing(CarpenterMenu m) => m.Action == CarpenterMenu.CarpentryAction.Demolish;
        public static void set_demolishing(CarpenterMenu m, bool v) => Dat(m, CarpenterMenu.CarpentryAction.Demolish, v);
        public static bool get_moving(CarpenterMenu m) => m.Action == CarpenterMenu.CarpentryAction.Move;
        public static void set_moving(CarpenterMenu m, bool v) => Dat(m, CarpenterMenu.CarpentryAction.Move, v);
        public static bool get_painting(CarpenterMenu m) => m.Action == CarpenterMenu.CarpentryAction.Paint;
        public static void set_painting(CarpenterMenu m, bool v) => Dat(m, CarpenterMenu.CarpentryAction.Paint, v);
        public static bool get_upgrading(CarpenterMenu m) => m.Action == CarpenterMenu.CarpentryAction.Upgrade;
        public static void set_upgrading(CarpenterMenu m, bool v) => Dat(m, CarpenterMenu.CarpentryAction.Upgrade, v);
    }
#endif
}
