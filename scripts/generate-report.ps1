# Generuje zrzuty ekranu i sprawozdanie PDF (artifacts\SmashBook-dokumentacja.pdf).
# Wymaga: .NET SDK 10, Node.js 20+. Przyklad: .\scripts\generate-report.ps1 --author "Jan Kowalski"
$ErrorActionPreference = "Stop"
Push-Location (Join-Path $PSScriptRoot "..\tools\report")
try {
    npm install --no-audit --no-fund --silent
    npx playwright install chromium
    node generate.mjs @args
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
}
finally {
    Pop-Location
}
