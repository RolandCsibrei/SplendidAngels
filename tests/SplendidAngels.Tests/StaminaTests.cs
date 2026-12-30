using SplendidAngels.Rules;
using Xunit;

namespace SplendidAngels.Tests;

public class StaminaTests
{
    [Fact]
    public void Starts_full() => Assert.Equal(1f, new Stamina(130f).Fraction);

    [Fact]
    public void Spending_more_than_is_left_costs_nothing()
    {
        var stamina = new Stamina(50f);
        Assert.True(stamina.TrySpend(40f));
        Assert.False(stamina.TrySpend(20f));
        Assert.Equal(10f, stamina.Current);
    }

    [Fact]
    public void Lulu_can_dash_six_times_and_Dominique_five()
    {
        Assert.Equal(6, DashesFrom(130f));
        Assert.Equal(5, DashesFrom(100f));
    }

    [Fact]
    public void Draining_stops_at_zero_and_reports_empty()
    {
        var stamina = new Stamina(10f);
        Assert.True(stamina.Drain(10f, 0.5f));
        Assert.False(stamina.Drain(10f, 5f));
        Assert.Equal(0f, stamina.Current);
    }

    [Fact]
    public void Recovering_stops_at_the_maximum()
    {
        var stamina = new Stamina(100f);
        stamina.TrySpend(20f);
        stamina.Recover(25f, 10f);
        Assert.Equal(100f, stamina.Current);
    }

    [Fact]
    public void Jump_speed_reaches_the_requested_height()
    {
        var speed = JumpMath.SpeedForHeight(160f, 1800f);
        Assert.Equal(160f, speed * speed / (2f * 1800f), 2);
    }

    private static int DashesFrom(float max)
    {
        var stamina = new Stamina(max);
        var count = 0;
        while (stamina.TrySpend(20f))
            count++;
        return count;
    }
}
