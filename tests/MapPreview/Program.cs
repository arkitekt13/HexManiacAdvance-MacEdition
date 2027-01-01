using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using HavenSoft.HexManiac.AvaloniaUI.MapPreview;
using HavenSoft.HexManiac.AvaloniaUI.Windows;
using HavenSoft.HexManiac.Core.Models;
using HavenSoft.HexManiac.Core.Models.Map;
using HavenSoft.HexManiac.Core.ViewModels;
using HavenSoft.HexManiac.Core.ViewModels.Map;

int checks = 0;
void Check(bool condition, string message) {
   if (!condition) throw new InvalidOperationException(message);
   checks++;
}

var field = Enumerable.Repeat((short)1, 64 * 64).ToArray();
var actor = new Cutout(32, 32, 2, [2, -1, 2, 2], true);
var front = new Cutout(32, 33, 2, [-1, 3, 3, 3, 3, 3]);
var demo = new PreviewScene("test", 64, 64, field, field, [actor, front]);
var camera = new PreviewCamera { Zoom = 1 / 0.89, Tilt = 0 };
var frame = new short[field.Length];
camera.Draw(demo, 64, 64, frame);
Check(frame[30 * 64 + 31] == 2 && frame[31 * 64 + 31] == 3, "Occlusion and transparency");
camera.Original = true;
camera.Actors = false;
camera.Draw(demo, 64, 64, frame);
Check(frame.SequenceEqual(field), "Original without actors");
camera.Original = false;
camera.Tilt = 65;
camera.PanX = -130;
camera.PanY = 0;
camera.Zoom = 5;
camera.Draw(demo, 64, 64, frame);
Check(frame.Any(p => p == 1) && frame.Any(p => p != 1), "Clipping");
if (args.Length == 0) {
   Console.WriteLine($"CHECKS_PASSED:{checks} (pass a clean FireRed 1.0 path for integration checks)");
   return;
}

var bytes = File.ReadAllBytes(args[0]);
AppBuilder.Configure<HavenSoft.HexManiac.AvaloniaUI.App>().UseStandardRuntimePlatformSubsystem().UseSkia()
   .UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false }).SetupWithoutStarting();
SynchronizationContext.SetSynchronizationContext(new AvaloniaSynchronizationContext());
Directory.SetCurrentDirectory(AppContext.BaseDirectory);
var s = new Singletons();
var model = new HardcodeTablesModel(s, bytes.ToArray(), new StoredMetadata(Array.Empty<string>()));
model.InitializationWorkload.Wait();
var fs = new StubFileSystem();
var editor = new EditorViewModel(fs, InstantDispatch.Instance);
HavenSoft.HexManiac.AvaloniaUI.App.UpdateThemeDictionary(Application.Current!.Resources, editor.Theme);
var vp = new ViewPort("preview", model, InstantDispatch.Instance, s, fs: fs);
var map = new BlockMapViewModel(fs, new MapTutorialsViewModel(), vp, new Format(model), null, 3, 0) {
   IncludeBorders = false, ShowEvents = MapDisplayOptions.NoEvents
};
var saved = vp.ChangeHistory.IsSaved;
var metadata = model.ExportMetadata(null, s.MetadataInfo).Serialize();
var scene = PreviewScene.Capture(map);
Check(scene.Width == 384 && scene.Height == 320, "Pallet Town dimensions");
Check(scene.Objects.Count(o => o.Actor) == 3 && scene.Objects.Length == 49, "Pallet Town cutouts");
Check(scene.Objects.SequenceEqual(scene.Objects.OrderBy(o => o.Feet)), "Depth order");
Check(metadata.SequenceEqual(model.ExportMetadata(null, s.MetadataInfo).Serialize()), "Metadata changed");
Check(scene.Original.SequenceEqual(map.PixelData), "Baseline differs from HMA");
var window = new MapPreviewWindow(() => map);
window.Show();
void Pump() { window.UpdateLayout(); Dispatcher.UIThread.RunJobs(); }
Pump();
var view = window.FindControl<Image>("View")!;
Check(view.Source is WriteableBitmap, "Preview did not draw");
var first = view.Source;
window.FindControl<CheckBox>("Original")!.IsChecked = true;
Pump();
Check(view.Source != first && !window.FindControl<Slider>("Tilt")!.IsEnabled, "Original toggle");
window.FindControl<Button>("Reset")!.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
Pump();
Check(window.FindControl<Slider>("Tilt")!.IsEnabled, "Reset");
Check(model.RawData.SequenceEqual(bytes) && saved == vp.ChangeHistory.IsSaved, "Preview changed ROM or saved state");

// Change only the in-memory fixture. Move a sign and replace its old cell with grass.
int start = new LayoutModel(map.GetLayout()).BlockMap.Start;
int Cell(int x, int y) => start + (24 * y + x) * 2;
Array.Copy(model.RawData, Cell(5, 14), model.RawData, Cell(8, 14), 2);
Array.Copy(model.RawData, Cell(9, 14), model.RawData, Cell(5, 14), 2);
var moved = PreviewScene.Capture(map);
Check(moved.Objects.Any(o => o.Center == 136 && o.Feet == 240) &&
   !moved.Objects.Any(o => o.Center == 88 && o.Feet == 240), "Moved sign");
Check(!moved.Original.SequenceEqual(scene.Original), "Snapshot isolation");
var sign = map.BlockRenders[3].PixelData;
for (int i = 0; i < sign.Length; i++) sign[i] ^= 31;
Check(PreviewScene.Capture(map).Objects.Length == 49, "Palette-only change");
sign[0] = sign[7];
var custom = PreviewScene.Capture(map);
Check(custom.Objects.Length == 48 && custom.Ground[224 * 384 + 128] == sign[0], "Custom art fallback");
window.FindControl<Button>("Refresh")!.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
Pump();
Check(window.FindControl<TextBlock>("Counts")!.Text!.Contains("45 cutouts"), "Refresh");
window.Close();
model.RawData[0xBC] = 1;
try { PreviewScene.Capture(map); Check(false, "Accepted wrong version"); }
catch (InvalidDataException) { checks++; }
Console.WriteLine($"CHECKS_PASSED:{checks}");
