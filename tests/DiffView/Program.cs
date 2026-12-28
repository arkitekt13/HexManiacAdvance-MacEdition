using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using HavenSoft.HexManiac.AvaloniaUI;
using HavenSoft.HexManiac.AvaloniaUI.Controls;
using HavenSoft.HexManiac.AvaloniaUI.Windows;
using HavenSoft.HexManiac.Core.Models;
using HavenSoft.HexManiac.Core.ViewModels;
using HavenSoft.HexManiac.Review;
using Cell = HavenSoft.HexManiac.Core.Models.Point;

AppBuilder.Configure<App>().UseStandardRuntimePlatformSubsystem().UseSkia()
   .UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false }).WithInterFont().SetupWithoutStarting();
SynchronizationContext.SetSynchronizationContext(new AvaloniaSynchronizationContext());
Directory.SetCurrentDirectory(AppContext.BaseDirectory);

int checks = 0;
var failures = new List<string>();
void Check(bool condition, string message) {
   checks++;
   if (!condition) failures.Add(message);
}

using var left = new WorkflowFixture();
using var right = new WorkflowFixture();
const int firstChange = 0x7080, secondChange = 0x7480;
new NoTrackChange().ChangeData(right.Model, firstChange, new byte[] { 0x42 });
new NoTrackChange().ChangeData(right.Model, secondChange, new byte[] { 0x76 });
left.View.Tools.SelectedIndex = right.View.Tools.SelectedIndex = 0;
var leftBefore = left.State();
var rightBefore = right.State();
var leftToml = File.ReadAllBytes(left.MetadataFile);
var rightToml = File.ReadAllBytes(right.MetadataFile);
var editor = new EditorViewModel(left.FileSystem, left.Dispatch) { left.View, right.View };
var window = new MainWindow { Width = 1200, Height = 800, FileSystem = left.FileSystem, Editor = editor };
Application.Current.Resources["FileSystem"] = left.FileSystem;
window.Resources["FileSystem"] = left.FileSystem;
App.UpdateThemeDictionary(Application.Current.Resources, editor.Theme);
window.Show();
editor.GotoViewModel.ControlVisible = false;

void Pump() {
   Dispatcher.UIThread.RunJobs();
   window.UpdateLayout();
   AvaloniaHeadlessPlatform.ForceRenderTimerTick();
   Dispatcher.UIThread.RunJobs();
}

var command = OperatingSystem.IsMacOS() ? RawInputModifiers.Meta : RawInputModifiers.Control;
void Key(PhysicalKey key, RawInputModifiers modifiers = RawInputModifiers.None) {
   window.KeyPressQwerty(key, modifiers);
   window.KeyReleaseQwerty(key, modifiers);
   Pump();
}

int Address(ViewPort viewport, Cell selection) => viewport.ConvertViewPointToAddress(selection);
editor.SelectedIndex = 0;
Pump();
editor.DiffRight.Execute(null);
Pump();
var diff = editor.SelectedTab as DiffViewPort ?? throw new InvalidOperationException("Compare must open a Diff view model.");
var view = window.GetVisualDescendants().OfType<TabView>().SingleOrDefault(tab => ReferenceEquals(tab.DataContext, diff));
Check(view?.IsEffectivelyVisible == true, "The Mac comparison must render a TabView instead of the unported placeholder.");
if (view != null) {
   var hex = view.FindControl<HexContent>("HexContent");
   Check(ReferenceEquals(hex.ViewPort, diff) && hex.Bounds.Width > 100, "The comparison uses a laid-out shared hex surface.");
   var divider = diff.Width / 2;
   var row = Enumerable.Range(0, diff.Height).First(y => diff.IsSelected(new Cell(divider + 1, y)));
   Check(diff[0, row].Value == 0xFF && diff[divider + 1, row].Value == 0x42 && diff.IsSelected(new Cell(0, row)),
      "Both sides show distinct values for the same highlighted byte.");
   Check(ReferenceEquals(diff.ModelFor(new Cell(0, row)), left.Model) &&
      ReferenceEquals(diff.ModelFor(new Cell(divider + 1, row)), right.Model), "Each half resolves its own source model.");
   Check(diff.GetContextMenuItems(new Cell(divider, row), left.FileSystem).Count == 0,
      "The divider has no address actions.");
   Check(!view.FindControl<Grid>("ToolPanel").IsEffectivelyVisible, "The comparison has no editable tools.");
   hex.Focus();
   window.KeyTextInput("FF");
   Key(PhysicalKey.Delete);
   Key(PhysicalKey.V, command);
   Avalonia.Point At(int column, int line) {
      var surface = window.GetVisualDescendants().OfType<HexContent>().Single(control => ReferenceEquals(control.ViewPort, diff));
      return surface.TranslatePoint(new Avalonia.Point((column + .5) * surface.CellWidth, (line + .5) * surface.CellHeight), window).Value;
   }
   window.MouseWheel(At(0, row), new Vector(0, -1), RawInputModifiers.None);
   Pump();
   Check(diff.ScrollValue == 1, "The comparison scrolls by wheel.");
   Key(PhysicalKey.ArrowUp, command);
   Check(diff.ScrollValue == 0, "Command-Up scrolls the comparison up one row.");
   Key(PhysicalKey.ArrowDown, command);
   Check(diff.ScrollValue == 1, "Command-Down scrolls the comparison down one row.");
   diff.ScrollValue = 0;
   Pump();
   void DoubleClick(int column) {
      var point = At(column, row);
      for (int i = 0; i < 2; i++) {
         window.MouseDown(point, MouseButton.Left);
         window.MouseUp(point, MouseButton.Left);
      }
      Pump();
   }
   DoubleClick(0);
   Check(ReferenceEquals(editor.SelectedTab, left.View) && Address(left.View, left.View.SelectionStart) == firstChange,
      "Double-click on the left opens that source at the compared byte.");
   editor.SelectedIndex = 2;
   Pump();
   DoubleClick(divider + 1);
   Check(ReferenceEquals(editor.SelectedTab, right.View) && Address(right.View, right.View.SelectionStart) == firstChange,
      "Double-click in the first column on the right opens that source at the compared byte.");
}
Check(leftBefore.EqualsModel(left) && rightBefore.EqualsModel(right) &&
   !left.View.Undo.CanExecute(null) && !right.View.Undo.CanExecute(null),
   "Comparing and navigating cannot change either project's bytes, metadata or Undo history.");

left.View.ChangeHistory.CurrentChange.ChangeData(left.Model, firstChange, new byte[] { 0x10, 0x20, 0x30 });
left.View.ChangeHistory.CurrentChange.ChangeData(left.Model, secondChange, new byte[] { 0x40 });
left.View.ChangeHistory.ChangeCompleted();
var edited = left.State();
editor.SelectedIndex = 0;
editor.MaximumDiffSegments = 1;
left.View.Goto.Execute(0x20);
Pump();
Key(PhysicalKey.D, command | RawInputModifiers.Shift);
Check(ReferenceEquals(editor.SelectedTab, left.View) && Address(left.View, left.View.SelectionStart) == firstChange &&
   Address(left.View, left.View.SelectionEnd) == firstChange + 2, "A one-result limit jumps to and selects the first full changed range.");
Check(edited.EqualsModel(left) && left.View.Undo.CanExecute(null) && left.Saves == 0 && right.Saves == 0 &&
   File.ReadAllBytes(left.MetadataFile).SequenceEqual(leftToml) && File.ReadAllBytes(right.MetadataFile).SequenceEqual(rightToml),
   "Diff Since Last Save leaves the unsaved edit and on-disk sidecars alone.");
window.Editor = null;
window.Close();
if (failures.Count > 0) throw new InvalidOperationException(string.Join(Environment.NewLine, failures));
Console.WriteLine($"CHECKS_PASSED:{checks}");
