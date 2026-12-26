using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.Xna.Framework;
using TrebucketSiege.Rendering;
using TrebucketSiege.Settings;

namespace TrebucketSiege.Platform;

/// <summary>Windows, Linux and macOS: a window, files and ffmpeg. Not compiled into the other platforms.</summary>
public sealed class DesktopPlatform : IGamePlatform
{
    /// <inheritdoc />
    public bool CanQuit => true;

    /// <inheritdoc />
    public bool AsksBeforeQuitting => false;

    /// <inheritdoc />
    public void Quit(Game game) => game.Exit();

    /// <inheritdoc />
    public bool HasWindow => true;

    /// <inheritdoc />
    public bool PausesInBackground => false;

    /// <inheritdoc />
    public IReadOnlyList<ControlScheme> ControlSchemes { get; } =
        new[] { ControlScheme.Keyboard, ControlScheme.Mouse, ControlScheme.Gamepad };

    /// <inheritdoc />
    public ControlScheme DefaultControl => ControlScheme.Keyboard;

    /// <inheritdoc />
    public void SetUpScreen(GraphicsDeviceManager graphics)
    {
        graphics.PreferredBackBufferWidth = GameInfo.VirtualWidth;
        graphics.PreferredBackBufferHeight = GameInfo.VirtualHeight;
    }

    /// <inheritdoc />
    public ISaveStorage OpenSaves() => new FileSaves(SaveFolder.Find());

    /// <inheritdoc />
    public IFrameCapture CreateCapture(int width, int height, int framesPerSecond) =>
        new DesktopCapture(width, height, framesPerSecond);
}
