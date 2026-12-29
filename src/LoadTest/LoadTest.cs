using System.Linq;
using HarmonyLib;
using RimWorld;
using Verse;

namespace LoadTest
{
    /// <summary>Development only, never published: loads the colony saved by Verify.cs and tells what is left of the mod in it.</summary>
    [StaticConstructorOnStartup]
    public static class Startup
    {
        static Startup() => new Harmony("iskamele.loadtest").PatchAll();
    }

    [HarmonyPatch(typeof(MainMenuDrawer), nameof(MainMenuDrawer.Init))]
    public static class LoadAtMenu
    {
        private static bool started;

        public static void Postfix()
        {
            if (started) return;
            started = true;
            LongEventHandler.ExecuteWhenFinished(() => GameDataSaveLoader.LoadGame("BrainstemAdapterTest"));
        }
    }

    public class LoadTestGame : GameComponent
    {
        private int frames;

        public LoadTestGame(Game game) { }

        public override void GameComponentUpdate()
        {
            if (Find.CurrentMap == null || ++frames != 60) return;
            var map = Find.CurrentMap;
            var pawns = map.mapPawns.FreeColonistsSpawned;
            var implants = pawns.SelectMany(p => p.health.hediffSet.hediffs).OfType<Hediff_Level>().Where(h => h.def.defName == "BrainstemAdapter").Select(h => h.Label);
            var items = map.listerThings.AllThings.Count(t => t.def.defName == "BrainstemAdapter");
            var bills = map.listerBuildings.allBuildingsColonist.Concat(map.listerThings.AllThings.OfType<Building>()).Distinct().OfType<Building_WorkTable>().Sum(b => b.billStack.Count);
            for (int n = 0; n < 300; n++) Find.TickManager.DoSingleTick();
            Log.Message($"[Adapter] LOADED colonists={pawns.Count} broken={pawns.Count(p => p.health.hediffSet.hediffs.Any(h => h?.def == null))} implants=[{string.Join("; ", implants)}] items={items} bills={bills}, 300 ticks passed");
            foreach (var entry in Find.BattleLog.Battles.SelectMany(b => b.Entries).OfType<BattleLogEntry_ExplosionImpact>())
                Log.Message($"[Adapter] LOG {entry.ToGameStringFromPOV(null)}");
            Log.Message("[Adapter] DONE");
        }
    }
}
