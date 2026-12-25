using System.Numerics;

namespace TrebucketSiege.Core.Events;

/// <summary>The enemies of a battle.</summary>
public enum EnemyKind
{
    /// <summary>An archer on the walls.</summary>
    Archer,

    /// <summary>A knight in the field.</summary>
    Knight,

    /// <summary>A rival trebuchet.</summary>
    Rival,

    /// <summary>The leader on the main tower.</summary>
    Leader,
}

/// <summary>The fight begins.</summary>
public sealed record BattleStarted;

/// <summary>A trebuchet fired.</summary>
/// <param name="Position">Where the stone left from.</param>
/// <param name="FromPlayer">True if it was one of the player's.</param>
public sealed record StoneFired(Vector2 Position, bool FromPlayer);

/// <summary>A stone hit the ground, a wall or a machine.</summary>
/// <param name="Position">Where.</param>
/// <param name="FromPlayer">True if the player fired it.</param>
/// <param name="HitSomething">False if it only hit the ground, away from everybody.</param>
public sealed record StoneLanded(Vector2 Position, bool FromPlayer, bool HitSomething);

/// <summary>A block of the fortress broke.</summary>
/// <param name="Position">Its center.</param>
/// <param name="Material">What it was made of.</param>
public sealed record BlockBroken(Vector2 Position, Material Material);

/// <summary>Part of the fortress lost its support.</summary>
/// <param name="Position">Center of the first loose block.</param>
/// <param name="Count">How many blocks came loose.</param>
public sealed record WallCollapsed(Vector2 Position, int Count);

/// <summary>An archer shot.</summary>
/// <param name="Position">Where the arrow left from.</param>
public sealed record ArrowShot(Vector2 Position);

/// <summary>A rival trebuchet chose a target and started to charge: time to move.</summary>
/// <param name="Target">Where it aims.</param>
public sealed record RivalAiming(Vector2 Target);

/// <summary>A knight left the fortress.</summary>
/// <param name="X">Where.</param>
public sealed record KnightSentOut(float X);

/// <summary>One of the player's trebuchets was hit.</summary>
/// <param name="Index">Which one.</param>
/// <param name="Position">Where.</param>
/// <param name="Damage">Damage to the machine.</param>
/// <param name="Absorbed">Damage taken by the shield.</param>
public sealed record MachineHit(int Index, Vector2 Position, float Damage, float Absorbed);

/// <summary>A knight finished his sabotage.</summary>
/// <param name="Index">Which trebuchet.</param>
/// <param name="Position">Where.</param>
public sealed record MachineSabotaged(int Index, Vector2 Position);

/// <summary>A shield made a knight give up.</summary>
/// <param name="Position">Where.</param>
public sealed record KnightRepelled(Vector2 Position);

/// <summary>One of the player's trebuchets was destroyed.</summary>
/// <param name="Index">Which one.</param>
/// <param name="Position">Where.</param>
public sealed record MachineLost(int Index, Vector2 Position);

/// <summary>An enemy is out of the battle.</summary>
/// <param name="Kind">Which kind.</param>
/// <param name="Position">Where.</param>
public sealed record EnemyDefeated(EnemyKind Kind, Vector2 Position);

/// <summary>The enemy leader lost armor.</summary>
/// <param name="Position">Where.</param>
/// <param name="ArmorLeft">Points he still has.</param>
public sealed record LeaderHit(Vector2 Position, int ArmorLeft);

/// <summary>Most of the main tower fell. Spectacular, but the battle goes on while the leader stands.</summary>
public sealed record KeepFell;

/// <summary>The battle ended.</summary>
/// <param name="Result">How it ended.</param>
public sealed record BattleEnded(BattleResult Result);
