# Mac Edition 1.0.5

- Find `data.pokedex.formcategories`, `data.pokedex.formdescriptions`, and `data.pokedex.formdimensions` in new SCADE and SCADE + Ikarus projects. These tables expose alternate Pokédex category labels, descriptions, heights, and weights.
- The standard SCADE Pokédex table shows one editable description while retaining the second pointer in the ROM format.
- Description boxes in the Table editor show more lines. Long text wraps to the available width and scrolls alongside the text.

Thanks to the community tester who reported these issues and identified the forms tables.

New projects created by either utility get the updated TOML automatically. For projects created with the same SCADE build before 1.0.5, keep a backup of the project TOML and merge the three `data.pokedex.form…` definitions from the corresponding bundled TOML. To hide the second description, rename `description2<"">` to `unusedDescription<"">` in `data.pokedex.stats`. Preserve project-specific addresses and formatting.
