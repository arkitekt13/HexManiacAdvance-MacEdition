using System.Diagnostics;
using System.Text.Json;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.VisualTree;
using Avalonia;using Avalonia.Headless;using Avalonia.Threading;
using HavenSoft.HexManiac.AvaloniaUI;using HavenSoft.HexManiac.AvaloniaUI.MacPlatform;using HavenSoft.HexManiac.AvaloniaUI.Windows;
using HavenSoft.HexManiac.Core;using HavenSoft.HexManiac.Core.Models;using HavenSoft.HexManiac.Core.ViewModels;using HavenSoft.HexManiac.Review;
Directory.SetCurrentDirectory(AppContext.BaseDirectory);
AppBuilder.Configure<App>().UseStandardRuntimePlatformSubsystem().UseSkia().UseHeadless(new AvaloniaHeadlessPlatformOptions{UseHeadlessDrawing=false}).WithInterFont().SetupWithoutStarting();SynchronizationContext.SetSynchronizationContext(new AvaloniaSynchronizationContext());
int checks=0;void Check(bool ok,string message){checks++;if(!ok)throw new Exception(message);}
var root=Path.Combine(Path.GetTempPath(),"hma-profile-audit-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(root);
try{
 var profile=Path.Combine(root,"isolated profile");var names=new[]{"Tutorial Village.bin","Village [tutorial].bin","Village, v2.bin","Village \"notes\".bin","Haven's POKéMON 日本語.bin"};var paths=names.Select(n=>Path.Combine(root,n)).ToArray();
 var data=Enumerable.Repeat((byte)255,512).ToArray();data[0x100]=2;foreach(var path in paths)File.WriteAllBytes(path,data);
 using(var fs=new MacFileSystem(()=>null,appSupportDirectory:profile)){
  var first=new EditorViewModel(fs,InstantDispatch.Instance);Check(first.Count==0&&first.RecentFiles.Count==0&&!first.PreferScriptMapView&&!first.ShowScriptReferenceGrid,"Fresh isolated settings start at welcome with safe defaults.");
  first.PreferScriptMapView=true;first.ShowScriptReferenceGrid=true;first.InsertAutoActive=false;first.ZoomLevel=2;first.MaximumDiffSegments=17;first.MaximumSearchResults=321;foreach(var path in paths)first.RecentFiles.Add(path);first.WriteAppLevelMetadata();
 }
 string[] saved;
 using(var fs=new MacFileSystem(()=>null,appSupportDirectory:profile)){
  var next=new EditorViewModel(fs,InstantDispatch.Instance);Check(next.Count==0&&next.PreferScriptMapView&&next.ShowScriptReferenceGrid&&!next.InsertAutoActive&&next.ZoomLevel==2,"A fresh editor instance restores map/grid/assistance/zoom preferences without auto-opening a ROM.");
  Check(next.MaximumDiffSegments==17&&next.MaximumSearchResults==321,"Diff and search-result limits must restore from their own preference keys.");
  Check(paths.SequenceEqual(next.RecentFiles),"Recent paths with spaces, brackets, commas, quotes, apostrophes and Unicode must survive restart exactly.");
  saved=fs.MetadataFor(EditorViewModel.ApplicationName);Check(saved!=null&&fs.AppMetadataWarning==null,"The profile is readable without startup warnings.");
  Application.Current.Resources["FileSystem"]=fs;App.UpdateThemeDictionary(Application.Current.Resources,next.Theme);
  var window=new MainWindow{Editor=next,FileSystem=fs};Check(window.Width==1200&&window.Height==800,"Window geometry uses the existing safe default size.");window.Width=1400;window.Height=900;window.Editor=null;window.Close();
  var secondWindow=new MainWindow{Editor=next,FileSystem=fs};Check(secondWindow.Width==1200&&secondWindow.Height==800,"Window geometry is not currently persisted; reopening uses defaults.");secondWindow.Editor=null;secondWindow.Close();
 }
 // Reopen each exact persisted menu entry through its existing command, using only disposable files.
 foreach(var path in paths){
  var requested=new List<string>();var fs=new StubFileSystem{MetadataFor=name=>name==EditorViewModel.ApplicationName?saved:Array.Empty<string>(),Exists=File.Exists,LoadFile=name=>{requested.Add(name);return new LoadedFile(name,File.ReadAllBytes(name));},SaveMetadata=(_,_)=>true};
  var vm=new EditorViewModel(fs,InstantDispatch.Instance);vm.RecentFileViewModels.Single(entry=>entry.LongName==path).Open.Execute(null);
  var timer=Stopwatch.StartNew();while(vm.Count==0&&timer.Elapsed.TotalSeconds<10){Dispatcher.UIThread.RunJobs();Thread.Sleep(1);}
  Check(vm.SelectedTab is ViewPort opened&&opened.FullFileName==path&&requested.SequenceEqual(new[]{path}),"Recent menu reopens the exact selected disposable file.");
  Check(File.ReadAllBytes(path).SequenceEqual(data),"Reopening cannot edit file bytes.");vm.SelectedTab.Close.Execute(fs);
 }
 // Exercise the actual welcome-screen rows with two same-named projects.
 var copies = new[] { "First backup", "Second backup 日本語" }.Select(folder => Path.Combine(root, folder, "Village.bin")).ToArray();
 foreach (var path in copies) {
    Directory.CreateDirectory(Path.GetDirectoryName(path)!);
    File.WriteAllBytes(path, data);
 }
 var recentPaths = copies.Concat(paths.Take(3)).ToArray();
 var openedPaths = new List<string>();
 int pickerCalls = 0;
 var recentFs = new StubFileSystem {
    MetadataFor = name => name == EditorViewModel.ApplicationName
       ? new[] { "RecentFilesFormat = Json", $"RecentFiles = {JsonSerializer.Serialize(recentPaths)}" }
       : Array.Empty<string>(),
    Exists = File.Exists,
    LoadFile = path => {
       openedPaths.Add(path);
       return File.Exists(path) ? new LoadedFile(path, File.ReadAllBytes(path)) : null;
    },
    OpenFile = (_, _) => { pickerCalls++; return null; },
    SaveMetadata = (_, _) => true,
 };
 var recentEditor = new EditorViewModel(recentFs, InstantDispatch.Instance);
 Application.Current.Resources["FileSystem"] = recentFs;
 App.UpdateThemeDictionary(Application.Current.Resources, recentEditor.Theme);
 var recentWindow = new MainWindow { Editor = recentEditor, FileSystem = recentFs, Width = 1200, Height = 800 };
 recentWindow.Resources["FileSystem"] = recentFs;
 recentWindow.Show();
 void LayoutWelcome() {
    Dispatcher.UIThread.RunJobs();
    recentWindow.UpdateLayout();
    AvaloniaHeadlessPlatform.ForceRenderTimerTick();
    Dispatcher.UIThread.RunJobs();
 }
 LayoutWelcome();
 var welcome = recentWindow.FindControl<HavenSoft.HexManiac.AvaloniaUI.Controls.StartScreen>("WelcomeScreen")!;
 var recentPanel = welcome.FindControl<StackPanel>("WelcomeRecentProjects")!;
 Button[] Rows() => recentPanel.GetVisualDescendants().OfType<Button>()
    .Where(button => button.DataContext is RecentFileViewModel).ToArray();
 var rows = Rows();
 Check(recentPanel.IsEffectivelyVisible && rows.Length == 4, "Welcome displays only four of the five recent projects.");
 Check(rows.Select(row => row.Command).SequenceEqual(recentEditor.RecentFileViewModels.Take(4).Select(entry => entry.Open)),
    "The welcome rows use the four most recent Open Recent commands in order.");
 for (int i = 0; i < copies.Length; i++) {
    var row = rows[i];
    var folder = row.GetVisualDescendants().OfType<TextBlock>().Single(label => label.Name == "RecentProjectFolder");
    Check(folder.Text == Path.GetDirectoryName(copies[i]) && (string)ToolTip.GetTip(row) == copies[i],
       "Identically named projects show distinct parent folders and their full paths on hover.");
 }
 var point = rows[1].TranslatePoint(new Avalonia.Point(rows[1].Bounds.Width / 2, rows[1].Bounds.Height / 2), recentWindow)!.Value;
 void ClickSecondRecentRow() {
    recentWindow.MouseMove(point);
    recentWindow.MouseDown(point, MouseButton.Left);
    recentWindow.MouseUp(point, MouseButton.Left);
 }

 var fileMenu = NativeMenu.GetMenu(recentWindow)!.Items.OfType<NativeMenuItem>().Single(item => item.Header == "File").Menu!;
 var recentMenu = fileMenu.Items.OfType<NativeMenuItem>().Single(item => item.Header == "Open Recent");
 var nativeEntries = recentMenu.Menu!.Items.OfType<NativeMenuItem>().ToArray();
 Check(nativeEntries.Length == 5 && nativeEntries.Select(item => item.Command).SequenceEqual(recentEditor.RecentFileViewModels.Select(entry => entry.Open)),
    "File → Open Recent keeps all five project commands in order.");
 var expectedHeaders = copies.Select(path => $"Village — {Path.GetDirectoryName(path)}")
    .Concat(recentPaths.Skip(copies.Length).Select(path => Path.GetFileNameWithoutExtension(path))).ToArray();
 Check(nativeEntries.Select(item => item.Header).SequenceEqual(expectedHeaders),
    "File → Open Recent appends each parent path only to colliding names.");
 var nativeEntry = nativeEntries.Single(item => item.Command == rows[1].Command);
 var movedCopy = copies[1] + ".moved";
 File.Move(copies[1], movedCopy);

 ClickSecondRecentRow();
 LayoutWelcome();
 var welcomeError = welcome.FindControl<Border>("WelcomeError")!;
 var welcomeReportedPath = welcomeError.IsEffectivelyVisible && welcomeError.GetVisualDescendants().OfType<TextBlock>()
    .Any(label => label.Text?.Contains(copies[1], StringComparison.Ordinal) == true);
 recentEditor.ClearError.Execute(null);

 nativeEntry.Command!.Execute(nativeEntry.CommandParameter);
 LayoutWelcome();
 Check(pickerCalls == 0 && recentEditor.Count == 0 && openedPaths.SequenceEqual(new[] { copies[1], copies[1] }),
    "Both recent entry points try only the missing path without opening a picker or tab.");
 Check(welcomeReportedPath, "The welcome row displays the missing project's full path in the welcome error.");
 Check(recentEditor.ShowError && recentEditor.ErrorMessage.Contains(copies[1], StringComparison.Ordinal),
    "File → Open Recent reports the missing project's full path.");
 Check(recentEditor.RecentFiles.SequenceEqual(recentPaths), "A failed recent open keeps the same list for retry.");

 recentEditor.ClearError.Execute(null);
 File.Move(movedCopy, copies[1]);
 openedPaths.Clear();
 LayoutWelcome();
 ClickSecondRecentRow();
 var openTimer = Stopwatch.StartNew();
 while (recentEditor.Count == 0 && openTimer.Elapsed.TotalSeconds < 10) {
    LayoutWelcome();
    Thread.Sleep(1);
 }
 Check(openedPaths.SequenceEqual(new[] { copies[1] }) && recentEditor.SelectedTab is ViewPort copy && copy.FullFileName == copies[1],
    "Clicking the second same-named row opens the exact project in its row.");
 LayoutWelcome();
 Check(!welcome.IsEffectivelyVisible, "Opening a recent project hides the welcome screen.");
 recentEditor.SelectedTab.Close.Execute(recentFs);
 LayoutWelcome();
 var reopenedOrder = new[] { copies[1], copies[0], recentPaths[2], recentPaths[3] };
 Check(welcome.IsEffectivelyVisible && Rows().Select(row => ((RecentFileViewModel)row.DataContext!).LongName).SequenceEqual(reopenedOrder),
    "Closing the project brings welcome back with the latest four projects and the opened copy first.");
 var reorderedNativeMenu = recentMenu.Menu!.Items.OfType<NativeMenuItem>().ToArray();
 Check(reorderedNativeMenu.Select(item => item.Header).SequenceEqual(new[] { expectedHeaders[1], expectedHeaders[0] }.Concat(expectedHeaders.Skip(2))) &&
    reorderedNativeMenu.Select(item => item.Command).SequenceEqual(recentEditor.RecentFileViewModels.Select(entry => entry.Open)),
    "File → Open Recent refreshes the disambiguated labels and their exact commands when recency changes.");
 recentWindow.Width = 500;
 recentWindow.Height = 400;
 LayoutWelcome();
 var scroll = welcome.FindControl<ScrollViewer>("WelcomeScroll")!;
 Check(scroll.Extent.Height > scroll.Viewport.Height && scroll.Viewport.Width > 0,
    "The populated welcome content can scroll at a small window size.");
 Check(copies.All(path => File.ReadAllBytes(path).SequenceEqual(data)), "Opening from welcome leaves both ROM copies unchanged.");
 recentWindow.Editor = null;
 recentWindow.Close();
 // Existing literal/single-quoted and Windows-path profile entries retain their exact meaning.
 foreach(var legacy in new[]{"RecentFiles = [\"/roms/Village [demo], v1.bin\"]","RecentFiles = ['C:\\roms\\test.bin']","RecentFiles = [\"C:\\roms\\test.bin\"]"}){
  var expected=legacy.Contains("/roms/")?"/roms/Village [demo], v1.bin":"C:\\roms\\test.bin";
  string[] upgraded=null;var vm=new EditorViewModel(new StubFileSystem{MetadataFor=_=>new[]{legacy},Exists=path=>path==expected,SaveMetadata=(_,lines)=>{upgraded=lines;return true;}},InstantDispatch.Instance);
  Check(vm.RecentFiles.SequenceEqual(new[]{expected}),"Legacy quoted paths remain exact without interpreting Windows backslashes as escapes.");
  vm.WriteAppLevelMetadata();var migrated=new EditorViewModel(new StubFileSystem{MetadataFor=_=>upgraded,Exists=path=>path==expected},InstantDispatch.Instance);
  Check(upgraded.Contains("RecentFilesFormat = Json")&&migrated.RecentFiles.SequenceEqual(new[]{expected}),"Saving a legacy profile migrates its exact path without guessing escape meanings.");
 }
 foreach(var bad in new[]{"RecentFiles = [broken]","RecentFiles = [12]","RecentFiles = [null, \"\", \"/missing\"]"}){
  var vm=new EditorViewModel(new StubFileSystem{MetadataFor=_=>new[]{"RecentFilesFormat = Json",bad,"PreferScriptMapView = True"},Exists=_=>false},InstantDispatch.Instance);
  Check(vm.Count==0&&vm.RecentFiles.Count==0&&vm.PreferScriptMapView,"Malformed/missing recent entries do not crash startup or discard unrelated preferences.");
 }
 foreach(var setting in new[]{new[]{"MaximumSearchResults = 321"},new[]{"MaximumDiffSegments = 17"},new[]{"MaximumDiffSegments = 17","MaximumSearchResults = invalid"}}){
  var vm=new EditorViewModel(new StubFileSystem{MetadataFor=_=>setting},InstantDispatch.Instance);
  Check(vm.MaximumSearchResults==(setting.Length==1&&setting[0].StartsWith("MaximumSearchResults")?321:400),"A missing/invalid search limit uses its own default independently of diff settings.");
 }
 using(var f=new WorkflowFixture()){
  var prefs=Path.Combine(profile,"external-emulator.txt");var application=Path.Combine(root,"Applications with spaces","mGBA.app");Directory.CreateDirectory(Path.Combine(application,"Contents"));File.WriteAllText(Path.Combine(application,"Contents","Info.plist"),"synthetic application");
  int picks=0,starts=0;var errors=new List<string>();var bytes=f.Model.RawData.ToArray();
  var launcher=new ExternalEmulatorLauncher(prefs,()=>{picks++;return Task.FromResult(application);},info=>{starts++;Check(info.ArgumentList.SequenceEqual(new[]{"-a",application,f.View.FullFileName}),"Remembered emulator and ROM are separate launch arguments.");return Task.FromResult<string>(null);});
  UiSync.Run(()=>launcher.LaunchAsync(f.View,f.FileSystem,()=>false,errors.Add));
  launcher=new ExternalEmulatorLauncher(prefs,()=>{picks++;return Task.FromResult<string>(null);},_=>{starts++;return Task.FromResult<string>(null);});UiSync.Run(()=>launcher.LaunchAsync(f.View,f.FileSystem,()=>false,errors.Add));
  Check(picks==1&&starts==2&&errors.Count==0&&bytes.SequenceEqual(f.Model.RawData),"A new launcher reuses the saved emulator without touching the ROM or starting a real process.");
 }
 Check(paths.All(path=>File.ReadAllBytes(path).SequenceEqual(data)),"Every disposable opened file remains unchanged at the end of the profile audit.");
}finally{Directory.Delete(root,true);}
Console.WriteLine($"CHECKS_PASSED:{checks}");
