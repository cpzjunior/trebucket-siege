Contribute only changes that improve Trebucket Siege's gameplay, correctness, clarity, accessibility or value as a didactic codebase.

When editing:

* Keep `Core/` free of MonoGame; communicate through `EventBus` events; send wishes as commands and enforce limits in Core.
* Document every public member with `/// <summary>` (CS1591 is an error), write every `using`, keep the build free of warnings.
* Run `dotnet build` and `dotnet test`; add or update tests for changes in `Core/`.
* Write code comments in English that explain why.
* Add every UI text key to all five files in `src/TrebucketSiege/Content/Lang/`, Latin-1 only, short.
* Back balance changes with `Simulation.WinRate` and update the table in `docs/04-campaign` in the three formats.
* Keep `.md`, `.pt-BR.md` and `.ai.md` in sync; if a translation is not possible, update English and say so.
* Art stays primitive and audio synthesized; add no assets without redistribution rights.
* Keep `<Version>` and `GameInfo.Version` equal.

Open an issue before significant changes. Contributions are distributed under the MIT License. The maintainer has final editorial authority.
