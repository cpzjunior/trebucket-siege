| 🇺🇸 [en](README.md) | 🇧🇷 [pt-BR](README.pt-BR.md) | 🤖 [ai](README.ai.md) |
|---|---|---|

# 1. Arquitetura

O jogo tem uma grande regra: **a batalha não sabe que é um videogame**. `Core/` é C# puro, sem
referência ao MonoGame. Não tem teclas, pixels nem sons, então um teste joga um cerco inteiro em
milissegundos.

```mermaid
flowchart LR
    Input -->|SiegeCommand| Core
    Core -->|eventos| Scenes
    Scenes --> Rendering
    Scenes --> Audio
    Settings --> Scenes
    Localization --> Scenes
```

| Pasta | Responsabilidade | Pode usar |
|---|---|---|
| `Core/` | Regras, física, inimigos, campanha | Mais nada |
| `Input/` | Transforma dispositivos em comandos | Core, câmera |
| `Platform/` | O que muda entre desktop, navegador e Android | MonoGame |
| `Rendering/` | Câmera, formas, texto, captura | Core |
| `Scenes/`, `UI/` | Telas e menus | Tudo |
| `Audio/`, `Localization/`, `Settings/` | Sons, textos, arquivos JSON | Pouco ou nada |

Em um sistema de negócio, `Core/` seria a camada de domínio e as cenas seriam a interface. O ganho é
o mesmo: regras que mudam por um só motivo e são testadas sozinhas.

## Um passo do jogo

1. `TrebucketSiegeGame.Update` lê os dispositivos uma vez (`InputState`).
2. `BattleScene` pede um `SiegeCommand` ao controlador.
3. `Battle.Update(1/60 s, comando)` move tudo em uma ordem fixa.
4. A batalha publica eventos; a cena responde com sons, estilhaços e textos.
5. `Draw` lê a batalha e desenha. Desenhar nunca muda a batalha.

## Comandos: todos jogam com as mesmas regras

Teclado, mouse, gamepad, toque, os artilheiros rivais e o engenheiro automático dos testes de balanceamento
produzem um `MachineCommand`:

```csharp
public readonly record struct MachineCommand(
    float Move = 0f, float? AimAngle = null, bool Charge = false,
    bool ToggleShield = false, bool CancelCharge = false);
```

Um comando é um desejo. `Trebuchet.Update` aplica os limites: mover a 95 unidades/s, girar a 55°/s,
não andar enquanto carrega. O mouse pede um ângulo distante e mesmo assim gira na velocidade do
teclado, e os trabucos rivais usam exatamente a mesma classe que os seus.

## Um jogo, várias plataformas

`Platform/IGamePlatform.cs` lista tudo o que muda entre os sistemas: onde ficam os saves, se o
jogo pode fechar, se ele roda em uma janela, quais controles existem. As cenas fazem
perguntas ("posso sair?") e nunca verificam em que sistema estão.

| Projeto | Classe de plataforma | Saves | Fica de fora |
|---|---|---|---|
| `src/TrebucketSiege` | `DesktopPlatform` | Arquivos | — |
| `src/TrebucketSiege.Web` | `WebPlatform` | `localStorage` do navegador | Capturas, "Sair" |
| `src/TrebucketSiege.Android` | `AndroidPlatform` | Arquivos do aplicativo | Capturas, opções de janela |

Os projetos web e Android incluem os arquivos do projeto de desktop, em vez de referenciar uma
biblioteca, porque cada um compila com um pacote diferente do MonoGame.

O toque usa a mesma ordem. `SiegeTouch` transforma dedos em um `SiegeCommand` e não sabe nada de batalhas: um
arraste pede um ângulo, como faz o mouse, e a máquina continua girando na velocidade dela.

## Eventos: a batalha fala, os outros escutam

`Battle` publica fatos como `WallCollapsed` ou `KnightRepelled` em um `EventBus`. A cena se inscreve em
`Enter` e cancela as inscrições em `Exit`. Dar um som a um evento nunca toca nas regras.

## Regras são dados

`BattleRules` é um record com todo número que muda entre batalhas, e `BattleCatalog` é uma lista. Uma
batalha nova é uma entrada nova; uma dificuldade é uma expressão `with`:

```csharp
return rules with { ArcherError = rules.ArcherError / pressure, ... };
```

## Coordenadas

No `Core/`, **o Y cresce para cima**, então as fórmulas são as do livro de física. Na tela, o Y cresce
para baixo. `SiegeCamera` é a única classe que conhece os dois: `telaY = 606 - mundoY * 0.72`. O campo
tem 2700 unidades de largura e a câmera mostra 1778; a faixa no alto mostra o resto.

## Batalhas repetíveis

Tudo que é aleatório vem de um único `Random` com semente, e o vento é uma função pura do tempo. A mesma
semente com os mesmos comandos repete a mesma batalha, e um teste confere isso. É o que torna possível o
balanceamento por simulação ([capítulo 4](../04-campaign/README.pt-BR.md)).

## Dados salvos

`settings.json` e `campaign.json` ficam na pasta de dados do usuário (`%APPDATA%\TrebucketSiege` no
Windows, `~/.config/TrebucketSiege` no Linux). Cada objeto corrige valores impossíveis depois de carregar
(`Sanitize`), então um arquivo estragado nunca impede o jogo de abrir. A campanha é só uma lista de
melhores tempos: o tamanho dela diz quantas batalhas foram vencidas.

Se a pasta de dados não existir ou não aceitar gravação, `SaveFolder` tenta a pasta do usuário e depois
uma temporária, e nesse último caso o jogo mostra um aviso.
