using System;
using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using TacticalOrders.Core;
using TacticalOrders.Designators;
using TacticalOrders.Work;
using UnityEngine;
using Verse;
using Verse.AI;

namespace TacticalOrders.Patches
{
    internal static class TacticalOrdersPatches
    {
        [ThreadStatic]
        internal static bool InAreaDrag;

        internal static void AddIfMissing<T>(List<Designator> list) where T : Designator, new()
        {
            for (int i = 0; i < list.Count; i++)
                if (list[i] is T)
                    return;
            list.Add(new T());
        }
    }

    [HarmonyPatch(typeof(DesignationCategoryDef), nameof(DesignationCategoryDef.ResolveDesignators))]
    internal static class Patch_ResolveDesignators
    {
        [HarmonyPostfix]
        public static void Postfix(DesignationCategoryDef __instance)
        {
            if (__instance == null || !string.Equals(__instance.defName, "Orders", StringComparison.Ordinal))
                return;

            List<Designator> list = __instance.resolvedDesignators;
            if (list == null)
                return;

            TacticalOrdersPatches.AddIfMissing<Designator_AllowAll>(list);
            TacticalOrdersPatches.AddIfMissing<Designator_ForbidAll>(list);
            TacticalOrdersPatches.AddIfMissing<Designator_SelectSimilar>(list);
            TacticalOrdersPatches.AddIfMissing<Designator_HaulUrgently>(list);
            TacticalOrdersPatches.AddIfMissing<Designator_FinishOff>(list);
            TacticalOrdersPatches.AddIfMissing<Designator_HarvestMature>(list);
            TacticalOrdersPatches.AddIfMissing<Designator_StripMine>(list);
            TacticalOrdersPatches.AddIfMissing<TacticalOrders.Designators.Designator_MineVein>(list);
        }
    }

    [HarmonyPatch(typeof(ReverseDesignatorDatabase), nameof(ReverseDesignatorDatabase.InitDesignators))]
    internal static class Patch_ReverseInitDesignators
    {
        [HarmonyPostfix]
        public static void Postfix(ReverseDesignatorDatabase __instance)
        {
            List<Designator> des = __instance?.desList;
            if (des == null)
                return;
            TacticalOrdersPatches.AddIfMissing<Designator_HaulUrgently>(des);
            TacticalOrdersPatches.AddIfMissing<Designator_FinishOff>(des);
            TacticalOrdersPatches.AddIfMissing<Designator_HarvestMature>(des);
        }
    }

    // Append-only: never overwrites __result so sibling mod gizmos are preserved.
    [HarmonyPatch(typeof(CompForbiddable), nameof(CompForbiddable.CompGetGizmosExtra))]
    internal static class Patch_CompForbiddableGizmos
    {
        [HarmonyPostfix]
        public static IEnumerable<Gizmo> Postfix(IEnumerable<Gizmo> __result, CompForbiddable __instance)
        {
            if (__result != null)
            {
                foreach (Gizmo g in __result)
                    yield return g;
            }
            if (__instance?.parent is not Thing t || !t.Spawned || !t.def.EverHaulable)
                yield break;
            if (t.Map?.designationManager == null)
                yield break;

            bool isUrgent = t.Map.designationManager.DesignationOn(t, TacticalOrdersDefOf.HaulUrgentlyDesignation) != null;
            yield return new Command_Toggle
            {
                defaultLabel = "TO_Designator_HaulUrgently".Translate(),
                defaultDesc = "TO_Designator_HaulUrgentlyDesc".Translate(),
                icon = TacticalOrderIcons.Get("UI/TacticalOrders/HaulUrgently", "UI/Designators/Haul"),
                isActive = () => isUrgent,
                toggleAction = () =>
                {
                    if (isUrgent)
                        t.Map.designationManager.TryRemoveDesignationOn(t, TacticalOrdersDefOf.HaulUrgentlyDesignation);
                    else
                    {
                        if (t.IsForbidden(Faction.OfPlayer))
                            t.SetForbidden(false, warnOnFail: false);
                        t.Map.designationManager.AddDesignation(new Designation(t, TacticalOrdersDefOf.HaulUrgentlyDesignation));
                    }
                }
            };
        }
    }

    [HarmonyPatch(typeof(Designator), nameof(Designator.CreateReverseDesignationGizmo))]
    internal static class Patch_CreateReverseDesignationGizmo
    {
        [HarmonyPostfix]
        public static void Postfix(Designator __instance, Thing t, ref Command_Action __result)
        {
            if (__result == null || t == null || !t.Spawned || t.Map == null)
                return;
            if (TacticalOrdersMod.Settings?.enableReverseContextMenu == false)
                return;

            // Only attach right-click context actions cleanly; leaves MRK Spellbook IL disjoint.
            if (__instance is Designator_HaulUrgently && t.def != null)
            {
                Action origAction = __result.action;
                __result.action = () =>
                {
                    if (Event.current?.button == 1)
                    {
                        var opts = new List<FloatMenuOption>
                        {
                            new FloatMenuOption("TO_CtxHaulUrgentlyVisible".Translate(), () =>
                            {
                                List<Thing> matching = t.Map.listerThings.ThingsOfDef(t.def);
                                for (int i = 0; i < matching.Count; i++)
                                {
                                    Thing m = matching[i];
                                    if (m != null && m.Spawned && !m.Position.Fogged(t.Map)
                                        && t.Map.designationManager.DesignationOn(m, TacticalOrdersDefOf.HaulUrgentlyDesignation) == null)
                                    {
                                        if (m.IsForbidden(Faction.OfPlayer))
                                            m.SetForbidden(false, warnOnFail: false);
                                        t.Map.designationManager.AddDesignation(new Designation(m, TacticalOrdersDefOf.HaulUrgentlyDesignation));
                                    }
                                }
                            }),
                            new FloatMenuOption("TO_CtxSelectSimilarMap".Translate(), () =>
                            {
                                Find.Selector.ClearSelection();
                                List<Thing> matching = t.Map.listerThings.ThingsOfDef(t.def);
                                for (int i = 0; i < matching.Count; i++)
                                {
                                    Thing m = matching[i];
                                    if (SelectSimilarRules.Matches(m?.def?.defName, t.def.defName, m.Position.Fogged(t.Map), m.def.selectable, m.Spawned))
                                        Find.Selector.Select(m, playSound: false, forceDesignatorDeselect: false);
                                }
                            })
                        };
                        Find.WindowStack.Add(new FloatMenu(opts));
                        return;
                    }
                    origAction?.Invoke();
                };
            }
        }
    }

    // DesignateMultiCell is declared on Verse.Designator (not overridden on PlantsCut / PlantsHarvestWood).
    [HarmonyPatch(typeof(Designator), nameof(Designator.DesignateMultiCell))]
    internal static class Patch_DesignatorMultiCell
    {
        [HarmonyPrefix]
        public static void Prefix(Designator __instance, out bool __state)
        {
            __state = TacticalOrdersPatches.InAreaDrag;
            if (__instance is Designator_PlantsCut or Designator_PlantsHarvestWood)
                TacticalOrdersPatches.InAreaDrag = true;
        }

        [HarmonyFinalizer]
        public static Exception Finalizer(Exception __exception, bool __state)
        {
            TacticalOrdersPatches.InAreaDrag = __state;
            return __exception;
        }
    }

    [HarmonyPatch(typeof(Designator_PlantsCut), nameof(Designator_PlantsCut.CanDesignateThing))]
    internal static class Patch_PlantsCutCanDesignateThing
    {
        [HarmonyPostfix]
        public static void Postfix(Thing t, ref AcceptanceReport __result)
        {
            if (!__result.Accepted || t == null)
                return;
            bool block = TreeProtectionRules.ShouldBlockAreaDesignation(
                t.def?.defName,
                TacticalOrdersMod.Settings?.protectSpecialTrees ?? true,
                TacticalOrdersPatches.InAreaDrag,
                ModsConfig.RoyaltyActive,
                ModsConfig.IdeologyActive);
            if (block)
                __result = false;
        }
    }

    [HarmonyPatch(typeof(Designator_PlantsHarvestWood), nameof(Designator_PlantsHarvestWood.CanDesignateThing))]
    internal static class Patch_HarvestWoodCanDesignateThing
    {
        [HarmonyPostfix]
        public static void Postfix(Thing t, ref AcceptanceReport __result)
        {
            if (!__result.Accepted || t == null)
                return;
            bool block = TreeProtectionRules.ShouldBlockAreaDesignation(
                t.def?.defName,
                TacticalOrdersMod.Settings?.protectSpecialTrees ?? true,
                TacticalOrdersPatches.InAreaDrag,
                ModsConfig.RoyaltyActive,
                ModsConfig.IdeologyActive);
            if (block)
                __result = false;
        }
    }

    [HarmonyPatch(typeof(DesignationManager), nameof(DesignationManager.AddDesignation))]
    internal static class Patch_AddDesignation
    {
        [HarmonyPostfix]
        public static void Postfix(DesignationManager __instance, Designation newDes)
        {
            __instance?.map?.GetComponent<UrgentHaulMapComponent>()?.NotifyDesignationAdded(newDes);
        }
    }

    [HarmonyPatch(typeof(DesignationManager), nameof(DesignationManager.RemoveDesignation))]
    internal static class Patch_RemoveDesignation
    {
        [HarmonyPostfix]
        public static void Postfix(DesignationManager __instance, Designation des)
        {
            __instance?.map?.GetComponent<UrgentHaulMapComponent>()?.NotifyDesignationRemoved(des);
        }
    }

    // Clear urgent-haul designation ONLY after vanilla placement succeeds (partial-stack safe).
    [HarmonyPatch(typeof(Toils_Haul), nameof(Toils_Haul.PlaceHauledThingInCell))]
    internal static class Patch_PlaceHauledThingInCell
    {
        [HarmonyPostfix]
        public static void Postfix(ref Toil __result, bool storageMode)
        {
            if (!storageMode || __result == null)
                return;

            Toil toil = __result;
            Action origInit = toil.initAction;
            toil.initAction = () =>
            {
                Pawn actor = toil.actor;
                Thing carried = actor?.carryTracker?.CarriedThing;
                origInit?.Invoke();

                if (carried == null || carried.Destroyed || !carried.Spawned || carried.Map == null)
                    return;
                if (StoreUtility.IsInAnyStorage(carried))
                    carried.Map.designationManager.TryRemoveDesignationOn(carried, TacticalOrdersDefOf.HaulUrgentlyDesignation);
            };
        }
    }

    [HarmonyPatch(typeof(Pawn_DraftController), nameof(Pawn_DraftController.Drafted), MethodType.Setter)]
    internal static class Patch_DraftedSetter
    {
        [HarmonyPostfix]
        public static void Postfix(Pawn_DraftController __instance, bool value)
        {
            if (!value)
                DraftedHuntCoordinator.Reset(__instance?.pawn);
        }
    }

    // Non-destructive Postfix: preserves VEF MeleeReach/MVCF and Fire & Hazard Discipline transpiler.
    [HarmonyPatch(typeof(JobDriver_Wait), "CheckForAutoAttack")]
    internal static class Patch_CheckForAutoAttack
    {
        [HarmonyPostfix]
        public static void Postfix(JobDriver_Wait __instance)
        {
            if (__instance?.pawn != null)
                DraftedHuntCoordinator.TryAutoHunt(__instance.pawn);
        }
    }

    [HarmonyPatch(typeof(Pawn), nameof(Pawn.GetGizmos))]
    internal static class Patch_PawnGizmos
    {
        [HarmonyPostfix]
        public static IEnumerable<Gizmo> Postfix(IEnumerable<Gizmo> __result, Pawn __instance)
        {
            if (__result != null)
            {
                foreach (Gizmo g in __result)
                    yield return g;
            }
            if (__instance == null || !__instance.Drafted || __instance.Faction != Faction.OfPlayer || !__instance.IsColonistPlayerControlled)
                yield break;

            yield return new Command_Toggle
            {
                defaultLabel = "TO_PartyHuntLabel".Translate(),
                defaultDesc = "TO_PartyHuntDesc".Translate(),
                icon = TacticalOrderIcons.Get("UI/TacticalOrders/PartyHunt", "UI/Designators/Hunt"),
                isActive = () => DraftedHuntCoordinator.IsEnabled(__instance),
                toggleAction = () => DraftedHuntCoordinator.SetEnabled(__instance, !DraftedHuntCoordinator.IsEnabled(__instance))
            };
        }
    }

    [HarmonyPatch(typeof(Pawn), nameof(Pawn.Kill))]
    internal static class Patch_PawnKill
    {
        [HarmonyPostfix]
        public static void Postfix(Pawn __instance)
        {
            if (__instance == null || !DraftedHuntCoordinator.ConsumeHunted(__instance))
                return;
            if (TacticalOrdersMod.Settings?.partyHuntAutoUnforbid == true && __instance.Corpse != null)
                __instance.Corpse.SetForbidden(false, warnOnFail: false);
        }
    }

    [HarmonyPatch(typeof(Pawn_HealthTracker), "MakeDowned")]
    internal static class Patch_PawnMakeDowned
    {
        [HarmonyPostfix]
        public static void Postfix(Pawn_HealthTracker __instance)
        {
            if (TacticalOrdersMod.Settings?.partyHuntAutoFinishOff != true)
                return;
            Pawn pawn = __instance?.pawn;
            if (pawn == null || pawn.Dead || !pawn.Downed || !pawn.Spawned || pawn.Map == null)
                return;
            if (!DraftedHuntCoordinator.IsHunted(pawn))
                return;
            if (pawn.Map.designationManager.DesignationOn(pawn, TacticalOrdersDefOf.TO_FinishOffDesignation) == null)
                pawn.Map.designationManager.AddDesignation(new Designation(pawn, TacticalOrdersDefOf.TO_FinishOffDesignation));
        }
    }

    [HarmonyPatch(typeof(ThingWithComps), nameof(ThingWithComps.GetFloatMenuOptions))]
    internal static class Patch_ThingFloatMenuOptions
    {
        [HarmonyPostfix]
        public static IEnumerable<FloatMenuOption> Postfix(IEnumerable<FloatMenuOption> __result, ThingWithComps __instance, Pawn selPawn)
        {
            if (__result != null)
            {
                foreach (FloatMenuOption opt in __result)
                    yield return opt;
            }
            if (selPawn == null || !selPawn.Drafted || __instance is not Pawn target || !target.Downed || target.Dead)
                yield break;
            if (selPawn.WorkTagIsDisabled(WorkTags.Violent))
                yield break;

            FinishOffPolicy policy = WorkGiver_FinishOff.BuildPolicy();
            var cand = new FinishOffCandidate(
                target.Downed, target.Dead,
                target.HostileTo(Faction.OfPlayer),
                target.RaceProps?.Animal == true && target.Faction == Faction.OfPlayer,
                target.RaceProps?.IsMechanoid == true,
                target.RaceProps?.IsAnomalyEntity == true);
            if (!FinishOffRules.CanDesignate(cand, policy))
                yield break;

            yield return new FloatMenuOption("TO_FinishOffOrder".Translate(target.LabelShortCap), () =>
            {
                JobDef jobDef = TacticalOrdersDefOf.FinishOffJob;
                if (jobDef == null)
                    return;
                target.Map?.designationManager?.AddDesignation(new Designation(target, TacticalOrdersDefOf.TO_FinishOffDesignation));
                selPawn.jobs.TryTakeOrderedJob(JobMaker.MakeJob(jobDef, target));
            });
        }
    }
}
