// Składa sprawozdanie: szablon HTML + zrzuty + diagramy → PDF (Chromium page.pdf).
import { execSync } from 'node:child_process';
import fs from 'node:fs/promises';
import path from 'node:path';

const exists = (file) => fs.access(file).then(() => true, () => false);
const escapeHtml = (text) => text.replace(/[&<>"]/g, (c) => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;' }[c]));

async function dataUri(file) {
    const ext = path.extname(file).toLowerCase();
    const mime = ext === '.svg' ? 'image/svg+xml' : ext === '.png' ? 'image/png' : 'image/jpeg';
    return `data:${mime};base64,${(await fs.readFile(file)).toString('base64')}`;
}

function gitLog(root) {
    try {
        return execSync('git log --graph --all --format="%h%d %s" -n 30', { cwd: root, encoding: 'utf8', stdio: ['ignore', 'pipe', 'ignore'] })
            .replace(/\s+$/, '')
            .split('\n')
            .slice(0, 22)
            .join('\n');
    } catch {
        return 'Historia Git jest niedostępna w tym środowisku.';
    }
}

export async function buildPdf({ browser, root, shotsDir, outDir, meta, log }) {
    const templateDir = path.join(root, 'docs', 'report');
    let html = await fs.readFile(path.join(templateDir, 'report.html'), 'utf8');
    const css = await fs.readFile(path.join(templateDir, 'report.css'), 'utf8');

    html = html.replace('{{styles}}', css);

    for (const [, rel] of html.matchAll(/\{\{img:([^}]+)\}\}/g)) {
        const file = path.join(root, rel);
        const replacement = (await exists(file))
            ? `<img src="${await dataUri(file)}" alt="">`
            : `<div class="shot-missing">Brak pliku ${escapeHtml(rel)}</div>`;
        html = html.replace(`{{img:${rel}}}`, replacement);
    }

    const missing = [];
    for (const [, id] of html.matchAll(/\{\{shot:([\w-]+)\}\}/g)) {
        const file = path.join(shotsDir, `${id}.jpg`);
        let replacement;
        if (await exists(file)) {
            replacement = `<img src="${await dataUri(file)}" alt="">`;
        } else {
            missing.push(id);
            replacement = `<div class="shot-missing">Zrzut „${id}” powstaje automatycznie po uruchomieniu<br>scripts/generate-report (Playwright + uruchomiona aplikacja).</div>`;
        }
        html = html.replace(`{{shot:${id}}}`, replacement);
    }

    html = html
        .replaceAll('{{author}}', escapeHtml(meta.author))
        .replaceAll('{{repository}}', escapeHtml(meta.repository))
        .replaceAll('{{version}}', escapeHtml(meta.version))
        .replaceAll('{{date}}', escapeHtml(meta.date))
        .replace('{{gitlog}}', escapeHtml(gitLog(root)));

    await fs.mkdir(outDir, { recursive: true });
    const htmlFile = path.join(outDir, 'SmashBook-dokumentacja.html');
    const pdfFile = path.join(outDir, 'SmashBook-dokumentacja.pdf');
    await fs.writeFile(htmlFile, html, 'utf8');

    const page = await browser.newPage();
    try {
        await page.setContent(html, { waitUntil: 'networkidle', timeout: 45_000 });
    } catch {
        log('  (czcionki z Google Fonts niedostępne – używam czcionek systemowych)');
    }
    await page.evaluate(() => document.fonts?.ready).catch(() => {});
    await page.pdf({
        path: pdfFile,
        format: 'A4',
        printBackground: true,
        preferCSSPageSize: true,
        displayHeaderFooter: true,
        headerTemplate: '<div></div>',
        footerTemplate: `<div style="width:100%;font-size:8px;color:#8a97a8;padding:0 15mm;display:flex;justify-content:space-between;font-family:Arial,sans-serif">
            <span>SmashBook – sprawozdanie z projektu</span><span><span class="pageNumber"></span> / <span class="totalPages"></span></span></div>`
    });
    await page.close();

    return { pdfFile, htmlFile, missing };
}
