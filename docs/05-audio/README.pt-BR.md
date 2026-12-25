| 🇺🇸 [en](README.md) | 🇧🇷 [pt-BR](README.pt-BR.md) | 🤖 [ai](README.ai.md) |
|---|---|---|

# 5. Áudio

O jogo não traz **nenhum arquivo de áudio**. Efeitos e música são sintetizados no código quando ele abre.

## Efeitos a partir de osciladores

`ToneGenerator.Generate` desliza uma onda de uma frequência a outra, aplica um envelope (4 ms de ataque
para evitar estalos e depois uma queda linear) e converte para PCM mono de 16 bits.

| Forma de onda | Som | Usada em |
|---|---|---|
| Triangular | Suave e redondo | Trompas, escudo, flechas, menus |
| Ruído | Valores aleatórios, cada um mantido por um ciclo | Pedras, muros quebrando, lançamentos |
| Quadrada | Zumbido | A sabotagem |

No ruído, a "frequência" é quantas vezes o valor aleatório muda. Quanto mais baixa, mais pesado o objeto
parece. Três sons mostram isso:

| Som | Taxa do ruído | Duração | Parece |
|---|---|---|---|
| `WoodBreak` | 1500 → 380 Hz | 0,13 s | Um estalo seco |
| `StoneBreak` | 700 → 120 Hz | 0,20 s | Um bloco |
| `KeepFell` | 180 → 30 Hz | 1,60 s | Uma torre inteira |

A cena toca os efeitos da batalha com uma variação aleatória de ±12% no tom, para que cinco blocos quebrando
não soem como a mesma gravação cinco vezes. Esse acaso nunca toca nas regras.

## A música

`Audio/Music/` descreve a música como dados (`Song`, `Note`) e `SongRenderer` a transforma em amostras: uma
melodia, acordes arpejados, baixo e um tambor suave, depois um filtro passa-baixa e um pico seguro.

`MenuTheme` é uma marcha original de 16 compassos a **92 BPM em Ré dórico**. O dórico é uma escala menor com a
sexta elevada (Si natural em vez de Si bemol), comum em melodias medievais: soa antiga, não triste. O baixo
insiste na fundamental e na quinta, como um bordão. A seção do meio dispensa o tambor.

Limites conferidos por testes: só notas da escala na melodia, nada acima do Sol 5 (784 Hz), compassos
completos e um pico que nunca distorce.

A música toca nos menus e na pausa; as batalhas só têm efeitos, porque os avisos precisam ser ouvidos. Em uma
máquina sem dispositivo de áudio, o jogo fica mudo em vez de falhar.
