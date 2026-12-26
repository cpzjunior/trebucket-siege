using System;
using Microsoft.Xna.Framework;
using TrebucketSiege.Core;
using TrebucketSiege.Core.Campaign;
using TrebucketSiege.Rendering;
using TrebucketSiege.Settings;
using TrebucketSiege.UI;

namespace TrebucketSiege.Scenes;

/// <summary>Sets up a battle with free choices. Nothing here is locked and nothing changes the campaign.</summary>
public sealed class QuickBattleScene : Scene
{
    private readonly Menu _menu;

    /// <summary>Builds the screen from the last choices.</summary>
    /// <param name="services">Shared game services.</param>
    public QuickBattleScene(GameServices services)
        : base(services)
    {
        var choices = services.Settings.QuickBattle;
        _menu = new Menu { Top = 200f, Width = 780f, OnBack = GoBack }
            .Add(new ChoiceItem<FortressId>(
                () => Text.Get("quick.fortress"),
                Enum.GetValues<FortressId>(),
                () => choices.Fortress,
                value => choices.Fortress = value,
                value => Text.Get($"fortress.{value}")))
            .Add(new ChoiceItem<Difficulty>(
                () => Text.Get("quick.difficulty"),
                Enum.GetValues<Difficulty>(),
                () => choices.Difficulty,
                value => choices.Difficulty = value,
                value => Text.Get($"difficulty.{value}")))
            .Add(new SliderItem(
                () => Text.Get("quick.machines"),
                () => choices.Machines,
                value => choices.Machines = value,
                step: 1,
                min: 1,
                max: QuickBattleSettings.MaxMachines,
                format: value => $"{value}"))
            .Add(new ChoiceItem<WindOption>(
                () => Text.Get("quick.wind"),
                Enum.GetValues<WindOption>(),
                () => choices.Wind,
                value => choices.Wind = value,
                value => Text.Get($"wind.{value}")))
            .Add(new ButtonItem(() => Text.Get("briefing.start"), Start))
            .Add(new ButtonItem(() => Text.Get("common.back"), GoBack));
        _menu.Select(4);
    }

    /// <inheritdoc />
    public override void Exit() => Services.SaveSettings();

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
        ScreenDrawing.Dim(renderer, 0.3f);
        ScreenDrawing.DrawTitle(renderer, Text.Get("menu.quickBattle"));
        _menu.Draw(renderer);
        renderer.DrawText(
            renderer.UiFont,
            Text.Get($"fortress.{Services.Settings.QuickBattle.Fortress}.help"),
            new Vector2(640f, 580f),
            renderer.Theme.TextDim,
            TextAlign.Center,
            0.7f);
        ScreenDrawing.DrawFooter(renderer, Services.Hint("menu.hint"));
    }

    /// <summary>Creates a battle from the current choices.</summary>
    private static BattleScene CreateBattle(GameServices services)
    {
        var choices = services.Settings.QuickBattle;
        var battle = choices.Definition;
        return new BattleScene(services, new BattleSetup(battle, choices.ToRules(), GameServices.NewSeed(), result =>
            new ResultScene(services, new ResultInfo(
                battle,
                result,
                IsRecord: false,
                IsCampaignEnd: false,
                Next: null,
                () => CreateBattle(services),
                () => new QuickBattleScene(services)))));
    }

    /// <summary>Starts the battle.</summary>
    private void Start() => Services.Scenes.Switch(CreateBattle(Services));

    /// <summary>Returns to the main menu.</summary>
    private void GoBack() => Services.Scenes.Switch(new MainMenuScene(Services));
}
