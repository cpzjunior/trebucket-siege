# TS-02 Siege physics

`Ballistics.Step`: p += v·dt + a·dt²/2; v += a·dt, exact for constant a = (wind, -600). Used by stones, falling blocks, arrows (wind 0) and the aim guide. `SolveSpeed(from, to, angle, wind)`: closed form, null if unreachable. `SolveDirectShot(from, to, speed)`: low arc of the range equation, null if out of range.

Trebuchet: angle 20..80 degrees at 55 degrees/s, shot speed 300..1200 linear in charge over 1.6 s, reload 3 s, move 95/s, shield 60 repaired at 2.5/s while down, minimum 15 to raise. Release height 118.

Stones: radius 14, 4 sub-steps per 1/60 s step (5 units at full power). Damage 100 × clamp(speed/850, 0.35, 1.35); neighbors within 62 units take 45%; breaking the block halves the speed and the stone continues unless slower than 190. Rival stones ignore walls by design.

Fortress: 36-unit cells; wood 75 health, stone 170. Support cost: vertical 0, sideways 1, limit 2, computed by 0-1 BFS from ground cells. `DetachUnsupported(push)` creates falling blocks; `UpdateFalling` reports landings; crash damage wood 20, stone 38, times clamp(speed/400, 0.3, 1.5). Rubble is decorative.

Archers die by proximity to an impact or by landing faster than 240 units/s (one cell is safe, two are not). Wind: strength × (0.65·sin(0.11t+φ) + 0.35·sin(0.29t+2φ)).
