// Scenariusz zrzutów ekranu – przechodzi przez aplikację jak użytkownik i administrator.
import fs from 'node:fs/promises';
import path from 'node:path';
import { pathToFileURL } from 'node:url';

const DESKTOP = { viewport: { width: 1360, height: 850 }, deviceScaleFactor: 1.25, locale: 'pl-PL', timezoneId: 'Europe/Warsaw' };
const MOBILE = { viewport: { width: 390, height: 844 }, deviceScaleFactor: 2, isMobile: true, hasTouch: true, locale: 'pl-PL', timezoneId: 'Europe/Warsaw' };

const USER = { email: 'jan.kowalski@smashbook.test', password: 'User123!' };
const ADMIN = { email: 'admin@smashbook.test', password: 'Admin123!' };

const sleep = (ms) => new Promise((resolve) => setTimeout(resolve, ms));
const escapeHtml = (text) => text.replace(/[&<>]/g, (c) => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;' }[c]));

export async function captureScreenshots({ browser, baseUrl, shotsDir, mailDir, log }) {
    await fs.mkdir(shotsDir, { recursive: true });
    const results = { ok: [], failed: [] };

    const save = async (page, id, { fullPage = false, maxHeight = 2200 } = {}) => {
        await page.evaluate(() => document.fonts?.ready).catch(() => {});
        const size = page.viewportSize();
        const options = { path: path.join(shotsDir, `${id}.jpg`), type: 'jpeg', quality: 82, animations: 'disabled', caret: 'hide' };
        if (fullPage) {
            const height = await page.evaluate(() => document.documentElement.scrollHeight);
            options.fullPage = true;
            options.clip = { x: 0, y: 0, width: size.width, height: Math.min(height, maxHeight) };
        }
        await page.screenshot(options);
    };

    const step = async (id, action) => {
        try {
            await action();
            results.ok.push(id);
            log(`  ✓ ${id}`);
        } catch (error) {
            results.failed.push({ id, error: error.message.split('\n')[0] });
            log(`  ✗ ${id}: ${error.message.split('\n')[0]}`);
        }
    };

    const open = async (page, url) => {
        await page.goto(`${baseUrl}${url}`, { waitUntil: 'networkidle' });
    };

    const login = async (page, account) => {
        await open(page, '/Account/Login');
        await page.fill('#Email', account.email);
        await page.fill('#Password', account.password);
        await Promise.all([
            page.waitForURL((url) => !url.pathname.toLowerCase().startsWith('/account/login')),
            page.click('main form button[type="submit"]')
        ]);
        await page.waitForLoadState('networkidle');
    };

    const waitForToast = async (page) => {
        await page.waitForSelector('.toast.show', { timeout: 10_000 });
        await sleep(300);
    };

    const waitForSlots = async (page) => {
        await page.waitForSelector('.slot:not([disabled])', { timeout: 20_000 });
        await sleep(300);
    };

    // ---------------------------------------------------------------- Gość
    const guest = await browser.newContext(DESKTOP);
    const guestPage = await guest.newPage();

    await step('01-strona-glowna', async () => {
        await open(guestPage, '/');
        await sleep(1400); // animacja piłki na korcie
        await save(guestPage, '01-strona-glowna');
    });

    await step('02-katalog-uslug', async () => {
        await open(guestPage, '/uslugi');
        await save(guestPage, '02-katalog-uslug');
    });

    await step('03-szczegoly-uslugi', async () => {
        await open(guestPage, '/uslugi/1');
        await save(guestPage, '03-szczegoly-uslugi');
    });

    await step('04-rejestracja-walidacja', async () => {
        await open(guestPage, '/Account/Register');
        await guestPage.fill('#FirstName', 'Ola');
        await guestPage.fill('#Email', 'ola@');
        await guestPage.fill('#Password', 'tenis1');
        await guestPage.fill('#ConfirmPassword', 'tenis2');
        await guestPage.click('main form button[type="submit"]');
        await sleep(400);
        await save(guestPage, '04-rejestracja-walidacja');
    });

    await step('10-logowanie', async () => { // zrzut pomocniczy (README)
        await open(guestPage, '/Account/Login');
        await guestPage.fill('#Email', USER.email);
        await guestPage.click('.demo-accounts summary');
        await save(guestPage, '10-logowanie');
    });

    await guest.close();

    // ---------------------------------------------------------------- Użytkownik
    const user = await browser.newContext(DESKTOP);
    const userPage = await user.newPage();

    await step('05-rezerwacja', async () => {
        await login(userPage, USER);
        await open(userPage, '/rezerwuj/1');
        await userPage.waitForSelector('.flatpickr-calendar', { timeout: 15_000 });
        await waitForSlots(userPage);
        const slots = userPage.locator('.slot:not([disabled])');
        await slots.nth(Math.min(2, (await slots.count()) - 1)).click();
        await userPage.fill('#Notes', 'Gramy singla, poproszę o nowe piłki.');
        await userPage.check('#AcceptTerms');
        await save(userPage, '05-rezerwacja', { fullPage: true, maxHeight: 1500 });
    });

    await step('06-moje-rezerwacje', async () => {
        await Promise.all([
            userPage.waitForURL((url) => url.pathname.toLowerCase().startsWith('/reservations')),
            userPage.click('[data-submit]')
        ]);
        await waitForToast(userPage);
        await save(userPage, '06-moje-rezerwacje');
    });

    await step('07-zmiana-terminu', async () => {
        await open(userPage, '/Reservations');
        await Promise.all([
            userPage.waitForURL((url) => url.pathname.toLowerCase().includes('/reservations/edit')),
            userPage.locator('#upcoming a[href*="/Reservations/Edit/"]').first().click()
        ]);
        await waitForSlots(userPage);
        await save(userPage, '07-zmiana-terminu');
    });

    await step('08-anulowanie', async () => {
        await open(userPage, '/Reservations');
        await userPage.locator('#upcoming form[action*="/Cancel/"] button[type="submit"]').first().click();
        await userPage.waitForSelector('#confirmModal.show', { timeout: 5_000 });
        await sleep(400);
        await save(userPage, '08-anulowanie');
        await userPage.click('#confirmModal [data-bs-dismiss="modal"].btn');
    });

    await step('09-email', async () => {
        const files = (await fs.readdir(mailDir)).filter((name) => name.endsWith('.html')).sort();
        let file = null;
        for (const name of files) {
            const content = await fs.readFile(path.join(mailDir, name), 'utf8');
            if (content.includes('Rezerwacja przyjęta')) {
                file = path.join(mailDir, name);
            }
        }
        if (!file) {
            throw new Error('Nie znaleziono wiadomości „Rezerwacja przyjęta” w katalogu poczty.');
        }
        const mailPage = await user.newPage();
        await mailPage.setViewportSize({ width: 900, height: 820 });
        await mailPage.goto(pathToFileURL(file).href);
        await save(mailPage, '09-email');
        await mailPage.close();
    });

    await step('11-brak-dostepu', async () => {
        await open(userPage, '/Admin');
        await save(userPage, '11-brak-dostepu');
    });

    await user.close();

    // ---------------------------------------------------------------- Administrator
    const admin = await browser.newContext(DESKTOP);
    const adminPage = await admin.newPage();

    await step('12-admin-pulpit', async () => {
        await login(adminPage, ADMIN);
        await open(adminPage, '/Admin');
        await adminPage.waitForFunction(() => window.Chart && Object.keys(window.Chart.instances || {}).length >= 2, null, { timeout: 15_000 });
        await sleep(800);
        await save(adminPage, '12-admin-pulpit', { fullPage: true, maxHeight: 1350 });
    });

    await step('13-admin-rezerwacje', async () => {
        await open(adminPage, '/Admin/Reservations?status=Pending&upcoming=true');
        await save(adminPage, '13-admin-rezerwacje');
    });

    await step('14-admin-zatwierdzenie', async () => {
        await adminPage.locator('form[data-ajax-decision="approve"] button[type="submit"]').first().click();
        await waitForToast(adminPage);
        await save(adminPage, '14-admin-zatwierdzenie');
    });

    await step('15-admin-odrzucenie', async () => {
        await adminPage.locator('form[data-ajax-decision="reject"] button[type="submit"]').first().click();
        await adminPage.waitForSelector('#rejectModal.show', { timeout: 5_000 });
        await adminPage.fill('#rejectComment', 'Kort zarezerwowany na turniej klubowy – zapraszamy w innym terminie.');
        await sleep(300);
        await save(adminPage, '15-admin-odrzucenie');
        await adminPage.click('[data-reject-confirm]');
        await waitForToast(adminPage);
    });

    await step('16-admin-terminy', async () => {
        await open(adminPage, '/Admin/TimeSlots');
        await save(adminPage, '16-admin-terminy');
    });

    await step('17-admin-kalendarz', async () => {
        await open(adminPage, '/Admin/Calendar');
        await adminPage.waitForSelector('.fc-event', { timeout: 20_000 });
        await sleep(500);
        await save(adminPage, '17-admin-kalendarz', { fullPage: true, maxHeight: 1300 });
    });

    await step('18-admin-generator', async () => {
        await open(adminPage, '/Admin/TimeSlots/Generate?serviceId=3');
        await sleep(300);
        await save(adminPage, '18-admin-generator');
    });

    await step('19-admin-uslugi', async () => {
        await open(adminPage, '/Admin/Services');
        await save(adminPage, '19-admin-uslugi');
    });

    await step('20-admin-edycja-uslugi', async () => {
        await open(adminPage, '/Admin/Services/Edit/1');
        await adminPage.fill('#Name', 'Ko');
        await adminPage.fill('#Price', '0');
        await adminPage.click('main form button[type="submit"]');
        await sleep(400);
        await save(adminPage, '20-admin-edycja-uslugi');
    });

    await step('21-api', async () => {
        const tomorrow = new Date(Date.now() + 86_400_000).toISOString().slice(0, 10);
        const url = `/api/services/1/slots?date=${tomorrow}`;
        const response = await adminPage.request.get(`${baseUrl}${url}`);
        const json = await response.json();
        const body = escapeHtml(JSON.stringify(json.slice(0, 5), null, 2));
        await adminPage.setContent(`<!DOCTYPE html><html><body style="margin:0;font-family:Segoe UI,Arial,sans-serif;background:#0e2140;color:#dfe7f3">
            <div style="padding:14px 22px;background:#16325c;border-bottom:3px solid #d7f24a;font-size:15px">
              <strong style="color:#d7f24a">GET</strong> ${escapeHtml(url)}
              <span style="float:right">${response.status()} ${response.statusText()} – ${escapeHtml(response.headers()['content-type'] || '')}</span>
            </div>
            <pre style="margin:0;padding:18px 22px;font:14px/1.5 Consolas,'DejaVu Sans Mono',monospace;color:#e6eef8">${body}</pre>
          </body></html>`);
        await save(adminPage, '21-api');
    });

    await admin.close();

    // ---------------------------------------------------------------- Widok mobilny
    const mobile = await browser.newContext(MOBILE);
    const mobilePage = await mobile.newPage();

    await step('22-mobile-strona-glowna', async () => {
        await open(mobilePage, '/');
        await sleep(1400);
        await save(mobilePage, '22-mobile-strona-glowna');
    });

    await step('23-mobile-rezerwacja', async () => {
        await login(mobilePage, USER);
        await open(mobilePage, '/rezerwuj/2');
        await waitForSlots(mobilePage);
        await mobilePage.locator('.slot:not([disabled])').first().click();
        await mobilePage.locator('.slot-grid').scrollIntoViewIfNeeded();
        await save(mobilePage, '23-mobile-rezerwacja');
    });

    await step('24-mobile-moje-rezerwacje', async () => {
        await open(mobilePage, '/Reservations');
        await save(mobilePage, '24-mobile-moje-rezerwacje');
    });

    await mobile.close();
    return results;
}
