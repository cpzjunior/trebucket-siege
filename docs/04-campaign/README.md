| 🇺🇸 [en](README.md) | 🇧🇷 [pt-BR](README.pt-BR.md) | 🤖 [ai](README.ai.md) |
|---|---|---|

# 4. Campaign

## Every enemy asks a question

An enemy is interesting when it forces a decision. Each one has its own question and answer:

| Enemy | Question | Answer |
|---|---|---|
| Archer | Is this distance worth the arrows? | Step back, or break the wall under him |
| Knight | Do you see him coming? | Raise the shield, or hit him on the way |
| Rival trebuchet | Will you stay to finish this shot? | Leave the red mark |
| The leader | Hit him, or his tower? | A direct hit costs him 1 point; a tall fall costs more |
| The king | How long will you think? | A deadline, which also ends stalled battles |

<table>
<tr>
<td align="center"><img src="../media/images/knight-and-shield.png" alt="The knight against a raised shield"><br><sub>The knight against a raised shield</sub></td>
<td align="center"><img src="../media/images/rival-warning.png" alt="The red mark of a rival"><br><sub>The red mark of a rival</sub></td>
</tr>
</table>

Details that keep them fair:

- A knight gives **three blows**, 0.9 s apart, before the sabotage. A shield that goes up after the
  second one still needs to resist three. He goes home after one sabotage.
- A rival aims at where you **are** when it starts to charge. The mark, the sound and the charge
  are the warning.
- Archers miss more the farther they are, and fall with their wall. One block of height is safe;
  two are not.

## The leader

The target used to be the tower itself, marked by a flag on its highest block. When that block broke,
the flag jumped to another one, and a playtest found it frustrating: the eyes lost the target at the
very moment of a good hit. A person can move for a reason, so the flag became a leader who **walks**
and never jumps.

| | |
|---|---|
| Armor | 3 points; the guard of The Palisade has 2 |
| Stone | A direct or very close hit costs 1 point and knocks him down for 2 s |
| Fall | The first block is free; each block after it costs 1 point |
| Dodge | He runs in the last 0.45 s before the impact; the guard never does |

While he is down, stones do not hurt him, so one stone never counts twice. He may survive the fall of
the tower, and then he must be hit among the ruins. When he surrenders, the knights go home.

There are two ways to win, on purpose: a few precise shots at a small, moving target, or a patient
attack on the base of the tower. [This video](../media/videos/video-20261224-234533.mp4) shows the first
way: precise shots make the duke surrender with his tower still standing. The code is in `Core/Units/Leader.cs`.

## One new idea per fortress

| Fortress | New | Machines | Leader |
|---|---|---|---|
| The Palisade | Aiming; then switching machines | 1, 2 | The Guard |
| River Fort | Knights and the shield; a leader who dodges | 2, 2 | The Captain |
| Hill Castle | Stone and high ground | 2, 2 | The Duke |
| Windy Pass | Wind and a rival trebuchet | 2, 3 | The Prince |
| Royal Citadel | Everything, behind a thicker wall | 3, 3 | The False King |

The first battle has one machine, one archer, a longer aim guide and five minutes. There is
nothing to learn in it except aiming. Winning a battle opens the next one, and the best time of
each is saved. **Reset campaign** erases everything after a second confirmation.

## Balance by simulation

`AutoEngineer` plays the player's side with three profiles that differ in aim, learning speed,
reaction, shield and dodging. Each profile played 400 battles per stage:

| Battle | Weak | Medium | Strong | Average time (medium) |
|---|---|---|---|---|
| Palisade I | 100% | 100% | 100% | 19 s |
| Palisade II | 100% | 100% | 100% | 19 s |
| River Fort I | 100% | 100% | 100% | 29 s |
| River Fort II | 98% | 100% | 100% | 31 s |
| Hill Castle I | 88% | 100% | 100% | 51 s |
| Hill Castle II | 78% | 100% | 100% | 58 s |
| Windy Pass I | 64% | 92% | 100% | 51 s |
| Windy Pass II | 72% | 98% | 100% | 58 s |
| Royal Citadel I | 25% | 83% | 98% | 63 s |
| Royal Citadel II | 27% | 57% | 83% | 67 s |

How to read it: the first fortress must be really easy for everybody and the last one hard even
for the strong profile. People are slower than these profiles, which solve the ballistics by
formula and only add an error, so the deadlines are much longer than the average times. The table
compares battles with each other; it does not predict how often a person wins.

What the simulation changed during development:

- With the first numbers, rival trebuchets beat even the strong profile in about half of the late battles or more. It now
  waits longer between shots and hits less hard.
- Towers fell too quickly for knights to matter, so blocks became stronger.
- Starting closer to the walls made the last battle almost impossible for the medium profile (17%), so its
  rival became slower.
- A playtest showed towers standing on one leg. Walls now need balance, which made every battle a
  little shorter and the last one easier (39% to 48% for the medium profile).
- The leader made late battles easier, so the rivals of the Royal Citadel now shoot more often.

`BalanceTests` repeats a smaller version of this at every `dotnet test`. It also checks that the
engineer never wins a battle with a single stone: collapses are fun, but one lucky shot should not
decide a siege. The only exception is Palisade I, where a perfect low shot at the base wins at once: 26 of
14,091 combinations of angle, power and position tried with the enemies idle.

## Debug mode

In Debug builds, **F9** wins and **F10** loses the current battle through the same events as a real
result, so progress is saved too. Release builds do not contain these keys.
