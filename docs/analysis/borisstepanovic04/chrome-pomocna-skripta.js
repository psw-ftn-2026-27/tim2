const puppeteer = require('puppeteer-core');

exports.start = async (name, width = 1280, height = 900) => {
  const browser = await puppeteer.launch({
    executablePath: 'C:/Program Files/Google/Chrome/Application/chrome.exe',
    headless: 'new',
  });
  const page = await browser.newPage();
  await page.setViewport({ width, height });
  page.setDefaultTimeout(8000);
  page.on('pageerror', (e) => console.log('PAGEERR', e.message.slice(0, 150)));
  let n = 0;
  const o = {
    browser,
    page,
    wait: (ms) => new Promise((r) => setTimeout(r, ms)),
    go: async (url) => {
      await page.goto('http://localhost:4300' + url, { waitUntil: 'domcontentloaded' });
      await o.wait(1200);
    },
    shot: async (label, fullPage = true) => {
      const file = `${name}-${String(++n).padStart(2, '0')}-${label}.png`;
      await page.screenshot({ path: file, fullPage });
      const info = await page.evaluate(() => ({
        url: location.pathname,
        pageHeight: document.documentElement.scrollHeight,
        scrollWidth: document.documentElement.scrollWidth,
        viewWidth: innerWidth,
        scrollY,
        text: document.querySelector('main').innerText.replace(/\n+/g, ' | ').slice(0, 900),
      }));
      console.log('##', file, JSON.stringify(info));
    },
    click: async (text, selector = 'main a, main button') => {
      const ok = await page.evaluate(
        (t, s) => {
          const el = [...document.querySelectorAll(s)].find((e) => e.innerText.trim() === t && !e.disabled);
          if (!el) return false;
          el.click();
          return true;
        },
        text,
        selector,
      );
      console.log(ok ? 'click' : '!! NOT CLICKABLE', text);
      await o.wait(1000);
      return ok;
    },
    type: async (selector, value) => {
      await page.click(selector, { clickCount: 3 });
      await page.type(selector, String(value));
    },
    login: async (email) => {
      await o.go('/login');
      await o.type('#email', email);
      await o.type('#password', 'Password1!');
      await o.click('Log in');
    },
    clickMap: async (dx = 0, dy = 0, index = 0) => {
      const map = (await page.$$('.leaflet-container'))[index];
      await map.evaluate((e) => e.scrollIntoView({ block: 'center' }));
      await o.wait(300);
      const box = await map.boundingBox();
      await page.mouse.click(box.x + box.width / 2 + dx, box.y + box.height / 2 + dy);
      await o.wait(1200);
    },
    // Calls the API as the logged-in user, for test data and for reading what the UI does not show.
    api: (method, url, body) =>
      page.evaluate(
        async (m, u, b) => {
          const token = Object.values(localStorage).find((v) => v.startsWith('eyJ'));
          const r = await fetch(u, {
            method: m,
            headers: { Authorization: 'Bearer ' + token, 'Content-Type': 'application/json' },
            body: b ? JSON.stringify(b) : undefined,
          });
          const t = await r.text();
          return { status: r.status, body: t ? JSON.parse(t) : null };
        },
        method,
        url,
        body,
      ),
  };
  return o;
};

exports.run = (f) =>
  f()
    .catch((e) => console.log('FAIL', e.message))
    .finally(() => process.exit());
