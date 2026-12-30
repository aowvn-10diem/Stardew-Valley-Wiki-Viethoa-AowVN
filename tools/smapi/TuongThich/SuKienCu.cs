#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.Menus;

// Sự kiện của SMAPI 2 (trước 11/2018), SMAPI 3 đã bỏ. Tên lớp, tên sự kiện giữ y như cũ vì VaMaCu chỉ đổi tên không gian của lớp trong DLL của mod.
namespace AowVN.TuongThich.SuKienCu
{
    public class EventArgsClickableMenuChanged : EventArgs { public IClickableMenu? NewMenu { get; init; } public IClickableMenu? PriorMenu { get; init; } }
    public class EventArgsClickableMenuClosed : EventArgs { public IClickableMenu? PriorMenu { get; init; } }
    public class EventArgsIntChanged : EventArgs { public int NewInt { get; init; } public int PriorInt { get; init; } }
    public class EventArgsStringChanged : EventArgs { public string? NewString { get; init; } public string? PriorString { get; init; } }
    public class EventArgsCurrentLocationChanged : EventArgs { public GameLocation? NewLocation { get; init; } public GameLocation? PriorLocation { get; init; } }
    public class EventArgsPlayerWarped : EventArgs { public GameLocation? NewLocation { get; init; } public GameLocation? PriorLocation { get; init; } }
    public class EventArgsKeyPressed : EventArgs { public Keys KeyPressed { get; init; } }
    public class EventArgsControllerButtonPressed : EventArgs { public PlayerIndex PlayerIndex { get; init; } public Buttons ButtonPressed { get; init; } }
    public class EventArgsControllerButtonReleased : EventArgs { public PlayerIndex PlayerIndex { get; init; } public Buttons ButtonReleased { get; init; } }
    public class EventArgsMouseStateChanged : EventArgs { public MouseState PriorState { get; init; } public MouseState NewState { get; init; } public Point PriorPosition => new(this.PriorState.X, this.PriorState.Y); public Point NewPosition => new(this.NewState.X, this.NewState.Y); }
    public class EventArgsKeyboardStateChanged : EventArgs { public KeyboardState PriorState { get; init; } public KeyboardState NewState { get; init; } }
    public class EventArgsMineLevelChanged : EventArgs { public int PreviousMineLevel { get; init; } public int CurrentMineLevel { get; init; } }
    public class EventArgsInventoryChanged : EventArgs { public IList<Item> Inventory { get; init; } = Array.Empty<Item>(); public List<ItemStackChange> Added { get; init; } = new(); public List<ItemStackChange> Removed { get; init; } = new(); public List<ItemStackChange> QuantityChanged { get; init; } = new(); }
    public class ItemStackChange { public Item? Item { get; set; } public int StackChange { get; set; } public ChangeType ChangeType { get; set; } }
    public enum ChangeType { Removed, Added, StackChange }
    public class EventArgsInput : EventArgs
    {
        internal IModHelper? Giup;
        public SButton Button { get; init; }
        public ICursorPosition? Cursor { get; init; }
        public bool IsActionButton => this.Button.IsActionButton();
        public bool IsUseToolButton => this.Button.IsUseToolButton();
        public bool IsSuppressed { get; private set; }
        public void SuppressButton() => this.SuppressButton(this.Button);
        public void SuppressButton(SButton b) { this.IsSuppressed = true; this.Giup?.Input.Suppress(b); }
    }

    public static class SaveEvents { public static event EventHandler? BeforeCreate, AfterCreate, BeforeSave, AfterSave, AfterLoad, AfterReturnToTitle; internal static void Goi(string t) => Phat.Goi(t switch { nameof(BeforeCreate) => BeforeCreate, nameof(AfterCreate) => AfterCreate, nameof(BeforeSave) => BeforeSave, nameof(AfterSave) => AfterSave, nameof(AfterLoad) => AfterLoad, _ => AfterReturnToTitle }, EventArgs.Empty); }
    public static class TimeEvents { public static event EventHandler? AfterDayStarted; public static event EventHandler<EventArgsIntChanged>? TimeOfDayChanged; internal static void Ngay() => Phat.Goi(AfterDayStarted, EventArgs.Empty); internal static void Gio(EventArgsIntChanged e) => Phat.Goi(TimeOfDayChanged, e); }
    public static class MenuEvents { public static event EventHandler<EventArgsClickableMenuChanged>? MenuChanged; public static event EventHandler<EventArgsClickableMenuClosed>? MenuClosed; internal static void Doi(EventArgsClickableMenuChanged e) => Phat.Goi(MenuChanged, e); internal static void Dong(EventArgsClickableMenuClosed e) => Phat.Goi(MenuClosed, e); }
    public static class LocationEvents { public static event EventHandler<EventArgsCurrentLocationChanged>? CurrentLocationChanged; internal static void Goi(EventArgsCurrentLocationChanged e) => Phat.Goi(CurrentLocationChanged, e); }
    public static class PlayerEvents { public static event EventHandler<EventArgsPlayerWarped>? Warped; public static event EventHandler<EventArgsInventoryChanged>? InventoryChanged; internal static void Sang(EventArgsPlayerWarped e) => Phat.Goi(Warped, e); internal static void Tui(EventArgsInventoryChanged e) => Phat.Goi(InventoryChanged, e); }
    public static class MineEvents { public static event EventHandler<EventArgsMineLevelChanged>? MineLevelChanged; internal static void Goi(EventArgsMineLevelChanged e) => Phat.Goi(MineLevelChanged, e); }
    public static class InputEvents { public static event EventHandler<EventArgsInput>? ButtonPressed, ButtonReleased; internal static void Nhan(EventArgsInput e) => Phat.Goi(ButtonPressed, e); internal static void Tha(EventArgsInput e) => Phat.Goi(ButtonReleased, e); }
    public static class GameEvents
    {
        public static event EventHandler? Initialize, LoadContent, GameLoaded, FirstUpdateTick, UpdateTick, SecondUpdateTick, FourthUpdateTick, EighthUpdateTick, QuarterSecondTick, HalfSecondTick, OneSecondTick;
        internal static void MoGame() { Phat.Goi(Initialize, EventArgs.Empty); Phat.Goi(LoadContent, EventArgs.Empty); Phat.Goi(GameLoaded, EventArgs.Empty); }
        internal static void Nhip(uint n)
        {
            if (n <= 1) Phat.Goi(FirstUpdateTick, EventArgs.Empty);
            Phat.Goi(UpdateTick, EventArgs.Empty);
            if (n % 2 == 0) Phat.Goi(SecondUpdateTick, EventArgs.Empty);
            if (n % 4 == 0) Phat.Goi(FourthUpdateTick, EventArgs.Empty);
            if (n % 8 == 0) Phat.Goi(EighthUpdateTick, EventArgs.Empty);
            if (n % 15 == 0) Phat.Goi(QuarterSecondTick, EventArgs.Empty);
            if (n % 30 == 0) Phat.Goi(HalfSecondTick, EventArgs.Empty);
            if (n % 60 == 0) Phat.Goi(OneSecondTick, EventArgs.Empty);
        }
    }
    public static class GraphicsEvents
    {
        public static event EventHandler? OnPreRenderEvent, OnPreRenderGuiEvent, OnPostRenderGuiEvent, OnPreRenderHudEvent, OnPostRenderHudEvent, OnPostRenderEvent, Resize;
        internal static void Goi(string t) => Phat.Goi(t switch { nameof(OnPreRenderEvent) => OnPreRenderEvent, nameof(OnPreRenderGuiEvent) => OnPreRenderGuiEvent, nameof(OnPostRenderGuiEvent) => OnPostRenderGuiEvent, nameof(OnPreRenderHudEvent) => OnPreRenderHudEvent, nameof(OnPostRenderHudEvent) => OnPostRenderHudEvent, nameof(OnPostRenderEvent) => OnPostRenderEvent, _ => Resize }, EventArgs.Empty);
    }
    public static class ControlEvents
    {
        public static event EventHandler<EventArgsKeyPressed>? KeyPressed, KeyReleased;
        public static event EventHandler<EventArgsControllerButtonPressed>? ControllerButtonPressed;
        public static event EventHandler<EventArgsControllerButtonReleased>? ControllerButtonReleased;
        public static event EventHandler<EventArgsMouseStateChanged>? MouseChanged;
        public static event EventHandler<EventArgsKeyboardStateChanged>? KeyboardChanged;
        private static MouseState Chuot;
        private static KeyboardState Phim;
        internal static void Nhan(SButton b) { if (b.TryGetKeyboard(out Keys k)) Phat.Goi(KeyPressed, new EventArgsKeyPressed { KeyPressed = k }); else if (b.TryGetController(out Buttons c)) Phat.Goi(ControllerButtonPressed, new EventArgsControllerButtonPressed { ButtonPressed = c }); }
        internal static void Tha(SButton b) { if (b.TryGetKeyboard(out Keys k)) Phat.Goi(KeyReleased, new EventArgsKeyPressed { KeyPressed = k }); else if (b.TryGetController(out Buttons c)) Phat.Goi(ControllerButtonReleased, new EventArgsControllerButtonReleased { ButtonReleased = c }); }
        internal static void Nhip()
        {
            if (MouseChanged != null) { MouseState m = Game1.input.GetMouseState(); if (m != Chuot) { MouseState cu = Chuot; Chuot = m; Phat.Goi(MouseChanged, new EventArgsMouseStateChanged { PriorState = cu, NewState = m }); } }
            if (KeyboardChanged != null) { KeyboardState k = Game1.input.GetKeyboardState(); if (k != Phim) { KeyboardState cu = Phim; Phim = k; Phat.Goi(KeyboardChanged, new EventArgsKeyboardStateChanged { PriorState = cu, NewState = k }); } }
        }
    }

    /// <summary>Nghe sự kiện của SMAPI hiện tại rồi phát lại theo tên cũ. Chỉ nối khi có mod cần tới.</summary>
    internal static class Phat
    {
        public static bool Can;
        private static int TangCu;
        private static IMonitor? NhatKy;

        /// <summary>Một mod lỗi thì các mod khác vẫn nhận được sự kiện.</summary>
        internal static void Goi(Delegate? d, EventArgs e)
        {
            if (d == null) return;
            foreach (Delegate h in d.GetInvocationList())
                try { if (h is EventHandler x) x(null, e); else h.DynamicInvoke(null, e); }
                catch (Exception loi) { ChongVang.BaoLoiSuKien(h, loi is System.Reflection.TargetInvocationException { InnerException: { } trong } ? trong : loi); }
        }

        public static void Noi(IModHelper giup, IMonitor nhatKy)
        {
            if (!Can) return;
            NhatKy = nhatKy;
            NhatKy.Log("Có mod viết cho SMAPI 2, bật phần phát sự kiện kiểu cũ.", LogLevel.Trace);
            IModEvents s = giup.Events;
            s.GameLoop.GameLaunched += (_, _) => GameEvents.MoGame();
            s.GameLoop.UpdateTicked += (_, e) =>
            {
                GameEvents.Nhip(e.Ticks);
                ControlEvents.Nhip();
                int tang = Game1.CurrentMineLevel;
                if (Context.IsWorldReady && tang != TangCu) { MineEvents.Goi(new() { PreviousMineLevel = TangCu, CurrentMineLevel = tang }); TangCu = tang; }
            };
            s.GameLoop.SaveCreating += (_, _) => SaveEvents.Goi(nameof(SaveEvents.BeforeCreate));
            s.GameLoop.SaveCreated += (_, _) => SaveEvents.Goi(nameof(SaveEvents.AfterCreate));
            s.GameLoop.Saving += (_, _) => SaveEvents.Goi(nameof(SaveEvents.BeforeSave));
            s.GameLoop.Saved += (_, _) => SaveEvents.Goi(nameof(SaveEvents.AfterSave));
            s.GameLoop.SaveLoaded += (_, _) => SaveEvents.Goi(nameof(SaveEvents.AfterLoad));
            s.GameLoop.ReturnedToTitle += (_, _) => SaveEvents.Goi(nameof(SaveEvents.AfterReturnToTitle));
            s.GameLoop.DayStarted += (_, _) => TimeEvents.Ngay();
            s.GameLoop.TimeChanged += (_, e) => TimeEvents.Gio(new() { PriorInt = e.OldTime, NewInt = e.NewTime });
            s.Display.MenuChanged += (_, e) => { if (e.NewMenu != null) MenuEvents.Doi(new() { NewMenu = e.NewMenu, PriorMenu = e.OldMenu }); else MenuEvents.Dong(new() { PriorMenu = e.OldMenu }); };
            s.Display.Rendering += (_, _) => GraphicsEvents.Goi(nameof(GraphicsEvents.OnPreRenderEvent));
            s.Display.Rendered += (_, _) => GraphicsEvents.Goi(nameof(GraphicsEvents.OnPostRenderEvent));
            s.Display.RenderingActiveMenu += (_, _) => GraphicsEvents.Goi(nameof(GraphicsEvents.OnPreRenderGuiEvent));
            s.Display.RenderedActiveMenu += (_, _) => GraphicsEvents.Goi(nameof(GraphicsEvents.OnPostRenderGuiEvent));
            s.Display.RenderingHud += (_, _) => GraphicsEvents.Goi(nameof(GraphicsEvents.OnPreRenderHudEvent));
            s.Display.RenderedHud += (_, _) => GraphicsEvents.Goi(nameof(GraphicsEvents.OnPostRenderHudEvent));
            s.Display.WindowResized += (_, _) => GraphicsEvents.Goi(nameof(GraphicsEvents.Resize));
            s.Player.Warped += (_, e) => { if (!e.IsLocalPlayer) return; LocationEvents.Goi(new() { PriorLocation = e.OldLocation, NewLocation = e.NewLocation }); PlayerEvents.Sang(new() { PriorLocation = e.OldLocation, NewLocation = e.NewLocation }); };
            s.Player.InventoryChanged += (_, e) =>
            {
                if (e.IsLocalPlayer) PlayerEvents.Tui(new()
                {
                    Inventory = e.Player.Items.ToList(),
                    Added = e.Added.Select(i => new ItemStackChange { Item = i, StackChange = i.Stack, ChangeType = ChangeType.Added }).ToList(),
                    Removed = e.Removed.Select(i => new ItemStackChange { Item = i, StackChange = -i.Stack, ChangeType = ChangeType.Removed }).ToList(),
                    QuantityChanged = e.QuantityChanged.Select(i => new ItemStackChange { Item = i.Item, StackChange = i.NewSize - i.OldSize, ChangeType = ChangeType.StackChange }).ToList(),
                });
            };
            s.Input.ButtonPressed += (_, e) => { InputEvents.Nhan(new() { Button = e.Button, Cursor = e.Cursor, Giup = giup }); ControlEvents.Nhan(e.Button); };
            s.Input.ButtonReleased += (_, e) => { InputEvents.Tha(new() { Button = e.Button, Cursor = e.Cursor, Giup = giup }); ControlEvents.Tha(e.Button); };
        }
    }
}
