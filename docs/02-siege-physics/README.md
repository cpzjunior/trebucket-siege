| 🇺🇸 [en](README.md) | 🇧🇷 [pt-BR](README.pt-BR.md) | 🤖 [ai](README.ai.md) |
|---|---|---|

# 2. Siege physics

## The game loop

The game runs at a fixed 60 steps per second. A slow frame is capped at 1/30 s, so a hiccup slows
the battle down for an instant instead of making stones jump.

## Exact flight

A stone has constant acceleration: gravity (600 units/s²) down and wind sideways. For that case the
formula below is not an approximation, it is the solution, so the step size does not matter:

```csharp
position += velocity * seconds + acceleration * (0.5f * seconds * seconds);
velocity += acceleration * seconds;
```

The aim guide steps 0.07 s at a time and the stone 0.004 s, and they draw the same curve.

**Worked example.** Full power (1200 units/s) at 45° without wind:

- time in the air: `2 · 1200 · sin 45° / 600 ≈ 2.83 s`;
- range: `1200² · sin 90° / 600 = 2400 units`, almost the whole field.

## Solving a shot

The AI chooses an angle and needs the speed. Both axes share the same time `t`:

```
dx = v·cos·t + w·t²/2
dy = v·sin·t − g·t²/2
```

Isolate `v·t` in the first, replace it in the second, and only `t²` is left:

```
t² = (dx·tan − dy) / ((g + w·tan) / 2)
```

`Ballistics.SolveSpeed` is that formula, with no search and no loop. If `t²` is negative, the target
is above the line of fire. Archers have the opposite problem (fixed speed, free angle), solved by
`SolveDirectShot` with the classic range equation.

## Sub-steps

At 1200 units/s a stone moves 20 units per step, but its radius is 14: it could skip the corner of
a block. `Battle` splits each step in four, so it moves 5 units at a time and never skips
anything. A test fires at a wall one block thick at full power to prove it.

## Walls that know when to fall

A rigid-body engine would simulate the contact between every pair of blocks, and tall stacks would
shake. This game asks a simpler question: **is there a path from this block to the ground?**

- Going up from a supported block is free.
- Going sideways costs 1, and only 2 are allowed (`MaxOverhang`).

`Fortress.ComputeOverhang` answers with a breadth-first search in which free steps go to the front
of the queue (a "0-1 BFS"). Blocks beyond the limit become `FallingBlock`s:

```
. a . .        . a . .
s s s s   →    s s s .   the 4th block is 3 steps from the ground: it falls
s . . .        s . . .
```

A falling block flies with part of the push of the stone and breaks where it lands, hurting the
block below. That can start another fall: a chain reaction from two small rules.

The price of the simplification: loose blocks never pile up as solid obstacles. The rubble on the
ground is only decoration.

## What a hit does

1. Damage is `100 × speed / 850`, limited to between 0.35 and 1.35 times. Fast stones hit harder.
2. The hit block takes all of it, and its neighbors within 62 units take 45%.
3. If the block breaks, the stone goes on with half of its speed. Otherwise it stops.
4. Unsupported blocks fall.

Wood has 75 of health and breaks with one good hit; stone has 170 and needs two or three.

The main tower falls when 35% of it or less is standing. Waiting for the very last block would make
the end of every battle a boring hunt.

## Wind

The wind is the sum of two sine waves with unrelated periods, about 57 s and 22 s. It drifts
slowly and looks random, but it is a pure function of the battle time. It bends stones but not
arrows, so archers stay easy to read.
