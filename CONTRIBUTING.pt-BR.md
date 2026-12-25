| 🇺🇸 [en](CONTRIBUTING.md) | 🇧🇷 [pt-BR](CONTRIBUTING.pt-BR.md) | 🤖 [ai](CONTRIBUTING.ai.md) |
|---|---|---|

# Contribuindo

Contribuições para o Trebucket Siege são bem-vindas. O código foi feito para ser lido tanto quanto jogado,
então código mais claro e explicações melhores valem tanto quanto recursos novos.

## Issues

Para um bug, informe a versão do jogo (no menu principal), sistema operacional, controles, batalha, passos, o
que aconteceu e o que você esperava. Para uma ideia, explique como ela muda o jeito de jogar.

## Pull requests

Mantenha o foco e explique o porquê. Abra uma issue antes de mudanças grandes, como um modo ou inimigo novo.
Antes de abrir um pull request:

* Rode `dotnet build` e `dotnet test`. Avisos são erros.
* Jogue a mudança: testes não mostram se algo é divertido.

## Regras de código

* Mantenha `Core/` sem MonoGame e comunique por eventos.
* Documente todo membro público com `/// <summary>` e escreva todos os `using`.
* Escreva comentários em inglês que expliquem o porquê, não só o quê.
* Teste mudanças em `Core/` e justifique mudanças de balanceamento com taxas de vitória simuladas
  ([como](docs/04-campaign/README.pt-BR.md#balanceamento-por-simulação)).
* Adicione textos novos aos cinco arquivos de idioma, só com caracteres Latin-1.
* Atualize os docs em inglês, pt-BR e ai. Se não puder traduzir, diga isso no pull request.

## Recursos artísticos

A arte é feita de formas e o áudio é sintetizado. Não adicione imagens, sons ou fontes que você não tenha o
direito de compartilhar.

## Licença

Ao contribuir, você concorda que suas contribuições sejam distribuídas sob a [Licença MIT](LICENSE).
