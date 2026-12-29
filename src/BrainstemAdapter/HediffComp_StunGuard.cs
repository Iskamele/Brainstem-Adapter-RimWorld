using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace BrainstemAdapter
{
    public class StunGuardLevel
    {
        public int maxStunTicks;
        public int immunityTicks;
    }

    public class HediffCompProperties_StunGuard : HediffCompProperties
    {
        /// <summary>One per level of the implant; a hediff without levels uses the first.</summary>
        public List<StunGuardLevel> levels = new List<StunGuardLevel>();

        public HediffCompProperties_StunGuard() => compClass = typeof(HediffComp_StunGuard);

        public override IEnumerable<string> ConfigErrors(HediffDef parentDef)
        {
            foreach (var error in base.ConfigErrors(parentDef)) yield return error;
            if (levels.NullOrEmpty()) yield return "HediffCompProperties_StunGuard has no levels";
        }
    }

    /// <summary>Cuts stuns short and refuses new ones for a while. Works in any hediff.</summary>
    public class HediffComp_StunGuard : HediffComp
    {
        private const int TicksBetweenMotes = 120; // some mods stun again several times a second

        private int guardedUntil;
        private int nextMote;

        private HediffCompProperties_StunGuard Props => (HediffCompProperties_StunGuard)props;

        public StunGuardLevel Level => Props.levels[Mathf.Clamp(((parent as Hediff_Level)?.level ?? 1) - 1, 0, Props.levels.Count - 1)];

        public bool Allow(ref int ticks)
        {
            int now = Find.TickManager.TicksGame;
            if (StunGuard.Allow(now, ref ticks, Level.maxStunTicks, Level.immunityTicks, ref guardedUntil)) return true;
            BattleLogOfRefusal.Mark(Pawn);
            if (Pawn.Spawned && (now >= nextMote || nextMote - now > TicksBetweenMotes))
            {
                nextMote = now + TicksBetweenMotes;
                MoteMaker.ThrowText(Pawn.DrawPos, Pawn.Map, "Adapted".Translate(), Color.white);
            }
            return false;
        }

        public override string CompTipStringExtra
        {
            get
            {
                string tip = "BrainstemAdapter_Effect".Translate(Seconds(Level.maxStunTicks), Seconds(Level.immunityTicks));
                int left = guardedUntil - Find.TickManager.TicksGame;
                if (left > 0 && left <= Level.maxStunTicks + Level.immunityTicks) tip += "\n" + "BrainstemAdapter_Guarding".Translate(Seconds(left));
                return tip;
            }
        }

        private static string Seconds(int ticks) => Mathf.CeilToInt(ticks / 60f).ToString();

        public override void CompExposeData() => Scribe_Values.Look(ref guardedUntil, "guardedUntil");
    }

    /// <summary>Stuns of blows and of abilities all pass here.</summary>
    [HarmonyPatch(typeof(StunHandler), nameof(StunHandler.StunFor))]
    public static class StunForPatch
    {
        public static bool Prefix(StunHandler __instance, ref int ticks)
        {
            if (!(__instance.parent is Pawn pawn) || pawn.health?.hediffSet == null) return true;
            HediffComp_StunGuard best = null;
            foreach (var hediff in pawn.health.hediffSet.hediffs)
                if (hediff.TryGetComp<HediffComp_StunGuard>() is HediffComp_StunGuard guard && (best == null || guard.Level.immunityTicks > best.Level.immunityTicks))
                    best = guard;
            return best == null || best.Allow(ref ticks);
        }
    }

    [StaticConstructorOnStartup]
    public static class Startup
    {
        static Startup() => new Harmony("iskamele.brainstemadapter").PatchAll();
    }
}
