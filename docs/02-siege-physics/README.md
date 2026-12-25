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
shake. This game asks two simpler questions, in `Fortress.DetachUnsupported`.

![A wall collapses at Hill Castle](../media/images/collapse.png)

**1. Is there a short path from this block to the ground?**

- Going up from a supported block is free.
- Going sideways costs 1, and only 2 are allowed (`MaxOverhang`).

`ComputeOverhang` answers with a breadth-first search in which free steps go to the front of the
queue (a "0-1 BFS"). Blocks beyond the limit fall:

```
s s s s s s s    →    . s s s s s .   the ends are 3 steps from the column: they fall
. . . s . . .         . . . s . . .
```

**2. Is what stands on this row balanced, and is the row strong enough?**

A path is not enough: with only the first rule, a tower three blocks wide stood on one leg. So
`DetachUnbalanced` cuts the fortress above each row. Each connected part over the cut rests on its
**feet**, the blocks right below it:

- if the center of mass is not above the feet, the part tips over to that side;
- if there are more than 9 blocks per foot (`MaxLoad`), the feet give way.

**Worked example.** The tower of the first battle is 3 blocks wide and 5 high, so 12 blocks rest on its
base. The center of mass is 1.5 blocks from the left edge.

| Base left | Feet cover | Blocks per foot | Result |
|---|---|---|---|
| `. S S` | 1 to 3 | 6 | 1.5 is inside: it stands |
| `. . S` | 2 to 3 | 12 | 1.5 is outside: it tips to the left |
| `. S .` | 1 to 2 | 12 | Balanced, but too heavy: it comes down |

One fall can leave something else unsupported, so both rules repeat until nothing changes. The main
tower and the walls are separate buildings: they touch, but never hold each other. Otherwise a
small side wall could keep a tower in the air.

Loose blocks become `FallingBlock`s. They fly with part of the push of the stone and, when a part tips
over, the higher ones go faster, like a falling tree. Each block breaks where it lands, hurting the
block below. That can start another fall: a chain reaction from a few small rules.

The price of the simplification: loose blocks never pile up as solid obstacles. The rubble on the
ground is only decoration.

## What a hit does

1. Damage is `100 × speed / 850`, limited to between 0.35 and 1.35 times. Fast stones hit harder.
2. The hit block takes all of it, and its neighbors within 62 units take 45%.
3. If the block breaks, the stone goes on with half of its speed. Otherwise it stops.
4. Whatever lost its support or its balance falls.

Wood has 75 of health and breaks with one good hit; stone has 170 and needs two or three.

The leader on the main tower falls too when his floor breaks. One block of height is safe, and each
block after it costs a point of armor, so a tall tower that comes down defeats him by itself. The game
announces the fall of the tower when 35% of it or less is standing.

## Wind

The wind is the sum of two sine waves with unrelated periods, about 57 s and 22 s. It drifts
slowly and looks random, but it is a pure function of the battle time. It bends stones but not
arrows, so archers stay easy to read.
