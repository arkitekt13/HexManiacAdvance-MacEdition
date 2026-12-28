# Mac Edition 1.0.9

- **Export Backup** includes pending script edits in open tabs that share the ROM. If a draft cannot compile, HMA stops before writing the backup and keeps the draft available for correction.
- HMA reports success after both the backup ROM and its matching TOML are written. If the TOML write fails, HMA identifies the incomplete backup and a retry uses a new filename.

Export Backup leaves the original ROM and TOML files alone. Existing projects require no conversion.

The download is for Apple Silicon Macs.
