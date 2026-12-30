using System;
using System.Collections.Generic;

namespace TacticalOrders.Core
{
    /// <summary>
    /// Event-driven O(1) urgent-haul thing-ID registry. Zero Insert(0,...) shifting,
    /// zero background rebuild allocations when empty or steady-state.
    /// </summary>
    public sealed class UrgentHaulIndex
    {
        private readonly HashSet<int> _ids = new HashSet<int>();

        public int Count => _ids.Count;
        public bool IsEmpty => _ids.Count == 0;

        public bool Add(int thingId) => _ids.Add(thingId);
        public bool Remove(int thingId) => _ids.Remove(thingId);
        public bool Contains(int thingId) => _ids.Contains(thingId);
        public void Clear() => _ids.Clear();

        public int[] SnapshotIds()
        {
            if (_ids.Count == 0)
                return Array.Empty<int>();
            var copy = new int[_ids.Count];
            _ids.CopyTo(copy);
            return copy;
        }

        public int PruneWhere(Func<int, bool> shouldKeep)
        {
            if (shouldKeep == null || _ids.Count == 0)
                return 0;

            List<int> toRemove = null;
            foreach (int id in _ids)
            {
                if (!shouldKeep(id))
                {
                    toRemove ??= new List<int>();
                    toRemove.Add(id);
                }
            }

            if (toRemove == null)
                return 0;

            for (int i = 0; i < toRemove.Count; i++)
                _ids.Remove(toRemove[i]);
            return toRemove.Count;
        }
    }

    public readonly struct FinishOffCandidate
    {
        public readonly bool Downed;
        public readonly bool Dead;
        public readonly bool IsHostile;
        public readonly bool IsColonyAnimal;
        public readonly bool IsMechanoid;
        public readonly bool IsEntity;

        public FinishOffCandidate(bool downed, bool dead, bool isHostile, bool isColonyAnimal, bool isMechanoid, bool isEntity)
        {
            Downed = downed;
            Dead = dead;
            IsHostile = isHostile;
            IsColonyAnimal = isColonyAnimal;
            IsMechanoid = isMechanoid;
            IsEntity = isEntity;
        }
    }

    public readonly struct FinishOffPolicy
    {
        public readonly bool AllowColonyAnimals;
        public readonly bool AllowMechanoids;
        public readonly bool AllowEntities;
        public readonly int MinMeleeSkill;

        public FinishOffPolicy(bool allowColonyAnimals, bool allowMechanoids, bool allowEntities, int minMeleeSkill)
        {
            AllowColonyAnimals = allowColonyAnimals;
            AllowMechanoids = allowMechanoids;
            AllowEntities = allowEntities;
            MinMeleeSkill = minMeleeSkill;
        }
    }

    public static class FinishOffRules
    {
        public static bool CanDesignate(FinishOffCandidate target, FinishOffPolicy policy)
        {
            if (target.Dead || !target.Downed)
                return false;
            if (target.IsColonyAnimal && !policy.AllowColonyAnimals)
                return false;
            if (target.IsMechanoid && !policy.AllowMechanoids)
                return false;
            if (target.IsEntity && !policy.AllowEntities)
                return false;
            return target.IsHostile || target.IsColonyAnimal || target.IsMechanoid || target.IsEntity;
        }

        public static bool CanPawnExecute(bool violentCapable, int meleeSkill, FinishOffPolicy policy, bool isDraftedManualOrder)
        {
            if (!violentCapable)
                return false;
            if (isDraftedManualOrder)
                return true;
            return meleeSkill >= Math.Max(0, policy.MinMeleeSkill);
        }
    }

    public readonly struct GridCell
    {
        public readonly int X;
        public readonly int Z;

        public GridCell(int x, int z)
        {
            X = x;
            Z = z;
        }
    }

    public static class StripMineLayout
    {
        public static List<GridCell> ComputePatternCells(
            int minX,
            int minZ,
            int maxX,
            int maxZ,
            int spacingX,
            int spacingZ,
            int maxCells)
        {
            int stepX = Math.Max(1, spacingX);
            int stepZ = Math.Max(1, spacingZ);
            int cap = Math.Max(0, maxCells);
            var cells = new List<GridCell>();

            if (cap == 0 || maxX < minX || maxZ < minZ)
                return cells;

            int row = 0;
            for (int z = minZ; z <= maxZ; z += stepZ, row++)
            {
                int offset = (row % 2 == 1 && stepX > 1) ? stepX / 2 : 0;
                for (int x = minX + offset; x <= maxX; x += stepX)
                {
                    cells.Add(new GridCell(x, z));
                    if (cells.Count >= cap)
                        return cells;
                }
            }

            return cells;
        }
    }

    public static class TreeProtectionRules
    {
        public const string AnimaTreeDefName = "Plant_TreeAnima";
        public const string GauranlenTreeDefName = "Plant_TreeGauranlen";

        public static bool ShouldBlockAreaDesignation(
            string defName,
            bool protectEnabled,
            bool isAreaDrag,
            bool royaltyActive,
            bool ideologyActive)
        {
            if (!protectEnabled || !isAreaDrag || string.IsNullOrEmpty(defName))
                return false;
            if (royaltyActive && string.Equals(defName, AnimaTreeDefName, StringComparison.Ordinal))
                return true;
            if (ideologyActive && string.Equals(defName, GauranlenTreeDefName, StringComparison.Ordinal))
                return true;
            return false;
        }
    }

    public static class SelectSimilarRules
    {
        public static bool Matches(
            string candidateDefName,
            string referenceDefName,
            bool isFogged,
            bool isSelectable,
            bool spawned)
        {
            if (!spawned || isFogged || !isSelectable)
                return false;
            return !string.IsNullOrEmpty(referenceDefName)
                && string.Equals(candidateDefName, referenceDefName, StringComparison.Ordinal);
        }
    }

    public static class AllowAllFilter
    {
        public static bool ShouldAllow(
            bool isForbidden,
            bool isFogged,
            bool isRotten,
            bool isTaintedApparel,
            bool isChunk,
            bool inHomeArea,
            bool includeRotten,
            bool excludeTainted,
            bool excludeChunks,
            bool outsideHomeOnly)
        {
            if (!isForbidden || isFogged)
                return false;
            if (outsideHomeOnly && inHomeArea)
                return false;
            if (!includeRotten && isRotten)
                return false;
            if (excludeTainted && isTaintedApparel)
                return false;
            if (excludeChunks && isChunk)
                return false;
            return true;
        }
    }

    public static class VeinFloodFill
    {
        private static readonly (int dx, int dz)[] Cardinals =
        {
            (1, 0), (-1, 0), (0, 1), (0, -1)
        };

        /// <summary>
        /// Iterative 4-neighbor BFS flood-fill over matching connected vein cells with a hard cap.
        /// </summary>
        public static List<GridCell> CollectConnectedCells(
            GridCell start,
            int maxCells,
            Func<GridCell, bool> matches)
        {
            var result = new List<GridCell>();
            if (matches == null || maxCells <= 0 || !matches(start))
                return result;

            var visited = new HashSet<(int, int)>();
            var queue = new Queue<GridCell>();
            visited.Add((start.X, start.Z));
            queue.Enqueue(start);

            while (queue.Count > 0 && result.Count < maxCells)
            {
                GridCell current = queue.Dequeue();
                result.Add(current);
                if (result.Count >= maxCells)
                    break;

                for (int i = 0; i < Cardinals.Length; i++)
                {
                    var next = new GridCell(current.X + Cardinals[i].dx, current.Z + Cardinals[i].dz);
                    if (!visited.Add((next.X, next.Z)))
                        continue;
                    if (matches(next))
                        queue.Enqueue(next);
                }
            }

            return result;
        }
    }
}
