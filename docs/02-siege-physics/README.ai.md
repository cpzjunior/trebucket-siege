# TS-02 Siege physics

`Ballistics.Step`: p += v·dt + a·dt²/2; v += a·dt, exact for constant a = (wind, -600). Used by stones, falling blocks, arrows (wind 0) and the aim guide. `SolveSpeed(from, to, angle, wind)`: closed form, null if unreachable. `SolveDirectShot(from, to, speed)`: low arc of the range equation, null if out of range.

Trebuchet: angle 20..80 degrees at 55 degrees/s, shot speed 300..1200 linear in charge over 1.6 s, reload 3 s, move 95/s, shield 60 repaired at 2.5/s while down, minimum 15 to raise. Release height 118. `CancelCharge` (command, shield, sabotage, pause) keeps the stone and requires releasing the button before a new charge.

Stones: radius 14, 4 sub-steps per 1/60 s step (5 units at full power). Damage 100 × clamp(speed/850, 0.35, 1.35); neighbors within 62 units take 45%; breaking the block halves the speed and the stone continues unless slower than 190. Rival stones ignore walls by design.

Fortress: 36-unit cells; wood 75 health, stone 170. `DetachUnsupported(push)` repeats two rules until stable. Hanging: support cost vertical 0, sideways 1, limit 2, by 0-1 BFS from ground cells. Unbalanced: for each row, each connected part above it needs its center of mass strictly over its feet (blocks directly below) and at most 9 blocks per foot (`MaxLoad`); otherwise the whole part falls, tipping towards the unsupported side with speed growing with height. Keep and walls never connect. All blocks weigh the same. `UpdateFalling` reports landings; crash damage wood 20, stone 38, times clamp(speed/400, 0.3, 1.5). Rubble is decorative.

Leader: falls with his floor; damage = blocks fallen - 1; direct stone hit radius 30, impact radius 52; 2 s down and immune to stones after losing armor. Archers die by proximity to an impact or by landing faster than 240 units/s (one cell is safe, two are not). Wind: strength × (0.65·sin(0.11t+φ) + 0.35·sin(0.29t+2φ)).
