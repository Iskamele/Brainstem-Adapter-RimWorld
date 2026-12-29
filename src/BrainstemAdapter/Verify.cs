#if ADAPTER_VERIFY
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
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
            if (done || Find.CurrentMap == null || Find.CurrentMap.mapPawns.FreeColonistsSpawned.Count < 3) return;
            done = true;
            try { Run(); }
            catch (System.Exception e) { bad++; Log.Message("[Adapter] BAD exception: " + e); }
            Log.Message($"[Adapter] DONE bad={bad}");
        }

        private static void Skip(int ticks) => Find.TickManager.DebugSetTicksGame(Find.TickManager.TicksGame + ticks);

        private static readonly RecipeDef[] surgeries = new[] { "InstallBrainstemAdapter", "UpgradeBrainstemAdapter2", "UpgradeBrainstemAdapter3" }.Select(n => DefDatabase<RecipeDef>.GetNamed(n)).ToArray();

        /// <summary>Which of the surgeries the health tab would list for this pawn.</summary>
        private static string Offered(Pawn pawn) => string.Join(",", pawn.def.AllRecipes
            .Where(r => surgeries.Contains(r) && r.Worker.AvailableOnNow(pawn) && r.Worker.GetPartsToApplyOn(pawn, r).Any()).Select(r => r.defName));

        private static void Operate(RecipeDef surgery, Pawn pawn, Pawn doctor) => surgery.Worker.ApplyOnPawn(pawn,
            surgery.Worker.GetPartsToApplyOn(pawn, surgery).First(), doctor,
            new List<Thing> { ThingMaker.MakeThing(DefDatabase<ThingDef>.GetNamed("BrainstemAdapter")) }, new Bill_Medical(surgery, null));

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
                var surgery = surgeries[level - 1];
                Check($"level {level}: surgeries offered", Offered(pawn), surgery.defName);
                Operate(surgery, pawn, null);
                var got = (Hediff_Level)pawn.health.hediffSet.GetFirstHediffOfDef(hediff);
                Check($"level {level}: level", got?.level, level);
                Check($"level {level}: label", got.Label.EndsWith(")") && got.Label.Contains(level.ToString()) && !got.Label.Contains("BrainstemAdapter_"), true);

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
            Check("after the third none is offered", Offered(pawn), "");

            var doctor = pawns.FirstOrDefault(p => !p.skills.GetSkill(SkillDefOf.Medicine).TotallyDisabled) ?? pawn;
            var patient = pawns[2];
            Operate(surgeries[0], patient, null);
            surgeries[1].surgerySuccessChanceFactor = 0;
            Operate(surgeries[1], patient, doctor);
            surgeries[1].surgerySuccessChanceFactor = 1;
            var left = (Hediff_Level)patient.health.hediffSet.GetFirstHediffOfDef(hediff); // a bad failure destroys the brain, and the implant with it
            Check("a failed upgrade raises nothing", left == null || left.level == 1, true);
            Log.Message($"[Adapter] text: after the failure dead={patient.Dead} level={left?.level}");
            Check("Medicine of the surgeon", string.Join(",", surgeries.Select(r => r.skillRequirements.Single().minLevel)), "8,12,16");
            foreach (var r in surgeries) Log.Message($"[Adapter] text: {r.LabelCap} / {r.description}");

            pawn.stances.stunner.StopStun();
            Skip(60000); // the battles so far are over
            pawn.stances.stunner.StunFor(600, null);
            pawn.stances.stunner.StopStun();
            plain.stances.stunner.StunFor(600, null); // a newer battle elsewhere: the bearer's is no longer the first in the log
            plain.stances.stunner.StopStun();
            Check("two battles at once", pawn.records.BattleActive != null && pawn.records.BattleActive != Find.BattleLog.Battles[0], true);
            string Blast(Pawn target)
            {
                var before = Find.BattleLog.Battles.SelectMany(b => b.Entries).ToHashSet();
                GenExplosion.DoExplosion(target.Position, target.Map, 0.9f, DamageDefOf.Stun, null, 20);
                for (int n = 0; n < 30; n++) Find.TickManager.DoSingleTick();
                return string.Join(" | ", Find.BattleLog.Battles.SelectMany(b => b.Entries).Where(e => !before.Contains(e) && e.Concerns(target)).Select(e => e.ToGameStringFromPOV(null)));
            }
            foreach (var target in new[] { pawn, plain })
            {
                var log = Blast(target);
                Log.Message($"[Adapter] text: blast on {(target == pawn ? "the bearer" : "a plain colonist")}: {log}");
                Check("log tells that the stun was withstood", RefusalWords().Any(log.StripTags().Contains), target == pawn);
            }

            Languages(pawn, item, recipe, Blast); // before EMP knocks the bearer out

            Check("no brain shock before EMP", pawn.health.hediffSet.HasHediff(HediffDef.Named("BrainShock")), false);
            pawn.TakeDamage(new DamageInfo(DamageDefOf.EMP, 50));
            Check("brain shock from EMP", pawn.health.hediffSet.HasHediff(HediffDef.Named("BrainShock")), true);
            Log.Message($"[Adapter] text: blast on the shocked bearer, downed={pawn.Downed}: {Blast(pawn)} stun={pawn.stances.stunner.StunTicksLeft}");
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

        /// <summary>Every other language of the mod in turn, without a restart: its names, the tip and the line of the battle log.</summary>
        private void Languages(Pawn pawn, ThingDef item, RecipeDef recipe, System.Func<Pawn, string> blast)
        {
            var own = LanguageDatabase.activeLanguage;
            var ours = new DirectoryInfo(Path.Combine(LoadedModManager.RunningMods.First(m => m.PackageId == "iskamele.brainstemadapter").RootDir, "Languages"))
                .GetDirectories().Select(d => d.Name).Where(n => n != "English" && n != own.LegacyFolderName).ToList();
            var labels = new HashSet<string>();
            foreach (var name in ours)
            {
                var language = LanguageDatabase.AllLoadedLanguages.FirstOrDefault(l => l.LegacyFolderName == name || l.folderName == name);
                if (language == null) { Check($"{name}: known to the game", false, true); continue; }
                Apply(language);
                Check($"{name}: no loading errors", string.Join("; ", language.loadErrors.Concat(language.defInjections.SelectMany(p => p.loadErrors)).Where(e => e.Contains("Brainstem"))), "");
                Check($"{name}: names translated", item.label != "brainstem adapter" && recipe.label != "make brainstem adapter", true);
                labels.Add(name + recipe.label);
                Skip(5000);
                pawn.stances.stunner.StunFor(600, null);
                var adapter = (Hediff_Level)pawn.health.hediffSet.GetFirstHediffOfDef(HediffDef.Named("BrainstemAdapter"));
                string tip = adapter.GetComp<HediffComp_StunGuard>().CompTipStringExtra;
                Check($"{name}: texts of the implant", !tip.Contains("BrainstemAdapter_") && !tip.Contains("{") && !tip.Contains("last up to") && !adapter.Label.Contains("BrainstemAdapter_"), true);
                pawn.stances.stunner.StopStun();
                string log = blast(pawn).StripTags();
                Check($"{name}: log line", RefusalWords().Any(log.Contains) && !log.Contains("[") && !log.Contains("ERR"), true);
                Log.Message($"[Adapter] text: {adapter.Label} / {tip.Replace("\n", "⏎")} / {log}");
            }
            Check("languages differ", labels.Count, ours.Count);
            LanguageDatabase.activeLanguage = own;
        }

        /// <summary>What the log says of a refused stun: the longest piece of each sentence without the pawn's name.</summary>
        private static List<string> RefusalWords() => DefDatabase<RulePackDef>.GetNamed("BrainstemAdapter_Withstood").RulesPlusIncludes.OfType<Verse.Grammar.Rule_String>()
            .Select(r => Regex.Split(r.Generate(), @"\[[^\]]*\]|\(은\)는").OrderByDescending(x => x.Length).First().Trim()).ToList();

        private static void Apply(LoadedLanguage language)
        {
            LanguageDatabase.activeLanguage = language;
            language.InjectIntoData_BeforeImpliedDefs();
            language.InjectIntoData_AfterImpliedDefs();
            foreach (var pack in DefDatabase<RulePackDef>.AllDefs) // drop the sentences already read from the old texts
            {
                Traverse.Create(pack).Field("cachedRules").SetValue(null);
                if (Traverse.Create(pack).Field("rulePack").GetValue() is { } rules) Traverse.Create(rules).Field("rulesResolved").SetValue(null);
            }
        }
    }

    internal static class VerifyText
    {
        public static string ResearchPrerequisiteLabel(this RecipeDef recipe) => recipe.researchPrerequisite?.LabelCap ?? "none";
    }
}
#endif
