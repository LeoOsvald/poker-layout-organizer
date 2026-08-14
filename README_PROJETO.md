# PokerLayout Pro — projeto-fonte

Este pacote contém a solução Visual Studio completa do PokerLayout Pro, incluindo o arquivo `PokerLayoutPro.sln`, o projeto `.csproj`, código C#/WPF, XAML, modelos, providers, scanner, organizador de janelas e persistência local.

## Abrir no Visual Studio

Extraia o ZIP e abra `PokerLayoutPro.sln` no Visual Studio 2022 ou posterior com o workload **Desenvolvimento para Desktop com .NET** instalado. Depois, selecione `PokerLayoutPro` como projeto de inicialização e execute com `F5` ou `Ctrl+F5`.

## Compilar sem abrir o Visual Studio

No Windows com o .NET 8 SDK instalado, abra um PowerShell na pasta do projeto e execute:

```powershell
dotnet restore PokerLayoutPro.sln
dotnet build PokerLayoutPro.sln -c Release -p:EnableWindowsTargeting=true
```

O executável será gerado em:

```text
PokerLayoutPro/bin/Release/net8.0-windows/PokerLayoutPro.exe
```

Para publicar uma versão autocontida para Windows x64:

```powershell
dotnet publish PokerLayoutPro.csproj -c Release -r win-x64 --self-contained true -p:EnableWindowsTargeting=true -o publish
```

## Observações

O programa apenas detecta e reposiciona janelas reais por APIs do Windows. Ele não automatiza cliques, apostas, leitura de cartas ou qualquer ação dentro das mesas.

Todos os providers usam uma validação estrutural comum. No CoinPoker, o processo `CoinPoker` é o sinal primário: o título da mesa pode ser arbitrário, vazio ou até exatamente `CoinPoker`, e apenas janelas administrativas com sinais inequívocos são excluídas. Nos demais sites, processo e título são combinados com acrônimos e palavras-chave de poker (`NLHE`, `PLO`, `Omaha`, `Hold'em`, `No Limit`, `Pot Limit`) e sinais de blinds, valores, buy-in, chips, número de mesa ou play money. A aplicação também inclui o botão **Diagnóstico**, que grava os metadados das janelas em `logs/scan-debug-*.log` quando necessário.
