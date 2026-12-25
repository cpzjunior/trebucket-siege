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
| The king | How long will you think? | A deadline, which also ends stalled battles |

Details that keep them fair:

- A knight gives **three blows**, 0.9 s apart, before the sabotage. A shield that goes up after the
  second one still needs to resist three. He goes home after one sabotage.
- A rival aims at where you **are** when it starts to charge. The mark, the sound and the charge
  are the warning.
- Archers miss more the farther they are, and fall with their wall. One block of height is safe;
  two are not.

## One new idea per fortress

| Fortress | New | Machines |
|---|---|---|
| The Palisade | Aiming; then switching machines | 1, 2 |
| River Fort | Knights and the shield | 2, 2 |
| Hill Castle | Stone and high ground | 2, 2 |
| Windy Pass | Wind and a rival trebuchet | 2, 3 |
| Royal Citadel | Everything, behind a thicker wall | 3, 3 |

The first battle has one machine, one archer, a longer aim guide and five minutes. There is
nothing to learn in it except aiming. Winning a battle opens the next one, and the best time of
each is saved. **Reset campaign** erases everything after a second confirmation.

## Balance by simulation

`AutoEngineer` plays the player's side with three profiles that differ in aim, learning speed,
reaction, shield and dodging. Each profile played 400 battles per stage:

| Battle | Weak | Medium | Strong | Average time (medium) |
|---|---|---|---|---|
| Palisade I | 100% | 100% | 100% | 27 s |
| Palisade II | 100% | 100% | 100% | 26 s |
| River Fort I | 100% | 100% | 100% | 32 s |
| River Fort II | 96% | 100% | 100% | 42 s |
| Hill Castle I | 80% | 100% | 100% | 60 s |
| Hill Castle II | 65% | 100% | 100% | 75 s |
| Windy Pass I | 56% | 94% | 99% | 53 s |
| Windy Pass II | 53% | 97% | 100% | 68 s |
| Royal Citadel I | 16% | 79% | 100% | 76 s |
| Royal Citadel II | 16% | 39% | 77% | 86 s |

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

`BalanceTests` repeats a smaller version of this at every `dotnet test`. It also checks that no
battle is ever won with fewer than three stones: collapses are fun, but one lucky shot must not
decide a siege.

## Debug mode

In Debug builds, **F9** wins and **F10** loses the current battle through the same events as a real
result, so progress is saved too. Release builds do not contain these keys.
