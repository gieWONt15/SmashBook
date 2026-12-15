#!/usr/bin/env node
// Generator sprawozdania SmashBook.
//
//   node tools/report/generate.mjs                  – kompiluje i uruchamia aplikację, robi zrzuty, składa PDF
//   node tools/report/generate.mjs --pdf-only       – tylko PDF z istniejących zrzutów (docs/screenshots)
//   node tools/report/generate.mjs --no-app --base-url http://localhost:5080 --mail-dir <katalog>
//                                                   – zrzuty z już działającej aplikacji
//   --publish-dir <katalog>  uruchamia opublikowaną aplikację (CI)
//   --author "Imię Nazwisko" autor na stronie tytułowej (lub zmienna REPORT_AUTHOR)
//   --channel chrome         użyj zainstalowanego Google Chrome zamiast Chromium z Playwright
import { execSync } from 'node:child_process';
import fs from 'node:fs/promises';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
import { parseArgs } from 'node:util';
import { chromium } from 'playwright';
import { startApp } from './lib/app.mjs';
import { captureScreenshots } from './lib/capture.mjs';
import { buildPdf } from './lib/pdf.mjs';

const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..', '..');
const log = (message) => console.log(message);

const { values: args } = parseArgs({
    options: {
        'base-url': { type: 'string', default: 'http://127.0.0.1:5080' },
        'publish-dir': { type: 'string' },
        'mail-dir': { type: 'string' },
        'no-app': { type: 'boolean', default: false },
        'pdf-only': { type: 'boolean', default: false },
        out: { type: 'string', default: 'artifacts' },
        author: { type: 'string', default: process.env.REPORT_AUTHOR || '' },
        channel: { type: 'string' }
    }
});

async function readVersion() {
    const csproj = await fs.readFile(path.join(root, 'src', 'SmashBook.Web', 'SmashBook.Web.csproj'), 'utf8');
    return csproj.match(/<Version>([^<]+)<\/Version>/)?.[1] ?? '1.0.0';
}

function repositoryUrl() {
    if (process.env.GITHUB_REPOSITORY) {
        return `https://github.com/${process.env.GITHUB_REPOSITORY}`;
    }
    try {
        const remote = execSync('git config --get remote.origin.url', { cwd: root, encoding: 'utf8', stdio: ['ignore', 'pipe', 'ignore'] }).trim();
        return remote.replace(/^git@github\.com:/, 'https://github.com/').replace(/\.git$/, '') || 'https://github.com/<login>/SmashBook';
    } catch {
        return 'https://github.com/<login>/SmashBook';
    }
}

const shotsDir = path.join(root, 'docs', 'screenshots');
const outDir = path.resolve(root, args.out);
const baseUrl = args['base-url'].replace(/\/$/, '');

const browser = await chromium.launch(args.channel ? { channel: args.channel } : {});
let app = null;
let exitCode = 0;

try {
    if (!args['pdf-only']) {
        let mailDir = args['mail-dir'] ? path.resolve(args['mail-dir']) : path.join(root, 'src', 'SmashBook.Web', 'App_Data', 'mails');
        if (!args['no-app']) {
            app = await startApp({ root, baseUrl, publishDir: args['publish-dir'], log });
            mailDir = app.mailDir;
        }

        log('Zrzuty ekranu:');
        const shots = await captureScreenshots({ browser, baseUrl, shotsDir, mailDir, log });
        log(`Zrzuty: ${shots.ok.length} wykonanych, ${shots.failed.length} nieudanych.`);
        if (shots.failed.length > 0) {
            exitCode = 2;
        }
    }

    const meta = {
        author: args.author || '……………………………………',
        repository: repositoryUrl(),
        version: await readVersion(),
        date: new Date().toLocaleDateString('pl-PL', { day: 'numeric', month: 'long', year: 'numeric' })
    };

    log('Składanie sprawozdania PDF…');
    const { pdfFile, missing } = await buildPdf({ browser, root, shotsDir, outDir, meta, log });
    log(`Gotowe: ${path.relative(root, pdfFile)}${missing.length ? ` (brak zrzutów: ${missing.length})` : ''}`);
} catch (error) {
    console.error(error);
    exitCode = 1;
} finally {
    await app?.stop();
    await browser.close();
}

process.exit(exitCode);
