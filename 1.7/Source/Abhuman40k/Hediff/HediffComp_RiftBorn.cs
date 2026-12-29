using RimWorld;
using Verse;

namespace Abhuman40k;

// Herdstone births leave nothing to loot: gear goes when they die, then the body.
public class HediffComp_RiftBorn : HediffComp
{
    public override void Notify_PawnKilled()
    {
        Pawn.equipment?.DestroyAllEquipment();
        Pawn.apparel?.DestroyAll();
        Pawn.inventory?.DestroyAll();
    }

    public override void Notify_PawnDied(DamageInfo? dinfo, Hediff culprit = null)
    {
        base.Notify_PawnDied(dinfo, culprit);

        var corpse = Pawn.Corpse;
        if (corpse is not { Destroyed: false })
        {
            return;
        }

        if (corpse.MapHeld != null)
        {
            Abhuman40kDefOf.BEWH_HerdstoneRiftClose.SpawnMaintained(corpse.PositionHeld, corpse.MapHeld);
        }

        corpse.Destroy();
    }
}
