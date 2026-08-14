param(
    [switch]$Publish
)

$ErrorActionPreference = "Stop"

if ($Publish) {
    dotnet publish .\PokerLayoutPro.csproj -c Release -r win-x64 --self-contained true /p:PublishSingleFile=true -o .\publish\win-x64
    Write-Host "Publicação concluída em .\publish\win-x64"
}
else {
    dotnet restore .\PokerLayoutPro.csproj
    dotnet build .\PokerLayoutPro.csproj -c Release
    Write-Host "Build concluído. Execute com: dotnet run -c Release"
}
