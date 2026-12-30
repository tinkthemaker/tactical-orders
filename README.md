# Tactical Orders

Colony orders and drafted hunting for RimWorld 1.7, replacing **Allow Tool** without needing **HugsLib**.

## What it does
- Everyday orders: Allow All, Forbid All, Select Similar, Haul Urgently, Finish Off, Harvest Fully Grown, and Strip Mine (configurable spacing and safety cap).
- Drafted party hunting: Toggle on drafted colonists to hunt nearby game automatically, with optional auto-finish-off and auto-unforbid on kills.
- Special tree protection: Area-drag cut and wood-harvest orders skip Anima trees (Royalty) and Gauranlen trees (Ideology).
- Right-click quick actions: Right-click the Haul Urgently gizmo to mark matching visible items or select similar items across the map.
- Urgent-haul tracking: Shows an alert when urgently marked items have no storage spot, clears designations only after items actually land in storage, and stays quiet while paused.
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
