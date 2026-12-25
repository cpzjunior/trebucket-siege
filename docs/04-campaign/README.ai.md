# TS-04 Campaign

Enemy design: archer = distance trade-off; knight = attention (3 blows at 0.9 s, 6 damage each; bare machine sabotaged for 6 s, shield repels after 3 blocked blows, one sabotage per knight); rival = leave the marked spot (aims at the position at charge start, angle 60, random error); king = deadline.

Leader (`Core/Units/Leader.cs`, the target; replaced a flag that jumped between blocks): walks on the keep, never teleports; armor 3 (Palisade 2); stone hit -1 and 2 s down (immune to stones meanwhile); fall costs blocks - 1; dodges in the last 0.45 s (Palisade never). Defeat sends knights home. Names: Guard, Captain, Duke, Prince, False King (`leader.{Fortress}`). Victory = leader + archers + rivals; the keep may stand.

Progression: Palisade (1, 2 machines), RiverFort (2, 2; knights), HillCastle (2, 2; stone, high ground), WindyPass (2, 3; wind, rival), RoyalCitadel (3, 3; everything). Sequential unlock, best time per battle, reset with confirmation.

Balance: `AutoEngineer` with `EngineerProfile` Weak, Medium, Strong; 400 battles per cell; win rate weak/medium/strong: Palisade.1 100/100/100, Palisade.2 100/100/100, RiverFort.1 100/100/100, RiverFort.2 98/100/100, HillCastle.1 88/100/100, HillCastle.2 78/100/100, WindyPass.1 64/92/100, WindyPass.2 72/98/100, RoyalCitadel.1 25/83/98, RoyalCitadel.2 27/57/83. Rates order the battles; they do not predict human results. `BalanceTests` keeps wide limits and requires at least two stones per `AutoEngineer` victory; a perfect low shot can still win Palisade.1 alone (26 of 14,091 combinations tried).

Debug: F9/F10 call `Battle.ForceEnd`; progress is saved as in a real result.
