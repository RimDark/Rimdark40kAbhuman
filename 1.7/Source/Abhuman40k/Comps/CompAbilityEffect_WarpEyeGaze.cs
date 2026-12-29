using System;
using RimWorld;
using System.Collections.Generic;
using System.Linq;
using Verse;

namespace Abhuman40k;

public class CompAbilityEffect_WarpEyeGaze : CompAbilityEffect
{
    public new CompProperties_AbilityWarpEyeGaze Props => (CompProperties_AbilityWarpEyeGaze)props;

    public override void Apply(LocalTargetInfo target, LocalTargetInfo dest)
    {
        var targetPawn = target.Pawn;
        if (targetPawn == null || targetPawn.Dead)
        {
            return;
        }

        if (!StunNotKill(targetPawn))
        {
            targetPawn.Kill(new DamageInfo(Abhuman40kDefOf.BEWH_WarpGaze, 9999f, instigator: parent.pawn));
            return;
        }

        var stunTicks = StunTicks(targetPawn);
        if (stunTicks > 0)
        {
            targetPawn.stances?.stunner.StunFor(stunTicks, parent.pawn);
        }
    }

    private static float Consciousness(Pawn pawn)
    {
        return pawn.health.capacities.GetLevel(PawnCapacityDefOf.Consciousness);
    }

    // Longer for the psychically sensitive, shorter for stronger minds. Zero sensitivity shrugs it off.
    private int StunTicks(Pawn pawn)
    {
        var sensitivity = pawn.GetStatValue(StatDefOf.PsychicSensitivity);
        if (sensitivity <= 0f)
        {
            return 0;
        }

        var ticks = Props.baseStunTicks * sensitivity / Math.Max(Consciousness(pawn), 0.1f);
        return (int)Math.Min(Math.Max(ticks, Props.minStunTicks), Props.maxStunTicks);
    }

    private bool StunNotKill(Pawn pawn)
    {
        if (pawn == null)
        {
            return true;
        }

        if (Props.stunnedNotKilledPawnKindDef.Contains(pawn.kindDef))
        {
            return true;
        }

        if (pawn.GetStatValue(StatDefOf.PsychicSensitivity) <= 0f)
        {
            return true;
        }

        if (Consciousness(pawn) >= Props.surviveConsciousness)
        {
            return true;
        }

        if (pawn.genes == null)
        {
            return false;
        }

        return Enumerable.Any(pawn.genes.GenesListForReading, gene => Props.stunnedNotKilledGeneDef.Contains(gene.def));
    }
    
    public override string ExtraLabelMouseAttachment(LocalTargetInfo target)
    {
        if (target.Pawn == null)
        {
            return base.ExtraLabelMouseAttachment(target);
        }
        
        if (!StunNotKill(target.Pawn))
        {
            return "BEWH.Abhuman.Navigator.WillBeKilled".Translate();
        }

        var stunTicks = StunTicks(target.Pawn);
        return stunTicks > 0
            ? "BEWH.Abhuman.Navigator.WillBeStunned".Translate(stunTicks.TicksToSeconds().ToString("0.#"))
            : "BEWH.Abhuman.Navigator.WillBeUnaffected".Translate();
    }
}