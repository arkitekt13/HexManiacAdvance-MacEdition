using HavenSoft.HexManiac.Core.Models.Runs;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HavenSoft.HexManiac.Core.Models;
using HavenSoft.HexManiac.Core.Models.Map;
using HavenSoft.HexManiac.Core.ViewModels.Map;
using HexManiac.Core.Models.Runs.Sprites;

namespace HavenSoft.HexManiac.AvaloniaUI.MapPreview;

public record Cutout(int Center, int Feet, int Width, short[] Pixels, bool Actor = false) {
   public int Height => Pixels.Length / Width;
}

// All coordinates are source pixels. No live model references leave Capture.
public record PreviewScene(string Name, int Width, int Height, short[] Original, short[] Ground, Cutout[] Objects) {
   public static PreviewScene Capture(BlockMapViewModel map) {
      var layout = new LayoutModel(map.GetLayout());
      var cells = layout.BlockMap;
      if (cells.Model == null || cells.Model.GetGameCode() != HardcodeTablesModel.FireRed)
         throw new InvalidDataException("Open a FireRed 1.0 (BPRE0) map to use this preview.");
      if (cells.Width is < 1 or > 512 || cells.Height is < 1 or > 512 ||
          cells.Width * cells.Height > 32768 || cells.Start < 0 ||
          cells.Start > cells.Model.Count - 2 * cells.Width * cells.Height)
         throw new InvalidDataException("The map layout is missing, invalid or too large to preview.");

      var blocks = map.BlockRenders;
      var ids = new int[cells.Width * cells.Height];
      for (int y = 0; y < cells.Height; y++)
         for (int x = 0; x < cells.Width; x++) {
            int id = cells[x, y].Tile;
            if (id >= blocks.Count || blocks[id]?.PixelData?.Length != 256)
               throw new InvalidDataException($"Missing block {id:X3} at ({x}, {y}).");
            ids[y * cells.Width + x] = id;
         }
      var pixels = BlockmapRun.RenderMap(cells.Model, cells.Start, cells.Width, cells.Height, blocks).PixelData;
      var ground = (short[])pixels.Clone();
      var objects = new List<Cutout>();
      PalletScenery.Extract(ids, cells.Width, pixels, ground, objects);

      // Read object rows directly. The editor's full event discovery can annotate scripts.
      var sprites = cells.Model.GetTableModel(HardcodeTablesModel.OverworldSprites);
      if (sprites != null) {
         foreach (var obj in new MapModel(map.GetMapModel()).Events.Objects) {
            if (obj.X < 0 || obj.Y < 0 || obj.X >= cells.Width || obj.Y >= cells.Height ||
                obj.Graphics < 0 || obj.Graphics >= sprites.Count || obj.Graphics >= 240) continue;
            obj.Element.TryGetValue("moveType", out int move);
            if (move == 76) continue;
            var facing = move switch { 7 => 1, 9 => 2, 10 => 3, _ => 0 };
            var sprite = ObjectEventViewModel.Render(cells.Model, sprites, null, obj.Graphics, facing, () => -1);
            if (sprite?.PixelData == null || sprite.PixelWidth <= 0 || sprite.PixelHeight <= 0) continue;
            var art = sprite.PixelData.Select(p => p == sprite.Transparent ? (short)-1 : p).ToArray();
            objects.Add(new Cutout(obj.X * 16 + 8, (obj.Y + 1) * 16, sprite.PixelWidth, art, true));
         }
      }
      return new PreviewScene(map.FullName, cells.Width * 16, cells.Height * 16, pixels, ground,
         objects.OrderBy(o => o.Feet).ToArray());
   }
}

internal static class PalletScenery {
   // First block is only a lookup hint. Match the whole rectangle by pixel pattern,
   // numbering colors in encounter order so distinct palette recolors still work.
   // The mask identifies background colors by that same order, never by RGB.
   private record Rule(int First, int W, int H, uint Pattern, int Fill, int[] Background);
   private static readonly ILookup<int, Rule> Rules = new Rule[] {
      new(0x1c, 2, 2, 0x86487dd0, 0, [0,1,6]),
      new(0x1c, 2, 2, 0x6ece384d, 0, [0,1,6,7]),
      new(0x1e, 2, 2, 0xbba27a29, 0, [0,5,6]),
      // Connected forest edges share the next tree's crown.
      new(0x1c, 2, 2, 0x5513c388, 0, [0,1,6]),
      new(0x1c, 2, 2, 0x1e78963c, 0, [0,1,6,7,8]),
      new(0x1e, 2, 2, 0xbc15ea25, 0, [0,5,6]),
      new(0x03, 1, 1, 0x2b32aecf, 0, [0,6]),
      new(0x2a5, 1, 2, 0x340b5d7e, 0, [0,2]),
      new(0x02, 1, 1, 0x29a9cc09, 6, [6]),
      new(0x284, 1, 1, 0xdf2f5fcd, 9, [0,2,5,9]),
      new(0x287, 1, 1, 0xe22ed2fb, 0, [0,1,9,10]),
      // House and lab façades. No unseen sides or backs are synthesized.
      new(0x281, 5, 5, 0xf0aa9a5f, 13, [0,1,2,3,13]),
      new(0x2a8, 7, 5, 0xba2f8737, 0, [0,1,2,3]),
   }.ToLookup(r => r.First);

   internal static void Extract(int[] ids, int columns, short[] source, short[] ground, List<Cutout> objects) {
      int stride = columns * 16;
      var used = new bool[ids.Length];
      for (int cell = 0; cell < ids.Length; cell++) {
         int x = cell % columns, y = cell / columns;
         if (used[cell]) continue;
         foreach (var rule in Rules[ids[cell]]) {
            if (x + rule.W > columns || y + rule.H > ids.Length / columns) continue;
            bool overlaps = false;
            for (int j = 0; j < rule.H; j++)
               for (int i = 0; i < rule.W; i++) overlaps |= used[cell + j * columns + i];
            if (overlaps) continue;
            int width = rule.W * 16, height = rule.H * 16;
            int Offset(int i) => (y * 16 + i / width) * stride + x * 16 + i % width;
            var colors = new Dictionary<short, int>();
            uint hash = 2166136261;
            for (int i = 0; i < width * height; i++) {
               short p = source[Offset(i)];
               if (!colors.TryGetValue(p, out int index)) colors[p] = index = colors.Count;
               hash = unchecked((hash ^ (uint)index) * 16777619);
            }
            if (hash != rule.Pattern || colors.Count <= rule.Fill) continue;
            var fill = colors.First(c => c.Value == rule.Fill).Key;
            var cutout = new short[width * height];
            for (int i = 0; i < cutout.Length; i++) {
               int pos = Offset(i);
               short p = source[pos];
               bool background = rule.Background.Contains(colors[p]);
               cutout[i] = background ? (short)-1 : p;
               if (!background) ground[pos] = fill;
            }
            for (int j = 0; j < rule.H; j++)
               for (int i = 0; i < rule.W; i++) used[cell + j * columns + i] = true;
            objects.Add(new Cutout(x * 16 + width / 2, y * 16 + height, width, cutout));
            break;
         }
      }
   }
}
