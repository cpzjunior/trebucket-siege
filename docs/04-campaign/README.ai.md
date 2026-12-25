# TS-04 Campaign

Enemy design: archer = distance trade-off; knight = attention (3 blows at 0.9 s, 6 damage each; bare machine sabotaged for 6 s, shield repels after 3 blocked blows, one sabotage per knight); rival = leave the marked spot (aims at the position at charge start, angle 60, random error); king = deadline.

Progression: Palisade (1, 2 machines), RiverFort (2, 2; knights), HillCastle (2, 2; stone, high ground), WindyPass (2, 3; wind, rival), RoyalCitadel (3, 3; everything). Sequential unlock, best time per battle, reset with confirmation.

Balance: `AutoEngineer` with `EngineerProfile` Weak, Medium, Strong; 400 battles per cell; win rate weak/medium/strong: Palisade.1 100/100/100, Palisade.2 100/100/100, RiverFort.1 100/100/100, RiverFort.2 96/100/100, HillCastle.1 80/100/100, HillCastle.2 65/100/100, WindyPass.1 56/94/99, WindyPass.2 53/97/100, RoyalCitadel.1 16/79/100, RoyalCitadel.2 16/39/77. Rates order the battles; they do not predict human results. `BalanceTests` keeps wide limits and requires at least three stones per victory.

Debug: F9/F10 call `Battle.ForceEnd`; progress is saved as in a real result.
