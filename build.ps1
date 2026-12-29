param(
    [string]$GamePath = "F:\SteamLibrary\steamapps\common\Sons Of The Forest",
    [string]$ProjectAlias = "_Redloader",
    [string]$Configuration = "Release"
)

$ErrorActionPreference = "Stop"

Write-Host "== Nebula Menu 汉化 构建 =="
Write-Host "游戏路径 : $GamePath"
Write-Host "配置     : $Configuration"

dotnet build "NebulaMenuZh\NebulaMenuZh.csproj" `
    -c $Configuration `
    -p:GamePath="$GamePath" `
    -p:ProjectAlias="$ProjectAlias"

if ($LASTEXITCODE -ne 0) {
    Write-Host "构建失败，退出码 $LASTEXITCODE" -ForegroundColor Red
    exit $LASTEXITCODE
}

Write-Host ""
Write-Host "构建完成。产出：" -ForegroundColor Green
Write-Host "  $GamePath\$ProjectAlias\Mods\NebulaMenuZh.dll"
Write-Host "  $GamePath\$ProjectAlias\Mods\NebulaMenuZh\manifest.json"
