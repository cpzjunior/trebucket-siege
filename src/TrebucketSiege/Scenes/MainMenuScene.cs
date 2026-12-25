using Microsoft.Xna.Framework;
using TrebucketSiege.Rendering;
using TrebucketSiege.UI;

namespace TrebucketSiege.Scenes;

/// <summary>Title screen: campaign, quick battle, options and quit.</summary>
public sealed class MainMenuScene : Scene
{
    private readonly Menu _menu;

    /// <summary>Builds the menu.</summary>
    /// <param name="services">Shared game services.</param>
    public MainMenuScene(GameServices services)
        : base(services)
    {
        _menu = new Menu { Top = 330f }
            .Add(new ButtonItem(() => Text.Get("menu.campaign"), () => Services.Scenes.Switch(new CampaignScene(Services))))
            .Add(new ButtonItem(() => Text.Get("menu.quickBattle"), () => Services.Scenes.Switch(new QuickBattleScene(Services))))
            .Add(new ButtonItem(() => Text.Get("menu.options"), () => Services.Scenes.Switch(new OptionsScene(Services, this))))
            .Add(new ButtonItem(() => Text.Get("menu.quit"), Services.Quit));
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
        ScreenDrawing.DrawShadowedText(renderer, renderer.TitleFont, GameInfo.Title, new Vector2(640f, 110f), renderer.Theme.Text, 1.1f);
        ScreenDrawing.DrawShadowedText(renderer, renderer.UiFont, Text.Get("menu.subtitle"), new Vector2(640f, 210f), renderer.Theme.Accent, 1f);
        _menu.Draw(renderer);
        ScreenDrawing.DrawFooter(renderer, Text.Get("menu.hint"));
        renderer.DrawText(renderer.UiFont, GameInfo.Version, new Vector2(1260f, 695f), renderer.Theme.TextDim * 0.7f, TextAlign.Right, 0.55f);
    }
}
