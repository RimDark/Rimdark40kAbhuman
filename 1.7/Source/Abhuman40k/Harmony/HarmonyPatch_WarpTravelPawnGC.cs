using HarmonyLib;
using RimWorld.Planet;
using Verse;

namespace Abhuman40k;

/// <summary>
/// Keeps pawns in the warp safe from world pawn garbage collection. Travellers are world pawns
/// while the passage lasts, and vanilla only protects caravan members, transport pod passengers
/// and anyone who has ever been a colonist - slaves and prisoners are none of these, so the GC
/// discarded them mid-passage and they never arrived.
/// </summary>
[HarmonyPatch(typeof(WorldPawnGC), "GetCriticalPawnReason")]
public class WarpTravelPawnGCPatch
{
    public static void Postfix(Pawn pawn, ref string __result)
    {
        if (!__result.NullOrEmpty() || pawn.Discarded)
        {
            return;
        }

        if (ThingOwnerUtility.AnyParentIs<WarpTravelWorldObject>(pawn))
        {
            __result = "WarpTravel";
        }
    }
}
