# Dropdown keyboard regressions

Run `dotnet run --project tests/DropdownKeyboard` to exercise repeated Backspace,
text replacement, keyboard and mouse confirmation, cancellation, and a letter jump
to an unrealized row in a virtualized list. The default run uses fabricated data.

Pass a clean FireRed ROM path after `--` to exercise the four reported table
selectors, Quick Goto, and the map item template. The real-ROM run uses an in-memory
copy and verifies that filtering and navigation leave the ROM and history intact.
