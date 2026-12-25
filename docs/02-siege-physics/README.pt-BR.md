| 🇺🇸 [en](README.md) | 🇧🇷 [pt-BR](README.pt-BR.md) | 🤖 [ai](README.ai.md) |
|---|---|---|

# 2. Física do cerco

## O laço do jogo

O jogo roda a 60 passos fixos por segundo. Um quadro lento é limitado a 1/30 s, então um engasgo atrasa
a batalha por um instante em vez de fazer as pedras saltarem.

## Voo exato

Uma pedra tem aceleração constante: gravidade (600 unidades/s²) para baixo e vento para o lado. Nesse
caso, a fórmula abaixo não é uma aproximação, é a solução, e o tamanho do passo não importa:

```csharp
position += velocity * seconds + acceleration * (0.5f * seconds * seconds);
velocity += acceleration * seconds;
```

A guia de mira avança 0,07 s por vez e a pedra 0,004 s, e as duas traçam a mesma curva.

**Exemplo com números.** Força total (1200 unidades/s) a 45° sem vento:

- tempo no ar: `2 · 1200 · sen 45° / 600 ≈ 2,83 s`;
- alcance: `1200² · sen 90° / 600 = 2400 unidades`, quase o campo inteiro.

## Resolvendo um tiro

A IA escolhe um ângulo e precisa da velocidade. Os dois eixos compartilham o mesmo tempo `t`:

```
dx = v·cos·t + w·t²/2
dy = v·sen·t − g·t²/2
```

Isole `v·t` na primeira, substitua na segunda, e só sobra `t²`:

```
t² = (dx·tan − dy) / ((g + w·tan) / 2)
```

`Ballistics.SolveSpeed` é essa fórmula, sem busca e sem laço. Se `t²` for negativo, o alvo está acima da
linha de tiro. Os arqueiros têm o problema oposto (velocidade fixa, ângulo livre), resolvido por
`SolveDirectShot` com a equação clássica do alcance.

## Subpassos

A 1200 unidades/s, uma pedra anda 20 unidades por passo, mas seu raio é 14: ela poderia pular o canto de
um bloco. `Battle` divide cada passo em quatro, então ela anda 5 unidades por vez e nunca pula nada. Um
teste atira com força total em um muro de um bloco de espessura para provar.

## Muros que sabem quando cair

Um motor de corpos rígidos simularia o contato entre cada par de blocos, e pilhas altas tremeriam. Este
jogo faz duas perguntas mais simples, em `Fortress.DetachUnsupported`.

![Um muro desaba no Castelo da Colina](../media/images/collapse.png)

**1. Existe um caminho curto deste bloco até o chão?**

- Subir a partir de um bloco apoiado é grátis.
- Andar para o lado custa 1, e só 2 são permitidos (`MaxOverhang`).

`ComputeOverhang` responde com uma busca em largura em que os passos grátis vão para o início da fila
(uma "0-1 BFS"). Blocos além do limite caem:

```
s s s s s s s    →    . s s s s s .   as pontas estão a 3 passos da coluna: elas caem
. . . s . . .         . . . s . . .
```

**2. O que está sobre esta linha tem equilíbrio, e a linha aguenta o peso?**

Um caminho não basta: só com a primeira regra, uma torre de três blocos de largura ficava em pé sobre uma
perna. Por isso, `DetachUnbalanced` corta a fortaleza acima de cada linha. Cada parte conectada sobre o corte
se apoia nos seus **pés**, os blocos logo abaixo dela:

- se o centro de massa não está sobre os pés, a parte tomba para aquele lado;
- se há mais de 9 blocos por pé (`MaxLoad`), os pés cedem.

**Exemplo com números.** A torre da primeira batalha tem 3 blocos de largura e 5 de altura, então 12 blocos se
apoiam na base. O centro de massa fica a 1,5 bloco da borda esquerda.

| Base restante | Os pés cobrem | Blocos por pé | Resultado |
|---|---|---|---|
| `. S S` | 1 a 3 | 6 | 1,5 está dentro: fica em pé |
| `. . S` | 2 a 3 | 12 | 1,5 está fora: tomba para a esquerda |
| `. S .` | 1 a 2 | 12 | Equilibrada, mas pesada demais: desaba |

Uma queda pode deixar outra coisa sem apoio, então as duas regras se repetem até nada mudar. A torre principal
e os muros são construções separadas: encostam, mas nunca se sustentam. Senão, um pequeno muro lateral poderia
manter uma torre no ar.

Blocos soltos viram `FallingBlock`. Eles voam com parte do impulso da pedra e, quando uma parte tomba, os mais
altos vão mais rápido, como uma árvore caindo. Cada bloco se quebra onde cai, ferindo o bloco de baixo. Isso
pode causar outra queda: uma reação em cadeia a partir de poucas regras pequenas.

O preço da simplificação: blocos soltos nunca se empilham como obstáculos sólidos. Os escombros no chão
são só decoração.

## O que um impacto faz

1. O dano é `100 × velocidade / 850`, limitado entre 0,35 e 1,35 vezes. Pedras rápidas batem mais forte.
2. O bloco atingido recebe tudo, e os vizinhos a até 62 unidades recebem 45%.
3. Se o bloco quebra, a pedra segue com metade da velocidade. Senão, ela para.
4. O que perdeu o apoio ou o equilíbrio cai.

Madeira tem 75 de vida e quebra com um bom tiro; pedra tem 170 e precisa de dois ou três.

O líder na torre principal também cai quando seu chão quebra. Um bloco de altura é seguro, e cada bloco a mais
custa um ponto de armadura, então uma torre alta que desaba o derrota sozinha. O jogo anuncia a queda da torre
quando restam 35% dela ou menos.

## Vento

O vento é a soma de duas ondas senoidais com períodos sem relação entre si, de cerca de 57 s e 22 s. Ele
varia devagar e parece aleatório, mas é uma função pura do tempo de batalha. Ele desvia pedras, mas não
flechas, para que os arqueiros continuem fáceis de ler.
