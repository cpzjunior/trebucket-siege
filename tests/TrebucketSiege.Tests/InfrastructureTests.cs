using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TrebucketSiege.Audio;
using TrebucketSiege.Core;
using TrebucketSiege.Core.Campaign;
using TrebucketSiege.Core.Events;
using TrebucketSiege.Scenes;
using TrebucketSiege.Localization;
using TrebucketSiege.Settings;
using Xunit;

namespace TrebucketSiege.Tests;

public class EventBusTests
{
    private sealed record Ping(int Value);

    [Fact]
    public void Subscribers_receive_events_until_disposed()
    {
        var bus = new EventBus();
        var received = new List<int>();
        var subscription = bus.Subscribe<Ping>(ping => received.Add(ping.Value));

        bus.Publish(new Ping(1));
        subscription.Dispose();
        bus.Publish(new Ping(2));

        Assert.Equal(new[] { 1 }, received);
    }

    [Fact]
    public void Publishing_without_subscribers_is_a_no_op()
    {
        new EventBus().Publish(new Ping(1));
    }
}

public class LocalizationTests
{
    private static string LangFile(string code) => Path.Combine(AppContext.BaseDirectory, "Lang", $"{code}.json");

    private static IReadOnlyDictionary<string, string> Table(string code)
    {
        using var stream = File.OpenRead(LangFile(code));
        return Localizer.ParseTable(stream);
    }

    private static Localizer LoadLocalizer(string code) =>
        Localizer.Load(language => File.OpenRead(LangFile(language)), code);

    /// <summary>The sprite fonts contain Basic Latin and Latin-1 only (see Content/Fonts/*.spritefont).</summary>
    private static bool IsSupportedByFont(char character) =>
        character is >= ' ' and <= '~' or >= '\u00A0' and <= '\u00FF';

    [Fact]
    public void Every_language_has_exactly_the_same_keys_as_english()
    {
        var englishKeys = Table(LanguageCatalog.English.Code).Keys.OrderBy(k => k).ToArray();

        foreach (var language in LanguageCatalog.All)
        {
            Assert.Equal(englishKeys, Table(language.Code).Keys.OrderBy(k => k).ToArray());
        }
    }

    [Fact]
    public void Every_key_built_from_game_data_exists()
    {
        // Many keys are built at runtime from enum names (e.g. $"stage.{stage}"), so a typo or
        // a new enum value would only show up as [missing.key] on screen. This test lists them all.
        var keys = new List<string> { "king.campaignEnd" };
        keys.AddRange(Enum.GetValues<FortressId>().SelectMany(f => new[] { $"fortress.{f}", $"fortress.{f}.help", $"leader.{f}" }));
        keys.AddRange(BattleCatalog.All.Select(battle => $"briefing.{battle.Id}"));
        foreach (var outcome in Enum.GetValues<BattleOutcome>())
        {
            keys.Add($"outcome.{outcome}");
            keys.AddRange(Enumerable.Range(0, ResultScene.LinesPerOutcome).Select(i => $"king.{outcome}.{i}"));
        }

        keys.AddRange(Enum.GetValues<Difficulty>().Select(d => $"difficulty.{d}"));
        keys.AddRange(Enum.GetValues<WindOption>().Select(w => $"wind.{w}"));
        keys.AddRange(Enum.GetValues<EnemyKind>().Select(e => $"enemy.{e}"));
        keys.AddRange(Enum.GetValues<ThemeId>().Select(t => $"theme.{t}"));
        keys.AddRange(Enum.GetValues<ControlScheme>().Select(c => $"control.help.{c.ToString().ToLowerInvariant()}"));

        var table = Table(LanguageCatalog.English.Code);
        var missing = keys.Where(key => !table.ContainsKey(key)).ToArray();

        Assert.True(missing.Length == 0, "Missing keys: " + string.Join(", ", missing));
    }

    [Fact]
    public void Placeholders_are_the_same_in_every_language()
    {
        // A translation that forgets "{0}" would hide a number; one with an extra "{1}" would crash.
        var english = Table(LanguageCatalog.English.Code);
        foreach (var language in LanguageCatalog.All)
        {
            var table = Table(language.Code);
            foreach (var (key, text) in english)
            {
                for (var i = 0; i < 4; i++)
                {
                    var placeholder = "{" + i + "}";
                    Assert.True(text.Contains(placeholder) == table[key].Contains(placeholder), $"{language.Code} {key} {placeholder}");
                }
            }
        }
    }

    [Fact]
    public void Every_displayed_text_fits_the_font_character_set()
    {
        var texts = LanguageCatalog.All.SelectMany(language => Table(language.Code).Values)
            .Concat(LanguageCatalog.All.Select(language => language.NativeName));

        foreach (var text in texts)
        {
            var unsupported = text.Where(c => !IsSupportedByFont(c)).ToArray();
            Assert.True(unsupported.Length == 0, $"'{text}' has unsupported characters: {new string(unsupported)}");
        }
    }

    [Fact]
    public void Translates_and_switches_language_at_runtime()
    {
        var localizer = LoadLocalizer("en");
        Assert.Equal("Quick battle", localizer.Get("menu.quickBattle"));

        localizer.SetLanguage("pt-BR");

        Assert.Equal("Batalha rápida", localizer.Get("menu.quickBattle"));
        Assert.Equal("Desabou! 3 blocos", localizer.Format("battle.collapse", 3));
        Assert.Equal("Elige tu idioma", localizer.GetIn("es", "language.choose"));
    }

    [Fact]
    public void Unknown_key_is_shown_in_brackets()
    {
        Assert.Equal("[nope]", LoadLocalizer("en").Get("nope"));
    }

    [Fact]
    public void Unknown_language_falls_back_to_english()
    {
        Assert.Equal(LanguageCatalog.English, LoadLocalizer("xx").Current);
    }
}

public class JsonFileStoreTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "trebucket-siege-tests-" + Guid.NewGuid());

    private string FilePath(string name) => Path.Combine(_directory, name);

    private FileSaves Storage() => new(new SaveFolder(_directory, IsTemporary: false));

    private JsonFileStore<GameSettings> SettingsStore() =>
        new(Storage(), "settings.json", settings => settings.Sanitize(LanguageCatalog.Codes));

    public void Dispose()
    {
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }
    }

    [Fact]
    public void Missing_file_returns_defaults_without_language()
    {
        var settings = SettingsStore().Load();

        Assert.Null(settings.Language);
        Assert.Equal(80, settings.MasterVolume);
    }

    [Fact]
    public void Settings_round_trip()
    {
        var store = SettingsStore();
        var original = new GameSettings
        {
            Language = "de",
            MasterVolume = 30,
            MusicVolume = 10,
            Control = ControlScheme.Gamepad,
            Theme = ThemeId.Sunset,
            VisualEffects = false,
        };
        original.QuickBattle.Fortress = FortressId.WindyPass;
        original.QuickBattle.Difficulty = Difficulty.Hard;
        original.QuickBattle.Machines = 3;
        original.QuickBattle.Wind = WindOption.Gale;
        store.Save(original);

        var loaded = store.Load();

        Assert.Equal("de", loaded.Language);
        Assert.Equal(30, loaded.MasterVolume);
        Assert.Equal(10, loaded.MusicVolume);
        Assert.Equal(ControlScheme.Gamepad, loaded.Control);
        Assert.Equal(ThemeId.Sunset, loaded.Theme);
        Assert.False(loaded.VisualEffects);
        Assert.Equal(FortressId.WindyPass, loaded.QuickBattle.Fortress);
        Assert.Equal(Difficulty.Hard, loaded.QuickBattle.Difficulty);
        Assert.Equal(3, loaded.QuickBattle.Machines);
        Assert.Equal(WindOption.Gale, loaded.QuickBattle.Wind);
    }

    [Fact]
    public void Corrupted_file_falls_back_to_defaults()
    {
        Directory.CreateDirectory(_directory);
        File.WriteAllText(FilePath("settings.json"), "{ not json");

        Assert.Equal(80, SettingsStore().Load().SfxVolume);
    }

    [Fact]
    public void Out_of_range_values_are_sanitized()
    {
        Directory.CreateDirectory(_directory);
        File.WriteAllText(
            FilePath("settings.json"),
            """{ "Language": "klingon", "MasterVolume": 400, "SfxVolume": -3, "QuickBattle": { "Fortress": 99, "Machines": 7, "Wind": 42 } }""");

        var settings = SettingsStore().Load();

        Assert.Null(settings.Language);
        Assert.Equal(100, settings.MasterVolume);
        Assert.Equal(0, settings.SfxVolume);
        Assert.Equal(FortressId.Palisade, settings.QuickBattle.Fortress);
        Assert.Equal(3, settings.QuickBattle.Machines);
        Assert.Equal(WindOption.Calm, settings.QuickBattle.Wind);
    }

    [Fact]
    public void Campaign_round_trip()
    {
        var store = new JsonFileStore<CampaignProgress>(Storage(), "campaign.json", progress => progress.Sanitize());
        var campaign = new CampaignProgress();
        campaign.RecordVictory(0, 61.5f);
        campaign.RecordVictory(1, 80f);
        store.Save(campaign);

        Assert.Equal(new[] { 61.5f, 80f }, store.Load().BestSeconds);
    }
}

public class SaveFolderTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "trebucket-siege-folders-" + Guid.NewGuid());

    private string Place(string name) => Path.Combine(_root, name);

    public void Dispose()
    {
        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, recursive: true);
        }
    }

    [Fact]
    public void The_first_place_that_works_is_used_and_nothing_is_left_behind()
    {
        var folder = SaveFolder.Choose(new[] { () => Place("first"), () => Place("second") }, Place("temporary"));

        Assert.Equal(new SaveFolder(Path.Combine(Place("first"), SaveFolder.FolderName), IsTemporary: false), folder);
        Assert.Empty(Directory.GetFileSystemEntries(folder.FullPath));
        Assert.False(Directory.Exists(Place("second")));
    }

    [Fact]
    public void Empty_failing_and_unusable_places_are_skipped()
    {
        Directory.CreateDirectory(_root);
        File.WriteAllText(Place("file"), "a file cannot hold a folder");

        var folder = SaveFolder.Choose(
            new Func<string>[]
            {
                () => string.Empty,
                () => throw new UnauthorizedAccessException(),
                () => throw new IOException(),
                () => Place("file"),
                () => Place("home"),
            },
            Place("temporary"));

        Assert.False(folder.IsTemporary);
        Assert.StartsWith(Place("home"), folder.FullPath, StringComparison.Ordinal);
    }

    [Fact]
    public void Without_any_place_saves_are_temporary_but_still_work()
    {
        var folder = SaveFolder.Choose(new[] { () => string.Empty }, Place("temporary"));
        var store = new JsonFileStore<GameSettings>(new FileSaves(folder), "settings.json");

        store.Save(new GameSettings { MusicVolume = 10 });

        Assert.True(folder.IsTemporary);
        Assert.Equal(10, store.Load().MusicVolume);
    }
}

public class ToneGeneratorTests
{
    [Fact]
    public void Generates_16_bit_mono_pcm_of_the_requested_length()
    {
        var buffer = ToneGenerator.Generate(440f, 440f, 0.1f);

        Assert.Equal((int)(ToneGenerator.SampleRate * 0.1f) * 2, buffer.Length);
    }

    [Theory]
    [InlineData(Waveform.Triangle)]
    [InlineData(Waveform.Square)]
    [InlineData(Waveform.Noise)]
    public void Samples_stay_within_the_requested_amplitude(Waveform waveform)
    {
        var buffer = ToneGenerator.Generate(300f, 900f, 0.2f, waveform, amplitude: 0.5f);

        for (var i = 0; i < buffer.Length; i += 2)
        {
            var sample = (short)(buffer[i] | (buffer[i + 1] << 8));
            Assert.InRange(Math.Abs((int)sample), 0, (int)(short.MaxValue * 0.5f) + 1);
        }
    }

    [Fact]
    public void Noise_is_the_same_every_time()
    {
        // Effects are synthesized at every start; a fixed seed keeps them identical.
        Assert.Equal(
            ToneGenerator.Generate(1000f, 300f, 0.1f, Waveform.Noise),
            ToneGenerator.Generate(1000f, 300f, 0.1f, Waveform.Noise));
    }
}

public class QuickBattleSettingsTests
{
    [Fact]
    public void Choices_become_rules()
    {
        var choices = new QuickBattleSettings { Fortress = FortressId.RiverFort, Machines = 3, Wind = WindOption.Gale };

        var rules = choices.ToRules();

        Assert.Equal(3, rules.Machines);
        Assert.Equal(110f, rules.WindStrength);
        Assert.Equal(choices.Definition.Rules.Knights, rules.Knights);
    }
}
