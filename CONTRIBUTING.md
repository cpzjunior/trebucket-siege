| 🇺🇸 [en](CONTRIBUTING.md) | 🇧🇷 [pt-BR](CONTRIBUTING.pt-BR.md) | 🤖 [ai](CONTRIBUTING.ai.md) |
|---|---|---|

# Contributing

Contributions to Trebucket Siege are welcome. The code is meant to be read as much as played, so
clearer code and better explanations count as much as features.

## Issues

For a bug, tell the game version (on the main menu), operating system, controls, battle, steps, what
happened and what you expected. For an idea, explain how it changes the way the game is played.

## Pull requests

Keep them focused and explain why. Open an issue first for big changes, such as a new mode or
enemy. Before opening one:

* Run `dotnet build` and `dotnet test`. Warnings are errors.
* Play the change: tests do not show whether something is fun.

## Code guidelines

* Keep `Core/` free of MonoGame and communicate through events.
* Document every public member with `/// <summary>` and write every `using`.
* Write comments in English that explain why, not only what.
* Test changes in `Core/`, and back balance changes with simulated win rates
  ([how](docs/04-campaign/README.md#balance-by-simulation)).
* Add new texts to the five language files, with Latin-1 characters only.
* Update the docs in English, pt-BR and ai. If you cannot translate, say so in the pull request.

## Assets

Art is made of shapes and audio is synthesized. Do not add images, sounds or fonts you do not have
the right to share.

## License

By contributing, you agree that your contributions are distributed under the [MIT License](LICENSE).
