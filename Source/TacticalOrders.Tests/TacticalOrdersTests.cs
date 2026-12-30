using System;
using System.IO;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using TacticalOrders.Core;
using Xunit;

namespace TacticalOrders.Tests
{
    public class TacticalOrdersCoreTests
    {
        [Fact]
        public void UrgentHaulIndex_AddRemoveDedupPruneAndSnapshot()
        {
            var idx = new UrgentHaulIndex();
            Assert.True(idx.IsEmpty);
            Assert.Empty(idx.SnapshotIds());

            Assert.True(idx.Add(10));
            Assert.False(idx.Add(10));
            Assert.True(idx.Add(20));
            Assert.True(idx.Add(30));
            Assert.Equal(3, idx.Count);

            int pruned = idx.PruneWhere(id => id != 20);
            Assert.Equal(1, pruned);
            Assert.False(idx.Contains(20));
            Assert.Equal(2, idx.Count);

            Assert.True(idx.Remove(10));
            Assert.Single(idx.SnapshotIds());
        }

        [Fact]
        public void FinishOffRules_RespectsPoliciesAndDraftBypass()
        {
            var hostile = new FinishOffCandidate(downed: true, dead: false, isHostile: true, false, false, false);
            var colonyAnimal = new FinishOffCandidate(downed: true, dead: false, isHostile: false, isColonyAnimal: true, false, false);
            var mech = new FinishOffCandidate(downed: true, dead: false, isHostile: true, false, isMechanoid: true, false);
            var strict = new FinishOffPolicy(allowColonyAnimals: false, allowMechanoids: false, allowEntities: false, minMeleeSkill: 6);

            Assert.True(FinishOffRules.CanDesignate(hostile, strict));
            Assert.False(FinishOffRules.CanDesignate(colonyAnimal, strict));
            Assert.False(FinishOffRules.CanDesignate(mech, strict));
            Assert.False(FinishOffRules.CanPawnExecute(violentCapable: true, meleeSkill: 3, strict, isDraftedManualOrder: false));
            Assert.True(FinishOffRules.CanPawnExecute(violentCapable: true, meleeSkill: 3, strict, isDraftedManualOrder: true));
            Assert.False(FinishOffRules.CanPawnExecute(violentCapable: false, meleeSkill: 20, strict, isDraftedManualOrder: true));
        }

        [Fact]
        public void StripMineLayout_RespectsSpacingAndMaxCellCap()
        {
            var cells = StripMineLayout.ComputePatternCells(0, 0, 20, 20, spacingX: 3, spacingZ: 3, maxCells: 5000);
            Assert.NotEmpty(cells);
            Assert.All(cells, c => Assert.InRange(c.X, 0, 20));
            Assert.All(cells, c => Assert.InRange(c.Z, 0, 20));

            var capped = StripMineLayout.ComputePatternCells(0, 0, 100, 100, spacingX: 1, spacingZ: 1, maxCells: 25);
            Assert.Equal(25, capped.Count);
        }

        [Fact]
        public void TreeProtectionRules_RespectsDlcAndAreaDrag()
        {
            Assert.True(TreeProtectionRules.ShouldBlockAreaDesignation("Plant_TreeAnima", true, true, royaltyActive: true, ideologyActive: false));
            Assert.False(TreeProtectionRules.ShouldBlockAreaDesignation("Plant_TreeAnima", true, true, royaltyActive: false, ideologyActive: false));
            Assert.False(TreeProtectionRules.ShouldBlockAreaDesignation("Plant_TreeAnima", true, isAreaDrag: false, royaltyActive: true, ideologyActive: false));
            Assert.True(TreeProtectionRules.ShouldBlockAreaDesignation("Plant_TreeGauranlen", true, true, royaltyActive: false, ideologyActive: true));
        }

        [Fact]
        public void SelectSimilarRules_ExcludesFoggedUnselectableAndDespawned()
        {
            Assert.True(SelectSimilarRules.Matches("Steel", "Steel", isFogged: false, isSelectable: true, spawned: true));
            Assert.False(SelectSimilarRules.Matches("Steel", "Steel", isFogged: true, isSelectable: true, spawned: true));
            Assert.False(SelectSimilarRules.Matches("Steel", "Steel", isFogged: false, isSelectable: false, spawned: true));
            Assert.False(SelectSimilarRules.Matches("Steel", "Steel", isFogged: false, isSelectable: true, spawned: false));
            Assert.False(SelectSimilarRules.Matches("Plasteel", "Steel", isFogged: false, isSelectable: true, spawned: true));
        }

        [Fact]
        public void HaulSmarterReflectionContract_ExposesAllowToolShimSymbols()
        {
            string dllPath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "1.7", "Assemblies", "TacticalOrders.dll"));
            Assert.True(File.Exists(dllPath), $"Expected built assembly at {dllPath}");

            using FileStream fs = File.OpenRead(dllPath);
            using var peReader = new PEReader(fs);
            MetadataReader md = peReader.GetMetadataReader();

            bool foundWgHaulUrgently = false;
            bool foundWgJobOnThing = false;
            bool foundJdFinishOff = false;
            bool foundJdMakeNewToils = false;
            bool referencesHugsLib = false;

            foreach (AssemblyReferenceHandle arefHandle in md.AssemblyReferences)
            {
                string refName = md.GetString(md.GetAssemblyReference(arefHandle).Name);
                if (refName.IndexOf("HugsLib", StringComparison.OrdinalIgnoreCase) >= 0)
                    referencesHugsLib = true;
            }

            foreach (TypeDefinitionHandle tdHandle in md.TypeDefinitions)
            {
                TypeDefinition td = md.GetTypeDefinition(tdHandle);
                string ns = md.GetString(td.Namespace);
                string name = md.GetString(td.Name);
                if (ns == "AllowTool" && name == "WorkGiver_HaulUrgently")
                {
                    foundWgHaulUrgently = true;
                    foreach (MethodDefinitionHandle mh in td.GetMethods())
                        if (md.GetString(md.GetMethodDefinition(mh).Name) == "JobOnThing")
                            foundWgJobOnThing = true;
                }
                else if (ns == "AllowTool" && name == "JobDriver_FinishOff")
                {
                    foundJdFinishOff = true;
                    foreach (MethodDefinitionHandle mh in td.GetMethods())
                        if (md.GetString(md.GetMethodDefinition(mh).Name) == "MakeNewToils")
                            foundJdMakeNewToils = true;
                }
            }

            Assert.False(referencesHugsLib, "TacticalOrders.dll must NOT reference HugsLib.");
            Assert.True(foundWgHaulUrgently && foundWgJobOnThing, "Missing AllowTool.WorkGiver_HaulUrgently.JobOnThing shim.");
            Assert.True(foundJdFinishOff && foundJdMakeNewToils, "Missing AllowTool.JobDriver_FinishOff.MakeNewToils shim.");
        }

        [Fact]
        public void VeinFloodFill_CollectsConnectedClusterAndRespectsCapAndBarriers()
        {
            var ore = new System.Collections.Generic.HashSet<(int, int)>
            {
                (0, 0), (1, 0), (2, 0), (2, 1), (3, 1),
                (10, 10) // disconnected island
            };

            var cluster = VeinFloodFill.CollectConnectedCells(new GridCell(0, 0), maxCells: 50, gc => ore.Contains((gc.X, gc.Z)));
            Assert.Equal(5, cluster.Count);
            Assert.DoesNotContain(cluster, c => c.X == 10 && c.Z == 10);

            var capped = VeinFloodFill.CollectConnectedCells(new GridCell(0, 0), maxCells: 3, gc => ore.Contains((gc.X, gc.Z)));
            Assert.Equal(3, capped.Count);

            var empty = VeinFloodFill.CollectConnectedCells(new GridCell(5, 5), maxCells: 10, gc => ore.Contains((gc.X, gc.Z)));
            Assert.Empty(empty);
        }

        [Fact]
        public void AllowAllFilter_RespectsRottenTaintedChunkAndOutsideHomeRules()
        {
            Assert.True(AllowAllFilter.ShouldAllow(isForbidden: true, isFogged: false, isRotten: false, isTaintedApparel: false, isChunk: false, inHomeArea: true, includeRotten: false, excludeTainted: true, excludeChunks: true, outsideHomeOnly: false));
            Assert.False(AllowAllFilter.ShouldAllow(true, false, isRotten: true, false, false, false, includeRotten: false, true, true, false));
            Assert.True(AllowAllFilter.ShouldAllow(true, false, isRotten: true, false, false, false, includeRotten: true, true, true, false));
            Assert.False(AllowAllFilter.ShouldAllow(true, false, false, isTaintedApparel: true, false, false, includeRotten: false, excludeTainted: true, true, false));
            Assert.False(AllowAllFilter.ShouldAllow(true, false, false, false, isChunk: true, false, includeRotten: false, true, excludeChunks: true, false));
            Assert.False(AllowAllFilter.ShouldAllow(true, false, false, false, false, inHomeArea: true, includeRotten: false, true, true, outsideHomeOnly: true));
            Assert.True(AllowAllFilter.ShouldAllow(true, false, false, false, false, inHomeArea: false, includeRotten: false, true, true, outsideHomeOnly: true));
        }
    }
}
