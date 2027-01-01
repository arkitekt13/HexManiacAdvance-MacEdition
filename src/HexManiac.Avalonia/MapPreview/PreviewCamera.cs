using System;

namespace HavenSoft.HexManiac.AvaloniaUI.MapPreview;

// Fixed bearing, perspective ground and camera-facing sprites. Invert the ground
// projection once per screen row to avoid gaps between adjacent metatiles.
public sealed class PreviewCamera {
   public double Tilt { get; set; } = 39;
   public double Zoom { get; set; } = 1;
   public double PanX { get; set; }
   public double PanY { get; set; }
   public bool Original { get; set; }
   public bool Actors { get; set; } = true;

   public void Draw(PreviewScene scene, int width, int height, short[] frame) {
      Array.Fill(frame, (short)0x0caa);
      var angle = (Original ? 0 : Tilt) * Math.PI / 180;
      double pitch = Math.Cos(angle);
      double depth = 0.35 * Math.Sin(angle) / Math.Max(scene.Width, scene.Height);
      double near = 1 - depth * scene.Height / 2;
      double scale = Zoom * 0.89 * near * Math.Min((double)width / scene.Width, height / (scene.Height * pitch));
      double cx = width / 2.0 + PanX, cy = height / 2.0 + PanY;
      double halfW = scene.Width / 2.0, halfH = scene.Height / 2.0;
      double Project(double y) => cy + (y - halfH) * scale * pitch / (1 - depth * (y - halfH));
      cy -= (Project(0) + Project(scene.Height)) / 2 - cy;
      var ground = Original ? scene.Original : scene.Ground;
      for (int row = Math.Max(0, (int)Project(0)); row < Math.Min(height, Project(scene.Height)); row++) {
         double screen = row + 0.5 - cy;
         double y = screen / (scale * pitch + screen * depth);
         int sy = (int)Math.Floor(y + halfH);
         if (sy < 0 || sy >= scene.Height) continue;
         double step = (1 - depth * y) / scale;
         int start = Math.Max(0, (int)Math.Ceiling(cx - halfW / step - 0.5));
         int end = Math.Min(width, (int)Math.Ceiling(cx + halfW / step - 0.5));
         for (int x = start; x < end; x++) {
            int sx = Math.Clamp((int)((x + 0.5 - cx) * step + halfW), 0, scene.Width - 1);
            frame[row * width + x] = ground[sy * scene.Width + sx];
         }
      }

      // A shallow rim uses the map's own southern edge. It disappears overhead.
      int edge = (int)Math.Ceiling(Project(scene.Height) - 0.5) - 1;
      int thickness = (int)Math.Round(8 * scale * Math.Sin(angle));
      if (edge >= 0 && edge < height && thickness > 0) {
         for (int y = edge + 1; y <= Math.Min(height - 1, edge + thickness); y++) {
            int start = Math.Max(0, (int)Math.Ceiling(cx - halfW * scale / near - 0.5));
            int end = Math.Min(width, (int)Math.Ceiling(cx + halfW * scale / near - 0.5));
            for (int x = start; x < end; x++)
               frame[y * width + x] = (short)((frame[edge * width + x] & 0x7bde) >> 1);
         }
      }

      foreach (var item in scene.Objects) {
         if (item.Actor ? !Actors : Original) continue;
         double size = scale / (1 - depth * (item.Feet - halfH));
         double left = cx + (item.Center - halfW - item.Width / 2.0) * size;
         double bottom = Project(item.Feet), top = bottom - item.Height * size;
         int start = Math.Max(0, (int)Math.Ceiling(left - 0.5));
         int end = Math.Min(width, (int)Math.Ceiling(left + item.Width * size - 0.5));
         int last = Math.Min(height, (int)Math.Ceiling(bottom - 0.5));
         for (int y = Math.Max(0, (int)Math.Ceiling(top - 0.5)); y < last; y++) {
            int src = Math.Clamp((int)((y + 0.5 - top) / size), 0, item.Height - 1) * item.Width;
            for (int x = start; x < end; x++) {
               var color = item.Pixels[src + Math.Clamp((int)((x + 0.5 - left) / size), 0, item.Width - 1)];
               if (color >= 0) frame[y * width + x] = color;
            }
         }
      }
   }
}
