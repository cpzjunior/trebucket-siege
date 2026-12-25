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
| O rei | Quanto tempo vai pensar? | Um prazo, que também encerra batalhas travadas |

Detalhes que os mantêm justos:

- O cavaleiro dá **três golpes**, com 0,9 s entre eles, antes da sabotagem. Um escudo erguido depois do
  segundo ainda precisa resistir a três. Ele volta para casa depois de uma sabotagem.
- O rival mira onde você **está** quando começa a carregar. A marca, o som e a carga são o aviso.
- Arqueiros erram mais quanto mais longe estão, e caem com o muro. Um bloco de altura é seguro; dois, não.

## Uma ideia nova por fortaleza

| Fortaleza | Novidade | Máquinas |
|---|---|---|
| A Paliçada | Mirar; depois, alternar máquinas | 1, 2 |
| Forte do Rio | Cavaleiros e o escudo | 2, 2 |
| Castelo da Colina | Pedra e terreno alto | 2, 2 |
| Passo dos Ventos | Vento e um trabuco rival | 2, 3 |
| Cidadela Real | Tudo, atrás de um muro mais grosso | 3, 3 |

A primeira batalha tem uma máquina, um arqueiro, uma guia de mira mais longa e cinco minutos. Nela não há
nada a aprender além de mirar. Vencer uma batalha abre a próxima, e o melhor tempo de cada uma é salvo.
**Reiniciar campanha** apaga tudo depois de uma segunda confirmação.

## Balanceamento por simulação

`AutoEngineer` joga pelo jogador com três perfis, que diferem em mira, velocidade de aprendizado, reação,
escudo e esquiva. Cada perfil jogou 400 batalhas por fase:

| Batalha | Fraco | Médio | Forte | Tempo médio (perfil médio) |
|---|---|---|---|---|
| Paliçada I | 100% | 100% | 100% | 27 s |
| Paliçada II | 100% | 100% | 100% | 26 s |
| Forte do Rio I | 100% | 100% | 100% | 32 s |
| Forte do Rio II | 96% | 100% | 100% | 42 s |
| Castelo da Colina I | 80% | 100% | 100% | 60 s |
| Castelo da Colina II | 65% | 100% | 100% | 75 s |
| Passo dos Ventos I | 56% | 94% | 99% | 53 s |
| Passo dos Ventos II | 53% | 97% | 100% | 68 s |
| Cidadela Real I | 16% | 79% | 100% | 76 s |
| Cidadela Real II | 16% | 39% | 77% | 86 s |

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

`BalanceTests` repete uma versão menor disso a cada `dotnet test`. Ele também confere que nenhuma batalha é
vencida com menos de três pedras: desabamentos são divertidos, mas um tiro de sorte não pode decidir um
cerco.

## Modo de depuração

Em builds Debug, **F9** vence e **F10** perde a batalha atual pelos mesmos eventos de um resultado real,
então o progresso também é salvo. Builds Release não têm essas teclas.
