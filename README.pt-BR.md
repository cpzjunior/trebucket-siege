| 🇺🇸 [en](README.md) | 🇧🇷 [pt-BR](README.pt-BR.md) | 🤖 [ai](README.ai.md) |
|---|---|---|

# Trebucket Siege: Ballistic Warfare in Motion

Um jogo de ação e cerco feito com MonoGame (C#/.NET). Você é o chefe dos engenheiros de um rei
ambicioso: mova seus trabucos, calcule o tiro, derrube a torre principal e sobreviva aos
arqueiros, cavaleiros e trabucos rivais que respondem.

Este é um **jogo didático**, criado com a skill
[create-didactic-monogame](https://github.com/cpzjunior/skills/tree/main/game-development/create-didactic-monogame):
o código é todo documentado, e a [documentação](#aprenda-com-o-código) explica como e por que ele
foi feito assim.

## Recursos

- **Trabucos móveis:** comande até três máquinas em tempo real. Carregar um tiro prende a máquina
  no lugar, então cada pedra é um pequeno risco.
- **Balística de verdade:** velocidade, ângulo, gravidade e vento. A guia de mira mostra só o
  início do caminho, e uma marca branca lembra a força do último tiro.
- **Muros que caem:** os blocos se sustentam. Quebre a base e o que está em cima desaba, ferindo o
  que estiver embaixo.
- **Um inimigo que responde:** arqueiros atiram das muralhas, cavaleiros saem para sabotar e
  trabucos rivais marcam o alvo antes de atirar.
- **Escudos:** um escudo erguido absorve golpes e repele cavaleiros, mas se desgasta e prende você
  no lugar.
- **Campanha:** cinco fortalezas, dez batalhas. Cada fortaleza traz algo novo: arqueiros,
  cavaleiros, pedra em terreno alto, vento com um rival e, por fim, tudo junto.
- **Batalha rápida:** escolha fortaleza, dificuldade, número de trabucos e vento.
- **Opções:** 5 idiomas (English, Português, Español, Italiano, Deutsch); três volumes; teclado,
  mouse ou gamepad; tela cheia; 4 temas de cores; efeitos de movimento ligados ou não.
- **Sem arquivos de arte ou som:** tudo é desenhado com formas e sintetizado no código.

## Imagens

<table>
<tr>
<td align="center"><img src="docs/media/images/aim-guide.png" alt="Carregando um tiro na Cidadela Real"><br><sub>Carregando um tiro na Cidadela Real</sub></td>
<td align="center"><img src="docs/media/images/collapse.png" alt="Um muro desaba"><br><sub>Um muro desaba</sub></td>
</tr>
<tr>
<td align="center"><img src="docs/media/images/knight-and-shield.png" alt="Um cavaleiro e um escudo erguido"><br><sub>Um cavaleiro e um escudo erguido</sub></td>
<td align="center"><img src="docs/media/images/rival-warning.png" alt="Um trabuco rival marca o alvo em vermelho"><br><sub>Um rival marca o alvo em vermelho: saia daí!</sub></td>
</tr>
<tr>
<td align="center"><img src="docs/media/images/main-menu.png" alt="Menu principal"><br><sub>Menu principal</sub></td>
<td align="center"><img src="docs/media/images/campaign.png" alt="Campanha"><br><sub>Campanha</sub></td>
</tr>
</table>

## Requisitos

- [SDK do .NET 10](https://dotnet.microsoft.com/download)
- Windows, Linux ou macOS (MonoGame DesktopGL)

## Executar

```bash
dotnet run --project src/TrebucketSiege
dotnet test
```

O primeiro build restaura as ferramentas de conteúdo do MonoGame (`.config/dotnet-tools.json`) e
compila as fontes.

## Como jogar

| | Teclado | Mouse | Gamepad |
|---|---|---|---|
| Mover | A/D ou ←/→ | A/D | Analógico esquerdo ou direcional |
| Mirar | W/S ou ↑/↓ | Ponteiro | Analógico direito ou direcional |
| Carregar (segurar) e atirar (soltar) | Espaço | Botão esquerdo | A ou RT |
| Escudo | E ou Shift | Botão direito | X |
| Próximo trabuco | Tab, ou 1 a 3 | Roda | RB, LB ou Y |
| Pausa | Esc | Esc | Start |
| Tela cheia | F11 ou Alt+Enter | — | — |
| Captura de tela | F2 | — | — |
| Gravar vídeo (precisa do ffmpeg) | F3 | — | — |

O teclado é o padrão; mude em **Opções**. Para vencer, derrube a **torre avermelhada** e elimine os
arqueiros e trabucos rivais. Você perde se todos os trabucos forem destruídos ou se a paciência do
rei acabar.

Dicas: corrija a partir da marca branca ("um pouco mais que da última vez"); atire com uma máquina
enquanto a outra recarrega; erga o escudo quando um cavaleiro estiver perto; quando o chão ficar
vermelho, saia.

Em builds Debug, **F9** vence e **F10** perde a batalha atual
([detalhes](docs/04-campaign/README.pt-BR.md#modo-de-depuração)).

## Aprenda com o código

| Capítulo | O que você vai aprender |
|---|---|
| [1. Arquitetura](docs/01-architecture/README.pt-BR.md) | Camadas, a regra "o Core não conhece o MonoGame", comandos, eventos, regras como dados |
| [2. Física do cerco](docs/02-siege-physics/README.pt-BR.md) | Balística exata, como resolver um tiro, subpassos, muros que sabem quando cair |
| [3. Receitas](docs/03-how-to/README.pt-BR.md) | Adicionar tela, texto, batalha, material, som; capturar imagens e vídeo; publicar |
| [4. Campanha](docs/04-campaign/README.pt-BR.md) | Inimigos como perguntas, fortalezas como mapas de texto, balanceamento por simulação |
| [5. Áudio](docs/05-audio/README.pt-BR.md) | Como sons e música são sintetizados sem arquivos |

Regras impostas pelo build: avisos são erros, sem usings implícitos, tipos de referência anuláveis e
**documentação XML obrigatória** em todo membro público.

## Publicação

`scripts/publish.ps1` roda os testes e gera um zip independente por sistema em
`artifacts/release/<versão>/` ([detalhes](docs/03-how-to/README.pt-BR.md#publicar-uma-versão)).

## Contribuição e licença

Contribuições são bem-vindas: veja [CONTRIBUTING](CONTRIBUTING.pt-BR.md). O código usa a
[Licença MIT](LICENSE).

## Créditos

Conceito original: [Trebucket Siege: Ballistic Warfare in Motion](https://github.com/cpzjunior/project-ideas/tree/main/game-concepts/beginner/trebucket-siege-ballistic-warfare-in-motion),
do repositório [project-ideas](https://github.com/cpzjunior/project-ideas).

Fontes: [Archivo Black](https://github.com/Omnibus-Type/ArchivoBlack) e Anonymous Pro (Mark
Simonson), ambas sob a SIL Open Font License (veja `src/TrebucketSiege/Content/Fonts`). Música e
efeitos sonoros: originais, gerados pelo código do jogo.
