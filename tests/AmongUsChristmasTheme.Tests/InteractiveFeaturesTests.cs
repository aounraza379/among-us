using AmongUsChristmasTheme.Core.ThemeEngine;
using Xunit;

namespace AmongUsChristmasTheme.Tests;

public sealed class InteractiveFeaturesTests
{
    [Fact]
    public void MidnightCountdown_CountsDownFromTen_TriggersMultiWaveFinale_AndReturnsToIdle()
    {
        var state = new MidnightCountdownState();
        Assert.Equal(CountdownPhase.Idle, state.Phase);
        Assert.False(state.IsRunning);

        state.Start(10f, 4.5f);
        Assert.Equal(CountdownPhase.Counting, state.Phase);
        Assert.Equal(10, state.CurrentDisplayNumber);

        // Advance 1.1s -> should display 9
        CountdownTickResult tick1 = state.Tick(1.1f);
        Assert.Equal(CountdownPhase.Counting, tick1.Phase);
        Assert.Equal(9, tick1.DisplayNumber);
        Assert.False(tick1.EnteredFinale);
        Assert.False(tick1.TriggerFinaleWave);

        // Advance to just before 0 (remaining = 0.2s -> displays 1)
        CountdownTickResult tickNearEnd = state.Tick(8.7f);
        Assert.Equal(CountdownPhase.Counting, tickNearEnd.Phase);
        Assert.Equal(1, tickNearEnd.DisplayNumber);

        // Cross zero -> enters Finale with initial wave
        CountdownTickResult enterFinale = state.Tick(0.25f);
        Assert.Equal(CountdownPhase.Finale, enterFinale.Phase);
        Assert.True(enterFinale.EnteredFinale);
        Assert.True(enterFinale.TriggerFinaleWave);

        // Step through 4.5s finale and count additional waves
        int waveCount = 1; // initial wave
        for (int i = 0; i < 60; i++)
        {
            CountdownTickResult t = state.Tick(0.1f);
            if (t.TriggerFinaleWave)
            {
                waveCount++;
            }
        }

        Assert.True(waveCount >= 4, $"Expected at least 4 finale waves, got {waveCount}.");
        Assert.Equal(CountdownPhase.Idle, state.Phase);
        Assert.False(state.IsRunning);
    }

    [Fact]
    public void MidnightCountdown_CancelStopsImmediately_AndHandlesInvalidInputs()
    {
        var state = new MidnightCountdownState();
        state.Start(-5f, float.NaN); // falls back to defaults
        Assert.Equal(CountdownPhase.Counting, state.Phase);
        Assert.Equal(10, state.CurrentDisplayNumber);

        CountdownTickResult nanTick = state.Tick(float.NaN);
        Assert.Equal(CountdownPhase.Counting, nanTick.Phase);
        Assert.Equal(10, nanTick.DisplayNumber);

        state.Cancel();
        Assert.Equal(CountdownPhase.Idle, state.Phase);
        Assert.False(state.IsRunning);
        Assert.Equal(0, state.CurrentDisplayNumber);
    }

    [Fact]
    public void SabotageAtmosphereMath_ReturnsNeutralWhenInactive_AndBoundedPulseWhenActive()
    {
        Assert.Equal(0f, MidnightCountdownState.CalculateEmergencyPulseAlpha(1.23f, emergencyActive: false));
        Assert.Equal(0f, MidnightCountdownState.CalculateEmergencyPulseAlpha(float.NaN, emergencyActive: true));

        for (int i = 0; i < 40; i++)
        {
            float alpha = MidnightCountdownState.CalculateEmergencyPulseAlpha(i * 0.15f, emergencyActive: true);
            Assert.InRange(alpha, 0.079f, 0.241f);
        }

        Assert.Equal(1f, MidnightCountdownState.CalculateLightsBoostMultiplier(2.5f, lightsSabotaged: false));
        Assert.Equal(1f, MidnightCountdownState.CalculateLightsBoostMultiplier(float.PositiveInfinity, lightsSabotaged: true));

        for (int i = 0; i < 40; i++)
        {
            float boost = MidnightCountdownState.CalculateLightsBoostMultiplier(i * 0.15f, lightsSabotaged: true);
            Assert.InRange(boost, 1.139f, 1.341f);
        }
    }

    [Theory]
    [InlineData(5.0f, 0.0f, 3.0f, 0.42f, 2.58f)]   // Clamps upper drift inside top wall
    [InlineData(-2.0f, 0.0f, 3.0f, 0.42f, 0.42f)]  // Clamps lower drift inside bottom wall
    [InlineData(1.5f, 0.0f, 3.0f, 0.42f, 1.5f)]    // Keeps centered point untouched
    [InlineData(2.0f, 1.0f, 1.5f, 0.42f, 1.25f)]   // Narrow corridor snaps to exact midpoint
    [InlineData(4.2f, float.NegativeInfinity, float.PositiveInfinity, 0.42f, 4.2f)] // Unbounded passes through
    public void CorridorClamp_KeepsHallwayLightsStrictlyInsideWallBounds(
        float desired,
        float wallMin,
        float wallMax,
        float margin,
        float expected)
    {
        float actual = MidnightCountdownState.ClampToCorridorSpan(desired, wallMin, wallMax, margin);
        Assert.Equal(expected, actual, precision: 3);
    }
}
