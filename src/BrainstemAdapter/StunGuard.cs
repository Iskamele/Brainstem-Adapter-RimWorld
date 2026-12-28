namespace BrainstemAdapter
{
    /// <summary>When a stun may land and for how long. Knows nothing of the game, so it can be tested alone.</summary>
    public static class StunGuard
    {
        /// <summary>False if the stun must be dropped; otherwise shortens it and opens the time of immunity.</summary>
        public static bool Allow(int now, ref int ticks, int maxStun, int immunity, ref int guardedUntil)
        {
            if (ticks <= 0) return true;
            // further away than one whole cycle can only be a time saved in another game
            if (guardedUntil > now && guardedUntil - now <= maxStun + immunity) return false;
            if (ticks > maxStun) ticks = maxStun;
            guardedUntil = now + ticks + immunity;
            return true;
        }
    }
}
