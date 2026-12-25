using System;

namespace TrebucketSiege.Audio;

/// <summary>Basic wave shapes used by the synthesizer.</summary>
public enum Waveform
{
    /// <summary>Bright, buzzy, the classic arcade sound.</summary>
    Square,

    /// <summary>Soft and round, closer to a flute.</summary>
    Triangle,

    /// <summary>
    /// Random values held for one cycle each ("sample and hold" noise): the frequency sets how
    /// often the value changes, so low frequencies rumble and high ones hiss. Impacts and collapses.
    /// </summary>
    Noise,
}

/// <summary>
/// Synthesizes short retro "bleeps" and "crashes" as 16-bit mono PCM, so the game needs no
/// audio files.
/// Pure C#: MonoGame only wraps the resulting buffer in a <c>SoundEffect</c>.
/// </summary>
public static class ToneGenerator
{
    /// <summary>Samples per second of the generated effects.</summary>
    public const int SampleRate = 44100;

    /// <summary>Generates a tone that slides from one frequency to another and fades out.</summary>
    /// <param name="startFrequency">Pitch at the start, in Hz.</param>
    /// <param name="endFrequency">Pitch at the end, in Hz (equal to the start for a steady tone).</param>
    /// <param name="durationSeconds">Length of the sound.</param>
    /// <param name="waveform">Shape of the wave.</param>
    /// <param name="amplitude">Loudness from 0 to 1.</param>
    /// <returns>16-bit little-endian mono PCM bytes.</returns>
    public static byte[] Generate(
        float startFrequency,
        float endFrequency,
        float durationSeconds,
        Waveform waveform = Waveform.Square,
        float amplitude = 0.25f)
    {
        var sampleCount = Math.Max(1, (int)(SampleRate * durationSeconds));
        var samples = new float[sampleCount];
        var phase = 0.0;
        var attackSamples = Math.Max(1, (int)(SampleRate * 0.004f));

        // Fixed seed: the same effect always sounds the same.
        var noise = new Random(12345);
        var held = 0f;

        for (var i = 0; i < sampleCount; i++)
        {
            var progress = (float)i / sampleCount;
            var frequency = startFrequency + (endFrequency - startFrequency) * progress;
            phase += frequency / SampleRate;
            var wrapped = phase >= 1.0;
            phase -= Math.Floor(phase);

            if (waveform == Waveform.Noise && (wrapped || i == 0))
            {
                held = (float)(noise.NextDouble() * 2.0 - 1.0);
            }

            // Quick attack avoids clicks; linear decay gives the classic arcade "blip".
            var envelope = Math.Min(1f, (float)i / attackSamples) * (1f - progress);
            var value = waveform == Waveform.Noise ? held : Oscillator(waveform, phase);
            samples[i] = value * envelope * amplitude;
        }

        return ToPcm16(samples);
    }

    /// <summary>Value of a periodic waveform at a phase between 0 and 1, in the range -1 to 1.</summary>
    /// <param name="waveform">Shape of the wave (noise is not periodic and reads as a square here).</param>
    /// <param name="phase">Position inside one cycle, from 0 to 1.</param>
    public static float Oscillator(Waveform waveform, double phase) => waveform switch
    {
        Waveform.Triangle => (float)(1.0 - 4.0 * Math.Abs(phase - 0.5)),
        _ => phase < 0.5 ? 1f : -1f,
    };

    /// <summary>Converts samples in the range -1..1 into 16-bit little-endian PCM bytes.</summary>
    /// <param name="samples">Audio samples.</param>
    public static byte[] ToPcm16(float[] samples)
    {
        var buffer = new byte[samples.Length * 2];
        for (var i = 0; i < samples.Length; i++)
        {
            var sample = (short)Math.Clamp(samples[i] * short.MaxValue, short.MinValue, short.MaxValue);
            buffer[i * 2] = (byte)(sample & 0xFF);
            buffer[i * 2 + 1] = (byte)((sample >> 8) & 0xFF);
        }

        return buffer;
    }
}
