| 🇺🇸 [en](README.md) | 🇧🇷 [pt-BR](README.pt-BR.md) | 🤖 [ai](README.ai.md) |
|---|---|---|

# 3. Receitas

A maioria das mudanças toca poucos arquivos conhecidos. Rode `dotnet test` no fim de cada receita.

## Adicionar uma tela

1. Crie em `Scenes/` uma classe que derive de `Scene`.
2. Monte um `Menu` no construtor.
3. No `Update`, chame `_menu.Update(Input, Services.Audio)`; no `Draw`, desenhe `Services.Backdrop` e
   depois `_menu.Draw(renderer)`.
4. Abra com `Services.Scenes.Switch(new MyScene(Services))`.

## Adicionar um texto traduzido

1. Adicione a chave a **todos** os arquivos de `src/TrebucketSiege/Content/Lang/` (en, pt-BR, es, it,
   de).
2. Use `Text.Get("minha.chave")`, ou `Text.Format("minha.chave", valor)` para textos com `{0}`.
3. Os testes falham com chaves ausentes, chaves montadas a partir de enums, marcadores diferentes e
   caracteres fora do Latin-1.

Mantenha curtos os textos de menu: as linhas têm largura fixa. Use `Renderer.DrawWrapped` nos longos.

## Adicionar um idioma

Copie `en.json`, traduza e registre o idioma em `Localization/LanguageCatalog.cs`. Alfabetos fora do
Latin-1 também precisam de novas regiões nos arquivos `.spritefont` e de uma fonte que os tenha.

## Adicionar uma opção

1. Adicione uma propriedade a `Settings/GameSettings.cs` e confira-a em `Sanitize`.
2. Adicione a `Scenes/GameServices.cs` um método que muda, aplica e salva.
3. Adicione uma linha a `Scenes/OptionsScene.cs` e traduza o rótulo.

## Adicionar uma batalha

Adicione uma entrada a `Core/Campaign/BattleCatalog.cs`. A fortaleza é um desenho:

```csharp
new BattleDefinition(FortressId.HillCastle, 3, Terrain.Hill(120f),
    new BattleRules { Machines = 2, Knights = 5 }, new[]
    {
        ".a....SSS",
        ".sss..SSS",
        ".s.s..SSS",
    }),
```

| Símbolo | Significado |
|---|---|
| `w`, `s` | Bloco de madeira ou de pedra |
| `W`, `S` | O mesmo, como parte da torre principal, onde o líder anda |
| `a` | Arqueiro, em pé sobre o bloco de baixo |
| `r` | Centro de um trabuco rival (só na última linha) |
| `.` | Vazio |

Depois traduza `briefing.HillCastle.3`. Os testes conferem que a fortaleza fica em pé sozinha, que cabe no
campo e que os arqueiros têm chão. `Every_fortress_has_two_battles_in_order` espera duas batalhas por
fortaleza: atualize-o, e também `BattleText.Name`, se criar uma terceira.

## Adicionar uma fortaleza

1. Adicione um valor a `FortressId` e suas batalhas a `BattleCatalog`.
2. Dê cores a ela em `Rendering/FortressPalette.cs`.
3. Dê roupa e chapéu ao líder em `BattleArt.DrawLeader` e `DrawHeadgear`.
4. Traduza `fortress.{Nome}`, `fortress.{Nome}.help`, `leader.{Nome}` e as falas do rei.

## Adicionar um material

1. Adicione um valor a `Material` e seus números em `MaterialSpec.Of` (`Core/Fortress.cs`).
2. Dê uma letra a ele em `FortressLayout.Parse`.
3. Desenhe-o em `BattleArt.DrawBlock` e escolha o som em `BattleScene.OnBlockBroken`.

## Mudar a dificuldade

Mude os números da batalha em `BattleCatalog` ou os padrões em `BattleRules` e rode os testes:
`BalanceTests` simula centenas de batalhas e reclama se a primeira fortaleza deixar de ser fácil ou se a
última ficar impossível. `Simulation.WinRate` dá os números.

## Adicionar um som

1. Adicione um valor a `SoundCue` e sua receita no construtor de `AudioService`.
2. Toque-o em uma cena, em geral no tratador de um evento.

## Capturar imagens e gravar vídeos

- **F2** salva um PNG de 1280x720 em `Imagens/Trebucket Siege/`.
- **F3** começa e para um MP4 em `Vídeos/Trebucket Siege/`. Precisa do [ffmpeg](https://ffmpeg.org) no
  `PATH` (`winget install Gyan.FFmpeg` no Windows; depois, reabra o terminal e a IDE).

As mensagens e o ponto vermelho de gravação são desenhados fora da imagem capturada. Pare com F3 ou
fechando a janela: matar o processo, como faz o botão Stop do depurador, pode deixar um arquivo quebrado.
Os vídeos não têm som, porque o MonoGame não expõe o áudio mixado; para um trailer com som, use o
[OBS Studio](https://obsproject.com). O código está em `Rendering/FrameCapture.cs`.

## Gerar as versões de navegador e Android

As duas compilam os mesmos arquivos do jogo de desktop; cada projeto só acrescenta um ponto de
entrada e uma classe de plataforma. Elas não estão na solution, porque precisam de ferramentas
extras e o jogo de desktop não.

### Navegador

**Usa:** o projeto `src/TrebucketSiege.Web`, o .NET compilado para WebAssembly e uma prévia do
MonoGame, a primeira com suporte à web.

**Instale**, só uma vez (o `dotnet-serve` é um pequeno servidor web para testar):

```bash
dotnet workload restore src/TrebucketSiege.Web/TrebucketSiege.Web.csproj
dotnet tool install -g dotnet-serve
```

**Gere e teste:**

```bash
dotnet publish src/TrebucketSiege.Web -c Release -o artifacts/web
dotnet serve -d artifacts/web/wwwroot -p 8080
```

Abra `http://localhost:8080`. Abrir o `index.html` direto do disco não funciona. Para publicar,
envie o conteúdo de `artifacts/web/wwwroot` para o itch.io ou o GitHub Pages como está. Os saves
ficam no navegador do jogador.

### Android

**Usa:** o projeto `src/TrebucketSiege.Android`, o MonoGame estável, o Android SDK e um JDK. O Visual
Studio não é necessário.

**Instale**, só uma vez. O segundo comando baixa o Android SDK e o JDK para `C:\android` e aceita
as licenças do Android; os dois últimos dizem ao build onde eles estão. No Linux e no macOS, troque
as pastas e defina as duas variáveis no seu shell.

```powershell
dotnet workload install android
dotnet build src/TrebucketSiege.Android -t:InstallAndroidDependencies -f net10.0-android "-p:AndroidSdkDirectory=C:\android\sdk" "-p:JavaSdkDirectory=C:\android\jdk" -p:AcceptAndroidSDKLicenses=True
[Environment]::SetEnvironmentVariable('ANDROID_HOME', 'C:\android\sdk', 'User')
[Environment]::SetEnvironmentVariable('JAVA_HOME', 'C:\android\jdk', 'User')
```

Depois, abra um novo terminal. Se você usa o Visual Studio, a carga de trabalho "Desenvolvimento de
interface do usuário de aplicativo multiplataforma do .NET" substitui este passo.

**Gere e teste**, com um celular conectado (depuração USB ligada) ou um emulador aberto:

```bash
dotnet build src/TrebucketSiege.Android -t:Run
```

Para ter um `.apk` e copiar para o celular, use `./scripts/publish.ps1 -Android`
([Publicar uma versão](#publicar-uma-versão)).

Para atender outro sistema, implemente `Platform/IGamePlatform.cs` em um projeto como esses.

## Publicar uma versão

`scripts/publish.ps1` gera os pacotes que os jogadores baixam. Ele roda no PowerShell 7.4+
(Windows, Linux ou macOS):

1. Mude a versão em **dois** lugares: `<Version>` no `TrebucketSiege.csproj` e
   `GameInfo.Version` (mostrada no menu). O script para se os dois não baterem.
2. Rode `./scripts/publish.ps1` na raiz do repositório. Ele roda os testes, publica um build
   Release autocontido por sistema (o jogador não precisa do .NET) e empacota cada um em
   `artifacts/release/<versão>/`.
3. Crie a tag `v<versão>` (por exemplo `v1.1.0`) no GitHub e anexe os pacotes na release.

O padrão são todos os sistemas desktop que o MonoGame suporta: Windows, Linux e macOS, cada um
em x64 e ARM64. Escolha menos com `-Runtimes win-x64, linux-x64`. Builds Release não têm as
teclas de debug (F9/F10). Os pacotes de Windows são `.zip`; os de Linux e macOS são `.tar.gz`,
que guarda a permissão de executar o jogo. O build de macOS não é notarizado pela Apple, então
na primeira abertura o jogador precisa autorizá-lo nos ajustes de privacidade e segurança do
sistema.

O script vem da skill e encontra sozinho o projeto, o nome e a versão. `-Web` acrescenta a
versão de navegador em `.zip` e `-Android` acrescenta um `.apk`, assinado com a chave de debug
do computador que o gera: o celular só atualiza o jogo se o `.apk` novo tiver a mesma chave.
