| 🇺🇸 [en](README.md) | 🇧🇷 [pt-BR](README.pt-BR.md) | 🤖 [ai](README.ai.md) |
|---|---|---|

# 5. Audio

The game ships **no audio files**. Effects and music are synthesized in code when the game starts.

## Effects from oscillators

`ToneGenerator.Generate` slides a wave from one frequency to another, applies an envelope (4 ms of
attack to avoid clicks, then a linear fade-out) and converts it to 16-bit mono PCM.

| Waveform | Sound | Used for |
|---|---|---|
| Triangle | Soft and round | Horns, shield, arrows, menus |
| Noise | Random values, each held for one cycle | Stones, breaking walls, launches |
| Square | Buzzy | The sabotage |

In noise, the "frequency" is how often the random value changes. The lower it is, the heavier the
object sounds. Three cues show it:

| Cue | Noise rate | Length | Feels like |
|---|---|---|---|
| `WoodBreak` | 1500 → 380 Hz | 0.13 s | A dry crack |
| `StoneBreak` | 700 → 120 Hz | 0.20 s | A block |
| `KeepFell` | 180 → 30 Hz | 1.60 s | A whole tower |

The scene plays battle effects with a random pitch of ±12%, so five blocks breaking do not
sound like the same recording five times. That randomness never touches the rules.

## The music

`Audio/Music/` describes the song as data (`Song`, `Note`) and `SongRenderer` turns it into samples:
a lead, broken chords, bass and a soft drum, then a low-pass filter and a safe peak level.

`MenuTheme` is an original 16-bar march at **92 BPM in D Dorian**. Dorian is a minor scale with a
raised sixth (B natural instead of B flat), common in medieval melodies: it sounds ancient rather
than sad. The bass insists on root and fifth, like a drone. The middle section drops the drums.

Limits checked by tests: only notes of the scale in the melody, nothing above G5 (784 Hz), complete
bars and a peak that never distorts.

Music plays on menus and in the pause screen; battles have only effects, because the warnings
must be heard. On a machine without an audio device the game stays silent instead of failing.
