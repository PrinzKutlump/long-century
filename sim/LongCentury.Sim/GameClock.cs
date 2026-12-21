#nullable enable
using System;

namespace LongCentury.Sim;

/// <summary>UI clock state kept outside State so the state hash and saves never change (CLK2a).</summary>
public sealed class GameClock
{
    public static readonly double[] SecondsPerMonth = { 0, 4.0, 2.0, 1.0 };

    public int Speed { get; private set; } = 1;
    public bool Paused { get; private set; } = true;

    public void SetSpeed(int speed)
    {
        if (speed < 1 || speed > 3)
            throw new ArgumentOutOfRangeException(nameof(speed), "Speed must be 1, 2 or 3.");
        Speed = speed;
    }

    public void Pause() => Paused = true;

    public void Resume() => Paused = false;

    public void TogglePause() => Paused = !Paused;

    /// <summary>Whole months due after elapsedSeconds, at most one per call.</summary>
    public int MonthsDue(double elapsedSeconds)
    {
        if (Paused || elapsedSeconds < SecondsPerMonth[Speed]) return 0;
        return Math.Min(1, (int)(elapsedSeconds / SecondsPerMonth[Speed]));
    }
}
