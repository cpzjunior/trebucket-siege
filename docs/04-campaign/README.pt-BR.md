| 🇺🇸 [en](README.md) | 🇧🇷 [pt-BR](README.pt-BR.md) | 🤖 [ai](README.ai.md) |
|---|---|---|

# 4. Campanha

## Todo inimigo faz uma pergunta

Um inimigo é interessante quando obriga a decidir. Cada um tem sua pergunta e sua resposta:

| Inimigo | Pergunta | Resposta |
|---|---|---|
| Arqueiro | Esta distância vale as flechas? | Recue, ou quebre o muro embaixo dele |
| Cavaleiro | Você o viu chegar? | Erga o escudo, ou acerte-o no caminho |
| Trabuco rival | Vai ficar para terminar este tiro? | Saia da marca vermelha |
| O líder | Acertar nele, ou na torre? | Um acerto direto tira 1 ponto; uma queda alta tira mais |
| O rei | Quanto tempo vai pensar? | Um prazo, que também encerra batalhas travadas |

<table>
<tr>
<td align="center"><img src="../media/images/knight-and-shield.png" alt="O cavaleiro contra um escudo erguido"><br><sub>O cavaleiro contra um escudo erguido</sub></td>
<td align="center"><img src="../media/images/rival-warning.png" alt="A marca vermelha de um rival"><br><sub>A marca vermelha de um rival</sub></td>
</tr>
</table>

Detalhes que os mantêm justos:

- O cavaleiro dá **três golpes**, com 0,9 s entre eles, antes da sabotagem. Um escudo erguido depois do
  segundo ainda precisa resistir a três. Ele volta para casa depois de uma sabotagem.
- O rival mira onde você **está** quando começa a carregar. A marca, o som e a carga são o aviso.
- Arqueiros erram mais quanto mais longe estão, e caem com o muro. Um bloco de altura é seguro; dois, não.

## O líder

O alvo já foi a própria torre, marcada por uma bandeira no bloco mais alto. Quando esse bloco quebrava, a
bandeira pulava para outro, e um teste com jogador achou isso frustrante: os olhos perdiam o alvo bem na hora de um
bom acerto. Uma pessoa pode se mover por um motivo, então a bandeira virou um líder que **anda** e nunca pula.

| | |
|---|---|
| Armadura | 3 pontos; o guarda da Paliçada tem 2 |
| Pedra | Um acerto direto ou muito próximo tira 1 ponto e o derruba por 2 s |
| Queda | O primeiro bloco é de graça; cada bloco a mais tira 1 ponto |
| Esquiva | Ele corre nos últimos 0,45 s antes do impacto; o guarda nunca corre |

Enquanto está caído, pedras não o ferem, então a mesma pedra nunca vale duas vezes. Ele pode sobreviver à queda da
torre, e aí é preciso acertá-lo nas ruínas. Quando ele se rende, os cavaleiros voltam para casa.

Há dois jeitos de vencer, de propósito: poucos tiros precisos em um alvo pequeno que se move, ou um ataque paciente
à base da torre. [Este vídeo](../media/videos/video-20261224-234533.mp4) mostra o primeiro jeito: tiros precisos
fazem o duque se render com a torre ainda em pé. O código está em `Core/Units/Leader.cs`.

## Uma ideia nova por fortaleza

| Fortaleza | Novidade | Máquinas | Líder |
|---|---|---|---|
| A Paliçada | Mirar; depois, alternar máquinas | 1, 2 | O Guarda |
| Forte do Rio | Cavaleiros e o escudo; um líder que se esquiva | 2, 2 | O Capitão |
| Castelo da Colina | Pedra e terreno alto | 2, 2 | O Duque |
| Passo dos Ventos | Vento e um trabuco rival | 2, 3 | O Príncipe |
| Cidadela Real | Tudo, atrás de um muro mais grosso | 3, 3 | O Falso Rei |

A primeira batalha tem uma máquina, um arqueiro, uma guia de mira mais longa e cinco minutos. Nela não há
nada a aprender além de mirar. Vencer uma batalha abre a próxima, e o melhor tempo de cada uma é salvo.
**Reiniciar campanha** apaga tudo depois de uma segunda confirmação.

## Balanceamento por simulação

`AutoEngineer` joga pelo jogador com três perfis, que diferem em mira, velocidade de aprendizado, reação,
escudo e esquiva. Cada perfil jogou 400 batalhas por fase:

| Batalha | Fraco | Médio | Forte | Tempo médio (perfil médio) |
|---|---|---|---|---|
| Paliçada I | 100% | 100% | 100% | 19 s |
| Paliçada II | 100% | 100% | 100% | 19 s |
| Forte do Rio I | 100% | 100% | 100% | 29 s |
| Forte do Rio II | 98% | 100% | 100% | 31 s |
| Castelo da Colina I | 88% | 100% | 100% | 51 s |
| Castelo da Colina II | 78% | 100% | 100% | 58 s |
| Passo dos Ventos I | 64% | 92% | 100% | 51 s |
| Passo dos Ventos II | 72% | 98% | 100% | 58 s |
| Cidadela Real I | 25% | 83% | 98% | 63 s |
| Cidadela Real II | 27% | 57% | 83% | 67 s |

Como ler: a primeira fortaleza deve ser fácil de verdade para todos, e a última, difícil até para o perfil
forte. Pessoas são mais lentas que esses perfis, que resolvem a balística por fórmula e só somam um erro,
então os prazos são bem maiores que os tempos médios. A tabela compara as batalhas entre si; ela não prevê
quantas vezes uma pessoa vence.

O que a simulação mudou durante o desenvolvimento:

- Com os primeiros números, os trabucos rivais venciam até o perfil forte em cerca de metade das últimas
  batalhas ou mais. Agora esperam mais entre os tiros e batem menos forte.
- As torres caíam rápido demais para os cavaleiros importarem, então os blocos ficaram mais resistentes.
- Começar mais perto dos muros tornou a última batalha quase impossível para o perfil médio (17%), então o
  rival dela ficou mais lento.
- Um teste com jogador mostrou torres em pé sobre uma perna. Agora os muros precisam de equilíbrio, o que encurtou
  um pouco as batalhas e facilitou a última (de 39% para 48% no perfil médio).
- O líder facilitou as últimas batalhas, então os rivais da Cidadela Real agora atiram com mais frequência.

`BalanceTests` repete uma versão menor disso a cada `dotnet test`. Ele também confere que o engenheiro nunca
vence uma batalha com uma única pedra: desabamentos são divertidos, mas um tiro de sorte não deveria decidir um
cerco. A única exceção é a Paliçada I, em que um tiro rasante perfeito na base vence na hora: 26 de 14.091
combinações de ângulo, força e posição testadas com os inimigos parados.

## Modo de depuração

Em builds Debug, **F9** vence e **F10** perde a batalha atual pelos mesmos eventos de um resultado real,
então o progresso também é salvo. Builds Release não têm essas teclas.
