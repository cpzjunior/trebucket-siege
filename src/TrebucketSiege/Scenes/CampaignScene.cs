using System;
using System.Globalization;
using TrebucketSiege.Core.Campaign;
using TrebucketSiege.Rendering;
using TrebucketSiege.UI;

namespace TrebucketSiege.Scenes;

/// <summary>The ten battles of the campaign: the ones already won, the next one and the locked ones.</summary>
public sealed class CampaignScene : Scene
{
    private readonly Menu _menu;
    private readonly int _resetRow;
    private bool _confirmingReset;

    /// <summary>Builds the list and highlights the next battle.</summary>
    /// <param name="services">Shared game services.</param>
    public CampaignScene(GameServices services)
        : base(services)
    {
        _menu = new Menu { Top = 118f, Width = 860f, RowHeight = 43f, TextScale = 0.8f, OnBack = GoBack };
        for (var i = 0; i < BattleCatalog.All.Count; i++)
        {
            var index = i;
            _menu.Add(new ButtonItem(
                () => $"{index + 1}. {BattleText.Name(Text, BattleCatalog.All[index])}",
                () => Services.Scenes.Switch(new BriefingScene(Services, index)),
                () => StatusOf(index),
                () => Services.Campaign.IsUnlocked(index)));
        }

        _resetRow = BattleCatalog.All.Count;
        _menu.Add(new ButtonItem(() => Text.Get(_confirmingReset ? "campaign.resetConfirm" : "campaign.reset"), Reset))
            .Add(new ButtonItem(() => Text.Get("common.back"), GoBack));
        _menu.Select(Math.Min(Services.Campaign.BattlesWon, BattleCatalog.All.Count - 1));
    }

    /// <inheritdoc />
    public override void Update(float deltaSeconds)
    {
        Services.Backdrop.Update(deltaSeconds);
        _menu.Update(Input, Services.Audio);

        // Leaving the row cancels the question, so a stray Enter later cannot erase anything.
        if (_menu.SelectedIndex != _resetRow)
        {
            _confirmingReset = false;
        }
    }

    /// <inheritdoc />
    public override void Draw(Renderer renderer)
    {
        Services.Backdrop.Draw(renderer);
        ScreenDrawing.Dim(renderer, 0.3f);
        ScreenDrawing.DrawTitle(renderer, Text.Get("menu.campaign"), 24f);
        _menu.Draw(renderer);

        var help = _menu.SelectedIndex < BattleCatalog.All.Count
            ? Text.Get($"fortress.{BattleCatalog.All[_menu.SelectedIndex].Fortress}.help")
            : _menu.SelectedIndex == _resetRow ? Text.Get("campaign.reset.help") : Services.Hint("menu.hint");
        ScreenDrawing.DrawFooter(renderer, help, 660f);
    }

    /// <summary>"Best 1:23", "Next" or "Locked".</summary>
    private string StatusOf(int index)
    {
        if (Services.Campaign.BestOf(index) is { } best)
        {
            return Text.Format("campaign.best", BattleText.Clock(best));
        }

        return Text.Get(Services.Campaign.IsUnlocked(index) ? "campaign.next" : "campaign.locked");
    }

    /// <summary>Asks once and erases on the second activation.</summary>
    private void Reset()
    {
        if (!_confirmingReset)
        {
            _confirmingReset = true;
            return;
        }

        _confirmingReset = false;
        Services.Campaign.Reset();
        Services.SaveCampaign();
        _menu.Select(0);
    }

    /// <summary>Returns to the main menu.</summary>
    private void GoBack() => Services.Scenes.Switch(new MainMenuScene(Services));
}

/// <summary>Texts about battles used by several screens.</summary>
public static class BattleText
{
    /// <summary>Name of a battle: the fortress and which of its two battles it is.</summary>
    /// <param name="text">Translations.</param>
    /// <param name="battle">The battle.</param>
    public static string Name(Localization.Localizer text, BattleDefinition battle) =>
        $"{text.Get($"fortress.{battle.Fortress}")} {(battle.Number == 1 ? "I" : "II")}";

    /// <summary>Seconds as minutes and seconds, such as "1:05".</summary>
    /// <param name="seconds">Any time.</param>
    public static string Clock(float seconds)
    {
        var whole = (int)MathF.Ceiling(seconds);
        return string.Create(CultureInfo.InvariantCulture, $"{whole / 60}:{whole % 60:00}");
    }
}
