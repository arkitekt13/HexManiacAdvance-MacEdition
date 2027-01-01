using System;
using System.IO;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using HavenSoft.HexManiac.AvaloniaUI.Implementations;
using HavenSoft.HexManiac.AvaloniaUI.MapPreview;
using HavenSoft.HexManiac.Core.ViewModels.Map;

namespace HavenSoft.HexManiac.AvaloniaUI.Windows;

public partial class MapPreviewWindow : Window {
   private readonly PreviewCamera camera = new();
   private PreviewScene scene;
   private WriteableBitmap front, back;
   private short[] pixels;
   private Point? drag;
   private bool pending, closed;

   public MapPreviewWindow() {
      InitializeComponent();
      RenderOptions.SetBitmapInterpolationMode(View, BitmapInterpolationMode.None);
      Tilt.Value = camera.Tilt;
      Tilt.ValueChanged += (_, _) => QueueDraw();
      Zoom.ValueChanged += (_, _) => QueueDraw();
      Actors.IsCheckedChanged += (_, _) => QueueDraw();
      Original.IsCheckedChanged += (_, _) => QueueDraw();
      Reset.Click += (_, _) => ResetCamera();
      Viewport.SizeChanged += (_, _) => QueueDraw();
      View.PointerWheelChanged += (_, e) => {
         Zoom.Value = Math.Clamp(Zoom.Value * Math.Pow(1.12, e.Delta.Y), Zoom.Minimum, Zoom.Maximum);
         e.Handled = true;
      };
      View.PointerPressed += (_, e) => {
         if (!e.GetCurrentPoint(View).Properties.IsLeftButtonPressed) return;
         drag = e.GetPosition(View);
         e.Pointer.Capture(View);
      };
      View.PointerMoved += (_, e) => {
         if (drag is not Point previous) return;
         var current = e.GetPosition(View);
         camera.PanX += current.X - previous.X;
         camera.PanY += current.Y - previous.Y;
         drag = current;
         QueueDraw();
      };
      View.PointerReleased += (_, e) => { drag = null; e.Pointer.Capture(null); };
      View.PointerCaptureLost += (_, _) => drag = null;
      Closed += (_, _) => {
         closed = true;
         View.Source = null;
         front?.Dispose();
         back?.Dispose();
      };
   }

   public MapPreviewWindow(Func<BlockMapViewModel> current) : this() {
      Refresh.Click += (_, _) => Reload(current());
      Reload(current());
   }

   private void Reload(BlockMapViewModel map) {
      try {
         if (map == null) throw new InvalidDataException("Select a map in the editor first.");
         var next = PreviewScene.Capture(map);
         if (next.Name != scene?.Name) ResetCamera();
         scene = next;
         MapName.Text = scene.Name;
         int actors = scene.Objects.Count(o => o.Actor);
         Counts.Text = $"{scene.Width / 16} × {scene.Height / 16} blocks   ·   {scene.Objects.Length - actors} cutouts   ·   {actors} NPCs";
         ErrorText.Text = "";
         QueueDraw();
      } catch (Exception ex) {
         scene = null;
         View.Source = null;
         MapName.Text = "Preview unavailable";
         Counts.Text = "FireRed 1.0 · Experimental";
         ErrorText.Text = ex is InvalidDataException ? ex.Message : $"Could not read map graphics. {ex.Message}";
      }
   }

   private void ResetCamera() {
      camera.PanX = camera.PanY = 0;
      Tilt.Value = new PreviewCamera().Tilt;
      Zoom.Value = 1;
      Original.IsChecked = false;
      QueueDraw();
   }

   private void QueueDraw() {
      if (pending || closed) return;
      pending = true;
      Dispatcher.UIThread.Post(() => {
         pending = false;
         if (scene == null || closed) return;
         int w = (int)Viewport.Bounds.Width, h = (int)Viewport.Bounds.Height;
         if (w <= 0 || h <= 0) return;
         camera.Original = Original.IsChecked == true;
         camera.Actors = Actors.IsChecked == true;
         camera.Zoom = Zoom.Value;
         camera.Tilt = Tilt.Value;
         Tilt.IsEnabled = !camera.Original;
         Degrees.Text = camera.Original ? "0°" : $"{camera.Tilt:0}°";
         if (pixels?.Length != w * h) pixels = new short[w * h];
         camera.Draw(scene, w, h, pixels);
         var target = PixelBuffer.EnsureSize(back, w, h);
         if (target != back) back?.Dispose();
         PixelBuffer.Write555(target, pixels, w, h);
         View.Source = target;
         back = front;
         front = target;
      }, DispatcherPriority.Render);
   }
}
