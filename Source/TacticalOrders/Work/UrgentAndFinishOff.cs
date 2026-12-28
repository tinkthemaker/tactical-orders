using System.Collections.Generic;
using RimWorld;
using TacticalOrders.Core;
using Verse;
using Verse.AI;

namespace TacticalOrders.Work
{
    /// <summary>
    /// Pause-safe, event-driven urgent-haul and finish-off registry per map.
    /// Zero background rebuilds when paused; zero O(N) scanning when designation counts are 0.
    /// </summary>
    public sealed class UrgentHaulMapComponent : MapComponent
    {
        public readonly UrgentHaulIndex UrgentIds = new UrgentHaulIndex();
        private readonly Dictionary<int, Thing> _urgentThings = new Dictionary<int, Thing>();
        private int _finishOffCount;
        private bool _hasUnstorableUrgent;
        private int _nextAlertTick;

        public UrgentHaulMapComponent(Map map) : base(map)
        {
        }

        public bool HasUrgentHauls => !UrgentIds.IsEmpty;
        public bool HasFinishOffOrders => _finishOffCount > 0;
        public bool HasUnstorableUrgent => _hasUnstorableUrgent;
        public IEnumerable<Thing> UrgentThings => _urgentThings.Values;

        public override void FinalizeInit()
        {
            base.FinalizeInit();
            RebuildFromDesignations();
        }

        public void RebuildFromDesignations()
        {
            UrgentIds.Clear();
            _urgentThings.Clear();
            _finishOffCount = 0;

            if (map?.designationManager == null)
                return;

            DesignationDef urgentDef = TacticalOrdersDefOf.HaulUrgentlyDesignation;
            DesignationDef finishDef = TacticalOrdersDefOf.TO_FinishOffDesignation;

            if (urgentDef != null)
            {
                foreach (Designation d in map.designationManager.SpawnedDesignationsOfDef(urgentDef))
                {
                    if (d?.target.Thing is Thing t && t.Spawned)
                        RegisterUrgent(t);
                }
            }

            if (finishDef != null)
            {
                foreach (Designation _ in map.designationManager.SpawnedDesignationsOfDef(finishDef))
                    _finishOffCount++;
            }
        }

        public void NotifyDesignationAdded(Designation des)
        {
            if (des == null)
                return;
            if (des.def == TacticalOrdersDefOf.HaulUrgentlyDesignation && des.target.Thing is Thing t)
                RegisterUrgent(t);
            else if (des.def == TacticalOrdersDefOf.TO_FinishOffDesignation)
                _finishOffCount++;
        }

        public void NotifyDesignationRemoved(Designation des)
        {
            if (des == null)
                return;
            if (des.def == TacticalOrdersDefOf.HaulUrgentlyDesignation && des.target.Thing is Thing t)
                UnregisterUrgent(t.thingIDNumber);
            else if (des.def == TacticalOrdersDefOf.TO_FinishOffDesignation && _finishOffCount > 0)
                _finishOffCount--;
        }

        public void RegisterUrgent(Thing thing)
        {
            if (thing == null)
                return;
            UrgentIds.Add(thing.thingIDNumber);
            _urgentThings[thing.thingIDNumber] = thing;
            _nextAlertTick = 0;
        }

        public void UnregisterUrgent(int thingId)
        {
            UrgentIds.Remove(thingId);
            _urgentThings.Remove(thingId);
            if (UrgentIds.IsEmpty)
                _hasUnstorableUrgent = false;
        }

        public override void MapComponentTick()
        {
            // Never rebuild or poll while paused or empty.
            if (UrgentIds.IsEmpty || Find.TickManager == null || Find.TickManager.Paused)
                return;

            int now = Find.TickManager.TicksGame;
            if (now < _nextAlertTick)
                return;

            _nextAlertTick = now + 250;
            bool anyUnstorable = false;

            UrgentIds.PruneWhere(id =>
            {
                if (!_urgentThings.TryGetValue(id, out Thing t) || t == null || !t.Spawned || t.Destroyed || t.Map != map)
                {
                    _urgentThings.Remove(id);
                    return false;
                }
                if (map.designationManager.DesignationOn(t, TacticalOrdersDefOf.HaulUrgentlyDesignation) == null)
                {
                    _urgentThings.Remove(id);
                    return false;
                }
                if (!t.IsForbidden(Faction.OfPlayer)
                    && !StoreUtility.TryFindBestBetterStorageFor(t, null, map, StoreUtility.CurrentStoragePriorityOf(t), Faction.OfPlayer, out _, out _, needAccurateResult: false))
                {
                    anyUnstorable = true;
                }
                return true;
            });

            _hasUnstorableUrgent = anyUnstorable;
        }
    }

    public class WorkGiver_HaulUrgently : WorkGiver_Scanner
    {
        public override PathEndMode PathEndMode => PathEndMode.ClosestTouch;

        public override IEnumerable<Thing> PotentialWorkThingsGlobal(Pawn pawn)
        {
            UrgentHaulMapComponent comp = pawn?.Map?.GetComponent<UrgentHaulMapComponent>();
            return comp != null && comp.HasUrgentHauls ? comp.UrgentThings : System.Array.Empty<Thing>();
        }

        public override bool ShouldSkip(Pawn pawn, bool forced = false)
        {
            UrgentHaulMapComponent comp = pawn?.Map?.GetComponent<UrgentHaulMapComponent>();
            return comp == null || !comp.HasUrgentHauls;
        }

        public override Job JobOnThing(Pawn pawn, Thing t, bool forced = false)
        {
            if (pawn == null || t == null || !t.Spawned || t.IsForbidden(pawn))
                return null;
            if (t.Map?.designationManager?.DesignationOn(t, TacticalOrdersDefOf.HaulUrgentlyDesignation) == null)
                return null;
            if (!HaulAIUtility.PawnCanAutomaticallyHaulFast(pawn, t, forced))
                return null;

            return HaulAIUtility.HaulToStorageJob(pawn, t, forced);
        }
    }

    public class WorkGiver_FinishOff : WorkGiver_Scanner
    {
        public override PathEndMode PathEndMode => PathEndMode.Touch;

        public override bool ShouldSkip(Pawn pawn, bool forced = false)
        {
            UrgentHaulMapComponent comp = pawn?.Map?.GetComponent<UrgentHaulMapComponent>();
            if (comp == null || !comp.HasFinishOffOrders)
                return true;
            if (pawn == null || pawn.WorkTagIsDisabled(WorkTags.Violent))
                return true;
            int melee = pawn.skills?.GetSkill(SkillDefOf.Melee)?.Level ?? 0;
            return !FinishOffRules.CanPawnExecute(true, melee, BuildPolicy(), forced);
        }

        public override IEnumerable<Thing> PotentialWorkThingsGlobal(Pawn pawn)
        {
            if (pawn?.Map?.designationManager == null)
                yield break;
            UrgentHaulMapComponent comp = pawn.Map.GetComponent<UrgentHaulMapComponent>();
            if (comp == null || !comp.HasFinishOffOrders)
                yield break;

            foreach (Designation des in pawn.Map.designationManager.SpawnedDesignationsOfDef(TacticalOrdersDefOf.TO_FinishOffDesignation))
            {
                if (des?.target.Thing is Pawn target && target.Spawned)
                    yield return target;
            }
        }

        public override Job JobOnThing(Pawn pawn, Thing t, bool forced = false)
        {
            if (pawn == null || t is not Pawn target || !target.Spawned || target.Dead || !target.Downed)
                return null;
            if (target.Map?.designationManager?.DesignationOn(target, TacticalOrdersDefOf.TO_FinishOffDesignation) == null)
                return null;
            if (!pawn.CanReserve(target, 1, -1, null, forced))
                return null;

            int melee = pawn.skills?.GetSkill(SkillDefOf.Melee)?.Level ?? 0;
            if (!FinishOffRules.CanPawnExecute(!pawn.WorkTagIsDisabled(WorkTags.Violent), melee, BuildPolicy(), forced))
                return null;

            JobDef jobDef = TacticalOrdersDefOf.FinishOffJob;
            return jobDef != null ? JobMaker.MakeJob(jobDef, target) : null;
        }

        public static FinishOffPolicy BuildPolicy()
        {
            TacticalOrdersSettings s = TacticalOrdersMod.Settings;
            return new FinishOffPolicy(
                s?.finishOffAllowAnimals ?? false,
                ModsConfig.BiotechActive && (s?.finishOffAllowMechs ?? false),
                ModsConfig.AnomalyActive && (s?.finishOffAllowEntities ?? false),
                s?.finishOffMinMeleeSkill ?? 0);
        }
    }

    public class JobDriver_FinishOff : JobDriver
    {
        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            return pawn.Reserve(job.targetA, job, 1, -1, null, errorOnFailed);
        }

        public override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDespawnedOrNull(TargetIndex.A);
            this.FailOn(() => TargetA.Thing is Pawn p && (p.Dead || !p.Downed));

            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);

            Toil execute = ToilMaker.MakeToil("TO_FinishOffExecute");
            execute.initAction = () =>
            {
                if (TargetA.Thing is not Pawn victim || victim.Dead)
                    return;
                Designation des = victim.Map?.designationManager?.DesignationOn(victim, TacticalOrdersDefOf.TO_FinishOffDesignation);
                des?.Delete();
                var dinfo = new DamageInfo(DamageDefOf.ExecutionCut, 9999f, 999f, -1f, pawn, victim.health?.hediffSet?.GetBrain());
                victim.TakeDamage(dinfo);
            };
            execute.defaultCompleteMode = ToilCompleteMode.Instant;
            yield return execute;
        }
    }
}
