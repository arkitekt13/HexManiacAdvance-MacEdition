# FireRed 3D Map Preview — paused experiment

**Paused January 1, 2027.** Keep this prototype on the local branch `experimental/fr-preview-3d`. The first pass is commit `a2144360`, based on Mac Edition 1.0.16 at `4d9e376a`. The visual review found incomplete border trees in Pallet Town. We stopped before attempting a fix or expanding coverage. No merge or release is planned.

## Reproduce the missing tree tips

1. Open a clean English FireRed 1.0 ROM (`BPRE0`) in HMA Mac. Open Pallet Town, bank 3, map 0. The playable layout measures 24 × 20 blocks.
2. In the regular map editor, inspect the pointed tops of the trees down both sides and across the north edge. Include the surrounding border in this comparison.
3. Choose **Edit Map Header → 3D Preview (Experimental)** and press **Reset**. At the default 39° tilt, the northern trees have flat tops. The rows down both sides also lose their pointed crowns. The southern edge shows partial tips.
4. Compare **Original** with **NPCs** off, then turn **Original** off and try 0° and 39°. The preview’s Original view uses the inner layout only, so it cannot replace the full editor view as a reference for the border.

The side-by-side review confirmed the missing tips. Their precise cause is still open. The user’s screenshots remain outside Git, as do the ROM and all extracted game art.

## Where to investigate first

Under `src/HexManiac.Avalonia/MapPreview/`, inspect these stages separately.

- **Source crop.** `PreviewScene.Capture` renders the layout through `BlockmapRun.RenderMap` without the editor’s surrounding border. Check which northern crown pixels are already missing before extraction.
- **Cutout boundaries.** `PalletScenery.Extract` matches non-overlapping 2 × 2 tree patterns starting at block IDs `0x1C` or `0x1E`. Connected trees share crown art across rows. Check whether a tip belongs to the bottom of the previous rectangle and moves away when the two cutouts tilt. Inspect the color mask and ground fill separately.
- **Overlap.** `PreviewCamera.Draw` projects the ground and draws upright sprites in foot-position order. Compare isolated cutouts with the final frame to see whether a nearer tree covers the crown behind it.

For the first follow-up, trace one north-edge tree and two consecutive side trees through all three stages. Only then decide whether to sample extra border rows, change the cutout anchors or adjust drawing order. Keep the playable grid and event coordinates unchanged. Avoid a fix tied to Pallet Town coordinates.

**Ready for another visual review when** the north and side trees have intact tips at the default tilt, the southern crop matches the intended map boundary, and tilting through 0°, 39° and 65° leaves no detached tips, doubled crowns or exposed holes. Check one rearranged map as well. Add a synthetic regression fixture with a crown crossing a block boundary.

## What works and what remains limited

- The separate preview window reads unsaved edits on **Refresh**. Drag to pan, scroll to zoom, or use the tilt slider, NPC toggle and Original comparison. The editor entry point is in `Controls/MapTab.axaml` and its code-behind. The window lives in `Windows/MapPreviewWindow.axaml` and its code-behind.
- The clean Pallet Town sample produced 46 scenery cutouts and three static object sprites. The two houses, lab, trees, fences, signs and mailboxes use pixels from the open ROM. No external art or emulator is required.
- The camera faces north. Buildings are upright façades. At steep angles they can obscure other objects. The fill beneath extracted art approximates the hidden ground with a sampled color. The preview has no walking mode, live game state, animated water or script-driven NPC visibility.
- The BPRE0 header permits compatible hacks to try the preview. Recognition uses a candidate block ID and a fingerprint of the complete rendered color pattern. Distinct recolors can survive. Changed IDs, merged colors or altered shapes may leave objects flat. Other towns and full ROM hacks remain unverified.

## Verification at the pause

The first pass passed 18 preview checks with the clean ROM and 93 existing map-rendering checks. These covered the borderless baseline, scene counts, depth order, transparency, window controls, refresh, in-memory sign movement, recoloring, unfamiliar art fallback and model preservation. **None of those checks asserts that a tree crown is visually complete.** If the fix changes how trees are grouped, review the count assertions in `tests/MapPreview/Program.cs`.

See `tests/MapPreview/README.md` for the .NET 8 commands and optional local ROM argument. Run the existing regression suite with `dotnet run --project tests/MapRendering`. Keep any new fixtures synthetic and game data out of version control.
