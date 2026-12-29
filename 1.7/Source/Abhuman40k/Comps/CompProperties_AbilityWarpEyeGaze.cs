using System.Collections.Generic;
using RimWorld;
using Verse;


namespace Abhuman40k;

public class CompProperties_AbilityWarpEyeGaze : CompProperties_AbilityEffect
{
    public List<GeneDef> stunnedNotKilledGeneDef = new ();
    public List<PawnKindDef> stunnedNotKilledPawnKindDef = new ();

    // Consciousness at or above this survives the gaze.
    public float surviveConsciousness = 1.15f;
    public int baseStunTicks = 600;
    public int minStunTicks = 60;
    public int maxStunTicks = 1800;
    
    public CompProperties_AbilityWarpEyeGaze()
    {
        compClass = typeof(CompAbilityEffect_WarpEyeGaze);
    }
}