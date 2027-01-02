# Duskroll security

Duskroll is a public, offline single-player game. Anyone can inspect the source or modify their copy. Unlocks are local conveniences, and the game has no accounts, trading, remote scores or paid inventory. A local profile cannot prove that a player earned an unlock.

## Player data

`user://profile.cfg` contains five boolean flags: the Mage unlock, mute, soundtrack, tutorial and reduced motion preferences. The game accepts the earlier two-flag and four-flag formats as well. It reads at most 513 bytes, rejects unexpected fields, and uses defaults for invalid data. It writes a temporary file beside the profile and replaces the previous file after flushing. Gold, spell slots, enemy state and inventory live only in memory.

`user://bindings.bin` is a fixed-length list of keys and controller buttons. Invalid or duplicate bindings fall back to defaults. These checks reduce accidental corruption; preferences are still editable on the player's machine.

`Run` checks legal moves, occupancy, lane access, interaction distance, turn phases, attack range, skill and target indices, costs, stock and crafting inputs before changing state. It limits landmark decisions to one per visit, checks tonic capacity and requires victory at the ferry before descent. Gifts and chimes last for the current run. Smoke tests skip preference reads and writes. If a future version adds shared rewards or rankings, validate gameplay on a trusted server before accepting results.

## Releases

- Download from [GitHub Releases](https://github.com/RuriChoco/duskroll/releases). Compare the release digest with `Get-FileHash .\Duskroll-v0.6.0-win-x64.zip` in PowerShell. The builds are unsigned. A matching digest checks the download against the published archive.
- Export from a clean checkout. Keep signing keys and access tokens outside the project. The export preset disables script content and debug symbols; compiled .NET assemblies remain inspectable.
- `package.py` selects the executable, resource pack, declared .NET runtime files and specific notices. Avoid adding credentials or personal files to game resources.
- Run `dotnet list Duskroll.csproj package --vulnerable --include-transitive` and the tests in the README before a release.

## Reporting

Use [GitHub private vulnerability reporting](https://github.com/RuriChoco/duskroll/security/advisories/new) for sensitive reports. Include the game version, platform and impact. Keep credentials, private paths and personal data out of public issues.
