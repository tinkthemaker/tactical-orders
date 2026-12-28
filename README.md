# Tactical Orders

Clean-room RimWorld **1.7** (`.NET 10` / Waylith / Harmony 3.0) replacement for **Allow Tool** with **zero HugsLib dependency** — retiring `unlimitedhugs.hugslib` completely while preserving soft-compatibility reflection interop with **Haul Smarter** (`Hauler's Dream`).

## Features
- **Zero HugsLib dependency:** Pure `Verse.Mod`, `Verse.ModSettings`, `MapComponent`, and assembly-scoped Harmony 3.0 (`PatchAll(assembly)`).
- **Core tactical designators:** Allow All, Forbid All, Select Similar, Haul Urgently, Finish Off, Harvest Fully Grown, Strip Mine (configurable spacing + safety cap).
- **Drafted / Party Hunting:** Non-destructive `JobDriver_Wait.CheckForAutoAttack` Postfix (zero `return false` overrides; coexists cleanly with `VEF` and `Fire & Hazard Discipline`), auto-Finish Off, and auto-unforbid options.
- **Special-tree protection:** Soft-gated Royalty Anima and Ideology Gauranlen tree protection on area cut/chop drags.
- **Reverse-designator right-click context menu** (disjoint from `MRK Spellbook`).
- **Event-driven urgent-haul cache:** Pause-safe `UrgentHaulMapComponent` with post-placement designation clearing (partial-stack safe) and `Alert_NoUrgentStorage`.
- **Zero-cost Finish Off fast path:** Returns immediately when active designation count is `0`.
- **`Haul Smarter` / `Hauler's Dream` interop:** Defines `HaulUrgentlyDesignation` and thin forwarding shims `AllowTool.WorkGiver_HaulUrgently` and `AllowTool.JobDriver_FinishOff`.

## Building & Testing
```powershell
dotnet build Source/TacticalOrders.slnx -c Release
dotnet test Source/TacticalOrders.slnx -c Release
```
Local RimWorld deployment is strictly opt-in (`-p:SkipRimWorldDeploy=false -p:RimWorldModsDir=...`).

## License
MIT
