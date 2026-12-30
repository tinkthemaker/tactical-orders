using RimWorld;
using Verse;

namespace TacticalOrders
{
    [DefOf]
    public static class TacticalOrdersDefOf
    {
        public static DesignationDef HaulUrgentlyDesignation;
        public static DesignationDef TO_FinishOffDesignation;
        public static WorkTypeDef TO_HaulUrgently;
        public static WorkTypeDef TO_FinishOff;

        static TacticalOrdersDefOf()
        {
            DefOfHelper.EnsureInitializedInCtor(typeof(TacticalOrdersDefOf));
        }

        private static JobDef _finishOffJob;
        public static JobDef FinishOffJob =>
            _finishOffJob ??= DefDatabase<JobDef>.GetNamedSilentFail("TO_FinishOff");
    }

    public class TacticalOrdersSettings : ModSettings
    {
        public bool protectSpecialTrees = true;
        public bool partyHuntAutoFinishOff = true;
        public bool partyHuntAutoUnforbid = true;
        public bool partyHuntExcludePredators;
        public bool finishOffAllowAnimals;
        public bool finishOffAllowMechs;
        public bool finishOffAllowEntities;
        public int finishOffMinMeleeSkill;
        public bool allowAllExcludeRotten = true;
        public bool allowAllExcludeTainted = true;
        public bool allowAllExcludeChunks = true;
        public bool showNoStorageAlert = true;
        public bool enableReverseContextMenu = true;
        public int stripMineSpacingX = 3;
        public int stripMineSpacingY = 3;
        public int stripMineMaxCells = 5000;
        public int mineVeinMaxCells = 120;

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref protectSpecialTrees, "protectSpecialTrees", true);
            Scribe_Values.Look(ref partyHuntAutoFinishOff, "partyHuntAutoFinishOff", true);
            Scribe_Values.Look(ref partyHuntAutoUnforbid, "partyHuntAutoUnforbid", true);
            Scribe_Values.Look(ref partyHuntExcludePredators, "partyHuntExcludePredators", false);
            Scribe_Values.Look(ref finishOffAllowAnimals, "finishOffAllowAnimals", false);
            Scribe_Values.Look(ref finishOffAllowMechs, "finishOffAllowMechs", false);
            Scribe_Values.Look(ref finishOffAllowEntities, "finishOffAllowEntities", false);
            Scribe_Values.Look(ref finishOffMinMeleeSkill, "finishOffMinMeleeSkill", 0);
            Scribe_Values.Look(ref allowAllExcludeRotten, "allowAllExcludeRotten", true);
            Scribe_Values.Look(ref allowAllExcludeTainted, "allowAllExcludeTainted", true);
            Scribe_Values.Look(ref allowAllExcludeChunks, "allowAllExcludeChunks", true);
            Scribe_Values.Look(ref showNoStorageAlert, "showNoStorageAlert", true);
            Scribe_Values.Look(ref enableReverseContextMenu, "enableReverseContextMenu", true);
            Scribe_Values.Look(ref stripMineSpacingX, "stripMineSpacingX", 3);
            Scribe_Values.Look(ref stripMineSpacingY, "stripMineSpacingY", 3);
            Scribe_Values.Look(ref stripMineMaxCells, "stripMineMaxCells", 5000);
            Scribe_Values.Look(ref mineVeinMaxCells, "mineVeinMaxCells", 120);
        }
    }

    public class TacticalOrdersMod : Mod
    {
        public const string HarmonyId = "tinkthemaker.tacticalorders";
        public static TacticalOrdersSettings Settings { get; private set; }

        public TacticalOrdersMod(ModContentPack content) : base(content)
        {
            Settings = GetSettings<TacticalOrdersSettings>();
            var harmony = new HarmonyLib.Harmony(HarmonyId);
            foreach (System.Type type in typeof(TacticalOrdersMod).Assembly.GetTypes())
            {
                if (!type.IsDefined(typeof(HarmonyLib.HarmonyPatch), inherit: false))
                    continue;
                try
                {
                    harmony.CreateClassProcessor(type).Patch();
                }
                catch (System.Exception ex)
                {
                    Log.Error($"[Tactical Orders] Harmony patch failed for {type.Name}: {ex}");
                }
            }
        }

        public override string SettingsCategory() => "TO_SettingsCategory".Translate();

        public override void DoSettingsWindowContents(UnityEngine.Rect inRect)
        {
            var listing = new Listing_Standard();
            listing.Begin(inRect);
            try
            {
                listing.CheckboxLabeled("TO_ProtectSpecialTrees".Translate(), ref Settings.protectSpecialTrees);
                listing.CheckboxLabeled("TO_ShowNoStorageAlert".Translate(), ref Settings.showNoStorageAlert);
                listing.CheckboxLabeled("TO_EnableReverseContextMenu".Translate(), ref Settings.enableReverseContextMenu);
                listing.GapLine();
                listing.CheckboxLabeled("TO_AllowAllExcludeRotten".Translate(), ref Settings.allowAllExcludeRotten);
                listing.CheckboxLabeled("TO_AllowAllExcludeTainted".Translate(), ref Settings.allowAllExcludeTainted);
                listing.CheckboxLabeled("TO_AllowAllExcludeChunks".Translate(), ref Settings.allowAllExcludeChunks);
                listing.GapLine();
                listing.CheckboxLabeled("TO_PartyHuntAutoFinishOff".Translate(), ref Settings.partyHuntAutoFinishOff);
                listing.CheckboxLabeled("TO_PartyHuntAutoUnforbid".Translate(), ref Settings.partyHuntAutoUnforbid);
                listing.CheckboxLabeled("TO_PartyHuntExcludePredators".Translate(), ref Settings.partyHuntExcludePredators);
                listing.GapLine();
                listing.CheckboxLabeled("TO_FinishOffAllowAnimals".Translate(), ref Settings.finishOffAllowAnimals);
                if (ModsConfig.BiotechActive)
                    listing.CheckboxLabeled("TO_FinishOffAllowMechs".Translate(), ref Settings.finishOffAllowMechs);
                if (ModsConfig.AnomalyActive)
                    listing.CheckboxLabeled("TO_FinishOffAllowEntities".Translate(), ref Settings.finishOffAllowEntities);
                Settings.finishOffMinMeleeSkill = (int)listing.SliderLabeled("TO_FinishOffMinMelee".Translate(Settings.finishOffMinMeleeSkill), Settings.finishOffMinMeleeSkill, 0f, 20f);
                listing.GapLine();
                Settings.stripMineSpacingX = (int)listing.SliderLabeled("TO_StripMineSpacingX".Translate(Settings.stripMineSpacingX), Settings.stripMineSpacingX, 1f, 8f);
                Settings.stripMineSpacingY = (int)listing.SliderLabeled("TO_StripMineSpacingY".Translate(Settings.stripMineSpacingY), Settings.stripMineSpacingY, 1f, 8f);
                Settings.stripMineMaxCells = (int)listing.SliderLabeled("TO_StripMineMaxCells".Translate(Settings.stripMineMaxCells), Settings.stripMineMaxCells, 500f, 15000f);
                Settings.mineVeinMaxCells = (int)listing.SliderLabeled("TO_MineVeinMaxCells".Translate(Settings.mineVeinMaxCells), Settings.mineVeinMaxCells, 20f, 400f);
            }
            finally
            {
                listing.End();
            }
        }
    }
}
