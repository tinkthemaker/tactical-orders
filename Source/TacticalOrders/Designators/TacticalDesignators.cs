using System.Collections.Generic;
using RimWorld;
using TacticalOrders.Core;
using TacticalOrders.Work;
using UnityEngine;
using Verse;

namespace TacticalOrders.Designators
{
    internal static class TacticalOrderIcons
    {
        public static Texture2D Get(string customPath, string fallbackPath)
            => ContentFinder<Texture2D>.Get(customPath, reportFailure: false)
               ?? ContentFinder<Texture2D>.Get(fallbackPath, reportFailure: false);
    }

    public class Designator_AllowAll : Designator
    {
        public Designator_AllowAll()
        {
            defaultLabel = "TO_Designator_AllowAll".Translate();
            defaultDesc = "TO_Designator_AllowAllDesc".Translate();
            icon = TacticalOrderIcons.Get("UI/TacticalOrders/AllowAll", "UI/Designators/Claim");
            soundSucceeded = SoundDefOf.Designate_Claim;
            hotKey = KeyBindingDef.Named("TO_AllowAll");
        }

        public override AcceptanceReport CanDesignateCell(IntVec3 loc) => loc.InBounds(Map);

        public override IEnumerable<FloatMenuOption> RightClickFloatMenuOptions
        {
            get
            {
                yield return new FloatMenuOption("TO_CtxAllowMap".Translate(), () => RunAllow(onScreenOnly: false, outsideHomeOnly: false, forceIncludeRottenAndTainted: false));
                yield return new FloatMenuOption("TO_CtxAllowScreen".Translate(), () => RunAllow(onScreenOnly: true, outsideHomeOnly: false, forceIncludeRottenAndTainted: false));
                yield return new FloatMenuOption("TO_CtxAllowOutsideHome".Translate(), () => RunAllow(onScreenOnly: false, outsideHomeOnly: true, forceIncludeRottenAndTainted: false));
                yield return new FloatMenuOption("TO_CtxAllowAllIncludingBad".Translate(), () => RunAllow(onScreenOnly: false, outsideHomeOnly: false, forceIncludeRottenAndTainted: true));
            }
        }

        public override void ProcessInput(Event ev)
        {
            base.ProcessInput(ev);
            bool includeRottenAndTainted = ev?.shift == true;
            RunAllow(onScreenOnly: false, outsideHomeOnly: false, forceIncludeRottenAndTainted: includeRottenAndTainted);
        }

        public int RunAllow(bool onScreenOnly, bool outsideHomeOnly, bool forceIncludeRottenAndTainted)
        {
            if (Map == null)
                return 0;

            TacticalOrdersSettings s = TacticalOrdersMod.Settings;
            bool includeRotten = forceIncludeRottenAndTainted || !(s?.allowAllExcludeRotten ?? true);
            bool excludeTainted = !forceIncludeRottenAndTainted && (s?.allowAllExcludeTainted ?? true);
            bool excludeChunks = s?.allowAllExcludeChunks ?? true;
            CellRect? viewRect = onScreenOnly && Find.CameraDriver != null ? Find.CameraDriver.CurrentViewRect.ExpandedBy(1) : null;
            Area_Home home = Map.areaManager?.Home;

            int count = 0;
            List<Thing> things = Map.listerThings.ThingsInGroup(ThingRequestGroup.HaulableEver);
            for (int i = 0; i < things.Count; i++)
            {
                Thing t = things[i];
                if (t == null || !t.Spawned)
                    continue;
                if (viewRect.HasValue && !viewRect.Value.Contains(t.Position))
                    continue;

                bool isRotten = t.TryGetComp<CompRottable>() is CompRottable rot && rot.Stage != RotStage.Fresh;
                bool isTainted = t is Apparel ap && ap.WornByCorpse;
                bool isChunk = t.def.thingCategories != null && t.def.thingCategories.Contains(ThingCategoryDefOf.Chunks);
                bool inHome = home != null && home[t.Position];

                if (!AllowAllFilter.ShouldAllow(
                        t.IsForbidden(Faction.OfPlayer),
                        t.Position.Fogged(Map),
                        isRotten,
                        isTainted,
                        isChunk,
                        inHome,
                        includeRotten,
                        excludeTainted,
                        excludeChunks,
                        outsideHomeOnly))
                    continue;

                t.SetForbidden(false, warnOnFail: false);
                count++;
            }

            if (count > 0)
                Messages.Message("TO_MsgAllowedCount".Translate(count), MessageTypeDefOf.TaskCompletion, historical: false);
            else
                Messages.Message("TO_MsgAllowedNone".Translate(), MessageTypeDefOf.RejectInput, historical: false);

            return count;
        }

        public override void DesignateSingleCell(IntVec3 c) { }
    }

    public class Designator_ForbidAll : Designator
    {
        public Designator_ForbidAll()
        {
            defaultLabel = "TO_Designator_ForbidAll".Translate();
            defaultDesc = "TO_Designator_ForbidAllDesc".Translate();
            icon = TacticalOrderIcons.Get("UI/TacticalOrders/ForbidAll", "UI/Designators/Forbid");
            soundSucceeded = SoundDefOf.Designate_Claim;
        }

        public override AcceptanceReport CanDesignateCell(IntVec3 loc) => loc.InBounds(Map);

        public override IEnumerable<FloatMenuOption> RightClickFloatMenuOptions
        {
            get
            {
                yield return new FloatMenuOption("TO_CtxForbidMap".Translate(), () => RunForbid(onScreenOnly: false, outsideHomeOnly: false));
                yield return new FloatMenuOption("TO_CtxForbidScreen".Translate(), () => RunForbid(onScreenOnly: true, outsideHomeOnly: false));
                yield return new FloatMenuOption("TO_CtxForbidOutsideHome".Translate(), () => RunForbid(onScreenOnly: false, outsideHomeOnly: true));
            }
        }

        public override void ProcessInput(Event ev)
        {
            base.ProcessInput(ev);
            RunForbid(onScreenOnly: false, outsideHomeOnly: false);
        }

        public int RunForbid(bool onScreenOnly, bool outsideHomeOnly)
        {
            if (Map == null)
                return 0;

            CellRect? viewRect = onScreenOnly && Find.CameraDriver != null ? Find.CameraDriver.CurrentViewRect.ExpandedBy(1) : null;
            Area_Home home = Map.areaManager?.Home;

            int count = 0;
            List<Thing> things = Map.listerThings.ThingsInGroup(ThingRequestGroup.HaulableEver);
            for (int i = 0; i < things.Count; i++)
            {
                Thing t = things[i];
                if (t == null || !t.Spawned || t.Position.Fogged(Map) || t.IsForbidden(Faction.OfPlayer))
                    continue;
                if (viewRect.HasValue && !viewRect.Value.Contains(t.Position))
                    continue;
                if (outsideHomeOnly && home != null && home[t.Position])
                    continue;

                t.SetForbidden(true, warnOnFail: false);
                count++;
            }

            if (count > 0)
                Messages.Message("TO_MsgForbiddenCount".Translate(count), MessageTypeDefOf.TaskCompletion, historical: false);
            else
                Messages.Message("TO_MsgForbiddenNone".Translate(), MessageTypeDefOf.RejectInput, historical: false);

            return count;
        }

        public override void DesignateSingleCell(IntVec3 c) { }
    }

    public class Designator_SelectSimilar : Designator_Cells
    {
        public Designator_SelectSimilar()
        {
            defaultLabel = "TO_Designator_SelectSimilar".Translate();
            defaultDesc = "TO_Designator_SelectSimilarDesc".Translate();
            icon = TacticalOrderIcons.Get("UI/TacticalOrders/SelectSimilar", "UI/Designators/Search");
            useMouseIcon = true;
            hotKey = KeyBindingDef.Named("TO_SelectSimilar");
        }

        public override AcceptanceReport CanDesignateCell(IntVec3 loc) => loc.InBounds(Map);

        public override IEnumerable<FloatMenuOption> RightClickFloatMenuOptions
        {
            get
            {
                yield return new FloatMenuOption("TO_CtxSelectSimilarMap".Translate(), () => SelectMatching(onScreenOnly: false, additive: Event.current?.shift == true));
                yield return new FloatMenuOption("TO_CtxSelectSimilarScreen".Translate(), () => SelectMatching(onScreenOnly: true, additive: Event.current?.shift == true));
            }
        }

        public override void ProcessInput(Event ev)
        {
            if (ev?.alt == true && Find.Selector.FirstSelectedObject is Thing)
            {
                SelectMatching(onScreenOnly: false, additive: ev.shift);
                return;
            }
            base.ProcessInput(ev);
        }

        public int SelectMatching(bool onScreenOnly, bool additive)
        {
            if (Map == null || Find.Selector.FirstSelectedObject is not Thing refThing || refThing.def == null)
                return 0;

            CellRect? viewRect = onScreenOnly && Find.CameraDriver != null ? Find.CameraDriver.CurrentViewRect.ExpandedBy(1) : null;
            if (!additive)
                Find.Selector.ClearSelection();

            int count = 0;
            List<Thing> matching = Map.listerThings.ThingsOfDef(refThing.def);
            for (int i = 0; i < matching.Count; i++)
            {
                Thing m = matching[i];
                if (m == null || (viewRect.HasValue && !viewRect.Value.Contains(m.Position)))
                    continue;
                if (SelectSimilarRules.Matches(m.def?.defName, refThing.def.defName, m.Position.Fogged(Map), m.def?.selectable == true, m.Spawned))
                {
                    Find.Selector.Select(m, playSound: false, forceDesignatorDeselect: false);
                    count++;
                }
            }

            if (count > 0)
                Messages.Message("TO_MsgSelectedSimilar".Translate(count, refThing.LabelCapNoCount), MessageTypeDefOf.TaskCompletion, historical: false);
            return count;
        }

        public override void DesignateSingleCell(IntVec3 c)
        {
            DesignateMultiCell(new[] { c });
        }

        public override void DesignateMultiCell(IEnumerable<IntVec3> cells)
        {
            if (Map == null || cells == null || Find.Selector.FirstSelectedObject is not Thing refThing || refThing.def == null)
                return;

            bool shift = Event.current?.shift == true;
            if (!shift)
                Find.Selector.ClearSelection();

            int count = 0;
            var seen = new HashSet<int>();
            foreach (IntVec3 c in cells)
            {
                if (!c.InBounds(Map) || c.Fogged(Map))
                    continue;
                List<Thing> list = c.GetThingList(Map);
                for (int i = 0; i < list.Count; i++)
                {
                    Thing t = list[i];
                    if (t == null || !seen.Add(t.thingIDNumber))
                        continue;
                    if (SelectSimilarRules.Matches(t.def?.defName, refThing.def.defName, false, t.def?.selectable == true, t.Spawned))
                    {
                        Find.Selector.Select(t, playSound: false, forceDesignatorDeselect: false);
                        count++;
                    }
                }
            }

            if (count > 0)
                Messages.Message("TO_MsgSelectedSimilar".Translate(count, refThing.LabelCapNoCount), MessageTypeDefOf.TaskCompletion, historical: false);
        }
    }

    public class Designator_HaulUrgently : Designator
    {
        public override DrawStyleCategoryDef DrawStyleCategory => DrawStyleCategoryDefOf.FilledRectangle;

        public Designator_HaulUrgently()
        {
            defaultLabel = "TO_Designator_HaulUrgently".Translate();
            defaultDesc = "TO_Designator_HaulUrgentlyDesc".Translate();
            icon = TacticalOrderIcons.Get("UI/TacticalOrders/HaulUrgently", "UI/Designators/Haul");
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
            icon = TacticalOrderIcons.Get("UI/TacticalOrders/FinishOff", "UI/Designators/Slaughter");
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
            icon = TacticalOrderIcons.Get("UI/TacticalOrders/HarvestMature", "UI/Designators/Harvest");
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
            icon = TacticalOrderIcons.Get("UI/TacticalOrders/StripMine", "UI/Designators/Mine");
            hotKey = KeyBindingDef.Named("TO_StripMine");
        }

        public override void RenderHighlight(List<IntVec3> dragCells)
        {
            if (dragCells == null || dragCells.Count == 0 || Map == null)
                return;

            List<IntVec3> patternCells = ComputePatternInCells(dragCells);
            if (patternCells.Count > 0)
            {
                GenDraw.DrawFieldEdges(patternCells, new Color(0.38f, 0.85f, 1f, 0.85f));
                DesignatorUtility.RenderHighlightOverSelectableCells(this, patternCells);
            }
        }

        public override void DesignateMultiCell(IEnumerable<IntVec3> cells)
        {
            if (cells == null || Map == null)
                return;

            List<IntVec3> patternCells = ComputePatternInCells(cells);
            for (int i = 0; i < patternCells.Count; i++)
            {
                IntVec3 loc = patternCells[i];
                if (CanDesignateCell(loc).Accepted)
                    DesignateSingleCell(loc);
            }
        }

        private List<IntVec3> ComputePatternInCells(IEnumerable<IntVec3> cells)
        {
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
            var result = new List<IntVec3>();
            if (cellSet.Count == 0)
                return result;

            TacticalOrdersSettings s = TacticalOrdersMod.Settings;
            List<GridCell> pattern = StripMineLayout.ComputePatternCells(
                minX, minZ, maxX, maxZ,
                s?.stripMineSpacingX ?? 3,
                s?.stripMineSpacingY ?? 3,
                s?.stripMineMaxCells ?? 5000);

            for (int i = 0; i < pattern.Count; i++)
            {
                var loc = new IntVec3(pattern[i].X, 0, pattern[i].Z);
                if (cellSet.Contains(loc))
                    result.Add(loc);
            }
            return result;
        }
    }

    public class Designator_MineVein : Designator_Mine
    {
        public Designator_MineVein()
        {
            defaultLabel = "TO_Designator_MineVein".Translate();
            defaultDesc = "TO_Designator_MineVeinDesc".Translate();
            icon = TacticalOrderIcons.Get("UI/TacticalOrders/MineVein", "UI/Designators/Mine");
            useMouseIcon = true;
            hotKey = KeyBindingDef.Named("TO_MineVein");
        }

        public override void DesignateSingleCell(IntVec3 c)
        {
            if (Map == null || !c.InBounds(Map) || c.Fogged(Map))
                return;

            Building mineable = c.GetFirstMineable(Map);
            if (mineable?.def == null)
                return;

            ThingDef targetDef = mineable.def;
            int maxCells = TacticalOrdersMod.Settings?.mineVeinMaxCells ?? 120;
            List<GridCell> connected = VeinFloodFill.CollectConnectedCells(
                new GridCell(c.x, c.z),
                maxCells,
                gc =>
                {
                    var cell = new IntVec3(gc.X, 0, gc.Z);
                    if (!cell.InBounds(Map) || cell.Fogged(Map))
                        return false;
                    Building b = cell.GetFirstMineable(Map);
                    return b != null && b.def == targetDef;
                });

            int designated = 0;
            for (int i = 0; i < connected.Count; i++)
            {
                var cell = new IntVec3(connected[i].X, 0, connected[i].Z);
                if (Map.designationManager.DesignationAt(cell, DesignationDefOf.Mine) == null)
                {
                    Map.designationManager.AddDesignation(new Designation(cell, DesignationDefOf.Mine));
                    designated++;
                }
            }

            if (designated > 0)
                Messages.Message("TO_MsgMineVeinDesignated".Translate(designated, targetDef.LabelCap), MessageTypeDefOf.TaskCompletion, historical: false);
        }
    }
}
