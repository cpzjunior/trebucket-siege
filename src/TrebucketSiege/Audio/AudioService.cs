using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework.Audio;
using TrebucketSiege.Settings;

namespace TrebucketSiege.Audio;

/// <summary>Every sound effect of the game.</summary>
public enum SoundCue
{
    /// <summary>The horn that starts a battle.</summary>
    Horn,

    /// <summary>A trebuchet releases a stone.</summary>
    Launch,

    /// <summary>A stone lands.</summary>
    Impact,

    /// <summary>A wooden block breaks.</summary>
    WoodBreak,

    /// <summary>A stone block breaks.</summary>
    StoneBreak,

    /// <summary>Part of a wall comes loose.</summary>
    Collapse,

    /// <summary>An archer shoots.</summary>
    Arrow,

    /// <summary>One of the player's machines is hit.</summary>
    MachineHit,

    /// <summary>The shield takes the hit.</summary>
    ShieldHit,

    /// <summary>The shield goes up or down.</summary>
    ShieldMove,

    /// <summary>A rival trebuchet is aiming at the player.</summary>
    Warning,

    /// <summary>A knight rides out.</summary>
    KnightHorn,

    /// <summary>A trebuchet is sabotaged.</summary>
    Sabotage,

    /// <summary>A knight gives up on a shield.</summary>
    Repelled,

    /// <summary>An enemy is out of action.</summary>
    EnemyDefeated,

    /// <summary>The main tower falls.</summary>
    KeepFell,

    /// <summary>Another machine is selected.</summary>
    SelectMachine,

    /// <summary>The battle is won.</summary>
    Victory,

    /// <summary>The battle is lost.</summary>
    Defeat,

    /// <summary>Menu selection moved or value changed.</summary>
    MenuMove,

    /// <summary>Menu item activated.</summary>
    MenuConfirm,

    /// <summary>Going back, or a disabled item.</summary>
    MenuBack,
}

/// <summary>
/// Plays the synthesized sound effects. Master volume goes to MonoGame's global
/// <c>SoundEffect.MasterVolume</c> (shared with the music); the effects volume is applied per sound.
/// </summary>
public sealed class AudioService : IDisposable
{
    private readonly Dictionary<SoundCue, SoundEffect> _effects = new();
    private float _sfxVolume = 1f;

    /// <summary>Synthesizes every effect. On machines without audio, the service stays silent.</summary>
    public AudioService()
    {
        try
        {
            Add(SoundCue.Horn, ToneGenerator.Generate(196f, 294f, 0.7f, Waveform.Triangle, 0.4f));

            // A heavy "whoosh": noise that slows down as the arm loses speed.
            Add(SoundCue.Launch, ToneGenerator.Generate(2600f, 350f, 0.3f, Waveform.Noise, 0.26f));

            // The lower the noise rate, the heavier the object sounds.
            Add(SoundCue.Impact, ToneGenerator.Generate(420f, 70f, 0.32f, Waveform.Noise, 0.5f));
            Add(SoundCue.WoodBreak, ToneGenerator.Generate(1500f, 380f, 0.13f, Waveform.Noise, 0.3f));
            Add(SoundCue.StoneBreak, ToneGenerator.Generate(700f, 120f, 0.2f, Waveform.Noise, 0.36f));
            Add(SoundCue.Collapse, ToneGenerator.Generate(260f, 45f, 0.9f, Waveform.Noise, 0.45f));
            Add(SoundCue.Arrow, ToneGenerator.Generate(1500f, 900f, 0.09f, Waveform.Triangle, 0.12f));
            Add(SoundCue.MachineHit, ToneGenerator.Generate(900f, 160f, 0.16f, Waveform.Noise, 0.36f));
            Add(SoundCue.ShieldHit, ToneGenerator.Generate(240f, 180f, 0.1f, Waveform.Triangle, 0.5f));
            Add(SoundCue.ShieldMove, ToneGenerator.Generate(180f, 300f, 0.12f, Waveform.Triangle, 0.4f));
            Add(SoundCue.Warning, ToneGenerator.Generate(620f, 460f, 0.35f, Waveform.Triangle, 0.36f));
            Add(SoundCue.KnightHorn, ToneGenerator.Generate(330f, 392f, 0.4f, Waveform.Triangle, 0.32f));
            Add(SoundCue.Sabotage, ToneGenerator.Generate(300f, 70f, 0.5f, Waveform.Square, 0.16f));
            Add(SoundCue.Repelled, ToneGenerator.Generate(440f, 660f, 0.2f, Waveform.Triangle, 0.36f));
            Add(SoundCue.EnemyDefeated, ToneGenerator.Generate(660f, 880f, 0.1f, Waveform.Triangle, 0.3f));
            Add(SoundCue.KeepFell, ToneGenerator.Generate(180f, 30f, 1.6f, Waveform.Noise, 0.55f));
            Add(SoundCue.SelectMachine, ToneGenerator.Generate(392f, 523f, 0.07f, Waveform.Triangle, 0.32f));
            Add(SoundCue.Victory, ToneGenerator.Generate(392f, 784f, 0.8f, Waveform.Triangle, 0.45f));
            Add(SoundCue.Defeat, ToneGenerator.Generate(294f, 110f, 0.9f, Waveform.Triangle, 0.42f));
            Add(SoundCue.MenuMove, ToneGenerator.Generate(520f, 520f, 0.03f, Waveform.Triangle, 0.35f));
            Add(SoundCue.MenuConfirm, ToneGenerator.Generate(660f, 990f, 0.09f, Waveform.Triangle, 0.35f));
            Add(SoundCue.MenuBack, ToneGenerator.Generate(440f, 300f, 0.08f, Waveform.Triangle, 0.35f));
        }
        catch (Exception)
        {
            // No audio device (e.g. OpenAL missing): run silently instead of crashing.
            Dispose();
        }
    }

    /// <summary>Applies the volumes chosen in the options.</summary>
    /// <param name="settings">Current settings.</param>
    public void ApplySettings(GameSettings settings)
    {
        if (_effects.Count == 0)
        {
            return;
        }

        SoundEffect.MasterVolume = settings.MasterVolume / (float)GameSettings.MaxVolume;
        _sfxVolume = settings.SfxVolume / (float)GameSettings.MaxVolume;
    }

    /// <summary>Plays an effect.</summary>
    /// <param name="cue">Which effect.</param>
    /// <param name="pitch">-1 (one octave down) to 1 (one octave up).</param>
    /// <param name="pan">-1 (left speaker) to 1 (right speaker).</param>
    /// <param name="volume">Extra volume factor (0 to 1), e.g. quieter sounds for the enemy.</param>
    public void Play(SoundCue cue, float pitch = 0f, float pan = 0f, float volume = 1f)
    {
        if (_sfxVolume <= 0f || !_effects.TryGetValue(cue, out var effect))
        {
            return;
        }

        effect.Play(_sfxVolume * Math.Clamp(volume, 0f, 1f), Math.Clamp(pitch, -1f, 1f), Math.Clamp(pan, -1f, 1f));
    }

    /// <summary>Releases the sound buffers.</summary>
    public void Dispose()
    {
        foreach (var effect in _effects.Values)
        {
            effect.Dispose();
        }

        _effects.Clear();
    }

    /// <summary>Wraps PCM bytes into a MonoGame sound.</summary>
    private void Add(SoundCue cue, byte[] pcm) =>
        _effects[cue] = new SoundEffect(pcm, ToneGenerator.SampleRate, AudioChannels.Mono);
}
