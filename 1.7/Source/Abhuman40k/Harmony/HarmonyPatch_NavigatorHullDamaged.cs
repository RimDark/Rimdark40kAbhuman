using HarmonyLib;
using Verse;

namespace Abhuman40k;

[HarmonyPatch(typeof(Building), nameof(Building.PreApplyDamage))]
public class NavigatorHullDamagedPatch
{
    public static void Postfix(Building __instance, DamageInfo dinfo, bool absorbed)
    {
        if (!__instance.def.IsWall || absorbed || !__instance.Spawned)
        {
            return;
        }

        if (!dinfo.Def.harmsHealth || dinfo.Amount <= 0f)
        {
            return;
        }

        __instance.Map.GetComponent<MapComponent_NavigatorRescue>()?.Notify_HullWallDamaged(__instance);
    }
}
