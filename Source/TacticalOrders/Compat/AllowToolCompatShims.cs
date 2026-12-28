using System.Collections.Generic;
using Verse;
using Verse.AI;

namespace AllowTool
{
    /// <summary>
    /// Minimal clean-room compatibility alias so Haul Smarter (Hauler's Dream)
    /// resolves AllowTool.WorkGiver_HaulUrgently automatically via reflection
    /// without HugsLib or worldleader.allowtool installed.
    /// </summary>
    public class WorkGiver_HaulUrgently : TacticalOrders.Work.WorkGiver_HaulUrgently
    {
        public override Job JobOnThing(Pawn pawn, Thing t, bool forced = false)
        {
            return base.JobOnThing(pawn, t, forced);
        }
    }

    /// <summary>
    /// Minimal clean-room compatibility alias so Haul Smarter (Hauler's Dream)
    /// resolves AllowTool.JobDriver_FinishOff automatically via reflection.
    /// </summary>
    public class JobDriver_FinishOff : TacticalOrders.Work.JobDriver_FinishOff
    {
        public override IEnumerable<Toil> MakeNewToils()
        {
            return base.MakeNewToils();
        }
    }
}
