# Tactical Orders

Colony orders and drafted hunting for RimWorld 1.7, replacing **Allow Tool** without needing **HugsLib**.

## What it does
- Everyday orders with custom icons: Allow All, Forbid All, Select Similar (box drag, Shift to add, Alt-click whole map, right-click for map or screen), Haul Urgently, Finish Off, and Harvest Fully Grown. Allow/Forbid All show item counts and right-click scope menus (map, on screen, outside home area).
- Smarter mining: Strip Mine previews its staggered grid live while dragging, and Mine Connected Vein marks an entire visible connected ore vein in one click up to your configured cell limit.
- Drafted party hunting: Toggle on drafted colonists to shoot nearby wild animals automatically, with working auto-finish-off for downed targets and auto-unforbid on kills.
- Special tree protection: Area-drag cut and wood-harvest orders skip Anima trees (Royalty) and Gauranlen trees (Ideology).
- Urgent-haul tracking: Shows an alert when urgently marked items have no storage spot, clears designations only after items land in storage, and stays quiet while paused.
- Works alongside Hauler's Dream / Haul Smarter.

## Build & Test
```powershell
dotnet build Source/TacticalOrders.slnx -c Release
dotnet test Source/TacticalOrders.slnx -c Release
```
Opt-in RimWorld deployment:
```powershell
dotnet build Source/TacticalOrders.slnx -c Release -p:SkipRimWorldDeploy=false -p:RimWorldModsDir="D:/SteamLibrary/steamapps/common/RimWorld/Mods"
```

## License
MIT
