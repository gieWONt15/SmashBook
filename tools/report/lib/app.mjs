// Uruchamia aplikację SmashBook na czystej bazie danych na potrzeby zrzutów ekranu.
import { spawn, spawnSync } from 'node:child_process';
import fs from 'node:fs/promises';
import os from 'node:os';
import path from 'node:path';

const sleep = (ms) => new Promise((resolve) => setTimeout(resolve, ms));

export async function startApp({ root, baseUrl, publishDir, log }) {
    const workDir = await fs.mkdtemp(path.join(os.tmpdir(), 'smashbook-report-'));
    const mailDir = path.join(workDir, 'mails');

    let cwd;
    if (publishDir) {
        cwd = path.resolve(root, publishDir);
    } else {
        cwd = path.join(root, 'src', 'SmashBook.Web');
        log('Kompilacja aplikacji (dotnet build -c Release)…');
        const build = spawnSync('dotnet', ['build', '-c', 'Release', '--nologo', '-v', 'quiet'], { cwd, stdio: 'inherit' });
        if (build.status !== 0) {
            throw new Error('dotnet build zakończył się błędem.');
        }
    }

    const dll = publishDir ? 'SmashBook.Web.dll' : path.join('bin', 'Release', 'net10.0', 'SmashBook.Web.dll');
    const env = {
        ...process.env,
        ASPNETCORE_ENVIRONMENT: 'Production',
        ASPNETCORE_URLS: baseUrl,
        DOTNET_NOLOGO: '1',
        ConnectionStrings__DefaultConnection: `Data Source=${path.join(workDir, 'report.db')}`,
        Email__Provider: 'File',
        Email__PickupDirectory: mailDir,
        Email__PublicUrl: baseUrl,
        Seed__DemoData: 'true'
    };

    log(`Start aplikacji: dotnet ${dll} (${baseUrl})`);
    const child = spawn('dotnet', [dll], { cwd, env, stdio: ['ignore', 'pipe', 'pipe'] });
    const output = [];
    const collect = (chunk) => {
        const text = chunk.toString();
        output.push(text);
        if (process.env.REPORT_VERBOSE) {
            process.stdout.write(`[app] ${text}`);
        }
    };
    child.stdout.on('data', collect);
    child.stderr.on('data', collect);

    let exited = false;
    child.on('exit', () => { exited = true; });

    const deadline = Date.now() + 180_000;
    while (Date.now() < deadline) {
        if (exited) {
            throw new Error(`Aplikacja zakończyła działanie przed startem:\n${output.join('')}`);
        }

        try {
            const response = await fetch(`${baseUrl}/health`);
            if (response.ok) {
                log('Aplikacja gotowa.');
                return {
                    mailDir,
                    stop: async () => {
                        if (!exited) {
                            child.kill();
                            await sleep(500);
                        }
                        await fs.rm(workDir, { recursive: true, force: true }).catch(() => {});
                    }
                };
            }
        } catch {
            // serwer jeszcze nie nasłuchuje
        }

        await sleep(1000);
    }

    child.kill();
    throw new Error(`Aplikacja nie odpowiedziała na /health w ciągu 3 minut:\n${output.join('')}`);
}
