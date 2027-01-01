# FireRed 1.0 map preview

**Paused experiment.** See the [handoff and known issues](../../docs/FR_3D_MAP_PREVIEW.md) before resuming work on border trees.

Open a BPRE0 ROM in the Mac editor. In the map editor choose Pallet Town (bank 3, map 0), then **Edit Map Header → 3D Preview (Experimental)**. The window takes a snapshot of the active map. Press **Refresh** after edits or changing maps. The preview reads the open model and never needs a saved ROM. Drag to pan, scroll to zoom, and adjust tilt from overhead to 65°. For the clean editor baseline, select **Original** and clear **NPCs**.

This is a fixed-bearing diorama with a perspective ground plane. House fronts, the lab, trees, mailboxes, fences and signs use cutouts from matching Pallet Town block patterns. A block ID only selects candidate rules. The rule verifies the complete rendered color pattern with colors numbered by first appearance. Distinct recolors can match. Altered geometry, changed IDs and merged colors can fall back to flat art. The fill under each cutout is an approximation sampled from the same artwork. At steep angles the fronts can hide nearby objects. NPCs are static object events and do not reflect game flags, script timing, or variable sprites. No emulator or external art is used.

## Run the checks

From the repository root with .NET 8, run

```sh
dotnet build tests/MapPreview --disable-build-servers -m:1
dotnet tests/MapPreview/bin/Debug/net8.0/MapPreview.dll
dotnet tests/MapPreview/bin/Debug/net8.0/MapPreview.dll "/absolute/path/to/clean-fire-red-1.0.gba"
```

Without a ROM the checks use a synthetic scene. The optional integration checks exercise the HMA reader, headless Avalonia window and camera controls. They also move a sign, recolor pixels and substitute unfamiliar artwork in memory. Only use a clean English FireRed 1.0 ROM for these expectations. Keep the ROM, screenshots and game data outside the repository.
