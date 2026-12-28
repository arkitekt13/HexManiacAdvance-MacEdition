# HexManiacAdvance Mac Edition

<img src="assets/macos/AppIcon.png" alt="HMA Mac Edition map icon" width="112">

A macOS edition of **HexManiacAdvance**, an editor for Pokémon Game Boy Advance ROMs,
with improvements to Mac controls, map editing, scripting and reliability.

Built on the remarkable work of **[Haven](https://github.com/haven1433/HexManiacAdvance)**,
who created HexManiacAdvance and its extensive tutorials, and
**[xavierkeys](https://github.com/Xkeys-bot/HexManiacAdvance-mac)**, who established the original
working Mac port. Thank you both for making this edition possible.

Mac Edition is maintained by [arkitekt13](https://github.com/arkitekt13).

**Mac Edition 1.0.8 is released for Apple Silicon**, signed with Developer ID and notarized by Apple.
Version 1.0.8 fixes Find Next and Previous and lets Find search the current ROM from Map View. See the [1.0.8 release notes](docs/RELEASE_NOTES_1.0.8.md).

See the [feature and accomplishment summary](output/pdf/HexManiacAdvance_MacEdition_Accomplishments.pdf).
Maintainers can follow the [signing and notarization guide](docs/MAC_SIGNING.md) for future releases.

## Installation

### Option 1: Download the app

**[Download the latest Mac Edition for Apple Silicon](https://github.com/arkitekt13/HexManiacAdvance-MacEdition/releases/latest)** · [Release history](RELEASE_NOTES.md)

1. Download the **Apple Silicon / arm64** ZIP for an M-series Mac.
2. Open Downloads. If the ZIP has not unpacked automatically, double-click it.
3. Drag **HexManiacAdvance.app** into **Applications**.
4. Open the app from Applications, click **Open ROM**, and choose your `.gba` file.

Save your work and quit HMA before replacing the app. To check for an update from HMA, choose **Help → Check for Updates…**.

The release is **Developer ID signed and Apple-notarized**. No .NET installation is needed.
Game ROMs and emulators are not included. Keep your project's `.gba` and matching `.toml` together.
The current release supports Apple Silicon. Intel hardware remains unverified.
See the [Mac usage guide](docs/MAC_SETUP.md) for controls, utilities and troubleshooting.

### Option 2: Download and run the source code

1. Open **Apple menu → About This Mac**. If it lists an **Apple M-series chip**, choose **Arm64** in the next step. If it lists an **Intel processor**, choose **x64**.
2. Open the **[.NET 8 download page](https://dotnet.microsoft.com/en-us/download/dotnet/8.0)**. In **Build apps – SDK**, find the **macOS** row. Under **Installers**, download **Arm64** or **x64** for your Mac. Open the downloaded installer and finish installation.
3. **[Download the source ZIP](https://github.com/arkitekt13/HexManiacAdvance-MacEdition/archive/refs/heads/avalonia-port.zip)** and save it in **Downloads**.
4. Open Downloads. If the ZIP has not unpacked automatically, double-click it. Leave the extracted folder in Downloads, named **HexManiacAdvance-MacEdition-avalonia-port**.
5. Press **Command-Space**, type **Terminal**, and press **Return**.
6. Copy this entire command, paste it into Terminal, and press **Return**:

```sh
cd "$HOME/Downloads/HexManiacAdvance-MacEdition-avalonia-port" &&
dotnet run --project src/HexManiac.Avalonia/HexManiac.Avalonia.csproj
```

7. Wait for the app to open. The first launch downloads the files it needs and builds the app.
8. Click **Open ROM** and choose your `.gba` file.

Keep Terminal open while using this version. To launch it again later, repeat steps 5–6.
If a command fails, see [source launch troubleshooting](docs/MAC_SETUP.md#source-launch-troubleshooting).

## Features

### ROM utilities

- **SCADE ROM base utility** - Start your own FireRed hack with a feature-rich ROM base built on expanded CFRU (Complete FireRed Upgrade) and DPE (Dynamic Pokémon Expansion), with additional features and fixes by [ShinyMiner & Team](https://github.com/Shiny-Miner/CFRU-expansion). HMA applies the patch to your exact unmodified English FireRed 1.0 ROM and installs the matching editor definitions (TOML) beside it automatically.
- **Ikarus Visual Upgrade for vanilla FireRed** - Apply the visual and map upgrade to a 16 MiB English FireRed 1.0 or 1.1 vanilla-based project after creating a verified ROM/TOML backup. Undo and Redo are available.
- **Ikarus Visual Upgrade for SCADE (Experimental)** - Create a new ROM and matching TOML from the exact fresh output of the bundled SCADE utility. This path uses a relocated graphics patch with limited gameplay testing. [Utility requirements and testing limits](docs/IKARUS_UTILITIES.md).
- **Tutorial Village** - Create the supplied tutorial as a new ROM and matching TOML from exact unmodified English FireRed 1.1. Explore its map, NPCs and event scripts as editable examples; the original base stays unchanged.

Ikarus changes some map layouts and behaviors as well as graphics. Start with a fresh or minimally edited vanilla project for the vanilla path. Use the SCADE-specific utility for SCADE projects because the original IPS overlaps expanded sprite data.

### Utility credits

| Included utility | Creators and original project |
| --- | --- |
| SCADE | **ShinyMiner & Team** — [CFRU Expansion](https://github.com/Shiny-Miner/CFRU-expansion) |
| Ikarus Visual Upgrade | **Ikarus & Many Contributors** — [Ikarus Tileset Patch V3.2](https://www.pokecommunity.com/threads/ikarus-tileset-patch-v3-2-fixed-version-gen-4-tiles-for-fire-red.532686/) |

The Ikarus fixed release includes bug fixes by **LibertyTwins**. Full contributor credits
and creator notes are preserved with the bundled utilities; HMA provides their installation workflow.

### SCADE Pokédex editing

- **Pokémon forms** - Edit alternate form categories, descriptions, heights, and weights. The description editor wraps long lines and places the scrollbar beside the text. [Pokédex form editing notes](docs/RELEASE_NOTES_1.0.5.md).
- **Regional Pokédex order** - Open `data.pokedex.displayorder` with Command-G to choose which species or form appears in each slot. Use the National Dex reorder tool to change National numbering separately. [Regional display order notes](docs/RELEASE_NOTES_1.0.6.md).
- **Existing projects** - When a supported SCADE or SCADE + Ikarus project is missing the Regional Dex table, choose **Add Regional Dex Table** from the notice or **Utilities**. Save normally to keep the definition in your existing TOML. [Project upgrade notes](docs/RELEASE_NOTES_1.0.7.md).

### Map editing

- **Trackpad panning and zoom** - Pan with Option-drag and zoom with the on-screen minus/plus buttons.
- **Clear map status** - See map dimensions and cursor coordinates, with pixel dimensions available on hover.
- **Map image export** - Save PNGs into a `MapImages` folder beside your ROM, choose which events to include, and overwrite or save an updated copy.
- **NPC sprite selection** - Choose a sprite before placing an NPC and remember that choice during the session.
- **Stable image previews** - Large sprites, tilesets, NPC summaries and Go To previews fit their available space without blocking clicks.
- **Steady border editing** - Paint border blocks without the panel repeatedly closing and reopening.
- **Reachable editor controls** - Scrollbars leave room for field arrows, tile flip controls stay clickable, and Block ID stays in place.
- **Reliable map edits** - Fixes cover interrupted drags, copied blocks, movement permissions, conditional map-script rows and Undo/Redo.
- **Keyboard map navigation** - Type successive letters in **Quick Goto** to narrow the list, then press Enter to open the selected map. [Navigation notes](docs/RELEASE_NOTES_1.0.4.md).

### Scripting

- **Map beside script source** - Switch to Map View to pan and zoom around a map reference, with an optional tile grid and no tile editing.
- **Click-to-open scripts** - Click objects, script events or script signposts in Map View to open their code, with Object ID and Flag or event Variable Number shown for context.
- **Steady, readable source** - Long scripts keep their place through compilation, selected text stays readable, and minus/plus buttons control text size.
- **Faster sign editing** - Enter through a signpost arrow to select just its first dialogue block for replacement.
- **Ready-to-fill script blocks** - Supported dialogue and movement commands insert `<auto>` and braces, including when chosen from suggestions.
- **Visible dialogue warnings** - Underlines show text that may overflow the in-game dialogue box.
- **Better flag and variable suggestions** - Suggestions account for more variable operands, refresh after edits and allow reuse after the final protected reference is removed.
- **Protected script drafts** - Navigation, saving, closing and Undo/Redo account for pending or rejected source.
- **Safe compilation failures** - Failed script/resource compilation restores ROM data while keeping your source and error messages.

### Everyday Mac use

- **Mac keyboard and mouse controls** - Command-C/X/V work in the active text field, and Control-click opens context menus.
- **Ready-to-type navigation** - Command-G focuses Go To and preserves the first character as the panel expands. [Navigation notes](docs/RELEASE_NOTES_1.0.4.md).
- **Searchable dropdowns** - Type or delete text in Pokémon, Items, Moves, and Trainers selectors, and jump to offscreen matches in list-only dropdowns. [Dropdown notes](docs/RELEASE_NOTES_1.0.3.md).
- **Tutorial Village welcome image** - A faded map background introduces the project while keeping the welcome actions clear.
- **Easier field editing** - Short fields select their contents when reached with Tab, and encounter suggestions support mouse selection.
- **Check for Updates** - Use Help for an immediate uncached check; available, up-to-date and retry feedback is shown without installing anything automatically.
- **External emulator support** - Launch your saved ROM in an installed emulator such as mGBA.
- **Less repeated work** - Improvements reduce unnecessary rendering, script layout calculations, highlighting and data lookups.

See the [accomplishments PDF](output/pdf/HexManiacAdvance_MacEdition_Accomplishments.pdf) for a grouped summary and measured improvements, or the [detailed changelog](CodexChanges.md) for individual fixes and validation.

The 1.0.8 Find update passed **91 groups / 25,444 assertions** with zero failures or skips. The signed runtime passed **871 lifecycle assertions**, and the public ZIP matches the notarized archive. See the [release verification record](tests/MacPackaging/notarization-1.0.8-verification.json).

## Help

- **Learn ROM editing and scripting:** [Haven's HMA tutorials](https://github.com/haven1433/HexManiacAdvance/wiki).
- **Ask general HMA questions and share scripts:** [Join the official HMA Discord](https://discord.gg/x9eQuBg).
- **Connect mGBA or learn the Mac controls:** [Mac usage guide](docs/MAC_SETUP.md).
- **Report a Mac Edition bug:** [Open an issue](https://github.com/arkitekt13/HexManiacAdvance-MacEdition/issues).

Developers and testers: [build and verification commands](docs/DEVELOPMENT.md) · [testing checklist](docs/MAC_HELPER_TESTING.md).

## License

[MIT](LICENSE), retaining the original project's copyright and attribution.
