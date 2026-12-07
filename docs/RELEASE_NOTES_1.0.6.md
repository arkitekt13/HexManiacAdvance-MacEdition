# Mac Edition 1.0.6

- Edit which species or form appears in each slot of the SCADE Regional Pokédex. Use **Command-G** to find `data.pokedex.displayorder`, then edit the species in the Table editor. Both the SCADE and SCADE + Ikarus utilities include this table in new projects.
- The National Dex reorder tool continues to edit National numbering separately. To change the order in both views, make the corresponding edits in each.

## Existing SCADE projects

Your current ROM and TOML still work. Updating the app won’t add this table to a project you already created. For projects based on the SCADE release bundled in HMA 1.0.5, back up the project’s `.toml`, close the ROM in HMA, and add this block once to the existing TOML. Reopen the project to see the table. If `data.pokedex.displayorder` is already defined, keep a single definition. Check the address against your project if you use a different SCADE build or moved the table yourself.

```toml
[[NamedAnchors]]
Name = '''data.pokedex.displayorder'''
Address = 0x1A8E11E
Format = '''[species:data.pokemon.names]1025'''
DefaultHash = ''''''
```

Thanks to the community tester who found and shared the display-order definition.
