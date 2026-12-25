using System.Collections.Generic;
using Microsoft.Xna.Framework;
using TrebucketSiege.Core.Campaign;
using TrebucketSiege.Rendering;
using TrebucketSiege.UI;

namespace TrebucketSiege.Scenes;

/// <summary>The king's orders before a campaign battle, and what to expect in it.</summary>
public sealed class BriefingScene : Scene
{
    private readonly int _index;
    private readonly BattleDefinition _battle;
    private readonly Menu _menu;

    /// <summary>Creates the briefing of a battle.</summary>
    /// <param name="services">Shared game services.</param>
    /// <param name="index">Position in the campaign.</param>
    public BriefingScene(GameServices services, int index)
        : base(services)
    {
        _index = index;
        _battle = BattleCatalog.All[index];
        _menu = new Menu { Top = 540f, RowHeight = 54f, OnBack = GoBack }
            .Add(new ButtonItem(() => Text.Get("briefing.start"), () => Services.Scenes.Switch(CreateBattle(Services, _index))))
            .Add(new ButtonItem(() => Text.Get("common.back"), GoBack));
    }

    /// <summary>Creates a campaign battle that saves the progress and leads to its result.</summary>
    /// <param name="services">Shared game services.</param>
    /// <param name="index">Position in the campaign.</param>
    public static BattleScene CreateBattle(GameServices services, int index)
    {
        var battle = BattleCatalog.All[index];
        return new BattleScene(services, new BattleSetup(battle, battle.Rules, GameServices.NewSeed(), result =>
        {
            var isRecord = false;
            if (result.IsVictory)
            {
                isRecord = services.Campaign.RecordVictory(index, result.Seconds);
                services.SaveCampaign();
            }

            var isLast = index == BattleCatalog.All.Count - 1;
            var next = result.IsVictory && !isLast ? new BriefingScene(services, index + 1) : null;
            return new ResultScene(services, new ResultInfo(
                battle,
                result,
                isRecord,
                result.IsVictory && isLast,
                next,
                () => CreateBattle(services, index),
                () => new CampaignScene(services)));
        }));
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
        var theme = renderer.Theme;
        Services.Backdrop.Draw(renderer);
        ScreenDrawing.Dim(renderer, 0.3f);
        ScreenDrawing.DrawTitle(renderer, BattleText.Name(Text, _battle), 50f);

        renderer.FillRect(190f, 150f, 900f, 370f, theme.Panel * 0.85f);
        renderer.DrawText(renderer.UiFont, Text.Get("briefing.king"), new Vector2(640f, 166f), theme.Accent, TextAlign.Center, 0.7f);
        renderer.DrawWrapped(renderer.UiFont, Text.Get($"briefing.{_battle.Id}"), 640f, 202f, 830f, theme.Text, 0.78f);

        // Translations have very different lengths, so each line starts where the previous one ended.
        var y = 338f;
        foreach (var line in Facts())
        {
            y += renderer.DrawWrapped(renderer.UiFont, line, 640f, y, 840f, theme.TextDim, 0.68f) + 6f;
        }

        _menu.Draw(renderer);
    }

    /// <summary>What the battle has, in short lines.</summary>
    private IEnumerable<string> Facts()
    {
        var rules = _battle.Rules;
        yield return Text.Format("briefing.machines", rules.Machines, BattleText.Clock(rules.DeadlineSeconds));
        yield return Text.Get($"fortress.{_battle.Fortress}.help");
        yield return Text.Get(BattleScene.ControlHelpKey(Services.Settings.Control));
        yield return Text.Get("briefing.goal");
    }

    /// <summary>Returns to the campaign.</summary>
    private void GoBack() => Services.Scenes.Switch(new CampaignScene(Services));
}
