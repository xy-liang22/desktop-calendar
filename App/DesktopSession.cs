using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Threading;
using Forms = System.Windows.Forms;
using DesktopCalendar.Core;

namespace DesktopCalendar;

// Tray/recovery outlive the component HWND; Explorer never owns this manager's window.
internal sealed class DesktopSession : IDisposable
{
    readonly WindowPreferencesStore store;
    readonly Forms.NotifyIcon tray;
    readonly System.Drawing.Icon trayIcon;
    readonly Forms.ToolStripMenuItem pin;
    readonly DispatcherTimer saveTimer = new() { Interval = TimeSpan.FromMilliseconds(500) };
    bool closing, recovered, disposed;
    int maintenanceDepth;
    bool recoveryBlocked;
    internal RevealShortcut Hotkey { get; } = new();
    internal bool HotkeyUnavailable => Preferences.RevealHotkey.Length > 0 && Hotkey.Value != Preferences.RevealHotkey;
    internal IDisposable SuspendPreferences() { maintenanceDepth++; saveTimer.Stop(); return new PreferencePause(this); }
    sealed class PreferencePause(DesktopSession session) : IDisposable { public void Dispose() { session.maintenanceDepth--; } }
    internal async System.Threading.Tasks.Task ReloadRestoredAsync()
    {
        Preferences = store.Load(); Localization.Apply(Preferences.UiLanguage); RefreshLanguage(); ReloadCalendar();
        FontPreferences.Apply(Preferences.TextScale);
        bool hotkeyReady = Hotkey.Apply(Preferences.RevealHotkey);
        if (Planner != null) await Planner.RestorePreferencesAsync(Preferences);
        var previous = Window; CreateWindow(false); previous.CloseForRecovery();
        if (!hotkeyReady) Window.SettingsNotice.Text = MainWindow.Text("ShortcutUnavailable");
    }
    internal MainWindow Window { get; private set; } = null!;
    internal WindowPreferences Preferences { get; private set; }
    internal bool Testing { get; }
    internal bool VisualChecks { get; }
    internal bool TrayVisible => tray.Visible;
    internal string Notice => store.Notice;
    internal PlannerController? Planner { get; }
    internal string DataDirectory { get; }
    internal CalendarKnowledge Calendar { get; private set; }
    internal void ReloadCalendar() { Calendar = new CalendarKnowledge(System.IO.Path.Combine(DataDirectory, "calendar-knowledge.json")); }
    internal DesktopSession(bool testing, bool visualChecks = false, bool restartCheck = false, bool lifecycleCheck = false, bool plannerCheck = false)
    {
        Testing = testing;
        VisualChecks = visualChecks;
        string directory = plannerCheck ? StageThreeChecks.DirectoryPath : lifecycleCheck ? LifecycleChecks.DirectoryPath : restartCheck ? RevisionChecks.RestartDirectory
            : visualChecks ? Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "artifacts", "ui-check-preferences"))
            : testing ? Path.Combine(Path.GetTempPath(), "DesktopCalendar-Checks-" + Guid.NewGuid().ToString("N"))
            : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DesktopCalendar");
        DataDirectory = directory;
        try { if (Directory.Exists(directory)) new PlannerBackup(directory).RecoverInterrupted(); }
        catch (Exception ex) when (ex is IOException or InvalidDataException or System.Text.Json.JsonException or UnauthorizedAccessException) { recoveryBlocked = true; }
        Calendar = new CalendarKnowledge(Path.Combine(directory, "calendar-knowledge.json"));
        store = new WindowPreferencesStore(Path.Combine(directory, "window-preferences.json"));
        Preferences = store.Load();
        FontPreferences.Apply(Preferences.TextScale);
        Localization.Apply(Preferences.UiLanguage);
        if (!testing || plannerCheck) Planner = new PlannerController(Path.Combine(directory, "planner-data.json"), Preferences, maintenanceBlocked: recoveryBlocked);
        var menu = new Forms.ContextMenuStrip();
        menu.Items.Add(MainWindow.Text("Locate"), null, (_, _) => Dispatch(() => Locate()));
        pin = new Forms.ToolStripMenuItem(MainWindow.Text("Topmost"));
        pin.Click += (_, _) => Dispatch(() => Window.SetPinned(!Window.IsPinned)); menu.Items.Add(pin);
        menu.Items.Add(MainWindow.Text("Settings"), null, (_, _) => Dispatch(() => { Locate(); Window.OpenSettings(); }));
        menu.Items.Add(MainWindow.Text("SafeLocate"), null, (_, _) => Dispatch(() => Locate(true)));
        menu.Items.Add(MainWindow.Text("Exit"), null, (_, _) => Dispatch(() => Exit(0)));
        trayIcon = AppBrand.TrayIcon();
        tray = new Forms.NotifyIcon { Text = MainWindow.Text("AppName"), Icon = trayIcon, ContextMenuStrip = menu, Visible = true };
        tray.DoubleClick += (_, _) => Dispatch(() => Locate());
        saveTimer.Tick += (_, _) => { saveTimer.Stop(); Save(); };
        CreateWindow(false);
        Hotkey.Invoked += ToggleFromShortcut;
        if (!Hotkey.Apply(Preferences.RevealHotkey)) Window.SettingsNotice.Text = MainWindow.Text("ShortcutUnavailable");
        if (Planner != null) { Planner.PreferencesChanged += Changed; _ = Planner.InitializeAsync(); }
    }
    static void Dispatch(Action action) => Application.Current.Dispatcher.Invoke(action);
    internal void RefreshLanguage()
    {
        string[] keys = { "Locate", "Topmost", "Settings", "SafeLocate", "Exit" };
        for (int i = 0; i < keys.Length; i++) tray.ContextMenuStrip!.Items[i].Text = MainWindow.Text(keys[i]);
        tray.Text = MainWindow.Text("AppName");
    }
    void CreateWindow(bool fallback)
    {
        var settings = Preferences;
        var window = new MainWindow(this, settings);
        if (VisualChecks) window.Title = MainWindow.Text("GuiCheckTitle");
        Window = window; Application.Current.MainWindow = window;
        window.ContentRendered += (_, _) =>
        {
            window.FinishStartup(); Changed();
        };
        window.Closed += (_, _) =>
        {
            if (closing || window != Window) return;
            // A single recovery after owned HWND loss. No Explorer operation or reattach loop.
            if (!recovered) { recovered = true; Application.Current.Dispatcher.BeginInvoke(() => CreateWindow(true)); }
        };
        window.PrepareStartup(settings, fallback);
        window.Show();
    }
    internal void Changed()
    {
        if (maintenanceDepth > 0) return;
        if (closing || !Window.Ready || !Window.LayerInitialized) return;
        Preferences = Window.SnapshotPreferences();
        pin.Checked = Window.IsPinned;
        saveTimer.Stop(); saveTimer.Start();
    }
    internal bool Save()
    {
        if (maintenanceDepth > 0 || recoveryBlocked || File.Exists(Path.Combine(DataDirectory, "restore-journal.json"))) return false;
        if (!Window.Ready) return false;
        if (DesktopWindowMode.IsWindow(Window.Handle)) Preferences = Window.SnapshotPreferences();
        bool saved = store.Save(Preferences); if (!saved) Window.RefreshLayerStatus(); return saved;
    }
    internal void Locate(bool safe = false)
    {
        if (!DesktopWindowMode.IsWindow(Window.Handle)) { recovered = false; CreateWindow(true); return; }
        Window.ShowComponent();
        if (safe) Window.DesktopMode.Fallback();
        else Window.DesktopMode.Apply(Window.PreferredPinned);
        Window.RefreshLayerStatus(); Window.Activate();
        Changed();
    }
    void ToggleFromShortcut()
    {
        if (closing || maintenanceDepth > 0 || Window.PlannerDialogDepth > 0) return;
        if (Window.IsVisible && Window.IsActive && Window.Mode is DisplayMode.Normal or DisplayMode.Compact)
        {
            Window.PlannerView?.CancelTodoDrag();
            Window.HideToTray();
        }
        else Locate();
    }
    internal void ShellSignal()
    {
        if (closing) return;
        Window.DesktopMode.CheckOwner();
        Window.RefreshLayerStatus();
        // NotifyIcon also handles TaskbarCreated itself. Refresh on this shell event only.
        tray.Visible = false; tray.Visible = true;
    }
    internal void TestTrayShow() => tray.ContextMenuStrip!.Items[0].PerformClick();
    internal string TrayMenuText(int index) => tray.ContextMenuStrip!.Items[index].Text ?? "";
    internal void TestTrayPin() => pin.PerformClick();
    internal void TestTraySettings() => tray.ContextMenuStrip!.Items[2].PerformClick();
    internal void TestWindowLoss() { Save(); Window.CloseForRecovery(); }
    internal async void Exit(int code)
    {
        if (closing) return;
        if (Planner != null && !Testing)
        {
            // A tray exit follows the editor's save-on-close contract, including failures.
            var sheets = Application.Current.Windows.OfType<PlannerDialogs.Sheet>().Reverse().ToArray();
            foreach (var sheet in sheets)
            {
                if (!sheet.AutoSaveClose || !await sheet.SaveAndCloseAsync(true)) { sheet.Activate(); return; }
            }
            if (!await Planner.CommitInlineAsync()) { Window.Activate(); return; }
        }
        if (Planner != null && !Testing && Planner.QuickDraft.Length > 0 && !PlannerDialogs.Confirm(Window, MainWindow.Text("Exit"), MainWindow.Text("PlannerExitDraft"))) return;
        closing = true; if (Planner != null) await Planner.StopAsync();
        Save(); Dispose(); Window.CloseForRecovery(); Application.Current.Shutdown(code);
    }
    public void Dispose()
    {
        if (disposed) return;
        disposed = true; Hotkey.Dispose(); Planner?.Dispose(); saveTimer.Stop(); tray.ContextMenuStrip?.Dispose(); tray.Dispose(); trayIcon.Dispose();
    }
}
