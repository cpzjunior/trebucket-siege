using System;
using System.Linq;
using Microsoft.Xna.Framework;
using TrebucketSiege.Core;
using TrebucketSiege.Core.Campaign;
using TrebucketSiege.Core.Units;
using TrebucketSiege.Localization;
using TrebucketSiege.Rendering;

namespace TrebucketSiege.Scenes;

/// <summary>Draws the numbers of a battle: machines, clock, leader, garrison, wind, map and power bar.</summary>
public sealed class BattleHud
{
    private const float MapLeft = 390f;
    private const float MapWidth = 500f;
    private const float MapTop = 78f;

    private readonly Localizer _text;
    private readonly FortressId _fortress;
    private float _time;

    /// <summary>Creates the HUD.</summary>
    /// <param name="text">Translations.</param>
    /// <param name="fortress">Which fortress, to name its leader.</param>
    public BattleHud(Localizer text, FortressId fortress)
    {
        _fortress = fortress;
        _text = text;
    }

    /// <summary>Advances the blinking marks.</summary>
    /// <param name="deltaSeconds">Frame duration.</param>
    public void Update(float deltaSeconds) => _time += deltaSeconds;

    /// <summary>Draws everything.</summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="battle">The battle.</param>
    /// <param name="camera">The camera, to show on the map what is on the screen.</param>
    public void Draw(Renderer renderer, Battle battle, SiegeCamera camera)
    {
        renderer.FillRect(0f, 0f, renderer.Width, 70f, renderer.Theme.Panel * 0.82f);
        for (var i = 0; i < battle.Machines.Count; i++)
        {
            DrawMachineCard(renderer, battle, i);
        }

        DrawClock(renderer, battle);
        DrawEnemy(renderer, battle);
        DrawMap(renderer, battle, camera);
        DrawPower(renderer, battle);
    }

    /// <summary>Health, shield and state of one of the player's machines.</summary>
    private void DrawMachineCard(Renderer renderer, Battle battle, int index)
    {
        var theme = renderer.Theme;
        var machine = battle.Machines[index];
        var x = TouchLayout.CardLeft + index * TouchLayout.CardStep;
        var selected = index == battle.SelectedIndex;
        renderer.FillRect(x, 6f, 170f, 58f, Color.Black * (selected ? 0.45f : 0.2f));
        if (selected)
        {
            renderer.DrawRectOutline(new Rectangle((int)x, 6, 170, 58), theme.Accent);
        }

        renderer.DrawText(renderer.UiFont, $"{index + 1}", new Vector2(x + 10f, 14f), selected ? theme.Accent : theme.Text, TextAlign.Left, 1f);

        var health = machine.Health / machine.MaxHealth;
        DrawBar(renderer, x + 36f, 13f, 124f, 11f, health, health > 0.35f ? theme.Good : theme.Bad);
        DrawBar(renderer, x + 36f, 28f, 124f, 7f, machine.Shield / Trebuchet.MaxShield, new Color(206, 160, 96));

        var (key, color) = !machine.IsAlive ? ("hud.lost", theme.Bad)
            : machine.IsSabotaged ? ("hud.sabotaged", theme.Bad)
            : machine.ShieldUp ? ("hud.shield", new Color(236, 190, 120))
            : machine.ReloadRemaining > 0f ? ("hud.reloading", theme.TextDim)
            : ("hud.ready", theme.Good);
        renderer.DrawText(renderer.UiFont, _text.Get(key), new Vector2(x + 36f, 40f), color, TextAlign.Left, 0.5f);
    }

    /// <summary>The king's patience; it turns red at the end.</summary>
    private void DrawClock(Renderer renderer, Battle battle)
    {
        var theme = renderer.Theme;
        var urgent = battle.TimeLeft < 30f;
        var color = urgent && _time % 1f < 0.5f ? theme.Bad : theme.Text;
        renderer.DrawText(renderer.UiFont, BattleText.Clock(battle.TimeLeft), new Vector2(640f, 6f), color, TextAlign.Center, 1.25f);
        renderer.DrawText(renderer.UiFont, _text.Get("hud.deadline"), new Vector2(640f, 45f), theme.TextDim, TextAlign.Center, 0.5f);
    }

    /// <summary>The leader who must be defeated, who is left to defend him and the wind.</summary>
    private void DrawEnemy(Renderer renderer, Battle battle)
    {
        var theme = renderer.Theme;

        // One piece per point of armor: points are few, so counting them beats reading a bar.
        var leader = battle.Leader;
        renderer.DrawText(renderer.UiFont, _text.Get($"leader.{_fortress}"), new Vector2(1268f, 6f), theme.TextDim, TextAlign.Right, 0.55f);
        var piece = 220f / leader.MaxArmor;
        for (var i = 0; i < leader.MaxArmor; i++)
        {
            DrawBar(renderer, 1048f + i * piece + 4f, 26f, piece - 4f, 12f, i < leader.Armor ? 1f : 0f, theme.Rival);
        }

        var rivals = battle.Rivals.Count(rival => rival.IsAlive);
        var garrison = _text.Format("hud.garrison", battle.Archers.Count, battle.Knights.Count + battle.KnightsWaiting, rivals);
        renderer.DrawText(renderer.UiFont, garrison, new Vector2(1268f, 44f), theme.Text, TextAlign.Right, 0.5f);

        if (battle.Rules.WindStrength <= 0f)
        {
            return;
        }

        var wind = battle.WindNow;
        renderer.DrawText(renderer.UiFont, _text.Get("hud.wind"), new Vector2(770f, 6f), theme.TextDim, TextAlign.Center, 0.55f);
        var length = wind * 0.4f;
        var tip = new Vector2(770f + length, 40f);
        renderer.FillRect(769f, 32f, 2f, 16f, theme.TextDim);
        renderer.DrawLine(new Vector2(770f - length, 40f), tip, theme.Accent, 4f);
        if (MathF.Abs(length) > 4f)
        {
            var side = MathF.Sign(length);
            renderer.DrawLine(tip, tip + new Vector2(-9f * side, -8f), theme.Accent, 4f);
            renderer.DrawLine(tip, tip + new Vector2(-9f * side, 8f), theme.Accent, 4f);
        }
    }

    /// <summary>The whole battlefield in a strip: what the camera does not show is still visible here.</summary>
    private void DrawMap(Renderer renderer, Battle battle, SiegeCamera camera)
    {
        float X(float world) => MapLeft + world / Battlefield.Width * MapWidth;

        renderer.FillRect(MapLeft, MapTop, MapWidth, 14f, renderer.Theme.Panel * 0.8f);
        renderer.DrawRectOutline(
            new Rectangle((int)X(camera.Left), (int)MapTop, (int)(SiegeCamera.ViewWidth / Battlefield.Width * MapWidth), 14),
            renderer.Theme.TextDim * 0.8f,
            1);

        renderer.FillRect(X(battle.Fortress.Left), MapTop + 3f, X(battle.Fortress.Right) - X(battle.Fortress.Left), 8f, new Color(150, 130, 130) * 0.8f);
        foreach (var rival in battle.Rivals.Where(rival => rival.IsAlive))
        {
            renderer.FillCircle(new Vector2(X(rival.X), MapTop + 7f), 5f, MachineArt.EnemyBanner);
        }

        if (battle.Leader.IsAlive)
        {
            renderer.FillRect(X(battle.Leader.Position.X) - 2f, MapTop + 1f, 4f, 12f, new Color(255, 226, 110));
        }

        foreach (var knight in battle.Knights)
        {
            renderer.FillCircle(new Vector2(X(knight.X), MapTop + 7f), 4f, new Color(255, 170, 90));
        }

        for (var i = 0; i < battle.Machines.Count; i++)
        {
            var machine = battle.Machines[i];
            if (machine.IsAlive)
            {
                var color = i == battle.SelectedIndex ? renderer.Theme.Accent : new Color(110, 170, 255);
                renderer.FillCircle(new Vector2(X(machine.X), MapTop + 7f), 5f, color);
            }
        }
    }

    /// <summary>
    /// Power and angle of the next shot. The white mark is the power of the previous one: "a bit
    /// more than last time" is how people correct their aim.
    /// </summary>
    private void DrawPower(Renderer renderer, Battle battle)
    {
        const float x = 410f;
        const float y = 664f;
        const float width = 460f;
        const float height = 20f;

        var theme = renderer.Theme;
        var machine = battle.Selected;
        renderer.FillRect(x - 130f, y - 14f, width + 260f, height + 28f, theme.Panel * 0.8f);
        renderer.DrawText(renderer.UiFont, _text.Get("hud.power"), new Vector2(x - 14f, y - 2f), theme.TextDim, TextAlign.Right, 0.7f);
        renderer.FillRect(x, y, width, height, Color.Black * 0.5f);
        renderer.FillRect(x, y, width * machine.Charge, height, Color.Lerp(theme.Good, theme.Bad, machine.Charge));
        for (var i = 1; i < 10; i++)
        {
            renderer.FillRect(x + width * i / 10f, y + height - 6f, 1f, 6f, theme.TextDim);
        }

        if (machine.LastCharge is { } last)
        {
            renderer.FillRect(x + width * last - 1.5f, y - 5f, 3f, height + 10f, Color.White);
        }

        if (machine.ReloadRemaining > 0f)
        {
            // A thin line that fills while the crew reloads.
            renderer.FillRect(x, y + height + 4f, width * (1f - machine.ReloadRemaining / Trebuchet.ReloadSeconds), 3f, theme.TextDim);
        }

        renderer.DrawText(renderer.UiFont, $"{machine.Angle:0}\u00B0", new Vector2(x + width + 18f, y - 6f), theme.Text, TextAlign.Left, 1f);
    }

    /// <summary>A horizontal bar with a dark background.</summary>
    private static void DrawBar(Renderer renderer, float x, float y, float width, float height, float ratio, Color color)
    {
        renderer.FillRect(x, y, width, height, Color.Black * 0.5f);
        renderer.FillRect(x, y, width * Math.Clamp(ratio, 0f, 1f), height, color);
    }
}
