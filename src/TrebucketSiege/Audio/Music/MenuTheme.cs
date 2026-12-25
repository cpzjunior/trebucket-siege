using System.Collections.Generic;

namespace TrebucketSiege.Audio.Music;

/// <summary>
/// The menu music: an original 16-bar loop composed for this game, a calm medieval march.
/// </summary>
/// <remarks>
/// Choices that give it its character and keep it pleasant for hours:
/// <list type="bullet">
/// <item>D Dorian, the mode of many medieval melodies: a minor scale whose B natural sounds
/// ancient instead of sad.</item>
/// <item>A walking tempo (92 BPM) and a bass that insists on root and fifth, like a drone.</item>
/// <item>Nothing above G5 (784 Hz): no piercing highs.</item>
/// <item>A quieter middle section without drums gives the ear a break.</item>
/// </list>
/// </remarks>
public static class MenuTheme
{
    /// <summary>Highest MIDI note any instrument may use (G5).</summary>
    public const int HighestNote = 79;

    /// <summary>Pitch classes of the D Dorian scale (D=2, E=4, F=5, G=7, A=9, B=11, C=0).</summary>
    public static readonly int[] MelodyScale = { 0, 2, 4, 5, 7, 9, 11 };

    private const int BeatsPerBar = 4;

    // Chords as (bass root, arpeggio notes); MIDI numbers.
    private static readonly (int Bass, int[] Arp) Dm = (38, new[] { 57, 62, 65, 69 });
    private static readonly (int Bass, int[] Arp) C = (36, new[] { 55, 60, 64, 67 });
    private static readonly (int Bass, int[] Arp) G = (43, new[] { 55, 59, 62, 67 });
    private static readonly (int Bass, int[] Arp) F = (41, new[] { 57, 60, 65, 69 });
    private static readonly (int Bass, int[] Arp) Am = (45, new[] { 57, 60, 64, 69 });

    /// <summary>Builds the song.</summary>
    public static Song Create()
    {
        var chords = new[]
        {
            Dm, C, Dm, G, // A
            Dm, C, Am, Dm, // A'
            F, C, G, Am, // B: contrast, no kick drum
            Dm, C, G, Dm, // A''
        };

        // Melody per bar: (MIDI note or 0 for a rest, length in beats). Each bar sums to 4 beats.
        var melody = new (int Midi, float Beats)[][]
        {
            new[] { (69, 1f), (74, 1f), (72, 0.5f), (71, 0.5f), (69, 1f) },
            new[] { (67, 1.5f), (69, 0.5f), (64, 2f) },
            new[] { (65, 1f), (69, 1f), (74, 1f), (72, 1f) },
            new[] { (71, 3f), (0, 1f) },

            new[] { (69, 1f), (74, 1f), (76, 0.5f), (74, 0.5f), (72, 1f) },
            new[] { (67, 1f), (72, 1f), (71, 0.5f), (69, 0.5f), (67, 1f) },
            new[] { (69, 1.5f), (67, 0.5f), (64, 1f), (60, 1f) },
            new[] { (62, 3f), (0, 1f) },

            new[] { (0, 1f), (69, 1f), (72, 2f) },
            new[] { (67, 2f), (64, 2f) },
            new[] { (0, 1f), (67, 1f), (71, 1f), (74, 1f) },
            new[] { (72, 2f), (69, 1f), (0, 1f) },

            new[] { (74, 1.5f), (76, 0.5f), (77, 1f), (74, 1f) },
            new[] { (76, 1f), (72, 1f), (67, 2f) },
            new[] { (71, 1f), (69, 0.5f), (67, 0.5f), (65, 1f), (64, 1f) },
            new[] { (62, 3f), (0, 1f) },
        };

        var notes = new List<Note>();
        for (var bar = 0; bar < chords.Length; bar++)
        {
            var start = bar * BeatsPerBar;
            var chord = chords[bar];
            var isContrastSection = bar is >= 8 and < 12;

            AddBass(notes, chord.Bass, start);
            AddArpeggio(notes, chord.Arp, start);
            if (!isContrastSection)
            {
                notes.Add(new Note(Instrument.Kick, 0, start, 0.5f));
                notes.Add(new Note(Instrument.Kick, 0, start + 2, 0.5f));
            }

            var beat = (float)start;
            foreach (var (midi, length) in melody[bar])
            {
                if (midi > 0)
                {
                    notes.Add(new Note(Instrument.Lead, midi, beat, length));
                }

                beat += length;
            }
        }

        return new Song(92f, chords.Length * BeatsPerBar, notes);
    }

    /// <summary>A marching bass: root and fifth, with a small step up before the next bar.</summary>
    private static void AddBass(List<Note> notes, int root, int barStart)
    {
        notes.Add(new Note(Instrument.Bass, root, barStart, 1.4f));
        notes.Add(new Note(Instrument.Bass, root + 7, barStart + 1.5f, 0.45f));
        notes.Add(new Note(Instrument.Bass, root, barStart + 2f, 0.9f));
        notes.Add(new Note(Instrument.Bass, root + 7, barStart + 3f, 0.9f));
    }

    /// <summary>Eight eighth notes climbing the chord and coming back, like a plucked lute.</summary>
    private static void AddArpeggio(List<Note> notes, int[] chord, int barStart)
    {
        var pattern = new[] { 0, 1, 2, 3, 2, 1, 2, 1 };
        for (var i = 0; i < pattern.Length; i++)
        {
            notes.Add(new Note(Instrument.Arpeggio, chord[pattern[i]], barStart + i * 0.5f, 0.45f));
        }
    }
}
