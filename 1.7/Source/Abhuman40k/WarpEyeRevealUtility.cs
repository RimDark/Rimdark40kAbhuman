using System;
using System.Collections.Generic;
using RimWorld;
using Verse;

namespace Abhuman40k;

//Backs HarmonyPatch_WarpEyeReveal. Answers "is some pawn with a revealing gene close enough to drag this
//one back into perception", which the patch feeds into HediffComp_Invisibility.ForcedVisible.
[StaticConstructorOnStartup]
public static class WarpEyeRevealUtility
{
    private const int RefreshIntervalTicks = 30;

    private readonly struct Seer
    {
        public readonly Pawn pawn;
        public readonly DefModExtension_RevealsInvisible modExtension;
        public readonly float radius;

        public Seer(Pawn pawn, DefModExtension_RevealsInvisible modExtension, float radius)
        {
            this.pawn = pawn;
            this.modExtension = modExtension;
            this.radius = radius;
        }
    }

    private static readonly List<(GeneDef geneDef, DefModExtension_RevealsInvisible modExtension)> revealerGenes = new();

    //Both caches live for one RefreshIntervalTicks bucket. Seer lists are built per map on first use.
    private static readonly Dictionary<Map, List<Seer>> seersByMap = new Dictionary<Map, List<Seer>>();
    private static readonly Dictionary<Pawn, bool> resultByTarget = new Dictionary<Pawn, bool>();
    private static readonly Stack<List<Seer>> seerListPool = new Stack<List<Seer>>();
    private static int cachedBucket = -1;

    static WarpEyeRevealUtility()
    {
        foreach (var geneDef in DefDatabase<GeneDef>.AllDefsListForReading)
        {
            var modExtension = geneDef.GetModExtension<DefModExtension_RevealsInvisible>();
            if (modExtension != null)
            {
                revealerGenes.Add((geneDef, modExtension));
            }
        }
    }

    public static void ResetCache()
    {
        cachedBucket = -1;
        ClearCaches();
    }

    public static bool IsRevealed(Pawn target)
    {
        if (revealerGenes.Count == 0 || target == null || !target.Spawned)
        {
            return false;
        }

        var map = target.Map;
        var tickManager = Find.TickManager;
        if (map == null || tickManager == null)
        {
            return false;
        }

        var bucket = tickManager.TicksGame / RefreshIntervalTicks;
        if (bucket != cachedBucket)
        {
            cachedBucket = bucket;
            ClearCaches();
        }

        if (resultByTarget.TryGetValue(target, out var cached))
        {
            return cached;
        }

        var result = ComputeRevealed(target, map);
        resultByTarget[target] = result;
        return result;
    }

    private static bool ComputeRevealed(Pawn target, Map map)
    {
        if (!seersByMap.TryGetValue(map, out var seers))
        {
            seers = BuildSeers(map);
            seersByMap[map] = seers;
        }

        var targetPosition = target.Position;
        for (var i = 0; i < seers.Count; i++)
        {
            var seer = seers[i];
            var pawn = seer.pawn;

            //The seer list is up to RefreshIntervalTicks stale, so it can hold pawns that have
            //since despawned or moved to another map.
            if (pawn == target || !pawn.Spawned || pawn.Map != map)
            {
                continue;
            }

            //Faction level check on purpose. Thing.HostileTo runs through IsPsychologicallyInvisible,
            //which comes straight back into the patch that called us and blows the stack.
            if (seer.modExtension.hostileOnly && !target.Faction.HostileTo(pawn.Faction))
            {
                continue;
            }

            var seerPosition = pawn.Position;
            if (!targetPosition.InHorDistOf(seerPosition, seer.radius))
            {
                continue;
            }

            if (seer.modExtension.requiresLineOfSight && !GenSight.LineOfSight(seerPosition, targetPosition, map, true))
            {
                continue;
            }

            return true;
        }

        return false;
    }

    private static void ClearCaches()
    {
        foreach (var seers in seersByMap.Values)
        {
            seers.Clear();
            seerListPool.Push(seers);
        }

        seersByMap.Clear();
        resultByTarget.Clear();
    }

    private static List<Seer> BuildSeers(Map map)
    {
        var seers = seerListPool.Count > 0 ? seerListPool.Pop() : new List<Seer>();

        var pawns = map.mapPawns.AllPawnsSpawned;
        for (var i = 0; i < pawns.Count; i++)
        {
            var pawn = pawns[i];
            var modExtension = ActiveModExtensionFor(pawn);
            if (modExtension != null)
            {
                seers.Add(new Seer(pawn, modExtension, RadiusFor(pawn, modExtension)));
            }
        }

        return seers;
    }

    private static float RadiusFor(Pawn seer, DefModExtension_RevealsInvisible modExtension)
    {
        if (modExtension.psychicSensitivityFactor <= 0f)
        {
            return modExtension.radius;
        }

        var psychicSensitivity = seer.GetStatValue(StatDefOf.PsychicSensitivity);
        return Math.Max(0f, modExtension.radius * (1f + ((psychicSensitivity - 1f) * modExtension.psychicSensitivityFactor)));
    }

    private static DefModExtension_RevealsInvisible ActiveModExtensionFor(Pawn seer)
    {
        if (seer.genes == null || seer.Dead || seer.Downed || !seer.Awake())
        {
            return null;
        }

        foreach (var (geneDef, modExtension) in revealerGenes)
        {
            if (!seer.genes.HasActiveGene(geneDef))
            {
                continue;
            }

            if (BlockedByApparel(seer, modExtension.blockedIfCovered))
            {
                continue;
            }

            return modExtension;
        }

        return null;
    }

    private static bool BlockedByApparel(Pawn seer, List<BodyPartGroupDef> bodyPartGroups)
    {
        if (bodyPartGroups.NullOrEmpty())
        {
            return false;
        }

        var wornApparel = seer.apparel?.WornApparel;
        if (wornApparel == null)
        {
            return false;
        }

        foreach (var apparel in wornApparel)
        {
            var coveredGroups = apparel.def.apparel?.bodyPartGroups;
            if (coveredGroups == null)
            {
                continue;
            }

            foreach (var bodyPartGroup in coveredGroups)
            {
                if (bodyPartGroups.Contains(bodyPartGroup))
                {
                    return true;
                }
            }
        }

        return false;
    }
}
