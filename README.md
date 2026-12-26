| 🇺🇸 [en](README.md) | 🇧🇷 [pt-BR](README.pt-BR.md) | 🤖 [ai](README.ai.md) |
|---|---|---|

# Trebucket Siege: Ballistic Warfare in Motion

A siege action game built with MonoGame (C#/.NET). You are the chief engineer of an ambitious
king: move your trebuchets, work out the shot, defeat the leader on the main tower and survive
the archers, knights and rival trebuchets that answer back.

This is a **didactic game**, built with the skill
[create-didactic-monogame](https://github.com/cpzjunior/skills/tree/main/game-development/create-didactic-monogame):
the code is fully documented, and the [documentation](#learn-from-the-code) explains how and
why it is built this way.

## Features

- **Mobile trebuchets:** command up to three machines in real time. Charging a shot pins a
  machine down, so every stone is a small risk.
- **Real ballistics:** speed, angle, gravity and wind. The aim guide shows only the start of the
  path, and a white mark remembers the power of your last shot.
- **Walls that fall:** walls need balance and a strong enough base. Break it and what is above
  tips over, hurting whatever is below.
- **A leader on the run:** each fortress has its own, from a guard to a false king. He patrols the
  tower, runs from stones and falls with it.
- **An enemy that answers:** archers shoot from the walls, knights ride out to sabotage, and
  rival trebuchets mark their target before firing.
- **Shields:** a raised shield absorbs hits and repels knights, but wears out and pins you down.
- **Campaign:** five fortresses, ten battles. Each fortress adds something new: archers, knights,
  stone on high ground, wind with a rival, and finally everything at once.
- **Quick battle:** choose the fortress, difficulty, number of trebuchets and wind.
- **Options:** 5 languages (English, Português, Español, Italiano, Deutsch); three volumes;
  keyboard, mouse or gamepad; fullscreen; 4 color themes; motion effects on or off.
- **No art or sound files:** everything is drawn with shapes and synthesized in code.

## Videos

Click an image to open the video. The videos have no sound: MonoGame does not expose the mixed audio,
so the game's recorder (F3) captures only the picture.

<table>
<tr>
<td align="center"><a href="docs/media/videos/video-20261224-234417.mp4"><img src="docs/media/images/video-river-fort.png" alt="River Fort I: a knight and the captain (0:34)"></a><br><sub>▶ River Fort I: a knight and the captain (0:34)</sub></td>
<td align="center"><a href="docs/media/videos/video-20261224-234533.mp4"><img src="docs/media/images/video-hill-castle.png" alt="Hill Castle I: the duke surrenders (1:13)"></a><br><sub>▶ Hill Castle I: the duke surrenders (1:13)</sub></td>
<td align="center"><a href="docs/media/videos/video-20261224-234958.mp4"><img src="docs/media/images/video-windy-pass.png" alt="Windy Pass I: wind and a rival trebuchet (1:06)"></a><br><sub>▶ Windy Pass I: wind and a rival trebuchet (1:06)</sub></td>
</tr>
</table>

## Screenshots

<table>
<tr>
<td align="center"><img src="docs/media/images/aim-guide.png" alt="Charging a shot at the Royal Citadel"><br><sub>Charging a shot at the Royal Citadel</sub></td>
<td align="center"><img src="docs/media/images/collapse.png" alt="A wall collapses"><br><sub>A wall collapses</sub></td>
</tr>
<tr>
<td align="center"><img src="docs/media/images/knight-and-shield.png" alt="A knight and a raised shield"><br><sub>A knight and a raised shield</sub></td>
<td align="center"><img src="docs/media/images/rival-warning.png" alt="A rival trebuchet marks its target in red"><br><sub>A rival marks its target in red: move!</sub></td>
</tr>
<tr>
<td align="center"><img src="docs/media/images/main-menu.png" alt="Main menu"><br><sub>Main menu</sub></td>
<td align="center"><img src="docs/media/images/campaign.png" alt="Campaign"><br><sub>Campaign</sub></td>
</tr>
</table>

## Requirements

The desktop game only needs the [.NET 10 SDK](https://dotnet.microsoft.com/download). The other
versions are optional:

| Version | Project | MonoGame | Install besides .NET |
|---|---|---|---|
| Desktop (Windows, Linux, macOS) | `src/TrebucketSiege` | DesktopGL 3.8.6.1 | Nothing |
| Browser | `src/TrebucketSiege.Web` | WebGL2 3.8.7-preview.1 (a preview) | `wasm-tools` workload |
| Android 9 or newer | `src/TrebucketSiege.Android` | Android 3.8.6.1 | `android` workload, Android SDK and a JDK |

The commands are in [Build the browser and Android versions](docs/03-how-to/README.md#build-the-browser-and-android-versions).

## Run

```bash
dotnet run --project src/TrebucketSiege
dotnet test
```

The first build restores the MonoGame content tools (`.config/dotnet-tools.json`) and builds the
fonts.

## How to play

| | Keyboard | Mouse | Gamepad | Touch |
|---|---|---|---|---|
| Move | A/D or ←/→ | A/D | Left stick or D-pad | Arrows on the left corner |
| Aim | W/S or ↑/↓ | Pointer | Right stick or D-pad | Drag up or down on the field |
| Charge (hold) and fire (release) | Space | Left button | A or RT | The stone on the right corner |
| Cancel the charge | Q | Right button while charging | B | Slide the finger away from the stone |
| Shield | E or Shift | Right button | X | Shield button |
| Next trebuchet | Tab, or 1 to 3 | Wheel | RB, LB or Y | Tap its card on the bar |
| Pause | Esc | Esc | Start | Button under the bar |
| Fullscreen | F11 or Alt+Enter | — | — | — |
| Screenshot | F2 | — | — | — |
| Record video (needs ffmpeg) | F3 | — | — | — |

The keyboard is the default; change it in **Options**. To win, defeat the **leader** on the
red-tinted tower (hit him, or bring the tower down under him) and clear the archers and rival
trebuchets. You lose if every trebuchet is destroyed or
the king's patience runs out.

Tips: correct from the white mark ("a bit more than last time"); too much power? cancel and keep the stone; fire with one machine while the
other reloads; raise the shield when a knight is close; when the ground turns red, move.

In Debug builds, **F9** wins and **F10** loses the current battle
([details](docs/04-campaign/README.md#debug-mode)).

## Learn from the code

| Chapter | What you will learn |
|---|---|
| [1. Architecture](docs/01-architecture/README.md) | Layers, the "Core doesn't know MonoGame" rule, commands, events, data-driven rules |
| [2. Siege physics](docs/02-siege-physics/README.md) | Exact ballistics, solving a shot, sub-steps, walls that know when to fall |
| [3. How-to recipes](docs/03-how-to/README.md) | Add a screen, a text, a battle, a material, a sound; capture screenshots and video; release |
| [4. Campaign](docs/04-campaign/README.md) | Enemies as questions, fortresses as text maps, balance by simulation |
| [5. Audio](docs/05-audio/README.md) | How sounds and music are synthesized without files |

Rules enforced by the build: warnings are errors, no implicit usings, nullable reference types
and **mandatory XML documentation** for every public member.

## Release

`scripts/publish.ps1` runs the tests and builds a self-contained package per system in
`artifacts/release/<version>/` ([details](docs/03-how-to/README.md#publish-a-release)).

## Contributing and license

Contributions are welcome: see [CONTRIBUTING](CONTRIBUTING.md). The code is under the
[MIT License](LICENSE).

## Credits

Original concept: [Trebucket Siege: Ballistic Warfare in Motion](https://github.com/cpzjunior/project-ideas/tree/main/game-concepts/beginner/trebucket-siege-ballistic-warfare-in-motion),
from the [project-ideas](https://github.com/cpzjunior/project-ideas) repository.

Fonts: [Archivo Black](https://github.com/Omnibus-Type/ArchivoBlack) and Anonymous Pro (Mark
Simonson), both under the SIL Open Font License (see `src/TrebucketSiege/Content/Fonts`). Music
and sound effects: original, generated by the game's code.
