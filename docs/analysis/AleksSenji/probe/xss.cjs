const root = process.argv[2];
const { JSDOM } = require(root + '/node_modules/jsdom');
const dom = new JSDOM('<div id="m" style="width:400px;height:400px"></div>', { runScripts: 'dangerously', resources: 'usable', url: 'http://localhost/', pretendToBeVisual: true });
const w = dom.window;
w.localStorage.setItem('explorer.token', 'DEMO-TOKEN');
const s = w.document.createElement('script');
s.textContent = require('fs').readFileSync(root + '/node_modules/leaflet/dist/leaflet-src.js', 'utf8');
w.document.head.appendChild(s);
const L = w.L;
const map = L.map('m').setView([45, 19], 10);
const name = '<img src="data:image/png;base64,AAAA" onerror="window.stolen=localStorage.getItem(\'explorer.token\')">';
function t(label, content) {
  const pin = L.marker([45, 19]).addTo(map); pin.bindTooltip(content); pin.openTooltip();
  console.log(label, '-> img element:', !!pin.getTooltip().getElement().querySelector('img'));
}
t('string (kao map.ts)', name);
const el = w.document.createElement('span'); el.textContent = name; t('element + textContent (ispravka)', el);
// fire error event as the browser would for a broken image
w.document.querySelector('img[onerror]').dispatchEvent(new w.Event('error'));
console.log('window.stolen =', w.stolen);
process.exit(0);
