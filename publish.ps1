# MonsterASP / IIS için yayın paketi üretir: .\publish.ps1  →  publish\SigortaCRM.zip
$ErrorActionPreference = "Stop"
Remove-Item -Recurse -Force publish -ErrorAction SilentlyContinue
dotnet publish src/SigortaCRM.Web -c Release -o publish/site
Compress-Archive -Path publish/site/* -DestinationPath publish/SigortaCRM.zip -Force
Write-Host "Hazır: publish\SigortaCRM.zip" -ForegroundColor Green
