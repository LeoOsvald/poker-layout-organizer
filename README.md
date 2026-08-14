# PokerLayout Pro

O **PokerLayout Pro** é um organizador de janelas de mesas de poker para Windows, inspirado em organizadores visuais como o Jurojin. O aplicativo gerencia apenas posição, tamanho e agrupamento de janelas; ele não automatiza ações dentro do poker.

> O projeto não clica em botões de jogo, não aposta, não lê cartas, stacks ou HUDs e não toma decisões de jogo.

## Funcionalidades atuais

| Área | Implementação |
|---|---|
| Plataforma | .NET 8, C#, WPF e Windows Desktop |
| Editor | Canvas visual com controles embutidos em cada mesa |
| Posição | Pos X e Pos Y livres, inclusive valores negativos |
| Dimensão | Largura e altura editáveis por campos ou redimensionamento visual |
| Sobreposição | Permitida; mesas podem ocupar a mesma área |
| Duplicação | Botões dentro da mesa para duplicar acima, abaixo, à esquerda ou à direita |
| Bloqueio | Opção para bloquear largura e altura individualmente |
| Layouts | Apenas layouts criados e salvos pelo usuário em um único dropdown |
| Organização | Serviço em segundo plano aplica o layout salvo automaticamente às mesas detectadas |
| Detecção | Scanner periódico por título, processo, classe e dimensões |
| Persistência | JSON local para layouts, configurações e logs |
| Segurança | Somente gerenciamento de janelas via APIs oficiais do Windows |

Não existem mais layouts Grid/Stack/Cascade, perfis de quantidade, hotkeys globais, bandeja do sistema, importação/exportação legada ou seleção global de monitor.

## Sites reconhecidos

Os providers atuais incluem PokerStars, CoinPoker, GGPoker/Natural8/PokerOK, WPN e clientes associados, PartyPoker, 888poker/Pacific Poker, Winamax, Unibet, Ignition/Bodog e um fallback para outros clientes que apresentem sinais claros de uma mesa.

Lobbies, launchers, caixas, menus, login, configurações, listas de torneios, histórico, replay, loja, conta e outras telas de navegação são filtrados antes da classificação. O fallback genérico não aceita apenas a marca do cliente; ele exige sinais de mesa no título, como `Table`, `Cash Game`, `Hold'em`, `Tournament Table`, `Seat` ou identificadores equivalentes.

A detecção depende dos nomes de processo e títulos fornecidos por cada cliente. Se um site usar outro executável ou título, adicione seus aliases em `Providers/PokerProviders.cs`.

## Fluxo de uso

1. Abra o cliente de poker e entre nas mesas.
2. Abra o PokerLayout Pro e aguarde o scanner detectar as janelas.
3. Clique em **Novo layout**, informe um nome e escolha o monitor.
4. Adicione a quantidade de mesas desejada.
5. Edite cada mesa diretamente no canvas. Arraste o corpo para mover; use os campos de posição e dimensão; redimensione pelo canto; duplique pelos botões direcionais; ou exclua a mesa.
6. Clique em **Salvar layout**. O serviço em segundo plano passa a usar essa versão do layout.
7. Abra novas mesas ou aguarde a próxima varredura: as janelas detectadas serão posicionadas automaticamente.

A organização automática aplica os slots salvos diretamente com `SetWindowPos`/`MoveWindow` quando detecta novas mesas ou um layout atualizado. Não há recalculo por grade, snap ou bloqueio automático de overlap. Quando houver mais janelas detectadas do que slots salvos, os slots são reutilizados em ciclo. Depois de aplicado com sucesso, o mesmo conjunto de mesas não é reorganizado a cada ciclo do scanner.

## Estrutura

```text
PokerLayoutPro/
├── Core/              contratos e primitivas MVVM
├── Native/            declarações P/Invoke de user32.dll
├── Services/          scanner, monitores, logger e organização automática
├── Providers/         reconhecimento por site e filtro de lobby
├── Models/            entidades persistidas e snapshots
├── Configuration/     caminhos, defaults vazios e stores JSON
├── ViewModels/        estado e comandos da interface
├── Views/             janela principal WPF e editor visual
├── Assets/            ícone monocromático do aplicativo
├── App.xaml           tema escuro e estilos de controles
├── PokerLayoutPro.sln
└── PokerLayoutPro.csproj
```

## Executar no Windows

É necessário um computador Windows, pois o aplicativo depende de WPF e de APIs nativas do `user32.dll`. Com o SDK .NET 8 instalado, abra um PowerShell na pasta do projeto:

```powershell
dotnet restore
dotnet build PokerLayoutPro.sln -c Release
dotnet run --project .\PokerLayoutPro.csproj -c Release
```

Para gerar um executável autocontido para Windows 64-bit, sem exigir o .NET Runtime na máquina de destino:

```powershell
dotnet publish .\PokerLayoutPro.csproj `
  -c Release `
  -r win-x64 `
  --self-contained true `
  /p:PublishSingleFile=true `
  /p:IncludeNativeLibrariesForSelfExtract=true `
  -o .\publish\win-x64
```

O executável será gerado em:

```text
publish\win-x64\PokerLayoutPro.exe
```

Para modo portátil, crie um arquivo vazio chamado `portable.flag` ao lado do executável. Nesse modo, os arquivos JSON e a pasta de logs ficam junto do programa.

## Diagnóstico

Os logs diários ficam em `logs/pokerlayout-AAAA-MM-DD.log`. Se nenhuma janela for detectada, confirme que a mesa está aberta e visível, que o cliente não está minimizado e que seus títulos/processos estão contemplados nos providers. Lobbies e telas principais são deliberadamente ignorados.

## Build

A solução foi validada em Release com **0 warnings e 0 errors** no ambiente de compilação. A execução visual e a detecção final precisam ser verificadas em Windows com os clientes de poker instalados.
