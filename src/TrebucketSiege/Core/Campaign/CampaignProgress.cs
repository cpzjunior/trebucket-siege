using System;
using System.Collections.Generic;
using System.Linq;

namespace TrebucketSiege.Core.Campaign;

/// <summary>
/// What the player has conquered, saved as JSON. A list of best times says everything: its
/// length is the number of battles won, which also tells the next one.
/// </summary>
public sealed class CampaignProgress
{
    /// <summary>Best time of each battle won, in seconds and in campaign order.</summary>
    public List<float> BestSeconds { get; set; } = new();

    /// <summary>Battles won so far.</summary>
    public int BattlesWon => BestSeconds.Count;

    /// <summary>True once every fortress was conquered.</summary>
    public bool IsComplete => BattlesWon >= BattleCatalog.All.Count;

    /// <summary>True if a battle can be played: the ones already won and the next.</summary>
    /// <param name="index">Position in the campaign.</param>
    public bool IsUnlocked(int index) => index >= 0 && index <= BattlesWon && index < BattleCatalog.All.Count;

    /// <summary>Best time of a battle, or null if it was not won yet.</summary>
    /// <param name="index">Position in the campaign.</param>
    public float? BestOf(int index) => index >= 0 && index < BestSeconds.Count ? BestSeconds[index] : null;

    /// <summary>Records a victory.</summary>
    /// <param name="index">Position in the campaign.</param>
    /// <param name="seconds">How long it took.</param>
    /// <returns>True if it is the first victory or a better time.</returns>
    public bool RecordVictory(int index, float seconds)
    {
        if (!IsUnlocked(index))
        {
            return false;
        }

        if (index == BestSeconds.Count)
        {
            BestSeconds.Add(seconds);
            return true;
        }

        if (seconds >= BestSeconds[index])
        {
            return false;
        }

        BestSeconds[index] = seconds;
        return true;
    }

    /// <summary>Forgets everything.</summary>
    public void Reset() => BestSeconds.Clear();

    /// <summary>Fixes values that may have been hand-edited or saved by an older version.</summary>
    public void Sanitize()
    {
        BestSeconds = (BestSeconds ?? new List<float>())
            .Take(BattleCatalog.All.Count)
            .Select(seconds => float.IsFinite(seconds) ? Math.Clamp(seconds, 1f, 3600f) : 3600f)
            .ToList();
    }
}
