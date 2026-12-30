using System.Collections.Generic;
using RimWorld;
using TacticalOrders.Core;
using Verse;
using Verse.AI;

namespace TacticalOrders.Work
{
    /// <summary>
    /// Tracks drafted Party Hunting toggles and hunted pawn IDs per session (no static Map leaks).
    /// </summary>
    public static class DraftedHuntCoordinator
    {
        private static readonly HashSet<int> EnabledPawnIds = new HashSet<int>();
        private static readonly HashSet<int> HuntedTargetIds = new HashSet<int>();

        public static bool IsEnabled(Pawn pawn) => pawn != null && EnabledPawnIds.Contains(pawn.thingIDNumber);

        public static void SetEnabled(Pawn pawn, bool enabled)
        {
            if (pawn == null)
                return;
            if (enabled)
                EnabledPawnIds.Add(pawn.thingIDNumber);
            else
                EnabledPawnIds.Remove(pawn.thingIDNumber);
        }

        public static void Reset(Pawn pawn)
        {
            if (pawn != null)
                EnabledPawnIds.Remove(pawn.thingIDNumber);
        }

        public static void MarkHunted(Pawn target)
        {
            if (target != null)
                HuntedTargetIds.Add(target.thingIDNumber);
        }

        public static bool IsHunted(Pawn target)
        {
            return target != null && HuntedTargetIds.Contains(target.thingIDNumber);
        }

        public static bool ConsumeHunted(Pawn target)
        {
            return target != null && HuntedTargetIds.Remove(target.thingIDNumber);
        }

        public static void TryAutoHunt(Pawn shooter)
        {
            if (shooter == null || !shooter.Spawned || shooter.Map == null || !shooter.Drafted || !IsEnabled(shooter))
                return;
            if (shooter.drafter != null && !shooter.drafter.FireAtWill)
                return;
            if (shooter.stances?.FullBodyBusy == true)
                return;

            Verb verb = shooter.CurrentEffectiveVerb;
            if (verb == null || verb.verbProps == null || verb.verbProps.IsMeleeAttack)
                return;

            float maxRange = verb.verbProps.range;
            float maxRangeSq = maxRange * maxRange;
            bool excludePredators = TacticalOrdersMod.Settings?.partyHuntExcludePredators ?? false;

            IReadOnlyList<Pawn> allPawns = shooter.Map.mapPawns.AllPawnsSpawned;
            Pawn best = null;
            float bestDistSq = float.MaxValue;

            for (int i = 0; i < allPawns.Count; i++)
            {
                Pawn cand = allPawns[i];
                if (cand == null || cand == shooter || cand.Dead || !cand.AnimalOrWildMan())
                    continue;
                if (cand.Faction != null || cand.Downed)
                    continue;
                if (excludePredators && cand.RaceProps?.predator == true)
                    continue;

                float distSq = (cand.Position - shooter.Position).LengthHorizontalSquared;
                if (distSq > maxRangeSq || distSq >= bestDistSq)
                    continue;
                if (!verb.CanHitTarget(cand))
                    continue;

                best = cand;
                bestDistSq = distSq;
            }

            if (best == null)
                return;

            MarkHunted(best);
            shooter.TryStartAttack(best);
        }
    }

    public class Alert_NoUrgentStorage : Alert
    {
        public Alert_NoUrgentStorage()
        {
            defaultLabel = "TO_AlertNoStorage".Translate();
            defaultExplanation = "TO_AlertNoStorageDesc".Translate();
            defaultPriority = AlertPriority.Medium;
        }

        public override AlertReport GetReport()
        {
            if (TacticalOrdersMod.Settings?.showNoStorageAlert == false)
                return false;

            List<Map> maps = Find.Maps;
            if (maps == null)
                return false;

            for (int i = 0; i < maps.Count; i++)
            {
                UrgentHaulMapComponent comp = maps[i].GetComponent<UrgentHaulMapComponent>();
                if (comp != null && comp.HasUnstorableUrgent)
                    return true;
            }
            return false;
        }
    }
}
