using System;

namespace TrebucketSiege.Core;

/// <summary>
/// The wind as a pure function of time: two sine waves with periods that never line up, so it
/// drifts slowly and is hard to predict, yet the same seed always gives the same weather.
/// </summary>
/// <param name="Strength">Largest acceleration, in units/s².</param>
/// <param name="Phase">Offset that makes each battle different.</param>
public sealed record Wind(float Strength, float Phase)
{
    /// <summary>Horizontal acceleration at a moment. Positive blows to the right.</summary>
    /// <param name="seconds">Battle time.</param>
    public float At(float seconds) =>
        Strength * (0.65f * MathF.Sin(seconds * 0.11f + Phase) + 0.35f * MathF.Sin(seconds * 0.29f + Phase * 2f));
}
