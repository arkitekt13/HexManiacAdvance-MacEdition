# Mac Edition 1.0.7

- When you open a supported SCADE or SCADE + Ikarus project that is missing its Regional Dex definition, HMA offers **Add Regional Dex Table**. Choose it, then save normally to keep the definition in your project's TOML.
- If you dismiss the offer, **Utilities → Add Regional Dex Table** is still available for that project. Open `data.pokedex.displayorder` with Command-G to edit the Regional slots.

The upgrade checks the game's Regional list and its references so edited projects still qualify. It preserves existing definitions and ROM bytes. This applies to the SCADE layout bundled by Mac Edition. Projects that already define the table keep their definition.
