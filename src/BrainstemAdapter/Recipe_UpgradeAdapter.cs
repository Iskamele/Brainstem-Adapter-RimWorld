using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace BrainstemAdapter
{
    /// <summary>The level of the implant that a surgery starts from.</summary>
    public class UpgradeFrom : DefModExtension
    {
        public int level = 1;
    }

    /// <summary>
    /// The game's surgery that raises the level of an implant suits any level and never fails.
    /// This one has its own level, so that each step can ask for its own skill, and fails like the installation.
    /// </summary>
    public class Recipe_UpgradeAdapter : Recipe_ChangeImplantLevel
    {
        public override IEnumerable<BodyPartRecord> GetPartsToApplyOn(Pawn pawn, RecipeDef recipe)
        {
            int from = recipe.GetModExtension<UpgradeFrom>().level;
            return base.GetPartsToApplyOn(pawn, recipe).Where(part => pawn.health.hediffSet.hediffs
                .Any(h => h is Hediff_Level implant && h.def == recipe.changesHediffLevel && h.Part == part && implant.level == from));
        }

        public override void ApplyOnPawn(Pawn pawn, BodyPartRecord part, Pawn billDoer, List<Thing> ingredients, Bill bill)
        {
            if (billDoer != null && CheckSurgeryFail(billDoer, pawn, ingredients, part, bill)) return;
            base.ApplyOnPawn(pawn, part, billDoer, ingredients, bill);
        }
    }
}
