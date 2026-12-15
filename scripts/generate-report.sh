#!/usr/bin/env bash
# Generuje zrzuty ekranu i sprawozdanie PDF (artifacts/SmashBook-dokumentacja.pdf).
# Wymaga: .NET SDK 10, Node.js 20+. Przykład: ./scripts/generate-report.sh --author "Jan Kowalski"
set -euo pipefail

cd "$(dirname "$0")/../tools/report"
npm install --no-audit --no-fund --silent
npx playwright install chromium
node generate.mjs "$@"
