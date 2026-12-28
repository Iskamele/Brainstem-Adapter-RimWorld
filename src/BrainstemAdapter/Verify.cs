#if ADAPTER_VERIFY
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using Verse;

namespace BrainstemAdapter
{
    /// <summary>Development check, compiled only with -p:DefineConstants=ADAPTER_VERIFY: a test map, then real stuns.</summary>
    [HarmonyPatch(typeof(MainMenuDrawer), nameof(MainMenuDrawer.Init))]
    public static class VerifyStart
    {
        private static bool started;

        public static void Postfix()
        {
            if (started) return;
            started = true;
            LongEventHandler.ExecuteWhenFinished(() => { Root_Play.SetupForQuickTestPlay(); PageUtility.InitGameStart(); });
        }
    }

    public class VerifyGame : GameComponent
    {
        private bool done;
        private int bad;

        public VerifyGame(Game game) { }

        private void Check(string what, object got, object want)
        {
            bool ok = Equals(got, want);
            if (!ok) bad++;
            Log.Message($"[Adapter] {(ok ? "ok " : "BAD")} {what}: {got}{(ok ? "" : ", want " + want)}");
        }

        public override void GameComponentUpdate()
        {
            if (done || Find.CurrentMap == null || Find.CurrentMap.mapPawns.FreeColonistsSpawned.Count < 2) return;
            done = true;
            try { Run(); }
            catch (System.Exception e) { bad++; Log.Message("[Adapter] BAD exception: " + e); }
            Log.Message($"[Adapter] DONE bad={bad}");
        }

        private static void Skip(int ticks) => Find.TickManager.DebugSetTicksGame(Find.TickManager.TicksGame + ticks);

        private void Run()
        {
            var pawns = Find.CurrentMap.mapPawns.FreeColonistsSpawned.ToList();
            Pawn pawn = pawns[0], plain = pawns[1];
            var item = DefDatabase<ThingDef>.GetNamed("BrainstemAdapter");
            var hediff = DefDatabase<HediffDef>.GetNamed("BrainstemAdapter");
            var recipe = DefDatabase<RecipeDef>.GetNamed("Make_BrainstemAdapter");
            Log.Message($"[Adapter] text: {item.label} / {item.description.Replace("\n", "⏎")}");
            Log.Message($"[Adapter] text: {recipe.label} / {recipe.ResearchPrerequisiteLabel()} / {string.Join(", ", recipe.ingredients.Select(i => i.Summary))}");

            plain.stances.stunner.StunFor(600, null);
            plain.stances.stunner.StunFor(900, null);
            Check("no implant: stuns go on", plain.stances.stunner.StunTicksLeft, 900);
            plain.stances.stunner.StopStun();

            var cycles = new[] { (180, 300), (120, 600), (60, 900) };
            for (int level = 1; level <= 3; level++)
            {
                var thing = (ThingWithComps)ThingMaker.MakeThing(item);
                var effects = thing.AllComps.OfType<CompUseEffect>().OrderByDescending(c => c.OrderPriority).ToList();
                Check($"level {level}: may be installed", effects.All(c => c.CanBeUsedBy(pawn).Accepted), true);
                foreach (var effect in effects) effect.DoEffect(pawn);
                Check($"level {level}: item is used up", thing.Destroyed, true);
                var got = (Hediff_Level)pawn.health.hediffSet.GetFirstHediffOfDef(hediff);
                Check($"level {level}: level", got?.level, level);

                var (max, immunity) = cycles[level - 1];
                var stunner = pawn.stances.stunner;
                Skip(5000);
                stunner.StunFor(600, null);
                Check($"level {level}: cut", stunner.StunTicksLeft, max);
                stunner.StunFor(900, null);
                Check($"level {level}: not prolonged", stunner.StunTicksLeft, max);
                Log.Message($"[Adapter] text: {got.Label} / {got.TryGetComp<HediffComp_StunGuard>().CompTipStringExtra.Replace("\n", "⏎")}");
                stunner.StopStun();
                Skip(max + immunity - 1);
                stunner.StunFor(600, null);
                Check($"level {level}: immune to the last tick", stunner.StunTicksLeft, 0);
                Skip(1);
                pawn.TakeDamage(new DamageInfo(DamageDefOf.Stun, 20));
                Check($"level {level}: a blow lands after it, cut", stunner.StunTicksLeft, max);
                pawn.TakeDamage(new DamageInfo(DamageDefOf.Stun, 20));
                stunner.StopStun();
                pawn.TakeDamage(new DamageInfo(DamageDefOf.Stun, 20));
                Check($"level {level}: next blow does not stun", stunner.StunTicksLeft, 0);
                if (level == 3) Check("time of immunity is saved", Scribe.saver.DebugOutputFor(got).Contains("guardedUntil"), true);
            }
            var fourth = ((ThingWithComps)ThingMaker.MakeThing(item)).AllComps.OfType<CompUseEffect>();
            Check("a fourth is refused", fourth.All(c => c.CanBeUsedBy(pawn).Accepted), false);

            Check("no brain shock before EMP", pawn.health.hediffSet.HasHediff(HediffDef.Named("BrainShock")), false);
            pawn.TakeDamage(new DamageInfo(DamageDefOf.EMP, 50));
            Check("brain shock from EMP", pawn.health.hediffSet.HasHediff(HediffDef.Named("BrainShock")), true);
            plain.TakeDamage(new DamageInfo(DamageDefOf.EMP, 50));
            Check("no implant: no shock from EMP", plain.health.hediffSet.HasHediff(HediffDef.Named("BrainShock")), false);

            var mech = PawnGenerator.GeneratePawn(PawnKindDef.Named("Mech_Scyther"), Faction.OfMechanoids);
            GenSpawn.Spawn(mech, pawn.Position, pawn.Map);
            mech.Kill(null);
            var parts = new List<Thing> { mech.Corpse };
            foreach (var (name, count) in new[] { ("Plasteel", 20), ("ComponentSpacer", 2) })
            {
                var part = ThingMaker.MakeThing(ThingDef.Named(name));
                part.stackCount = count;
                parts.Add(part);
            }
            Check("recipe: takes a dead mechanoid and parts", parts.All(p => recipe.fixedIngredientFilter.Allows(p) && recipe.ingredients.Any(i => i.filter.Allows(p))), true);
            Check("recipe: not a human corpse", recipe.fixedIngredientFilter.Allows(plain.RaceProps.corpseDef), false);
            Check("recipe: at the fabrication bench", ThingDef.Named("FabricationBench").AllRecipes.Contains(recipe), true);
            var bench = (Building_WorkTable)GenSpawn.Spawn(ThingMaker.MakeThing(ThingDef.Named("FabricationBench")), pawn.Position, pawn.Map);
            var made = GenRecipe.MakeRecipeProducts(recipe, plain, parts, mech.Corpse, bench).ToList();
            Check("recipe: makes one adapter", string.Join(",", made.Select(t => t.def.defName + " x" + t.stackCount)), "BrainstemAdapter x1");
            Check("sold by traders", item.tradeability.TraderCanSell(), false);

            // a colony that uses all of the mod, for src/LoadTest
            GenPlace.TryPlaceThing(ThingMaker.MakeThing(item), pawn.Position, pawn.Map, ThingPlaceMode.Near);
            bench.billStack.AddBill(recipe.MakeNewBill());
            Find.ResearchManager.FinishProject(recipe.researchPrerequisite);
            GameDataSaveLoader.SaveGame("BrainstemAdapterTest");
        }
    }

    internal static class VerifyText
    {
        public static string ResearchPrerequisiteLabel(this RecipeDef recipe) => recipe.researchPrerequisite?.LabelCap ?? "none";
    }
}
#endif
