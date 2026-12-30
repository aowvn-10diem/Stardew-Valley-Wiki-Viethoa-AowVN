#if SMAPI_FOR_ANDROID
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Xml.Serialization;
using HarmonyLib;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;
using Microsoft.Xna.Framework.Graphics;
using Netcode;
using StardewModdingAPI.Android.Facades;
using StardewValley;
using StardewValley.GameData.Shops;
using StardewValley.Menus;
using StardewValley.SaveSerialization;

namespace StardewModdingAPI.Android.ModPc;

/// <summary>The desktop game's <c>CarpenterMenu.CarpentryAction</c>, in the same order.</summary>
public enum CarpentryAction { None, Demolish, Move, Paint, Upgrade }

[PcMembersOf(typeof(CarpenterMenu))]
public static class CarpenterMenuPc
{
    private static readonly FieldInfo BlueprintsField = AccessTools.Field(typeof(CarpenterMenu), "blueprints");
    private static readonly FieldInfo IndexField = AccessTools.Field(typeof(CarpenterMenu), "currentBlueprintIndex");
    private static readonly (CarpentryAction Action, FieldInfo Field)[] ActionFields =
    [
        (CarpentryAction.Demolish, AccessTools.Field(typeof(CarpenterMenu), "demolishing")),
        (CarpentryAction.Move, AccessTools.Field(typeof(CarpenterMenu), "moving")),
        (CarpentryAction.Paint, AccessTools.Field(typeof(CarpenterMenu), "painting")),
        (CarpentryAction.Upgrade, AccessTools.Field(typeof(CarpenterMenu), "upgrading"))
    ];

    public static List<CarpenterMenu.BlueprintEntry> get_Blueprints(CarpenterMenu self)
    {
        return (List<CarpenterMenu.BlueprintEntry>)BlueprintsField.GetValue(self)!;
    }

    public static CarpenterMenu.BlueprintEntry? get_Blueprint(CarpenterMenu self)
    {
        List<CarpenterMenu.BlueprintEntry>? list = get_Blueprints(self);
        int index = (int)IndexField.GetValue(self)!;
        return list != null && index >= 0 && index < list.Count
            ? list[index]
            : null; // the desktop field is null until the first blueprint is selected
    }

    public static void set_Blueprint(CarpenterMenu self, CarpenterMenu.BlueprintEntry value)
    {
        int index = get_Blueprints(self).IndexOf(value);
        if (index >= 0)
            IndexField.SetValue(self, index);
    }

    public static void SetNewActiveBlueprint(CarpenterMenu self, int index)
    {
        int count = get_Blueprints(self).Count;
        if (count == 0)
            return;

        index %= count;
        IndexField.SetValue(self, index < 0 ? index + count : index);
        self.setNewActiveBlueprint();
    }

    public static void SetNewActiveBlueprint(CarpenterMenu self, CarpenterMenu.BlueprintEntry blueprint)
    {
        set_Blueprint(self, blueprint);
        self.setNewActiveBlueprint();
    }

    public static CarpentryAction get_Action(CarpenterMenu self)
    {
        foreach ((CarpentryAction action, FieldInfo field) in ActionFields)
        {
            if ((bool)field.GetValue(self)!)
                return action;
        }
        return CarpentryAction.None;
    }

    public static void set_Action(CarpenterMenu self, CarpentryAction value)
    {
        foreach ((CarpentryAction action, FieldInfo field) in ActionFields)
            field.SetValue(self, action == value);
    }

    public static ClickableTextureComponent? get_moveButton(CarpenterMenu self) => Buttons.Upgrade(ref self.moveButton);
    public static ClickableTextureComponent? get_demolishButton(CarpenterMenu self) => Buttons.Upgrade(ref self.demolishButton);
    public static ClickableTextureComponent? get_paintButton(CarpenterMenu self) => Buttons.Upgrade(ref self.paintButton);
    public static void set_moveButton(CarpenterMenu self, ClickableTextureComponent value) => self.moveButton = value;
    public static void set_demolishButton(CarpenterMenu self, ClickableTextureComponent value) => self.demolishButton = value;
    public static void set_paintButton(CarpenterMenu self, ClickableTextureComponent value) => self.paintButton = value;
}

[PcMembersOf(typeof(CarpenterMenu.BlueprintEntry))]
public static class BlueprintEntryPc
{
    public static string get_TokenizedDisplayName(CarpenterMenu.BlueprintEntry self)
    {
        return self.Skin?.Name ?? self.Data.Name;
    }

    public static string? get_TokenizedDisplayNameForGeneralType(CarpenterMenu.BlueprintEntry self)
    {
        return self.Skin != null ? self.Skin.NameForGeneralType : self.Data.NameForGeneralType;
    }

    public static string get_DisplayNameForGeneralType(CarpenterMenu.BlueprintEntry self)
    {
        return StardewValley.TokenizableStrings.TokenParser.ParseText(get_TokenizedDisplayNameForGeneralType(self)) ?? self.DisplayName;
    }
}

[PcMembersOf(typeof(AnimalQueryMenu))]
public static class AnimalQueryMenuPc
{
    public static ClickableTextureComponent? get_moveHomeButton(AnimalQueryMenu self) => Buttons.Upgrade(ref self.moveHomeButton);
    public static ClickableTextureComponent? get_sellButton(AnimalQueryMenu self) => Buttons.Upgrade(ref self.sellButton);
    public static ClickableTextureComponent? get_allowReproductionButton(AnimalQueryMenu self) => Buttons.Upgrade(ref self.allowReproductionButton);
    public static void set_moveHomeButton(AnimalQueryMenu self, ClickableTextureComponent value) => self.moveHomeButton = value;
    public static void set_sellButton(AnimalQueryMenu self, ClickableTextureComponent value) => self.sellButton = value;
    public static void set_allowReproductionButton(AnimalQueryMenu self, ClickableTextureComponent value) => self.allowReproductionButton = value;
}

/// <summary>Handles buttons which have an icon on desktop, but are plain text buttons on Android.</summary>
internal static class Buttons
{
    /// <summary>Swap a plain button for an icon button with the same bounds and navigation, so the menu and the mod share one instance. It has no texture, so drawing it does nothing.</summary>
    public static ClickableTextureComponent? Upgrade(ref ClickableComponent? button)
    {
        if (button is null or ClickableTextureComponent)
            return (ClickableTextureComponent?)button;

        ClickableTextureComponent upgraded = new(button.name, button.bounds, button.label, "", null, new Rectangle(0, 0, 1, 1), 4f)
        {
            myID = button.myID,
            leftNeighborID = button.leftNeighborID,
            rightNeighborID = button.rightNeighborID,
            upNeighborID = button.upNeighborID,
            downNeighborID = button.downNeighborID,
            myAlternateID = button.myAlternateID,
            region = button.region,
            visible = button.visible,
            item = button.item,
            fullyImmutable = button.fullyImmutable
        };
        button = upgraded;
        return upgraded;
    }
}

[PcMembersOf(typeof(DiscreteColorPicker))]
public static class DiscreteColorPickerPc
{
    // these don't use any instance data, but are instance methods on Android
    private static readonly DiscreteColorPicker Picker = CreatePicker();

    [PcStatic]
    public static Color getColorFromSelection(int selection) => Picker.getColorFromSelection(selection);

    [PcStatic]
    public static int getSelectionFromColor(Color c) => Picker.getSelectionFromColor(c);

    private static DiscreteColorPicker CreatePicker()
    {
        // skip the constructor, which needs a loaded save
        var picker = (DiscreteColorPicker)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(DiscreteColorPicker));
        picker.totalColors = 21;
        return picker;
    }
}

[PcMembersOf(typeof(AnimalPage))]
public static class AnimalPagePc
{
    public static AnimalPage.AnimalEntry? GetSocialEntry(AnimalPage self, int index)
    {
        List<AnimalPage.AnimalEntry> entries = self.AnimalEntries;
        if (entries.Count == 0)
            return null;
        return entries[index < 0 || index >= entries.Count ? 0 : index];
    }
}

[PcMembersOf(typeof(CraftingPage))]
public static class CraftingPagePc
{
    // Android puts crafted items directly into the inventory, so nothing is ever held on the cursor
    private static readonly ExtraState<Item?> HeldItem = new();

    // ... and shows no inventory, so give mods one which can't be clicked
    private static readonly ExtraState<InventoryMenu?> Inventory = new();

    public static InventoryMenu get_inventory(CraftingPage self)
    {
        if (Inventory.Get(self, null) is not { } menu)
            Inventory.Set(self, menu = new InventoryMenu(-10000, -10000, playerInventory: true));
        return menu;
    }

    public static void set_inventory(CraftingPage self, InventoryMenu value) => Inventory.Set(self, value);

    public static Item? get_heldItem(CraftingPage self) => HeldItem.Get(self, null);

    public static void set_heldItem(CraftingPage self, Item? value)
    {
        HeldItem.Set(self, null);
        if (value != null && Game1.player.addItemToInventory(value) is { } leftover)
            Game1.createItemDebris(leftover, Game1.player.getStandingPosition(), Game1.player.FacingDirection);
    }
}

[PcMembersOf(typeof(MenuWithInventory))]
public static class MenuWithInventoryPc
{
    private static readonly ExtraState<int> HoverAmount = new();

    public static int get_hoverAmount(MenuWithInventory self) => HoverAmount.Get(self, 0);
    public static void set_hoverAmount(MenuWithInventory self, int value) => HoverAmount.Set(self, value);

    public static void receiveRightClickOnlyToolAttachments(MenuWithInventory self, int x, int y)
    {
        self.heldItem = self.inventory.rightClick(x, y, self.heldItem, playSound: true, onlyCheckToolAttachments: true);
    }
}

[PcMembersOf(typeof(InventoryMenu))]
public static class InventoryMenuPc
{
    public static void SetPosition(InventoryMenu self, int x, int y)
    {
        self.movePosition(x - self.xPositionOnScreen, y - self.yPositionOnScreen);
    }
}

[PcMembersOf(typeof(ItemGrabMenu))]
public static class ItemGrabMenuPc
{
    private static readonly ExtraState<int> TopBorderOffset = new();
    private static readonly FieldInfo SpritesField = AccessTools.Field(typeof(ItemGrabMenu), "_transferredItemSprites");

    public static int get_storageSpaceTopBorderOffset(ItemGrabMenu self) => TopBorderOffset.Get(self, 0);
    public static void set_storageSpaceTopBorderOffset(ItemGrabMenu self, int value) => TopBorderOffset.Set(self, value);

    public static List<TransferredItemSprite> get__transferredItemSprites(ItemGrabMenu self) => (List<TransferredItemSprite>)SpritesField.GetValue(self)!;
    public static void set__transferredItemSprites(ItemGrabMenu self, List<TransferredItemSprite> value) => SpritesField.SetValue(self, value);
}

[PcMembersOf(typeof(OptionsButton))]
public static class OptionsButtonPc
{
    public static void draw(OptionsButton self, SpriteBatch b, int slotX, int slotY, IClickableMenu? context) => OptionsElementRewriter.draw(self, b, slotX, slotY, context);
}

[PcMembersOf(typeof(CollectionsPage))]
public static class CollectionsPagePc
{
    public static CollectionsPage New(int x, int y, int width, int height)
    {
        return new CollectionsPage(x, y, width, height, Game1.uiViewport.Width / 1280f, Game1.uiViewport.Height / 720f, x);
    }

    public static void postWindowSizeChange(CollectionsPage self, IClickableMenu oldMenu) { }
}

[PcMembersOf(typeof(SkillsPage))]
public static class SkillsPagePc
{
    public static SkillsPage New(int x, int y, int width, int height)
    {
        return new SkillsPage(x, y, width, height, Game1.uiViewport.Width / 1280f, Game1.uiViewport.Height / 720f);
    }
}

// the desktop game copies the scroll position after resizing the window; the window can't be resized on Android
[PcMembersOf(typeof(OptionsPage))]
public static class OptionsPagePc
{
    public static void postWindowSizeChange(OptionsPage self, IClickableMenu oldMenu) { }
}

[PcMembersOf(typeof(SocialPage))]
public static class SocialPagePc
{
    public static void postWindowSizeChange(SocialPage self, IClickableMenu oldMenu) { }
}

[PcMembersOf(typeof(ISoundBank))]
public static class SoundBankPc
{
    private static readonly FieldInfo SoundBankField = AccessTools.Field(typeof(SoundBankWrapper), "soundBank");

    public static CueDefinition? GetCueDefinition(ISoundBank self, string name)
    {
        return self is SoundBankWrapper
            ? ((SoundBank)SoundBankField.GetValue(self)!).GetCueDefinition(name)
            : null; // same as the desktop DummySoundBank
    }
}

[PcMembersOf(typeof(GameWindow))]
public static class GameWindowPc
{
    public static void set_Position(GameWindow self, Point value) { }
}

[PcMembersOf(typeof(SaveGame))]
public static class SaveGamePc
{
    [PcStatic]
    public static IEnumerator<int> getLoadEnumerator(string file) => SaveGame.getLoadEnumerator(file, loadEmergencySave: false, loadBackupSave: false);

    // Android saves through generated code, so replacing a serializer has no effect (same as the existing SaveGameFacade)
    [PcStatic]
    public static XmlSerializer get_locationSerializer() => SaveSerializer.GetSerializer(typeof(GameLocation));

    [PcStatic]
    public static void set_locationSerializer(XmlSerializer value) { }

    [PcStatic]
    public static XmlSerializer get_descriptionElementSerializer() => SaveSerializer.GetSerializer(typeof(StardewValley.Quests.DescriptionElement));

    [PcStatic]
    public static void set_descriptionElementSerializer(XmlSerializer value) { }

    [PcStatic]
    public static XmlSerializer get_legacyDescriptionElementSerializer() => SaveSerializer.GetSerializer(typeof(StardewValley.SaveMigrations.SaveMigrator_1_6.LegacyDescriptionElement));

    [PcStatic]
    public static void set_legacyDescriptionElementSerializer(XmlSerializer value) { }
}

public static class NetStringPc
{
    public static string? ToValue(NetFieldBase<string, NetString>? field) => field?.Value;
}

/// <summary>Replaces <c>DeepClonerExtensions.ShallowClone</c>, which is part of the desktop game assembly.</summary>
public static class ShallowCloner
{
    private static readonly MethodInfo CloneMethod = typeof(object).GetMethod("MemberwiseClone", BindingFlags.Instance | BindingFlags.NonPublic)!;

    public static T ShallowClone<T>(T obj)
    {
        return obj is null or string
            ? obj
            : (T)CloneMethod.Invoke(obj, null)!;
    }
}
#endif
