#if SMAPI_FOR_ANDROID
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using Microsoft.Xna.Framework;
using StardewModdingAPI.Android.Facades;
using StardewValley;
using StardewValley.Menus;
using StardewValley.Objects;

namespace StardewModdingAPI.Android.ModPc;

/// <summary>Lets mods set the filter tabs of a shop menu. The Android menu has tabs, but only filters by a few hardcoded shop IDs.</summary>
[HarmonyPatch]
internal static class ShopMenuTabs
{
    private static readonly ExtraState<List<ShopTabClickableTextureComponentFacade>> Tabs = new();
    private static readonly FieldInfo CurrentTabField = AccessTools.Field(typeof(ShopMenu), "currentTab");
    private static readonly FieldInfo IsCatalogueField = AccessTools.Field(typeof(ShopMenu), "_isCatalogue");
    private static readonly FieldInfo IsStorageShopField = AccessTools.Field(typeof(ShopMenu), "_isStorageShop");
    private static readonly MethodInfo LayoutMethod = AccessTools.Method(typeof(ShopMenu), "initialiseMobileLayout");
    private static readonly MethodInfo RebuildButtonsMethod = AccessTools.Method(typeof(ShopMenu), "rebuildSaleButtons");
    private static readonly MethodInfo SetCurrentItemMethod = AccessTools.Method(typeof(ShopMenu), "setCurrentItem", [typeof(int)]);
    private static readonly MethodInfo SetScrollBarMethod = AccessTools.Method(typeof(ShopMenu), "setScrollBarToCurrentIndex");

    public static List<ShopTabClickableTextureComponentFacade> Get(ShopMenu menu)
    {
        if (Tabs.TryGet(menu, out var tabs))
            return tabs;

        // copy the menu's own tabs with their filters, so a mod can add to them
        tabs = CreateDefaultTabs(menu);
        Tabs.Set(menu, tabs);
        return tabs;
    }

    public static void Set(ShopMenu menu, List<ShopTabClickableTextureComponentFacade>? tabs)
    {
        Tabs.Set(menu, tabs ?? new());
        CurrentTabField.SetValue(menu, 0);
    }

    public static ShopMenu.OnPurchaseDelegate? ToOnPurchase(Func<ISalable, Farmer, int, bool>? onPurchase)
    {
        return onPurchase != null
            ? (item, who, countTaken, _) => onPurchase(item, who, countTaken)
            : null;
    }

    public static List<ShopTabClickableTextureComponentFacade> CreateDresserTabs()
    {
        return
        [
            CreateTab(0, new Rectangle(0, 48, 16, 16), _ => true),
            CreateTab(1, new Rectangle(16, 48, 16, 16), item => item is Item { Category: SObjectCategory.Hat }),
            CreateTab(2, new Rectangle(32, 48, 16, 16), item => item is Clothing clothing && clothing.clothesType.Value == Clothing.ClothesType.SHIRT),
            CreateTab(3, new Rectangle(48, 48, 16, 16), item => item is Clothing clothing && clothing.clothesType.Value == Clothing.ClothesType.PANTS),
            CreateTab(4, new Rectangle(0, 64, 16, 16), item => item is Item { Category: SObjectCategory.Boots }),
            CreateTab(5, new Rectangle(16, 64, 16, 16), item => item is Item { Category: SObjectCategory.Ring })
        ];
    }

    private static class SObjectCategory
    {
        public const int Hat = -95;
        public const int Ring = -96;
        public const int Boots = -97;
    }

    private static ShopTabClickableTextureComponentFacade CreateTab(int index, Rectangle sourceRect, Func<ISalable, bool> filter)
    {
        return new ShopTabClickableTextureComponentFacade(new Rectangle(0, 0, 64, 64), Game1.mouseCursors2, sourceRect, 4f)
        {
            myID = 99999 + index,
            upNeighborID = -99998,
            downNeighborID = -99998,
            rightNeighborID = 3546,
            Filter = filter
        };
    }

    /// <summary>Copy the tabs created by the game. Each filter keeps whichever items the game shows for that tab.</summary>
    private static List<ShopTabClickableTextureComponentFacade> CreateDefaultTabs(ShopMenu menu)
    {
        List<ShopTabClickableTextureComponentFacade> tabs = new();
        if (menu.tabButtons.Count == 0)
            return tabs;

        int previousTab = (int)CurrentTabField.GetValue(menu)!;
        List<ISalable> previousItems = menu.forSale;
        for (int i = 0; i < menu.tabButtons.Count; i++)
        {
            CurrentTabField.SetValue(menu, i);
            menu.forSale = new List<ISalable>();
            menu.applyTab();
            HashSet<ISalable> shown = new(menu.forSale, ReferenceEqualityComparer.Instance);

            ClickableTextureComponent from = menu.tabButtons[i];
            tabs.Add(new ShopTabClickableTextureComponentFacade(from.bounds, from.texture, from.sourceRect, from.scale)
            {
                myID = from.myID,
                upNeighborID = from.upNeighborID,
                downNeighborID = from.downNeighborID,
                rightNeighborID = from.rightNeighborID,
                Filter = shown.Contains
            });
        }

        CurrentTabField.SetValue(menu, previousTab);
        menu.forSale = previousItems;
        return tabs;
    }

    /// <summary>Show the mod's tabs in place of the game's.</summary>
    [HarmonyPrefix]
    [HarmonyPatch(typeof(ShopMenu), nameof(ShopMenu.repositionTabs))]
    private static void BeforeRepositionTabs(ShopMenu __instance)
    {
        if (!Tabs.TryGet(__instance, out var tabs))
            return;

        // the list may have been changed in place by the mod
        if (!__instance.tabButtons.SequenceEqual(tabs))
            __instance.tabButtons = tabs.ConvertAll(tab => (ClickableTextureComponent)tab);

        // make room for the tabs beside the item list
        if (!(bool)IsStorageShopField.GetValue(__instance)! && (bool)IsCatalogueField.GetValue(__instance)! != tabs.Count > 0)
        {
            IsCatalogueField.SetValue(__instance, tabs.Count > 0);
            LayoutMethod.Invoke(__instance, null);
            RebuildButtonsMethod.Invoke(__instance, null);
        }
    }

    /// <summary>Filter the items using the mod's tabs.</summary>
    [HarmonyPrefix]
    [HarmonyPatch(typeof(ShopMenu), nameof(ShopMenu.applyTab))]
    private static bool BeforeApplyTab(ShopMenu __instance)
    {
        if (!Tabs.TryGet(__instance, out var tabs) || tabs.Count == 0)
            return true;

        int index = (int)CurrentTabField.GetValue(__instance)!;
        Func<ISalable, bool>? filter = index >= 0 && index < tabs.Count
            ? tabs[index].Filter
            : null;
        __instance.forSale = __instance.itemPriceAndStock.Keys.Where(item => filter is null || filter(item)).ToList();
        __instance.currentItemIndex = 0;
        SetCurrentItemMethod.Invoke(__instance, [0]);
        SetScrollBarMethod.Invoke(__instance, null);
        return false;
    }
}
#endif
