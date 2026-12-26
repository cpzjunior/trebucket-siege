using System;
using TrebucketSiege.Localization;
using TrebucketSiege.Rendering;
using TrebucketSiege.Settings;
using TrebucketSiege.UI;

namespace TrebucketSiege.Scenes;

/// <summary>
/// Global preferences: language, volumes, controls, display and looks. Every change is
/// applied and saved immediately. Reachable from the main menu and from the pause menu
/// (it returns to whichever scene opened it).
/// </summary>
public sealed class OptionsScene : Scene
{
    private static readonly bool[] OnOff = { false, true };

    private readonly IScene _returnTo;
    private readonly Menu _menu;
    private readonly MenuItem _controlItem;
    private readonly MenuItem _effectsItem;

    /// <summary>Builds the options menu.</summary>
    /// <param name="services">Shared game services.</param>
    /// <param name="returnTo">Scene to go back to.</param>
    public OptionsScene(GameServices services, IScene returnTo)
        : base(services)
    {
        _returnTo = returnTo;
        var settings = services.Settings;

        _controlItem = new ChoiceItem<ControlScheme>(
            () => Text.Get("options.control"),
            services.Platform.ControlSchemes,
            () => settings.Control,
            Services.SetControl,
            FormatScheme);

        _effectsItem = new ChoiceItem<bool>(
            () => Text.Get("options.visualEffects"),
            OnOff,
            () => settings.VisualEffects,
            Services.SetVisualEffects,
            OnOffText);

        _menu = new Menu { Top = 140f, Width = 780f, RowHeight = 48f, TextScale = 0.9f, OnBack = GoBack }
            .Add(new ChoiceItem<Language>(
                () => Text.Get("options.language"),
                LanguageCatalog.All,
                () => Text.Current,
                language => Services.SetLanguage(language.Code),
                language => language.NativeName))
            .Add(new SliderItem(
                () => Text.Get("options.masterVolume"),
                () => settings.MasterVolume,
                value => Services.SetVolumes(value, settings.MusicVolume, settings.SfxVolume)))
            .Add(new SliderItem(
                () => Text.Get("options.musicVolume"),
                () => settings.MusicVolume,
                value => Services.SetVolumes(settings.MasterVolume, value, settings.SfxVolume)))
            .Add(new SliderItem(
                () => Text.Get("options.sfxVolume"),
                () => settings.SfxVolume,
                value => Services.SetVolumes(settings.MasterVolume, settings.MusicVolume, value)))
            .Add(_controlItem);

        if (services.Platform.HasWindow)
        {
            _menu.Add(new ChoiceItem<bool>(
                () => Text.Get("options.display"),
                OnOff,
                () => settings.Fullscreen,
                Services.SetFullscreen,
                fullscreen => Text.Get(fullscreen ? "display.fullscreen" : "display.windowed")));
        }

        _menu.Add(new ChoiceItem<ThemeId>(
                () => Text.Get("options.theme"),
                Enum.GetValues<ThemeId>(),
                () => settings.Theme,
                Services.SetTheme,
                theme => Text.Get($"theme.{theme}")))
            .Add(_effectsItem)
            .Add(new ButtonItem(() => Text.Get("options.back"), GoBack));
    }

    /// <inheritdoc />
    public override void Update(float deltaSeconds)
    {
        Services.Backdrop.Update(deltaSeconds);
        _menu.Update(Input, Services.Audio);
    }

    /// <inheritdoc />
    public override void Draw(Renderer renderer)
    {
        Services.Backdrop.Draw(renderer);
        ScreenDrawing.DrawTitle(renderer, Text.Get("options.title"), 40f);
        _menu.Draw(renderer);

        ScreenDrawing.DrawFooter(renderer, ContextHelp(), 610f);
        ScreenDrawing.DrawFooter(renderer, Services.Hint("menu.hint"));
    }

    /// <summary>Explains the highlighted row when it needs explaining; otherwise the controls.</summary>
    private string ContextHelp()
    {
        if (_menu.Selected == _effectsItem)
        {
            return Text.Get("options.visualEffects.help");
        }

        return Text.Get(Services.Settings.Control switch
        {
            ControlScheme.Mouse => "control.help.mouse",
            ControlScheme.Gamepad => "control.help.gamepad",
            ControlScheme.Touch => "control.help.touch",
            _ => "control.help.keyboard",
        });
    }

    /// <summary>Name of a control scheme, with a warning when the gamepad is unplugged.</summary>
    private string FormatScheme(ControlScheme scheme)
    {
        var name = Text.Get(scheme switch
        {
            ControlScheme.Mouse => "control.mouse",
            ControlScheme.Gamepad => "control.gamepad",
            ControlScheme.Touch => "control.touch",
            _ => "control.keyboard",
        });

        return scheme == ControlScheme.Gamepad && !Input.IsGamePadConnected
            ? Text.Format("control.disconnected", name)
            : name;
    }

    /// <summary>"On" or "Off" in the current language.</summary>
    private string OnOffText(bool value) => Text.Get(value ? "options.on" : "options.off");

    /// <summary>Returns to the scene that opened the options.</summary>
    private void GoBack() => Services.Scenes.Switch(_returnTo);
}
