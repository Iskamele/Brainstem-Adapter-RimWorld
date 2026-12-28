using BrainstemAdapter;
using Xunit;

public class StunGuardTests
{
    const int Max = 120, Immunity = 720;

    [Fact]
    public void A_long_stun_is_cut_short()
    {
        int ticks = 600, until = 0;
        Assert.True(StunGuard.Allow(1000, ref ticks, Max, Immunity, ref until));
        Assert.Equal(Max, ticks);
        Assert.Equal(1000 + Max + Immunity, until);
    }

    [Fact]
    public void A_short_stun_stays_as_it_is_and_opens_immunity_from_its_own_end()
    {
        int ticks = 30, until = 0;
        Assert.True(StunGuard.Allow(1000, ref ticks, Max, Immunity, ref until));
        Assert.Equal(30, ticks);
        Assert.Equal(1000 + 30 + Immunity, until);
    }

    [Theory]
    [InlineData(1001)] // still stunned: a second blow does not start it again
    [InlineData(1200)] // awake and immune
    [InlineData(1839)] // the last tick of immunity
    public void No_stun_lands_until_the_immunity_ends(int now)
    {
        int ticks = 600, until = 0;
        StunGuard.Allow(1000, ref ticks, Max, Immunity, ref until);
        int second = 600, before = until;
        Assert.False(StunGuard.Allow(now, ref second, Max, Immunity, ref until));
        Assert.Equal(before, until); // blows during immunity do not prolong it
    }

    [Fact]
    public void After_the_immunity_a_stun_lands_again()
    {
        int ticks = 600, until = 0;
        StunGuard.Allow(1000, ref ticks, Max, Immunity, ref until);
        int second = 600;
        Assert.True(StunGuard.Allow(1840, ref second, Max, Immunity, ref until));
        Assert.Equal(Max, second);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void An_empty_stun_does_not_spend_the_guard(int empty)
    {
        int ticks = empty, until = 0;
        Assert.True(StunGuard.Allow(1000, ref ticks, Max, Immunity, ref until));
        Assert.Equal(0, until);
    }

    [Fact]
    public void A_time_from_another_game_does_not_make_immune_for_years()
    {
        int ticks = 600, until = 29_000_000; // a pawn carried over from an older colony
        Assert.True(StunGuard.Allow(1000, ref ticks, Max, Immunity, ref until));
        Assert.Equal(1000 + Max + Immunity, until);
    }
}
