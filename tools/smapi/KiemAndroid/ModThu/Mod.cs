// "Mod" viết theo game PC; sau khi SMAPI Android viết lại thì chạy trên DLL Android.
using System.Reflection;
using HarmonyLib;
using System.Runtime.CompilerServices;
using Microsoft.Xna.Framework;
using StardewValley;
using StardewValley.Menus;

public static class Thu
{
    static T Trong<T>() => (T)RuntimeHelpers.GetUninitializedObject(typeof(T));

    static void La(bool d, string t)
    {
        if (!d)
            throw new Exception("SAI " + t);
    }

    static void HeldItem()
    {
        var m = Trong<ItemGrabMenu>();
        var i = new StardewValley.Object();
        m.heldItem = i;
        La(ReferenceEquals(m.heldItem, i), "heldItem");
        m.hoverAmount = 7;
        La(m.hoverAmount == 7 && Trong<ItemGrabMenu>().hoverAmount == 0, "hoverAmount");
        m.HeldItemExitBehavior = ItemExitBehavior.ReturnToMenu;
        La(m.HeldItemExitBehavior == ItemExitBehavior.ReturnToMenu && ReferenceEquals(m.heldItem, i), "exit");
    }

    static void Carpenter()
    {
        var m = Trong<CarpenterMenu>();
        La(m.Action == CarpenterMenu.CarpentryAction.None, "none");
        for (var a = CarpenterMenu.CarpentryAction.None; a <= CarpenterMenu.CarpentryAction.Upgrade; a++)
        {
            m.Action = a;
            La(m.Action == a, "action " + a);
        }
    }

    static void Grab()
    {
        var m = Trong<ItemGrabMenu>();
        m.storageSpaceTopBorderOffset = 20;
        La(m.storageSpaceTopBorderOffset == 20, "offset");
        m._transferredItemSprites = new List<ItemGrabMenu.TransferredItemSprite>();
        La(m._transferredItemSprites.Count == 0, "sprites");
    }

    static void Mau()
    {
        var c = DiscreteColorPicker.getColorFromSelection(3);
        La(c != Color.Black, "màu");
        La(DiscreteColorPicker.getSelectionFromColor(c) == 3, "số màu");
    }

    static void Nut()
    {
        var m = Trong<AnimalQueryMenu>();
        La(m.sellButton == null, "null");
        m.sellButton = new ClickableTextureComponent(new Rectangle(1, 2, 3, 4), null, new Rectangle(0, 0, 1, 1), 4f);
        La(m.sellButton.bounds.X == 1, "nút");
    }

    static void CuaHang()
    {
        var m = Trong<ShopMenu>();
        m.GetType().GetField("tabButtons").SetValue(m, Activator.CreateInstance(m.GetType().GetField("tabButtons").FieldType));
        m.tabButtons = new List<ShopMenu.ShopTabClickableTextureComponent>();
        m.forSale = new List<ISalable>();
        m.itemPriceAndStock = new Dictionary<ISalable, ItemStockInformation>();
        var a = Trong<StardewValley.Object>();
        var b = Trong<StardewValley.Object>();
        m.itemPriceAndStock[a] = null;
        m.itemPriceAndStock[b] = null;
        m.tabButtons.Add(new ShopMenu.ShopTabClickableTextureComponent(new Rectangle(0, 0, 64, 64), null, new Rectangle(0, 0, 16, 16), 4f) { Filter = _ => true });
        m.tabButtons.Add(
            new ShopMenu.ShopTabClickableTextureComponent(new Rectangle(0, 0, 64, 64), null, new Rectangle(0, 0, 16, 16), 4f) { Filter = x => ReferenceEquals(x, b) }
        );
        La(m.tabButtons.Count == 2, "thêm thẻ");
        m.repositionTabs();
        La(((System.Collections.ICollection)m.GetType().GetField("tabButtons").GetValue(m)).Count == 2, "thẻ vào menu thật");
        m.applyTab();
        La(m.forSale.Count == 2, "lọc tất cả");
        m.GetType().GetField("currentTab", (BindingFlags)52).SetValue(m, 1);
        m.applyTab();
        La(m.forSale.Count == 1 && ReferenceEquals(m.forSale[0], b), "lọc thẻ 2");
        m.UseNoTabs();
        La(m.tabButtons.Count == 0, "bỏ thẻ");
        m.UseDresserTabs();
        La(m.tabButtons.Count == 6, "tủ đồ " + m.tabButtons.Count);
    }

    static void CraftGiu()
    {
        var m = Trong<CraftingPage>();
        La(m.heldItem == null, "crafting heldItem");
    }

    // cùng cách SpaceCore vá: bản Android có thêm một tham số tùy chọn
    [HarmonyPatch(typeof(Farmer), "couldInventoryAcceptThisItem", new Type[] { typeof(Item) })]
    static class VaThemThamSo
    {
        static void Prefix(Item item) { }
    }

    [HarmonyPatch(typeof(InventoryPage), "checkHeldItem")]
    static class VaHamKhongCo
    {
        static void Prefix() { }
    }

    [HarmonyPatch(typeof(ItemGrabMenu))]
    static class VaTungHam
    {
        [HarmonyPatch("CanHaveColorPicker"), HarmonyPostfix]
        static void KhongCo() { }

        [HarmonyPatch("draw", new Type[] { typeof(Microsoft.Xna.Framework.Graphics.SpriteBatch) }), HarmonyPostfix]
        static void Co() { }
    }

    static void VaHarmony()
    {
        var a = typeof(VaThemThamSo).GetCustomAttribute<HarmonyPatch>();
        La(a != null && AccessTools.DeclaredMethod(a.info.declaringType, a.info.methodName, a.info.argumentTypes) != null, "nhãn vá thêm tham số");
        La(typeof(VaHamKhongCo).GetCustomAttribute<HarmonyPatch>() == null, "bỏ nhãn vá hàm không có");
        var m = typeof(VaTungHam).GetMethods(BindingFlags.NonPublic | BindingFlags.Static);
        La(m.First(x => x.Name == "KhongCo").GetCustomAttribute<HarmonyPatch>() == null, "bỏ từng hàm");
        La(m.First(x => x.Name == "Co").GetCustomAttribute<HarmonyPatch>() != null, "giữ hàm có thật");
        La(AccessTools.Method(typeof(Farmer), "couldInventoryAcceptThisItem", new[] { typeof(Item) }) != null, "tìm hàm thêm tham số");
        La(new Harmony("thu").Patch(null, new HarmonyMethod(typeof(VaHamKhongCo), "Prefix")) == null, "vá hàm không có thì bỏ qua");
    }

    public static string Chay()
    {
        var r = new List<string>();
        foreach (
            var m in typeof(Thu)
                .GetMethods(BindingFlags.NonPublic | BindingFlags.Static)
                .Where(m => m.GetParameters().Length == 0 && m.ReturnType == typeof(void) && !m.Name.Contains('<'))
        )
            try
            {
                m.Invoke(null, null);
                r.Add("DAT  " + m.Name);
            }
            catch (Exception e)
            {
                while (e is TargetInvocationException || e is TypeInitializationException)
                    e = e.InnerException;
                r.Add("HONG " + m.Name + ": " + e.GetType().Name + " " + e.Message + "\n" + e.StackTrace);
            }
        return string.Join("\n", r);
    }
}
