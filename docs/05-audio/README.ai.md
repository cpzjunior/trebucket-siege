# TS-05 Audio

No audio files. `ToneGenerator.Generate(start Hz, end Hz, seconds, waveform, amplitude)` → 16-bit mono PCM, 4 ms attack, linear decay, fixed noise seed. Triangle: horns, shield, arrows, menus. Sample-and-hold noise: launches, impacts, breaks, collapses (lower rate = heavier). Square: sabotage. `AudioService` maps `SoundCue` to effects; `BattleScene.Play` varies pitch by ±12%.

Music: `Song`/`Note` data rendered by `SongRenderer`. `MenuTheme`: original, 16 bars, 92 BPM, D Dorian, root-fifth bass, no drums in bars 9 to 12. Tests: melody in scale, nothing above MIDI 79, 64 beats, peak limit. Plays on menus and pause only. Without an audio device the services stay silent.
