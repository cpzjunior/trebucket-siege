using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using TrebucketSiege.Core.Campaign;
using TrebucketSiege.Core.Controllers;
using TrebucketSiege.Core.Events;
using TrebucketSiege.Core.Units;

namespace TrebucketSiege.Core;

/// <summary>Stages of a battle.</summary>
public enum BattlePhase
{
    /// <summary>A short pause before the fight, to look around.</summary>
    Ready,

    /// <summary>The fight.</summary>
    Fighting,

    /// <summary>The battle has a result.</summary>
    Over,
}

/// <summary>How a battle can end.</summary>
public enum BattleOutcome
{
    /// <summary>The leader and the garrison are out of action.</summary>
    Victory,

    /// <summary>Every trebuchet of the player was destroyed.</summary>
    MachinesLost,

    /// <summary>The king ran out of patience.</summary>
    DeadlineMissed,
}

/// <summary>Numbers of a finished battle.</summary>
/// <param name="Outcome">How it ended.</param>
/// <param name="Seconds">How long the fight took.</param>
/// <param name="MachinesLeft">Trebuchets that survived.</param>
/// <param name="Machines">Trebuchets at the start.</param>
/// <param name="StonesFired">Shots of the player.</param>
/// <param name="BlocksBroken">Blocks that broke, directly or in a collapse.</param>
/// <param name="EnemiesDefeated">Archers, knights, rivals and the leader put out of action.</param>
public sealed record BattleResult(
    BattleOutcome Outcome,
    float Seconds,
    int MachinesLeft,
    int Machines,
    int StonesFired,
    int BlocksBroken,
    int EnemiesDefeated)
{
    /// <summary>True for a victory.</summary>
    public bool IsVictory => Outcome == BattleOutcome.Victory;
}

/// <summary>What controllers may see of a battle: everything, but read-only.</summary>
public interface IBattleView
{
    /// <summary>Rules of the battle.</summary>
    BattleRules Rules { get; }

    /// <summary>The ground.</summary>
    Terrain Terrain { get; }

    /// <summary>The enemy walls.</summary>
    Fortress Fortress { get; }

    /// <summary>The player's trebuchets, including the destroyed ones.</summary>
    IReadOnlyList<Trebuchet> Machines { get; }

    /// <summary>Index of the trebuchet that obeys the player.</summary>
    int SelectedIndex { get; }

    /// <summary>The trebuchet that obeys the player.</summary>
    Trebuchet Selected { get; }

    /// <summary>Enemy trebuchets, including the destroyed ones.</summary>
    IReadOnlyList<Trebuchet> Rivals { get; }

    /// <summary>Archers still fighting.</summary>
    IReadOnlyList<Archer> Archers { get; }

    /// <summary>Knights in the field.</summary>
    IReadOnlyList<Knight> Knights { get; }

    /// <summary>The enemy leader, even after his defeat.</summary>
    Leader Leader { get; }

    /// <summary>Stones in flight.</summary>
    IReadOnlyList<Stone> Stones { get; }

    /// <summary>Points where rival trebuchets are aiming right now.</summary>
    IReadOnlyList<Vector2> RivalTargets { get; }

    /// <summary>Wind right now, as a horizontal acceleration.</summary>
    float WindNow { get; }

    /// <summary>Seconds of fight so far.</summary>
    float Time { get; }
}

/// <summary>
/// One siege, from the first second to the result. It owns every object, advances them in a
/// fixed order and publishes events; it knows nothing about keys, pixels or sounds.
/// </summary>
public sealed class Battle : IBattleView
{
    /// <summary>Length of <see cref="BattlePhase.Ready"/>.</summary>
    public const float ReadySeconds = 1.5f;

    /// <summary>Health of a rival trebuchet.</summary>
    public const float RivalHealth = 120f;

    // At full power a stone moves 20 units per step, more than its radius: with four sub-steps
    // it moves 5, so it can never jump over a block.
    private const int StoneSubSteps = 4;

    private const float StoneDamage = 100f;
    private const float ReferenceSpeed = 850f;
    private const float WallSplashRadius = 62f;
    private const float WallSplashShare = 0.45f;
    private const float UnitSplashRadius = 72f;
    private const float RivalSplashDamage = 70f;
    private const float MachineSplashRadius = 95f;
    private const float PunchThrough = 0.5f;
    private const float StoppedSpeed = 190f;
    private const float WallPush = 0.22f;
    private const float RubbleRadius = 32f;
    private const float RubbleDamageToRivals = 12f;
    private const float FirstMachineX = 800f;
    private const float MachineSpacing = 170f;

    private readonly IEventBus _events;
    private readonly Random _random;
    private readonly Wind _wind;
    private readonly List<Trebuchet> _machines = new();
    private readonly List<Trebuchet> _rivals = new();
    private readonly List<RivalGunner> _gunners = new();
    private readonly List<Archer> _archers;
    private readonly List<Knight> _knights = new();
    private readonly List<Stone> _stones = new();
    private readonly List<Arrow> _arrows = new();

    private float _readyRemaining = ReadySeconds;
    private float _knightTimer;
    private bool _keepFell;
    private int _stonesFired;
    private int _blocksBroken;
    private int _enemiesDefeated;

    /// <summary>Sets up a battle.</summary>
    /// <param name="definition">Fortress, ground and starting positions.</param>
    /// <param name="rules">Rules to use (the definition's, possibly changed by the difficulty).</param>
    /// <param name="seed">Seed of everything random: the same seed and commands replay the same battle.</param>
    /// <param name="events">Where to announce what happens.</param>
    public Battle(BattleDefinition definition, BattleRules rules, int seed, IEventBus events)
    {
        Rules = rules;
        Terrain = definition.Terrain;
        _events = events;
        _random = new Random(seed);
        _wind = new Wind(rules.WindStrength, Next() * MathF.Tau);

        var layout = FortressLayout.Parse(definition.Map, Terrain);
        Fortress = layout.Fortress;
        _archers = layout.ArcherPositions
            .Select(position => new Archer(position, rules.ArcherReloadSeconds * (0.5f + Next())))
            .ToList();
        Leader = new Leader(Fortress, rules.LeaderArmor, rules.LeaderDodgeSeconds);
        foreach (var x in layout.RivalPositions)
        {
            _rivals.Add(new Trebuchet(x, -1, RivalHealth) { Angle = RivalGunner.ShotAngle });
            _gunners.Add(new RivalGunner(_random, rules));
        }

        for (var i = 0; i < rules.Machines; i++)
        {
            _machines.Add(new Trebuchet(FirstMachineX - i * MachineSpacing, 1, rules.MachineHealth));
        }

        KnightsWaiting = rules.Knights;
        _knightTimer = rules.KnightIntervalSeconds * 0.6f;
    }

    /// <inheritdoc />
    public BattleRules Rules { get; }

    /// <inheritdoc />
    public Terrain Terrain { get; }

    /// <inheritdoc />
    public Fortress Fortress { get; }

    /// <inheritdoc />
    public IReadOnlyList<Trebuchet> Machines => _machines;

    /// <inheritdoc />
    public int SelectedIndex { get; private set; }

    /// <inheritdoc />
    public Trebuchet Selected => _machines[SelectedIndex];

    /// <inheritdoc />
    public IReadOnlyList<Trebuchet> Rivals => _rivals;

    /// <inheritdoc />
    public IReadOnlyList<Archer> Archers => _archers;

    /// <inheritdoc />
    public IReadOnlyList<Knight> Knights => _knights;

    /// <inheritdoc />
    public Leader Leader { get; }

    /// <inheritdoc />
    public IReadOnlyList<Stone> Stones => _stones;

    /// <summary>Arrows in flight.</summary>
    public IReadOnlyList<Arrow> Arrows => _arrows;

    /// <inheritdoc />
    public IReadOnlyList<Vector2> RivalTargets => _gunners
        .Where((gunner, i) => gunner.Target is not null && _rivals[i].IsAlive)
        .Select(gunner => gunner.Target!.Value)
        .ToList();

    /// <inheritdoc />
    public float WindNow => _wind.At(Time);

    /// <inheritdoc />
    public float Time { get; private set; }

    /// <summary>Current stage of the battle.</summary>
    public BattlePhase Phase { get; private set; } = BattlePhase.Ready;

    /// <summary>The result, once the battle is over.</summary>
    public BattleResult? Result { get; private set; }

    /// <summary>Seconds left before the king gives up.</summary>
    public float TimeLeft => MathF.Max(0f, Rules.DeadlineSeconds - Time);

    /// <summary>Knights that have not left the fortress yet.</summary>
    public int KnightsWaiting { get; private set; }

    /// <summary>Archers and rival trebuchets still fighting. Knights go home when the leader is defeated.</summary>
    public int GarrisonLeft => _archers.Count + _rivals.Count(rival => rival.IsAlive);

    /// <summary>Advances the battle by one fixed step.</summary>
    /// <param name="seconds">Length of the step (1/60 s in the game).</param>
    /// <param name="command">What the player wants.</param>
    public void Update(float seconds, SiegeCommand command)
    {
        if (Phase == BattlePhase.Ready)
        {
            _readyRemaining -= seconds;
            if (_readyRemaining <= 0f)
            {
                Phase = BattlePhase.Fighting;
                _events.Publish(new BattleStarted());
            }

            return;
        }

        // After the end the world keeps moving (falling walls, flying stones), but nobody acts.
        if (Phase == BattlePhase.Fighting)
        {
            Time += seconds;
            Select(command);
            UpdateMachines(command.Machine, seconds);
            UpdateRivals(seconds);
            UpdateKnights(seconds);
            ShootArrows(seconds);
        }

        UpdateArchersFalling(seconds);
        UpdateLeader(seconds);
        UpdateStones(seconds);
        UpdateArrows(seconds);
        UpdateFallingBlocks(seconds);
        CheckEnd();
    }

    /// <summary>Debug only: ends the battle at once, through the normal events.</summary>
    /// <param name="victory">True to win.</param>
    public void ForceEnd(bool victory) => End(victory ? BattleOutcome.Victory : BattleOutcome.MachinesLost);

    /// <summary>Random number from 0 to 1.</summary>
    private float Next() => (float)_random.NextDouble();

    /// <summary>Changes the selected machine; destroyed ones are skipped.</summary>
    private void Select(SiegeCommand command)
    {
        if (command.Select is { } index && index >= 0 && index < _machines.Count && _machines[index].IsAlive)
        {
            SelectedIndex = index;
        }

        if (command.SelectNext || !Selected.IsAlive)
        {
            for (var i = 1; i <= _machines.Count; i++)
            {
                var candidate = (SelectedIndex + i) % _machines.Count;
                if (_machines[candidate].IsAlive)
                {
                    SelectedIndex = candidate;
                    break;
                }
            }
        }
    }

    /// <summary>The selected machine obeys the player; the others only reload and repair.</summary>
    private void UpdateMachines(MachineCommand command, float seconds)
    {
        for (var i = 0; i < _machines.Count; i++)
        {
            // Without the cancel, switching machines would release the charge as a shot.
            var own = i == SelectedIndex ? command : new MachineCommand(CancelCharge: true);
            if (_machines[i].Update(own, Terrain, seconds) is { } shot)
            {
                _stonesFired++;
                AddStone(shot.Position, shot.Velocity, fromPlayer: true);
            }
        }
    }

    /// <summary>Each rival machine obeys its gunner.</summary>
    private void UpdateRivals(float seconds)
    {
        for (var i = 0; i < _rivals.Count; i++)
        {
            if (!_rivals[i].IsAlive)
            {
                continue;
            }

            var before = _gunners[i].Target;
            var command = _gunners[i].GetCommand(this, _rivals[i], seconds);
            if (before is null && _gunners[i].Target is { } target)
            {
                _events.Publish(new RivalAiming(target));
            }

            if (_rivals[i].Update(command, Terrain, seconds) is { } shot)
            {
                AddStone(shot.Position, shot.Velocity, fromPlayer: false);
            }
        }
    }

    /// <summary>Puts a stone in the air.</summary>
    private void AddStone(Vector2 position, Vector2 velocity, bool fromPlayer)
    {
        _stones.Add(new Stone(position, velocity, fromPlayer));
        _events.Publish(new StoneFired(position, fromPlayer));
    }

    /// <summary>Sends knights out and moves the ones in the field.</summary>
    private void UpdateKnights(float seconds)
    {
        var gate = Fortress.Left - 12f;
        if (KnightsWaiting > 0 && Leader.IsAlive)
        {
            _knightTimer -= seconds;
            if (_knightTimer <= 0f)
            {
                _knightTimer = Rules.KnightIntervalSeconds;
                KnightsWaiting--;
                _knights.Add(new Knight(gate));
                _events.Publish(new KnightSentOut(gate));
            }
        }

        foreach (var knight in _knights)
        {
            if (!Leader.IsAlive)
            {
                knight.State = KnightState.Leaving;
            }

            var target = KnightTarget(knight);
            if (knight.State == KnightState.Leaving || target is null)
            {
                knight.Facing = 1;
                knight.X += Knight.Speed * seconds;
                continue;
            }

            var distance = target.X - knight.X;
            knight.Facing = distance < 0f ? -1 : 1;
            if (MathF.Abs(distance) > Knight.Reach)
            {
                knight.State = KnightState.Charging;
                knight.X += knight.Facing * Knight.Speed * seconds;
                continue;
            }

            knight.State = KnightState.Attacking;
            knight.BlowRemaining -= seconds;
            if (knight.BlowRemaining <= 0f)
            {
                knight.BlowRemaining = Knight.BlowSeconds;
                Strike(knight, target);
            }
        }

        _knights.RemoveAll(knight => !knight.IsAlive || (knight.State == KnightState.Leaving && knight.X >= gate));
    }

    /// <summary>The closest machine worth sabotaging: one that still works, if there is any.</summary>
    private Trebuchet? KnightTarget(Knight knight) => _machines
        .Where(machine => machine.IsAlive)
        .OrderBy(machine => machine.IsSabotaged)
        .ThenBy(machine => MathF.Abs(machine.X - knight.X))
        .FirstOrDefault();

    /// <summary>One blow: a shield tires the knight, a bare machine gets closer to a sabotage.</summary>
    private void Strike(Knight knight, Trebuchet machine)
    {
        var position = new Vector2(machine.X, Terrain.HeightAt(machine.X) + 40f);
        var shielded = machine.ShieldUp;
        HitMachine(machine, position, Knight.BlowDamage);

        if (shielded)
        {
            knight.BlockedBlows++;
            if (knight.BlockedBlows >= Knight.BlowsNeeded)
            {
                knight.State = KnightState.Leaving;
                _events.Publish(new KnightRepelled(position));
            }

            return;
        }

        knight.Blows++;
        if (knight.Blows >= Knight.BlowsNeeded && machine.IsAlive)
        {
            machine.Sabotage(Rules.SabotageSeconds);
            knight.State = KnightState.Leaving;
            _events.Publish(new MachineSabotaged(_machines.IndexOf(machine), position));
        }
    }

    /// <summary>Archers shoot at the closest machine in range, less precisely the farther it is.</summary>
    private void ShootArrows(float seconds)
    {
        foreach (var archer in _archers)
        {
            archer.ReloadRemaining -= seconds;
            if (archer.ReloadRemaining > 0f || archer.FallSpeed < 0f)
            {
                continue;
            }

            var machine = _machines.Where(m => m.IsAlive).OrderBy(m => MathF.Abs(m.X - archer.Position.X)).FirstOrDefault();
            if (machine is null)
            {
                return;
            }

            var distance = MathF.Abs(machine.X - archer.Position.X);
            var error = (Next() * 2f - 1f) * Rules.ArcherError * distance / 1000f;
            var aim = new Vector2(machine.X + error, Terrain.HeightAt(machine.X) + 45f);
            if (Ballistics.SolveDirectShot(archer.Bow, aim, Archer.ArrowSpeed) is not { } velocity)
            {
                // Out of range: look again soon.
                archer.ReloadRemaining = 0.5f;
                continue;
            }

            archer.ReloadRemaining = Rules.ArcherReloadSeconds * (0.8f + 0.4f * Next());
            _arrows.Add(new Arrow(archer.Bow, velocity));
            _events.Publish(new ArrowShot(archer.Bow));
        }
    }

    /// <summary>Drops the archers whose floor is gone; a long fall is deadly.</summary>
    private void UpdateArchersFalling(float seconds)
    {
        foreach (var archer in _archers)
        {
            if (HasFloor(archer.Position))
            {
                continue;
            }

            archer.FallSpeed -= Ballistics.Gravity * seconds;
            archer.Position += new Vector2(0f, archer.FallSpeed * seconds);
            if (!HasFloor(archer.Position))
            {
                continue;
            }

            if (-archer.FallSpeed > Archer.DeadlyFallSpeed)
            {
                Defeat(archer);
            }

            archer.FallSpeed = 0f;
        }

        _archers.RemoveAll(archer => !archer.IsAlive);
    }

    /// <summary>Moves the leader and announces what a fall cost him.</summary>
    private void UpdateLeader(float seconds)
    {
        if (Leader.Update(Fortress, Terrain, _stones, seconds) > 0)
        {
            AnnounceLeaderHit();
        }
    }

    /// <summary>Hits the leader if he is close to a point.</summary>
    private bool HitLeaderNear(Vector2 position, float radius)
    {
        if (Vector2.Distance(Leader.Body, position) > radius || !Leader.TakeHit())
        {
            return false;
        }

        AnnounceLeaderHit();
        return true;
    }

    /// <summary>Announces that the leader lost armor, and his defeat if it was the last point.</summary>
    private void AnnounceLeaderHit()
    {
        _events.Publish(new LeaderHit(Leader.Position, Leader.Armor));
        if (!Leader.IsAlive)
        {
            CountDefeat(EnemyKind.Leader, Leader.Position);
        }
    }

    /// <summary>True if there is a block or the ground right under a pair of feet.</summary>
    private bool HasFloor(Vector2 feet) =>
        feet.Y <= Terrain.HeightAt(feet.X) + 0.5f
        || Fortress.At(Fortress.ColumnAt(feet.X), Fortress.RowAt(feet.Y - 1f)) is not null;

    /// <summary>Moves the stones in small sub-steps and resolves what they hit.</summary>
    private void UpdateStones(float seconds)
    {
        var wind = WindNow;
        var step = seconds / StoneSubSteps;
        foreach (var stone in _stones)
        {
            for (var i = 0; i < StoneSubSteps && !stone.IsSpent; i++)
            {
                var position = stone.Position;
                var velocity = stone.Velocity;
                Ballistics.Step(ref position, ref velocity, wind, step);
                stone.Position = position;
                stone.Velocity = velocity;

                if (stone.FromPlayer)
                {
                    CollidePlayerStone(stone);
                }
                else
                {
                    CollideRivalStone(stone);
                }
            }
        }

        _stones.RemoveAll(stone => stone.IsSpent);
    }

    /// <summary>A stone of the player against units, rival machines, walls and the ground.</summary>
    private void CollidePlayerStone(Stone stone)
    {
        DefeatUnitsNear(stone.Position, Stone.Radius + 14f);
        HitLeaderNear(stone.Position, Leader.HitRadius);

        foreach (var rival in _rivals)
        {
            if (rival.IsAlive && Touches(rival, stone.Position))
            {
                HitRival(rival, stone.Position, StoneDamage * Force(stone));
                Land(stone, hitSomething: true);
                return;
            }
        }

        if (Fortress.FindTouching(stone.Position, Stone.Radius) is { } block)
        {
            var broke = HitWall(block, stone);
            DefeatUnitsNear(stone.Position, UnitSplashRadius * 0.7f);
            HitLeaderNear(stone.Position, Leader.SplashRadius);
            stone.Velocity *= PunchThrough;
            if (!broke || stone.Velocity.Length() < StoppedSpeed)
            {
                Land(stone, hitSomething: true);
            }

            return;
        }

        if (stone.Position.Y - Stone.Radius <= Terrain.HeightAt(stone.Position.X))
        {
            var before = _enemiesDefeated;
            DefeatUnitsNear(stone.Position, UnitSplashRadius);
            var hitRival = SplashRivals(stone.Position);
            var hitLeader = HitLeaderNear(stone.Position, Leader.SplashRadius);
            Land(stone, hitRival || hitLeader || _enemiesDefeated > before);
        }
    }

    /// <summary>
    /// A stone of a rival against the player's machines and the ground. It ignores the walls:
    /// the gunners know their own fortress and always shoot over it.
    /// </summary>
    private void CollideRivalStone(Stone stone)
    {
        var direct = _machines.FirstOrDefault(machine => machine.IsAlive && Touches(machine, stone.Position));
        var onGround = stone.Position.Y - Stone.Radius <= Terrain.HeightAt(stone.Position.X);
        if (direct is null && !onGround)
        {
            return;
        }

        var hit = false;
        foreach (var machine in _machines.Where(machine => machine.IsAlive))
        {
            // Full damage on a direct hit, fading with the distance to the side of the machine.
            var distance = MathF.Max(0f, MathF.Abs(machine.X - stone.Position.X) - Trebuchet.HalfWidth);
            var share = machine == direct ? 1f : 0.7f * (1f - distance / MachineSplashRadius);
            if (share > 0f)
            {
                hit = true;
                HitMachine(machine, stone.Position, Rules.RivalDamage * share);
            }
        }

        Land(stone, hit);
    }

    /// <summary>Damage factor of a stone, from its speed.</summary>
    private static float Force(Stone stone) => Math.Clamp(stone.Velocity.Length() / ReferenceSpeed, 0.35f, 1.35f);

    /// <summary>True if a stone at a position touches the frame of a machine.</summary>
    private bool Touches(Trebuchet machine, Vector2 position)
    {
        var ground = Terrain.HeightAt(machine.X);
        return MathF.Abs(position.X - machine.X) <= Trebuchet.HalfWidth + Stone.Radius
            && position.Y >= ground
            && position.Y <= ground + Trebuchet.Height + Stone.Radius;
    }

    /// <summary>Stops a stone and announces it.</summary>
    private void Land(Stone stone, bool hitSomething)
    {
        stone.IsSpent = true;
        _events.Publish(new StoneLanded(stone.Position, stone.FromPlayer, hitSomething));
    }

    /// <summary>Damages the hit block and its neighbors, then lets the unsupported ones fall.</summary>
    /// <returns>True if the hit block broke.</returns>
    private bool HitWall(Block block, Stone stone)
    {
        var damage = StoneDamage * Force(stone);
        var center = Fortress.CenterOf(block.Column, block.Row);
        var neighbors = Fortress.Blocks
            .Where(other => other != block && Vector2.Distance(Fortress.CenterOf(other.Column, other.Row), center) <= WallSplashRadius)
            .ToList();

        var broke = DamageBlock(block, damage);
        foreach (var neighbor in neighbors)
        {
            DamageBlock(neighbor, damage * WallSplashShare);
        }

        Collapse(stone.Velocity * WallPush);
        return broke;
    }

    /// <summary>Damages a block and announces it if it breaks.</summary>
    private bool DamageBlock(Block block, float damage)
    {
        if (!Fortress.Damage(block, damage))
        {
            return false;
        }

        _blocksBroken++;
        _events.Publish(new BlockBroken(Fortress.CenterOf(block.Column, block.Row), block.Material));
        return true;
    }

    /// <summary>Lets every unsupported block fall.</summary>
    private void Collapse(Vector2 push)
    {
        var loose = Fortress.DetachUnsupported(push);
        if (loose.Count > 0)
        {
            _events.Publish(new WallCollapsed(loose[0].Position, loose.Count));
        }
    }

    /// <summary>Falling blocks shatter where they land and damage what is under them.</summary>
    private void UpdateFallingBlocks(float seconds)
    {
        foreach (var (block, landing) in Fortress.UpdateFalling(Terrain, seconds))
        {
            _blocksBroken++;
            _events.Publish(new BlockBroken(block.Position, block.Source.Material));
            DefeatUnitsNear(block.Position, RubbleRadius);
            foreach (var rival in _rivals.Where(rival => rival.IsAlive && Touches(rival, block.Position)))
            {
                HitRival(rival, block.Position, RubbleDamageToRivals);
            }

            if (landing is not null)
            {
                var force = Math.Clamp(block.Velocity.Length() / 400f, 0.3f, 1.5f);
                DamageBlock(landing, MaterialSpec.Of(block.Source.Material).CrashDamage * force);
                Collapse(Vector2.Zero);
            }
        }
    }

    /// <summary>Moves the arrows and resolves what they hit.</summary>
    private void UpdateArrows(float seconds)
    {
        foreach (var arrow in _arrows)
        {
            var position = arrow.Position;
            var velocity = arrow.Velocity;
            Ballistics.Step(ref position, ref velocity, 0f, seconds);
            arrow.Position = position;
            arrow.Velocity = velocity;

            var machine = _machines.FirstOrDefault(m => m.IsAlive && Touches(m, position));
            if (machine is not null)
            {
                HitMachine(machine, position, Rules.ArrowDamage);
                arrow.IsSpent = true;
            }
            else if (position.Y <= Terrain.HeightAt(position.X))
            {
                arrow.IsSpent = true;
            }
        }

        _arrows.RemoveAll(arrow => arrow.IsSpent);
    }

    /// <summary>Damages one of the player's machines and announces it.</summary>
    private void HitMachine(Trebuchet machine, Vector2 position, float damage)
    {
        if (Phase == BattlePhase.Over)
        {
            return;
        }

        var index = _machines.IndexOf(machine);
        var outcome = machine.TakeHit(damage);
        _events.Publish(new MachineHit(index, position, outcome.Dealt, outcome.Absorbed));
        if (!machine.IsAlive)
        {
            _events.Publish(new MachineLost(index, position));
        }
    }

    /// <summary>Damages a rival machine and announces its destruction.</summary>
    private void HitRival(Trebuchet rival, Vector2 position, float damage)
    {
        rival.TakeHit(damage);
        if (!rival.IsAlive)
        {
            CountDefeat(EnemyKind.Rival, position);
        }
    }

    /// <summary>Damages the rivals close to an impact on the ground.</summary>
    private bool SplashRivals(Vector2 position)
    {
        var hit = false;
        foreach (var rival in _rivals.Where(rival => rival.IsAlive))
        {
            var distance = MathF.Max(0f, MathF.Abs(rival.X - position.X) - Trebuchet.HalfWidth);
            if (distance < UnitSplashRadius)
            {
                hit = true;
                HitRival(rival, position, RivalSplashDamage * (1f - distance / UnitSplashRadius));
            }
        }

        return hit;
    }

    /// <summary>Puts archers and knights near a point out of action.</summary>
    private void DefeatUnitsNear(Vector2 position, float radius)
    {
        foreach (var archer in _archers)
        {
            if (archer.IsAlive && Vector2.Distance(archer.Position + new Vector2(0f, 16f), position) <= radius)
            {
                Defeat(archer);
            }
        }

        foreach (var knight in _knights)
        {
            var body = new Vector2(knight.X, Terrain.HeightAt(knight.X) + 24f);
            if (knight.IsAlive && Vector2.Distance(body, position) <= radius + 8f)
            {
                knight.IsAlive = false;
                CountDefeat(EnemyKind.Knight, body);
            }
        }
    }

    /// <summary>Takes an archer out; the list is cleaned at the end of the step.</summary>
    private void Defeat(Archer archer)
    {
        archer.IsAlive = false;
        CountDefeat(EnemyKind.Archer, archer.Position);
    }

    /// <summary>Counts and announces a defeated enemy.</summary>
    private void CountDefeat(EnemyKind kind, Vector2 position)
    {
        _enemiesDefeated++;
        _events.Publish(new EnemyDefeated(kind, position));
    }

    /// <summary>Announces the fall of the tower and checks the victory and both defeats.</summary>
    private void CheckEnd()
    {
        _archers.RemoveAll(archer => !archer.IsAlive);

        if (!_keepFell && Fortress.KeepHasFallen)
        {
            _keepFell = true;
            _events.Publish(new KeepFell());
        }

        if (!Leader.IsAlive && GarrisonLeft == 0)
        {
            End(BattleOutcome.Victory);
        }
        else if (_machines.All(machine => !machine.IsAlive))
        {
            End(BattleOutcome.MachinesLost);
        }
        else if (TimeLeft <= 0f)
        {
            End(BattleOutcome.DeadlineMissed);
        }
    }

    /// <summary>Ends the battle once; later calls do nothing.</summary>
    private void End(BattleOutcome outcome)
    {
        if (Phase == BattlePhase.Over)
        {
            return;
        }

        Phase = BattlePhase.Over;
        Result = new BattleResult(
            outcome,
            Time,
            _machines.Count(machine => machine.IsAlive),
            _machines.Count,
            _stonesFired,
            _blocksBroken,
            _enemiesDefeated);
        _events.Publish(new BattleEnded(Result));
    }
}
