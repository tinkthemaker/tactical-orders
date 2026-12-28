using System.Collections.Generic;
using RimWorld;
using TacticalOrders.Core;
using TacticalOrders.Work;
using UnityEngine;
using Verse;

namespace TacticalOrders.Designators
{
    public class Designator_AllowAll : Designator
    {
        public Designator_AllowAll()
        {
            defaultLabel = "TO_Designator_AllowAll".Translate();
            defaultDesc = "TO_Designator_AllowAllDesc".Translate();
            icon = ContentFinder<Texture2D>.Get("UI/Designators/Claim", reportFailure: false);
            soundSucceeded = SoundDefOf.Designate_Claim;
            hotKey = KeyBindingDef.Named("TO_AllowAll");
        }

        public override AcceptanceReport CanDesignateCell(IntVec3 loc) => loc.InBounds(Map);

        public override void ProcessInput(Event ev)
        {
            base.ProcessInput(ev);
            if (Map == null)
                return;

            TacticalOrdersSettings s = TacticalOrdersMod.Settings;
            bool includeRotten = !(s?.allowAllExcludeRotten ?? true) || (ev?.shift == true);
            bool excludeTainted = s?.allowAllExcludeTainted ?? true;
            bool excludeChunks = s?.allowAllExcludeChunks ?? true;

            List<Thing> things = Map.listerThings.ThingsInGroup(ThingRequestGroup.HaulableEver);
            for (int i = 0; i < things.Count; i++)
            {
                Thing t = things[i];
                if (t == null || !t.Spawned || t.Position.Fogged(Map) || !t.IsForbidden(Faction.OfPlayer))
                    continue;
                if (!includeRotten && t.TryGetComp<CompRottable>() is CompRottable rot && rot.Stage != RotStage.Fresh)
                    continue;
                if (excludeTainted && t is Apparel ap && ap.WornByCorpse)
                    continue;
                if (excludeChunks && t.def.thingCategories != null && t.def.thingCategories.Contains(ThingCategoryDefOf.Chunks))
                    continue;
                t.SetForbidden(false, warnOnFail: false);
            }
        }

        public override void DesignateSingleCell(IntVec3 c) { }
    }

    public class Designator_ForbidAll : Designator
    {
        public Designator_ForbidAll()
        {
            defaultLabel = "TO_Designator_ForbidAll".Translate();
            defaultDesc = "TO_Designator_ForbidAllDesc".Translate();
            icon = ContentFinder<Texture2D>.Get("UI/Designators/Forbid", reportFailure: false);
            soundSucceeded = SoundDefOf.Designate_Claim;
        }

        public override AcceptanceReport CanDesignateCell(IntVec3 loc) => loc.InBounds(Map);

        public override void ProcessInput(Event ev)
        {
            base.ProcessInput(ev);
            if (Map == null)
                return;

            List<Thing> things = Map.listerThings.ThingsInGroup(ThingRequestGroup.HaulableEver);
            for (int i = 0; i < things.Count; i++)
            {
                Thing t = things[i];
                if (t == null || !t.Spawned || t.Position.Fogged(Map) || t.IsForbidden(Faction.OfPlayer))
                    continue;
                t.SetForbidden(true, warnOnFail: false);
            }
        }

        public override void DesignateSingleCell(IntVec3 c) { }
    }

    public class Designator_SelectSimilar : Designator_Cells
    {
        public Designator_SelectSimilar()
        {
            defaultLabel = "TO_Designator_SelectSimilar".Translate();
            defaultDesc = "TO_Designator_SelectSimilarDesc".Translate();
            icon = ContentFinder<Texture2D>.Get("UI/Designators/Search", reportFailure: false);
            useMouseIcon = true;
            hotKey = KeyBindingDef.Named("TO_SelectSimilar");
        }

        public override AcceptanceReport CanDesignateCell(IntVec3 loc) => loc.InBounds(Map);

        public override void DesignateSingleCell(IntVec3 c)
        {
            if (Map == null || !c.InBounds(Map))
                return;
            Thing firstRef = Find.Selector.FirstSelectedObject as Thing;
            if (firstRef == null)
                return;

            bool shift = Event.current?.shift == true;
            if (!shift)
                Find.Selector.ClearSelection();

            List<Thing> list = c.GetThingList(Map);
            for (int i = 0; i < list.Count; i++)
            {
                Thing t = list[i];
                if (SelectSimilarRules.Matches(t?.def?.defName, firstRef.def?.defName, c.Fogged(Map), t?.def?.selectable == true, t?.Spawned == true))
                    Find.Selector.Select(t, playSound: false, forceDesignatorDeselect: false);
            }
        }
    }

    public class Designator_HaulUrgently : Designator
    {
        public override DrawStyleCategoryDef DrawStyleCategory => DrawStyleCategoryDefOf.FilledRectangle;

        public Designator_HaulUrgently()
        {
            defaultLabel = "TO_Designator_HaulUrgently".Translate();
            defaultDesc = "TO_Designator_HaulUrgentlyDesc".Translate();
            icon = ContentFinder<Texture2D>.Get("UI/Designators/Haul", reportFailure: false);
            useMouseIcon = true;
            soundDragSustain = SoundDefOf.Designate_DragStandard;
            soundDragChanged = SoundDefOf.Designate_DragStandard_Changed;
            soundSucceeded = SoundDefOf.Designate_Haul;
            hotKey = KeyBindingDef.Named("TO_HaulUrgently");
        }

        public override DesignationDef Designation => TacticalOrdersDefOf.HaulUrgentlyDesignation;

        public override AcceptanceReport CanDesignateCell(IntVec3 c)
        {
            if (!c.InBounds(Map) || c.Fogged(Map))
                return false;
            List<Thing> things = c.GetThingList(Map);
            for (int i = 0; i < things.Count; i++)
                if (CanDesignateThing(things[i]).Accepted)
                    return true;
            return false;
        }

        public override AcceptanceReport CanDesignateThing(Thing t)
        {
            if (t == null || !t.Spawned || !t.def.EverHaulable)
                return false;
            return Map.designationManager.DesignationOn(t, Designation) == null;
        }

        public override void DesignateSingleCell(IntVec3 c)
        {
            List<Thing> things = c.GetThingList(Map);
            for (int i = 0; i < things.Count; i++)
            {
                if (CanDesignateThing(things[i]).Accepted)
                    DesignateThing(things[i]);
            }
        }

        public override void DesignateThing(Thing t)
        {
            if (t.IsForbidden(Faction.OfPlayer))
                t.SetForbidden(false, warnOnFail: false);
            Map.designationManager.AddDesignation(new Designation(t, Designation));
        }
    }

    public class Designator_FinishOff : Designator
    {
        public override DrawStyleCategoryDef DrawStyleCategory => DrawStyleCategoryDefOf.FilledRectangle;

        public Designator_FinishOff()
        {
            defaultLabel = "TO_Designator_FinishOff".Translate();
            defaultDesc = "TO_Designator_FinishOffDesc".Translate();
            icon = ContentFinder<Texture2D>.Get("UI/Designators/Slaughter", reportFailure: false);
            useMouseIcon = true;
            soundSucceeded = SoundDefOf.Designate_Hunt;
            hotKey = KeyBindingDef.Named("TO_FinishOff");
        }

        public override DesignationDef Designation => TacticalOrdersDefOf.TO_FinishOffDesignation;

        public override AcceptanceReport CanDesignateCell(IntVec3 c)
        {
            if (!c.InBounds(Map) || c.Fogged(Map))
                return false;
            List<Thing> things = c.GetThingList(Map);
            for (int i = 0; i < things.Count; i++)
                if (CanDesignateThing(things[i]).Accepted)
                    return true;
            return false;
        }

        public override AcceptanceReport CanDesignateThing(Thing t)
        {
            if (t is not Pawn p || !p.Spawned)
                return false;
            if (Map.designationManager.DesignationOn(p, Designation) != null)
                return false;

            FinishOffPolicy policy = WorkGiver_FinishOff.BuildPolicy();
            var cand = new FinishOffCandidate(
                p.Downed,
                p.Dead,
                p.HostileTo(Faction.OfPlayer),
                p.RaceProps?.Animal == true && p.Faction == Faction.OfPlayer,
                p.RaceProps?.IsMechanoid == true,
                p.RaceProps?.IsAnomalyEntity == true);
            return FinishOffRules.CanDesignate(cand, policy);
        }

        public override void DesignateSingleCell(IntVec3 c)
        {
            List<Thing> things = c.GetThingList(Map);
            for (int i = 0; i < things.Count; i++)
                if (CanDesignateThing(things[i]).Accepted)
                    DesignateThing(things[i]);
        }

        public override void DesignateThing(Thing t)
        {
            Map.designationManager.AddDesignation(new Designation(t, Designation));
        }
    }

    public class Designator_HarvestMature : Designator_PlantsHarvest
    {
        public Designator_HarvestMature()
        {
            defaultLabel = "TO_Designator_HarvestMature".Translate();
            defaultDesc = "TO_Designator_HarvestMatureDesc".Translate();
            hotKey = KeyBindingDef.Named("TO_HarvestMature");
        }

        public override AcceptanceReport CanDesignateThing(Thing t)
        {
            AcceptanceReport baseReport = base.CanDesignateThing(t);
            if (!baseReport.Accepted)
                return baseReport;
            return t is Plant p && p.LifeStage == PlantLifeStage.Mature;
        }
    }

    public class Designator_StripMine : Designator_Mine
    {
        public Designator_StripMine()
        {
            defaultLabel = "TO_Designator_StripMine".Translate();
            defaultDesc = "TO_Designator_StripMineDesc".Translate();
            hotKey = KeyBindingDef.Named("TO_StripMine");
        }

        public override void DesignateMultiCell(IEnumerable<IntVec3> cells)
        {
            if (cells == null || Map == null)
                return;

            int minX = int.MaxValue, minZ = int.MaxValue, maxX = int.MinValue, maxZ = int.MinValue;
            var cellSet = new HashSet<IntVec3>();
            foreach (IntVec3 c in cells)
            {
                if (!c.InBounds(Map))
                    continue;
                cellSet.Add(c);
                if (c.x < minX) minX = c.x;
                if (c.z < minZ) minZ = c.z;
                if (c.x > maxX) maxX = c.x;
                if (c.z > maxZ) maxZ = c.z;
            }
            if (cellSet.Count == 0)
                return;

            TacticalOrdersSettings s = TacticalOrdersMod.Settings;
            List<GridCell> pattern = StripMineLayout.ComputePatternCells(
                minX, minZ, maxX, maxZ,
                s?.stripMineSpacingX ?? 3,
                s?.stripMineSpacingY ?? 3,
                s?.stripMineMaxCells ?? 5000);

            for (int i = 0; i < pattern.Count; i++)
            {
                var loc = new IntVec3(pattern[i].X, 0, pattern[i].Z);
                if (cellSet.Contains(loc) && CanDesignateCell(loc).Accepted)
                    DesignateSingleCell(loc);
            }
        }
    }
}
