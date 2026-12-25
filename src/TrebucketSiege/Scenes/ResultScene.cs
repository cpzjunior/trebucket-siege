using System;
using Microsoft.Xna.Framework;
using TrebucketSiege.Core;
using TrebucketSiege.Core.Campaign;
using TrebucketSiege.Rendering;
using TrebucketSiege.UI;

namespace TrebucketSiege.Scenes;

/// <summary>Everything the result screen needs to know.</summary>
/// <param name="Battle">The battle that was fought.</param>
/// <param name="Result">How it ended.</param>
/// <param name="IsRecord">True for a new best time.</param>
/// <param name="IsCampaignEnd">True after winning the last battle of the campaign.</param>
/// <param name="Next">Scene of the next battle, or null if there is none.</param>
/// <param name="Retry">Creates the same battle again.</param>
/// <param name="Leave">Creates the screen the player came from.</param>
public sealed record ResultInfo(
    BattleDefinition Battle,
    BattleResult Result,
    bool IsRecord,
    bool IsCampaignEnd,
    IScene? Next,
    Func<IScene> Retry,
    Func<IScene> Leave);

/// <summary>Shows how a battle ended: the king's reaction, the numbers and what to do next.</summary>
public sealed class ResultScene : Scene
{
    /// <summary>How many different lines the king has for each kind of result.</summary>
    public const int LinesPerOutcome = 3;

    private readonly ResultInfo _info;
    private readonly string _kingKey;
    private readonly Menu _menu;

    /// <summary>Creates the screen.</summary>
    /// <param name="services">Shared game services.</param>
    /// <param name="info">The battle and its result.</param>
    public ResultScene(GameServices services, ResultInfo info)
        : base(services)
    {
        _info = info;

        // Chosen once: picking it inside Draw would change the line in every frame.
        _kingKey = info.IsCampaignEnd ? "king.campaignEnd" : $"king.{info.Result.Outcome}.{Random.Shared.Next(LinesPerOutcome)}";

        _menu = new Menu { Top = 500f, RowHeight = 54f, OnBack = Leave };
        if (info.Next is { } next)
        {
            _menu.Add(new ButtonItem(() => Text.Get("result.next"), () => Services.Scenes.Switch(next)));
        }

        _menu.Add(new ButtonItem(() => Text.Get("result.retry"), () => Services.Scenes.Switch(info.Retry())))
            .Add(new ButtonItem(() => Text.Get("result.leave"), Leave));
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
        var result = _info.Result;
        Services.Backdrop.Draw(renderer);
        ScreenDrawing.Dim(renderer, 0.3f);

        ScreenDrawing.DrawShadowedText(
            renderer,
            renderer.TitleFont,
            Text.Get($"outcome.{result.Outcome}"),
            new Vector2(640f, 40f),
            result.IsVictory ? theme.Good : theme.Bad,
            0.85f);
        renderer.DrawText(renderer.UiFont, BattleText.Name(Text, _info.Battle), new Vector2(640f, 112f), theme.TextDim, TextAlign.Center, 0.8f);

        renderer.FillRect(190f, 152f, 900f, 330f, theme.Panel * 0.85f);
        renderer.DrawWrapped(renderer.UiFont, Text.Get(_kingKey), 640f, 170f, 830f, theme.Text, 0.78f);

        DrawRow(renderer, 0, "result.time", BattleText.Clock(result.Seconds) + (_info.IsRecord ? "  " + Text.Get("result.record") : string.Empty), _info.IsRecord ? theme.Accent : theme.Text);
        DrawRow(renderer, 1, "result.machines", $"{result.MachinesLeft}/{result.Machines}", theme.Text);
        DrawRow(renderer, 2, "result.stones", $"{result.StonesFired}", theme.Text);
        DrawRow(renderer, 3, "result.blocks", $"{result.BlocksBroken}", theme.Text);
        DrawRow(renderer, 4, "result.enemies", $"{result.EnemiesDefeated}", theme.Text);

        _menu.Draw(renderer);
    }

    /// <summary>One line of numbers.</summary>
    private void DrawRow(Renderer renderer, int row, string key, string value, Color color)
    {
        var y = 300f + row * 34f;
        renderer.DrawText(renderer.UiFont, Text.Get(key), new Vector2(330f, y), renderer.Theme.TextDim, TextAlign.Left, 0.8f);
        renderer.DrawText(renderer.UiFont, value, new Vector2(950f, y), color, TextAlign.Right, 0.8f);
    }

    /// <summary>Returns to where the player came from.</summary>
    private void Leave() => Services.Scenes.Switch(_info.Leave());
}
