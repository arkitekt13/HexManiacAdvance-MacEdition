using HavenSoft.HexManiac.AvaloniaUI.Windows;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using HavenSoft.HexManiac.AvaloniaUI;
using HavenSoft.HexManiac.AvaloniaUI.Controls;
using HavenSoft.HexManiac.Core.Models;
using HavenSoft.HexManiac.Core.ViewModels;
using HavenSoft.HexManiac.Core.ViewModels.Tools;
AppBuilder.Configure<App>().UseStandardRuntimePlatformSubsystem().UseSkia().UseHeadless(new AvaloniaHeadlessPlatformOptions{UseHeadlessDrawing=false}).WithInterFont().SetupWithoutStarting();
SynchronizationContext.SetSynchronizationContext(new AvaloniaSynchronizationContext());
Directory.SetCurrentDirectory(AppContext.BaseDirectory);
var fs=new StubFileSystem();Application.Current.Resources["FileSystem"]=fs;App.UpdateThemeDictionary(Application.Current.Resources,new EditorViewModel(fs,InstantDispatch.Instance).Theme);
var vm=new FilteringComboOptions();vm.Update(new[]{new ComboOption("BULBASAUR",1),new ComboOption("IVYSAUR",2),new ComboOption("MEW",3),new ComboOption("MEWTWO",4)},0);
var filter=new AngleComboBox{DataContext=vm,Width=400,Height=32};
var many=Enumerable.Range(0,120).Select(i=>i==80?"Master Ball":i==81?"Max Potion":"Antidote "+i.ToString("D3")).ToArray();
var plain=new AngleComboBox{ItemsSource=many,SelectedIndex=0,Width=400,Height=32};
var leave = new Button { Content = "Leave" };
var win = new Window { Width = 650, Height = 400, Content = new StackPanel { Children = { filter, plain, leave } } };
win.Show();
void Pump() {
   Dispatcher.UIThread.RunJobs();
   win.Measure(new Size(650, 400));
   win.Arrange(new Rect(0, 0, 650, 400));
   AvaloniaHeadlessPlatform.ForceRenderTimerTick();
}
void Press(PhysicalKey key, RawInputModifiers modifiers = RawInputModifiers.None) {
   win.KeyPressQwerty(key, modifiers);
   win.KeyReleaseQwerty(key, RawInputModifiers.None);
   Pump();
}
int checks = 0;
void Check(bool ok, string message) { checks++; if (!ok) throw new Exception(message); }
Pump();
var input = filter.GetVisualDescendants().OfType<TextBox>().Single();
var commits = new List<int>();
vm.PropertyChanged += (_, e) => { if (e.PropertyName == nameof(vm.ModelValue)) commits.Add(vm.ModelValue); };
input.Focus();
input.CaretIndex = input.Text.Length;
Press(PhysicalKey.Backspace);
Check(input.Text == "BULBASAU" && input.IsFocused && filter.IsDropDownOpen, "First Backspace opens suggestions without moving focus.");
Press(PhysicalKey.Backspace);
Check(input.Text == "BULBASA" && input.IsFocused, "Second Backspace still reaches the field.");
input.SelectAll();
win.KeyTextInput("M"); Pump();
win.KeyTextInput("e"); Pump();
Check(input.Text == "Me" && input.IsFocused && vm.FilteredOptions.Count == 2, $"Select-all replacement accepts multiple individual characters: {input.Text}, {input.IsFocused}, {vm.FilteredOptions.Count}.");
Press(PhysicalKey.ArrowDown);
Check(input.Text == "Me" && input.IsFocused && vm.SelectedIndex == 1 && commits.Count == 0, "Arrow highlights without editing text or committing data.");
Press(PhysicalKey.Enter);
Check(input.Text == "MEWTWO" && !filter.IsDropDownOpen && commits.SequenceEqual(new[] { 4 }), "Enter commits precisely the highlighted model row.");
input.Focus(); input.SelectAll(); win.KeyTextInput("zzz"); Pump();
Check(input.IsFocused && vm.FilteredOptions.Count == 0, "No results still leaves the input editable.");
Press(PhysicalKey.Escape);
Check(input.Text == "MEWTWO" && !filter.IsDropDownOpen && commits.Count == 1, "Escape preserves the committed entry even with no matches.");
input.Focus(); input.SelectAll(); win.KeyTextInput("Bul"); Pump();
leave.Focus(); filter.IsDropDownOpen = false; Pump();
Check(input.Text == "MEWTWO" && commits.Count == 1, "Dismissal discards a different tentative match.");
input.Focus(); input.SelectAll(); win.KeyTextInput("Bul"); Pump();
var row = filter.ContainerFromIndex(0);
var popup = (WindowBase)TopLevel.GetTopLevel(row);
var point = row.TranslatePoint(new Avalonia.Point(8, row.Bounds.Height / 2), popup).Value;
popup.MouseDown(point, MouseButton.Left); popup.MouseUp(point, MouseButton.Left); Pump();
Check(vm.ModelValue == 1 && commits.SequenceEqual(new[] { 4, 1 }) && !filter.IsDropDownOpen, "Mouse can commit the already highlighted first match.");
plain.Focus(); plain.IsDropDownOpen = true; Pump();
Check(plain.ContainerFromIndex(80) == null, "The M match initially has no realized row.");
win.KeyTextInput("m"); Pump();
Check(plain.SelectedIndex == 80 && plain.ContainerFromIndex(80) != null, "Letter jump selects and shows the offscreen M match.");
win.KeyTextInput("ax"); Pump();
Check(plain.SelectedIndex == 81, "Subsequent letters refine the prefix across the full list.");
plain.IsDropDownOpen = false;
plain.PreviewTextSearch = true;
plain.SelectedIndex = 0;
plain.Focus(); plain.IsDropDownOpen = true; Pump();
foreach (var key in new[] { "m", "a", "x" }) { win.KeyTextInput(key); Pump(); }
Check(plain.SelectedIndex == 0 && (win.FocusManager.GetFocusedElement() as ComboBoxItem)?.Content.ToString() == "Max Potion",
   "Preview typeahead focuses an offscreen match without changing the committed selection.");
Press(PhysicalKey.Enter);
Check(plain.SelectedIndex == 81 && !plain.IsDropDownOpen, "Enter confirms the focused offscreen match.");
win.Close();
if (args.Length == 1) {
   var editor = new EditorViewModel(fs, InstantDispatch.Instance);
   var rom = File.ReadAllBytes(args[0]);
   var view = editor.OpenFileAsync(new LoadedFile(args[0], rom.ToArray())).GetAwaiter().GetResult();
   view.InitializationWorkload.GetAwaiter().GetResult();
   var tab = new TabView { DataContext = view };
   var tableWindow = new Window { Width = 1440, Height = 1000, Content = tab };
   tableWindow.Show();
   void LayoutTable() {
      Dispatcher.UIThread.RunJobs();
      tableWindow.Measure(new Size(1440, 1000));
      tableWindow.Arrange(new Rect(0, 0, 1440, 1000));
      AvaloniaHeadlessPlatform.ForceRenderTimerTick();
   }
   foreach (var name in new[] { "data.pokemon.stats", "data.items.stats", "data.pokemon.moves.stats.battle", "data.trainers.stats" }) {
      var address = view.Model.GetAddressFromAnchor(new NoDataChangeDeltaModel(), -1, name);
      Check(address >= 0, "Find actual table " + name);
      view.Goto.Execute(address); LayoutTable();
      var selector = tab.GetVisualDescendants().OfType<AngleComboBox>().Single(c => ReferenceEquals(c.DataContext, view.Tools.TableTool.CurrentElementSelector));
      var field = selector.GetVisualDescendants().OfType<TextBox>().Single();
      Check(field.IsEffectivelyVisible && field.Focus(), "Focus actual table selector " + name);
      var original = field.Text;
      field.SelectAll();
      tableWindow.KeyTextInput("m"); LayoutTable();
      tableWindow.KeyTextInput("a"); LayoutTable();
      Check(field.IsFocused && field.Text == "ma", "Accept successive characters in " + name);
      tableWindow.KeyPressQwerty(PhysicalKey.Escape, RawInputModifiers.None); LayoutTable();
      Check(field.Text == original && !selector.IsDropDownOpen, "Escape restores original table entry in " + name);
   }
   Check(view.Model.RawData.SequenceEqual(rom) && view.ChangeHistory.IsSaved, "Table filtering and cancellation preserve the ROM and saved state.");
   tableWindow.Close();
   var map = view.MapEditor;
   Check(map.IsValidState, "Real map editor loads.");
   map.NavigateTo(3, 0, 10, 10);
   var main = new MainWindow { Width = 1440, Height = 1000, FileSystem = fs, Editor = editor };
   tableWindow = main;
   main.Resources["FileSystem"] = fs;
   main.Show();
   editor.Add(map); LayoutTable();
   var mapTab = main.GetVisualDescendants().OfType<MapTab>().Single();
   var quick = mapTab.GetVisualDescendants().OfType<AngleComboBox>()
      .Single(c => ReferenceEquals(c.ItemsSource, map.PrimaryMap.SortedAvailableNames));
   void PressMapKey(PhysicalKey key, RawInputModifiers modifiers = RawInputModifiers.None) {
      main.KeyPressQwerty(key, modifiers);
      main.KeyReleaseQwerty(key, modifiers);
      LayoutTable();
   }
   void TypeMapPrefix(string query = "cer") {
      quick.Focus(); quick.IsDropDownOpen = true; LayoutTable();
      var originalMap = map.PrimaryMap;
      var prefix = "";
      foreach (var key in query) {
         prefix += key;
         main.KeyTextInput(key.ToString()); LayoutTable();
         var row = main.FocusManager.GetFocusedElement() as ComboBoxItem;
         Check(row?.Content.ToString().StartsWith(prefix, StringComparison.OrdinalIgnoreCase) == true,
            "Quick Goto focuses the first match for " + prefix);
         Check(ReferenceEquals(map.PrimaryMap, originalMap) && quick.IsDropDownOpen, "Typeahead does not navigate yet.");
      }
   }
   TypeMapPrefix();
   PressMapKey(PhysicalKey.Escape);
   Check(map.PrimaryMap.FullName.StartsWith("PALLET TOWN") && !quick.IsDropDownOpen, $"Escape cancels the map jump. Map={map.PrimaryMap.FullName}, popup={quick.IsDropDownOpen}.");
   TypeMapPrefix("cerulean ci");
   PressMapKey(PhysicalKey.Enter);
   Check(map.PrimaryMap.FullName == "CERULEAN CITY.3-3" && !quick.IsDropDownOpen, $"Enter opens Cerulean City. Map={map.PrimaryMap.FullName}, popup={quick.IsDropDownOpen}.");

   map.NavigateTo(3, 0, 10, 10); LayoutTable();
   TypeMapPrefix("cerulean ci");
   var focusedMap = (ComboBoxItem)main.FocusManager.GetFocusedElement();
   var mapPopup = TopLevel.GetTopLevel(focusedMap);
   var mapPoint = focusedMap.TranslatePoint(new Avalonia.Point(8, focusedMap.Bounds.Height / 2), mapPopup).Value;
   mapPopup.MouseDown(mapPoint, MouseButton.Left); mapPopup.MouseUp(mapPoint, MouseButton.Left); LayoutTable();
   Check(map.PrimaryMap.FullName == "CERULEAN CITY.3-3" && !quick.IsDropDownOpen, "Clicking the previewed row opens Cerulean City.");

   map.NavigateTo(3, 0, 10, 10); LayoutTable();
   PressMapKey(PhysicalKey.G, OperatingSystem.IsMacOS() ? RawInputModifiers.Meta : RawInputModifiers.Control);
   var gotoField = main.FindControl<AngleTextBox>("GotoBox").GetTextBox();
   Check(gotoField.IsFocused, "Command-G focuses its search field from the map tab.");
   foreach (var key in "cerulean city") { main.KeyTextInput(key.ToString()); LayoutTable(); }
   Check(gotoField.Text == "cerulean city" && gotoField.IsFocused, "Command-G keeps every character typed in the map name.");
   PressMapKey(PhysicalKey.Enter);
   Check(map.PrimaryMap.FullName == "CERULEAN CITY.3-3" && !editor.GotoViewModel.ControlVisible, "Command-G Enter opens the correct map.");

   map.Templates.SelectedTemplate = HavenSoft.HexManiac.Core.ViewModels.Map.TemplateType.Item;
   map.ShowTemplateSettings = true; LayoutTable();
   var template = mapTab.GetVisualDescendants().OfType<Avalonia.Controls.Primitives.Popup>()
      .Single(p => p.IsOpen && ReferenceEquals(p.DataContext, map.Templates));
   var item = template.Child.GetVisualDescendants().OfType<AngleComboBox>()
      .Single(c => ReferenceEquals(c.ItemsSource, map.Templates.ItemOptions));
   item.Focus(); item.IsDropDownOpen = true; LayoutTable();
   var popupTop = TopLevel.GetTopLevel(item);
   popupTop.KeyTextInput("m"); LayoutTable();
   Check(map.Templates.ItemOptions[map.Templates.ItemID].StartsWith("m", StringComparison.OrdinalIgnoreCase), "Item template receives the typed letter through the popup.");
   Check(view.Model.RawData.SequenceEqual(rom) && view.ChangeHistory.IsSaved, "Quick Goto and choosing a template item preserve ROM and saved state.");
   tableWindow.Close();
}
Console.WriteLine($"CHECKS_PASSED:{checks}");
