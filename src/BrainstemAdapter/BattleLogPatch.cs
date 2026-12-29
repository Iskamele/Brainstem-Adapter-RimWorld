using System.Linq;
using HarmonyLib;
using Verse;

namespace BrainstemAdapter
{
    /// <summary>
    /// The game writes "the blast stuns him" before it knows whether the stun lands. When the adapter refuses it,
    /// the line just written gets words of its own, through a damage type that exists only for them.
    /// </summary>
    public static class BattleLogOfRefusal
    {
        private static readonly AccessTools.FieldRef<BattleLogEntry_ExplosionImpact, DamageDef> damage =
            AccessTools.FieldRefAccess<BattleLogEntry_ExplosionImpact, DamageDef>("damageDef");
        private static readonly AccessTools.FieldRef<BattleLogEntry_ExplosionImpact, Pawn> recipient =
            AccessTools.FieldRefAccess<BattleLogEntry_ExplosionImpact, Pawn>("recipientPawn");

        public static void Mark(Pawn pawn)
        {
            if (pawn.records?.BattleActive?.Entries.FirstOrDefault() is BattleLogEntry_ExplosionImpact entry
                && recipient(entry) == pawn && entry.Age == 0 && damage(entry)?.causeStun == true)
                damage(entry) = DefDatabase<DamageDef>.GetNamed("BrainstemAdapter_Withstood");
        }
    }
}
