using System;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using DesktopCalendar.Core;

namespace DesktopCalendar;
internal static partial class StageThreeChecks
{
    static async Task RunWorkflowChecks(MainWindow window)
    {
        var c = window.Session.Planner!; c.Select(c.Today.AddDays(40), true); window.SetPage(false);
        var first = c.NewTodo("Workflow selected parent"); await c.ExecuteAsync(new SaveTodo(first));
        var child = c.NewTodo("Workflow child", first.Id); await c.ExecuteAsync(new AddChildTodo(child, TodoRef.Of(first)));
        var target = c.NewTodo("Workflow target"); await c.ExecuteAsync(new SaveTodo(target));
        MenuItem ActionFor(Guid id, string key) => window.PlannerView!.Items.Children.OfType<Border>().Single(b => b.Tag is Todo task && task.Id == id)
            .ContextMenu!.Items.OfType<MenuItem>().Single(m => Equals(m.Header, MainWindow.Text(key)));
        void OpenAction(Guid id, string key) => ActionFor(id, key).RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        await DriveAsync(() => OpenAction(first.Id, "Deadline"), async sheet =>
        {
            await Idle();
            Check("deadline menu opens expanded fields", Children<Expander>(sheet).Single(e => Equals(e.Header, MainWindow.Text("Deadline"))).IsExpanded);
            var fields = Children<DeadlineFields>(sheet).Single(); var kind = Children<ComboBox>(fields).First(); kind.SelectedIndex = 2;
            Field(sheet, "DeadlineTime").Text = "18：00"; await Idle();
            Check("deadline time input normalizes Chinese colon", Field(sheet, "DeadlineTime").Text == "18:00");
            Image(sheet, "workflow-deadline-editor.png"); await sheet.SaveAndCloseAsync(false);
            Check("deadline editor saves through existing transaction", !sheet.IsVisible && c.FindTodo(first.Id)!.Deadline?.Time == new TimeOnly(18, 0));
        });
        await DriveAsync(() => PlannerDialogs.Edit(window, c, c.FindTodo(first.Id)), async sheet =>
        {
            Children<Expander>(sheet).Single(e => Equals(e.Header, MainWindow.Text("Deadline"))).IsExpanded = true; await Idle();
            Field(sheet, "DeadlineTime").Text = "25:00";
            bool saved = await sheet.SaveAndCloseAsync(false); Check("invalid deadline keeps editor and stored value", !saved && sheet.IsVisible && c.FindTodo(first.Id)!.Deadline?.Time == new TimeOnly(18, 0));
        });
        await DriveAsync(() => Click(Children<Button>(window.PlannerView!).Single(b => System.Windows.Automation.AutomationProperties.GetName(b) == MainWindow.Text("BulkEdit"))), async sheet =>
        {
            Children<CheckBox>(sheet).Single(x => Equals(x.Content, first.Title)).IsChecked = true;
            Choice(sheet, "RepeatType").SelectedIndex = 1;
            Image(sheet, "workflow-batch-preview.png"); ApproveNext(sheet); await sheet.SaveAndCloseAsync(false);
            Check("batch dialog saves selected entry only", !sheet.IsVisible && c.FindTodo(child.Id)!.Kind == TodoKind.Once);
        });
        await DriveAsync(() => OpenAction(first.Id, "BulkEdit"), async sheet =>
        {
            var checks = Children<CheckBox>(sheet).Where(x => x.IsChecked == true).ToArray();
            Check("menu batch preselects only chosen item", checks.Length == 1 && Equals(checks[0].Content, first.Title));
            var date = Children<CheckBox>(sheet).Single(x => Equals(x.Content, MainWindow.Text("BulkDate")));
            date.IsChecked = true; date.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
            Children<DatePicker>(sheet).First().SelectedDate = first.PlannedDate.AddDays(2).ToDateTime(TimeOnly.MinValue);
            Choice(sheet, "RepeatType").SelectedIndex = 2; await Idle();
            ApproveNext(sheet); await sheet.SaveAndCloseAsync(false);
            Check("combined bulk date and type changes only checked task", !sheet.IsVisible && c.FindTodo(first.Id) is { Kind: TodoKind.CarryHistory } changed &&
                changed.PlannedDate == first.PlannedDate.AddDays(2) && c.FindTodo(child.Id)!.PlannedDate == first.PlannedDate);
        });
        await c.UndoAsync();
        await DriveAsync(() => PlannerDialogs.MoveHierarchy(window, c, c.FindTodo(first.Id)!, c.FindTodo(target.Id)), async sheet =>
        {
            Image(sheet, "workflow-hierarchy.png"); await sheet.SaveAndCloseAsync(false);
            Check("hierarchy dialog nests intact subtree", !sheet.IsVisible && c.FindTodo(first.Id)!.ParentId == target.Id && c.FindTodo(child.Id)!.ParentId == first.Id);
        });
        await c.UndoAsync(); Check("hierarchy undo restores root with deadline", c.FindTodo(first.Id)!.ParentId == null && c.FindTodo(first.Id)!.Deadline != null);
        var added = Enumerable.Range(0, 25).Select(i => c.NewTodo("Workflow long list " + i)).ToArray(); await c.ExecuteAsync(new BatchCommand([.. added.Select(t => new SaveTodo(t))])); await Idle();
        var v = window.PlannerView!; v.TodoScroll.ScrollToTop(); await Idle(); var revision = c.State!.Revision;
        v.BeginTodoDrag(c.FindTodo(first.Id)!, new Point(90, 30)); v.ContinueTodoDrag(new Point(90, 70));
        Check("in-list drag acquires capture without OLE modal loop", v.TodoDragging && v.TodoScroll.IsMouseCaptured);
        var targetRow = v.Items.Children.OfType<Border>().Single(b => b.Tag is Todo t && t.Id == target.Id);
        double rowHeight = targetRow.ActualHeight, viewport = v.TodoScroll.ActualHeight;
        v.ContinueTodoDrag(targetRow.TranslatePoint(new Point(30, rowHeight * .9), v.TodoScroll)); window.UpdateLayout();
        Check("edge feedback does not resize card or viewport", Math.Abs(targetRow.ActualHeight - rowHeight) < .1 && Math.Abs(v.TodoScroll.ActualHeight - viewport) < .1);
        v.ContinueTodoDrag(targetRow.TranslatePoint(new Point(30, rowHeight * .5), v.TodoScroll)); window.UpdateLayout();
        Check("nesting feedback names target without layout jump", v.DragHint.Text.Contains(target.Title) && Math.Abs(targetRow.ActualHeight - rowHeight) < .1 && Math.Abs(v.TodoScroll.ActualHeight - viewport) < .1);
        var wheel = new MouseWheelEventArgs(Mouse.PrimaryDevice, 0, -360) { RoutedEvent = Mouse.PreviewMouseWheelEvent }; v.TodoScroll.RaiseEvent(wheel); await Idle();
        Check("captured drag wheel moves actual list without saving", wheel.Handled && v.TodoScroll.VerticalOffset > 0 && c.State.Revision == revision);
        double scrolled = v.TodoScroll.VerticalOffset;
        var up = new MouseWheelEventArgs(Mouse.PrimaryDevice, 0, 120) { RoutedEvent = Mouse.PreviewMouseWheelEvent, Handled = true };
        v.Quick.RaiseEvent(up); await Idle();
        Check("drag scroll accepts wheel routed outside viewer even when already handled", v.TodoScroll.VerticalOffset < scrolled && v.TodoDragging);
        scrolled = v.TodoScroll.VerticalOffset;
        PostMessage(window.Handle, 0x020A, new IntPtr(-120 << 16), IntPtr.Zero); await Idle();
        double step = SystemParameters.WheelScrollLines < 0 ? v.TodoScroll.ViewportHeight : 16 * Math.Max(1, SystemParameters.WheelScrollLines);
        Check("native WM_MOUSEWHEEL scrolls down exactly once during capture", Math.Abs(v.TodoScroll.VerticalOffset - Math.Min(v.TodoScroll.ScrollableHeight, scrolled + step)) < 1);
        PostMessage(window.Handle, 0x020A, new IntPtr(120 << 16), IntPtr.Zero); await Idle();
        Check("native WM_MOUSEWHEEL scrolls back without ending drag", Math.Abs(v.TodoScroll.VerticalOffset - scrolled) < 1 && v.TodoDragging);
        v.ScrollDragEdge(new Point(26, viewport - 2)); var lower = v.TodoScroll.VerticalOffset;
        v.ScrollDragEdge(new Point(26, 2));
        Check("both drag edge directions scroll without committing", lower > scrolled && Math.Abs(v.TodoScroll.VerticalOffset - scrolled) < 1 && c.State.Revision == revision);
        string observedKey = "none"; KeyEventHandler traceKey = (_, e) => observedKey = e.Key + "/" + e.Handled;
        window.AddHandler(Keyboard.PreviewKeyDownEvent, traceKey, true);
        SendKey(v.TodoScroll, Key.Escape); window.RemoveHandler(Keyboard.PreviewKeyDownEvent, traceKey);
        Check($"Esc releases drag and leaves stored order intact (key={observedKey}, drag={v.TodoDragging}, capture={v.TodoScroll.IsMouseCaptured}, rev={c.State.Revision}/{revision})", !v.TodoDragging && !v.TodoScroll.IsMouseCaptured && c.State.Revision == revision);
        Check("drop center/edge zones unambiguous", PlannerView.TodoDropZone(5, 80) == -1 && PlannerView.TodoDropZone(40, 80) == 0 && PlannerView.TodoDropZone(75, 80) == 1);
        v.BeginTodoDrag(c.FindTodo(first.Id)!, new Point(90, 30)); v.ContinueTodoDrag(new Point(90, 70)); c.Select(c.Today); await Idle(); Check("date switch cancels stale gesture", !v.TodoDragging);
        c.Select(first.PlannedDate, true); v.TodoScroll.ScrollToTop(); await Idle(); Image(window, "workflow-todos.png");
        Check("calendar and rows share deadline prefix without timezone text", PlannerView.Prefix(c.FindTodo(first.Id)!, c.State).StartsWith("ddl:") && !PlannerView.Prefix(c.FindTodo(first.Id)!, c.State).Contains("+08:00"));
        var actual = c.Today.AddDays(-2); var start = actual.AddDays(-2);
        c.Select(start, true);
        var history = c.NewTodo("Backdate history") with { Kind = TodoKind.CarryHistory };
        var latest = c.NewTodo("Backdate latest") with { Kind = TodoKind.CarryLatest };
        await c.ExecuteAsync(new BatchCommand([new SaveTodo(history), new SaveTodo(latest)]));
        c.Select(actual, true); await Idle();
        var toggle = Children<CheckBox>(v.Items).Single(x => System.Windows.Automation.AutomationProperties.GetName(x) == MainWindow.Text("PlannerToggle") + " " + history.Title);
        toggle.IsChecked = true; toggle.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent)); await c.Pending;
        Check("historical row checkbox ends display on selected date", c.FindTodo(history.Id)!.FrozenCarryDate == actual && !c.On(c.Today).Any(t => t.Id == history.Id));
        c.Select(c.Today, true);
        await DriveAsync(() => OpenAction(latest.Id, "CarryBackdate"), async sheet =>
        {
            var picker = Children<DatePicker>(sheet).Single();
            picker.SelectedDate = start.AddDays(-1).ToDateTime(TimeOnly.MinValue);
            Check("completion date before plan cannot close or change task", !await sheet.SaveAndCloseAsync(false) && sheet.IsVisible && c.FindTodo(latest.Id)!.Status == TodoStatus.Pending);
            picker.SelectedDate = actual.ToDateTime(TimeOnly.MinValue); await Idle(); Image(sheet, "workflow-backdate.png");
            await sheet.SaveAndCloseAsync(false);
        });
        Check("latest menu goes to actual date and removes today", c.SelectedDate == actual && c.On(actual).Any(t => t.Id == latest.Id && t.Status == TodoStatus.Completed) && !c.On(c.Today).Any(t => t.Id == latest.Id));
        await DriveAsync(() => OpenAction(latest.Id, "PlannerEdit"), async sheet =>
        {
            Children<DatePicker>(sheet).Single(x => System.Windows.Automation.AutomationProperties.GetName(x) == MainWindow.Text("CarryCompletedOn")).SelectedDate = actual.AddDays(1).ToDateTime(TimeOnly.MinValue);
            await sheet.SaveAndCloseAsync(false);
        });
        Check("editor corrects existing completion and follows latest date", c.SelectedDate == actual.AddDays(1) && !c.On(actual).Any(t => t.Id == latest.Id) && c.FindTodo(latest.Id)!.FrozenCarryDate == c.SelectedDate);
        await c.UndoAsync(); await c.ReloadAsync();
        Check("undo and reload retain prior actual dates", c.FindTodo(latest.Id)!.FrozenCarryDate == actual && c.FindTodo(history.Id)!.FrozenCarryDate == actual);
        await c.ExecuteAsync(new SetTodoCompleted(TodoRef.Of(history), false));
        c.Select(actual.AddDays(-1), true); await Idle();
        var cell = Children<Button>(v).Single(b => b.Content is CalendarPreviewCell && Equals(b.Tag, actual));
        var item = Children<DockPanel>(cell).Single(r => r.Tag is CalendarTodoEntry t && t.Id == history.Id);
        var mark = item.Children.OfType<CheckBox>().Single();
        mark.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, mark)); await c.Pending;
        Check("calendar completion uses clicked day rather than selected day", c.FindTodo(history.Id)!.FrozenCarryDate == actual && !c.On(actual.AddDays(1)).Any(t => t.Id == history.Id));
        c.Select(actual, true);
        await DriveAsync(() => OpenAction(history.Id, "CarryCorrect"), async sheet =>
        {
            Children<DatePicker>(sheet).Single().SelectedDate = start.ToDateTime(TimeOnly.MinValue);
            await sheet.SaveAndCloseAsync(false);
        });
        Check("history menu can shorten an existing completion range", c.SelectedDate == start && !c.On(actual).Any(t => t.Id == history.Id));
        c.Select(first.PlannedDate, true);
        bool wasEnglish = Localization.English;
        foreach (string language in new[] { "en", "zh-CN" })
        {
            Localization.Apply(language);
            Check("workflow localized resources complete " + language, new[] { "BulkEdit", "HierarchyMove", "Deadline", "TodoDragHint", "DeadlineInvalid", "BulkSelectSubtree", "CarryCompletedOn", "CarryBackdate", "CarryCorrect", "CarryInvalidDay", "CarryCompletionHint" }.All(k => Application.Current.TryFindResource(k) is string value && !string.IsNullOrWhiteSpace(value)));
        }
        Localization.Apply(wasEnglish ? "en" : "zh-CN");
        // Render the existing toolbar at the supported minimum column width in both languages.
        var originalColumn = window.PlannerView!.ColumnDefinitions[2].Width;
        foreach (int language in new[] { 1, 0 })
        {
            window.LanguageChoice.SelectedIndex = language; await Idle(); window.PlannerView!.ColumnDefinitions[2].Width = new GridLength(200); await Idle();
            Image(window, "workflow-toolbar-" + (language == 1 ? "en" : "zh") + ".png");
        }
        window.LanguageChoice.SelectedIndex = wasEnglish ? 1 : 0; await Idle(); window.PlannerView!.ColumnDefinitions[2].Width = originalColumn;
    }
}
