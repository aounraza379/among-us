using System;

namespace AmongUsChristmasTheme.Core.ThemeEngine;

public enum CountdownPhase
{
    Idle = 0,
    Counting = 1,
    Finale = 2
}

public readonly struct CountdownTickResult
{
    public readonly CountdownPhase Phase;
    public readonly int DisplayNumber;
    public readonly bool EnteredFinale;
    public readonly bool TriggerFinaleWave;
    public readonly float FinaleProgress;

    public CountdownTickResult(
        CountdownPhase phase,
        int displayNumber,
        bool enteredFinale,
        bool triggerFinaleWave,
        float finaleProgress)
    {
        Phase = phase;
        DisplayNumber = displayNumber;
        EnteredFinale = enteredFinale;
        TriggerFinaleWave = triggerFinaleWave;
        FinaleProgress = finaleProgress;
    }
}

/// <summary>
/// Pure C# state machine for the live 10-second Midnight Countdown & Grand Finale event,
/// plus sabotage atmosphere pulse math (tested directly in xUnit with zero Unity dependency).
/// </summary>
public sealed class MidnightCountdownState
{
    public const float DefaultCountdownSeconds = 10f;
    public const float DefaultFinaleSeconds = 4.5f;
    public const float FinaleWaveIntervalSeconds = 0.85f;

    private float _remainingSeconds;
    private float _finaleElapsed;
    private float _finaleDuration = DefaultFinaleSeconds;
    private float _nextWaveTime;

    public CountdownPhase Phase { get; private set; } = CountdownPhase.Idle;
    public float RemainingSeconds => _remainingSeconds;
    public int CurrentDisplayNumber => Phase == CountdownPhase.Counting
        ? Math.Max(1, (int)Math.Ceiling(_remainingSeconds))
        : 0;
    public bool IsRunning => Phase != CountdownPhase.Idle;

    public void Start(float countdownSeconds = DefaultCountdownSeconds, float finaleSeconds = DefaultFinaleSeconds)
    {
        if (!float.IsFinite(countdownSeconds) || countdownSeconds <= 0f)
        {
            countdownSeconds = DefaultCountdownSeconds;
        }

        if (!float.IsFinite(finaleSeconds) || finaleSeconds <= 0f)
        {
            finaleSeconds = DefaultFinaleSeconds;
        }

        _remainingSeconds = countdownSeconds;
        _finaleDuration = finaleSeconds;
        _finaleElapsed = 0f;
        _nextWaveTime = 0f;
        Phase = CountdownPhase.Counting;
    }

    public void Cancel()
    {
        Phase = CountdownPhase.Idle;
        _remainingSeconds = 0f;
        _finaleElapsed = 0f;
        _nextWaveTime = 0f;
    }

    public CountdownTickResult Tick(float dt)
    {
        if (!float.IsFinite(dt) || dt < 0f)
        {
            dt = 0f;
        }

        if (Phase == CountdownPhase.Idle)
        {
            return new CountdownTickResult(CountdownPhase.Idle, 0, false, false, 0f);
        }

        if (Phase == CountdownPhase.Counting)
        {
            _remainingSeconds -= dt;
            if (_remainingSeconds <= 0f)
            {
                _remainingSeconds = 0f;
                Phase = CountdownPhase.Finale;
                _finaleElapsed = 0f;
                _nextWaveTime = FinaleWaveIntervalSeconds;
                return new CountdownTickResult(CountdownPhase.Finale, 0, enteredFinale: true, triggerFinaleWave: true, finaleProgress: 0f);
            }

            return new CountdownTickResult(CountdownPhase.Counting, CurrentDisplayNumber, false, false, 0f);
        }

        // Finale phase
        _finaleElapsed += dt;
        bool triggerWave = false;
        if (_finaleElapsed >= _nextWaveTime && _finaleElapsed < _finaleDuration)
        {
            triggerWave = true;
            _nextWaveTime += FinaleWaveIntervalSeconds;
        }

        float progress = _finaleDuration > 0f ? Math.Clamp(_finaleElapsed / _finaleDuration, 0f, 1f) : 1f;
        if (_finaleElapsed >= _finaleDuration)
        {
            Cancel();
            return new CountdownTickResult(CountdownPhase.Idle, 0, false, triggerWave, 1f);
        }

        return new CountdownTickResult(CountdownPhase.Finale, 0, false, triggerWave, progress);
    }

    /// <summary>
    /// Computes the subtle red emergency screen-edge pulse alpha during Reactor or O2 sabotages.
    /// Returns 0 immediately when no emergency sabotage is active.
    /// </summary>
    public static float CalculateEmergencyPulseAlpha(float elapsedSeconds, bool emergencyActive)
    {
        if (!emergencyActive || !float.IsFinite(elapsedSeconds))
        {
            return 0f;
        }

        float wave = 0.5f + 0.5f * (float)Math.Sin(elapsedSeconds * 4.5f);
        return 0.08f + 0.16f * wave; // Subtle 8%..24% edge tint
    }

    /// <summary>
    /// Computes the RGB brightness multiplier for luminous festive props when Lights are sabotaged.
    /// Returns 1.0 when lights are normal; gently pulses 1.14..1.34 when Lights are out.
    /// </summary>
    public static float CalculateLightsBoostMultiplier(float elapsedSeconds, bool lightsSabotaged)
    {
        if (!lightsSabotaged || !float.IsFinite(elapsedSeconds))
        {
            return 1f;
        }

        float wave = 0.5f + 0.5f * (float)Math.Sin(elapsedSeconds * 3.8f);
        return 1.14f + 0.20f * wave;
    }

    /// <summary>
    /// Clamps a desired corridor coordinate strictly inside wall raycast bounds with a safety margin.
    /// </summary>
    public static float ClampToCorridorSpan(float desired, float wallMin, float wallMax, float margin)
    {
        if (!float.IsFinite(wallMin) || !float.IsFinite(wallMax) || wallMin >= wallMax)
        {
            return desired;
        }

        float safeMin = wallMin + margin;
        float safeMax = wallMax - margin;
        if (safeMin > safeMax)
        {
            return (wallMin + wallMax) * 0.5f;
        }

        if (desired < safeMin) return safeMin;
        if (desired > safeMax) return safeMax;
        return desired;
    }
}
