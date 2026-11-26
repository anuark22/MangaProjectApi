$ErrorActionPreference = "Stop"

$apiRoot = Split-Path -Parent $MyInvocation.MyCommand.Path
$webRoot = Join-Path (Split-Path -Parent $apiRoot) "MangaWebProject"
$apiProject = Join-Path $apiRoot "MangaProjectApi\MangaProjectApi.csproj"
$wwwroot = Join-Path $apiRoot "MangaProjectApi\wwwroot"
$filesSrc = Join-Path $apiRoot "MangaProjectApi\Files"
$publishOut = Join-Path $apiRoot "publish-monsterasp"

Write-Host "1/4 Compilando frontend (MangaWebProject)..." -ForegroundColor Cyan
Push-Location $webRoot
npm run build
Pop-Location

Write-Host "2/4 Copiando dist/ hacia MangaProjectApi/wwwroot..." -ForegroundColor Cyan
if (Test-Path $wwwroot) {
    Remove-Item -Path $wwwroot -Recurse -Force
}
New-Item -ItemType Directory -Path $wwwroot | Out-Null
Copy-Item -Path (Join-Path $webRoot "dist\*") -Destination $wwwroot -Recurse -Force

Write-Host "3/4 Publicando MangaProjectApi (Release)..." -ForegroundColor Cyan
if (Test-Path $publishOut) {
    Remove-Item -Path $publishOut -Recurse -Force
}
dotnet publish $apiProject -c Release -o $publishOut

Write-Host "4/4 Copiando carpeta Files/..." -ForegroundColor Cyan
if (Test-Path $filesSrc) {
    $filesDst = Join-Path $publishOut "Files"
    if (!(Test-Path $filesDst)) {
        New-Item -ItemType Directory -Path $filesDst | Out-Null
    }
    Copy-Item -Path (Join-Path $filesSrc "*") -Destination $filesDst -Recurse -Force
}

Write-Host "`nListo! Carpeta generada en: $publishOut" -ForegroundColor Green
Write-Host "Recuerda editar ConnectionStrings.connection en $publishOut\appsettings.Production.json antes de subirlo a MonsterASP.NET." -ForegroundColor Yellow
