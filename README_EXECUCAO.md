# PokerLayout Pro

Aplicativo Windows em .NET 8/WPF para organizar janelas reais de mesas de poker por layouts desenhados livremente. O programa apenas enumera e reposiciona janelas; não executa cliques, apostas, leitura de cartas ou qualquer ação de jogo.

## Execução

1. Extraia o conteúdo do pacote ZIP em uma pasta local do Windows.
2. Execute `PokerLayoutPro.exe`.
3. Crie ou selecione um layout, ajuste os slots no editor visual e clique em **Salvar layout**.
4. Abra as mesas de poker. O scanner em segundo plano detectará as janelas e aplicará automaticamente o layout salvo quando houver mesas novas ou um layout atualizado.
5. Para alterar o posicionamento, ajuste os slots, salve novamente e deixe o aplicativo aplicar a nova configuração automaticamente.

O pacote inclui `portable.flag`, portanto `layouts.json`, `state.json` e a pasta `logs` ficam ao lado do executável. O serviço automático funciona enquanto o PokerLayout Pro estiver aberto e apenas reposiciona janelas; ele não envia cliques, apostas nem comandos para dentro das mesas.

## Diagnóstico CoinPoker

Se as mesas CoinPoker não aparecerem, deixe as mesas abertas e clique em **Diagnóstico**. O programa gravará um arquivo semelhante a `logs/scan-debug-AAAA-MM-DD-HHMMSS.log` contendo, para cada janela visível, título, processo, PID, classe, posição, dimensões, estado e providers que reconheceram aquela janela.

A detecção CoinPoker usa o processo `CoinPoker` como critério primário. Como todas as mesas podem compartilhar esse processo e alguns títulos podem ser arbitrários ou vazios, o título não é obrigatório e nem mesmo o título exato `CoinPoker` é usado para descartar a janela. O provider bloqueia somente janelas administrativas que contenham sinais inequívocos como lobby, launcher, login, cashier ou configurações. Há também um fallback por acrônimos e estrutura de jogo para versões que hospedam as mesas em processo genérico.

Para um diagnóstico preciso, envie o arquivo `scan-debug-*.log` gerado com as mesas CoinPoker abertas. Não é necessário enviar `state.json` ou `layouts.json`.

## Dados locais

Sem `portable.flag`, os dados ficam em `%LOCALAPPDATA%\\PokerLayoutPro`. Neste pacote portátil, eles ficam na pasta do executável.
