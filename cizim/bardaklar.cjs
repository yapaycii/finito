// Köşedeki hazır şekilleri çizer. Bardakları üç katmana ayırır: alt (tabak, camın arkası), sivi (gri; programda çayın rengine boyanır), ust (çizgi, şeker, parıltı).
// Öbür şekiller (cizim/sekiller) tek resimdir; program onları alttan yukarı doldurur. Program simgesi kimlik.txt'deki logodan yapılır.
// node cizim/bardaklar.cjs → uygulama/cizim.zip + uygulama/simge.ico
'use strict';
const fs = require('fs'), path = require('path'), { execFileSync } = require('child_process');
const pp = require(path.join(__dirname, '../../../araclar/kurgu/node_modules/puppeteer-core')), D = path.join(__dirname, 'bardaklar') + '/', CIK = path.join(__dirname, 'kareler') + '/', BOY = 240;
// sivi / alt: SVG'deki path sırası. sil: hiç çizilmeyen parçalar. kalin: çizgiye eklenen kalınlık. PNG'de sıvı renginden bulunur.
// buhar: buharın çıktığı yer (bardağın genişliğine ve boyuna oranla).
const L = [
  { ad: 'incebelli', tr: 'İnce belli', en: 'Tea glass', f: 'incebelli.svg', id: { sivi: ['path38248'], alt: ['path45079'], sil: ['path48290', 'path40866'] }, kalin: { path38192: 2.6 }, hale: 1, buhar: [.51, .05] },
  { ad: 'cikartma', tr: 'Çizgi', en: 'Line art', f: 'cikartma.svg', no: { sivi: [1], alt: [0] }, buhar: [.55, .2] },
  { ad: 'cam', tr: 'Cam', en: 'Clear glass', f: 'cam.png', buhar: [.42, .12] },
];
const TEK = [['kumsaati', 'Kum saati', 'Hourglass'], ['roket', 'Roket', 'Rocket'], ['pil', 'Pil', 'Battery']];
(async () => {
  fs.rmSync(CIK, { recursive: true, force: true }); fs.mkdirSync(CIK);
  const br = await pp.launch({ executablePath: process.env.CHROME || path.join(process.env.LOCALAPPDATA, 'ms-playwright/chromium-1243/chrome-win64/chrome.exe'), headless: true }), s = await br.newPage(); s.on('pageerror', e => console.log('HATA', e.message));
  const liste = [];
  for (const b of L) {
    const r = await s.evaluate(async (b, veri, BOY) => {
      const yukle = async u => { const i = new Image(); i.src = u; await i.decode(); return i; }, tuval = (w, h) => { const c = document.createElement('canvas'); c.width = w; c.height = h; return [c, c.getContext('2d', { willReadFrequently: true })]; };
      let K;
      if (b.f.endsWith('.svg')) {
        const katman = async hangi => {
          const e = new DOMParser().parseFromString(atob(veri), 'image/svg+xml').documentElement, P = [...e.querySelectorAll('path')], [, , w, h] = e.getAttribute('viewBox').split(/[\s,]+/).map(Number);
          e.setAttribute('width', w * 1000 / h); e.setAttribute('height', 1000);
          const tur = (p, i) => b.id ? (b.id.sil.includes(p.id) ? 'sil' : b.id.sivi.includes(p.id) ? 'sivi' : b.id.alt.includes(p.id) ? 'alt' : 'ust') : b.no.sivi.includes(i) ? 'sivi' : b.no.alt.includes(i) ? 'alt' : 'ust';
          P.forEach((p, i) => { if (tur(p, i) !== hangi) p.remove(); else if (hangi === 'sivi') { p.setAttribute('fill', '#fff'); p.style.fill = '#fff'; } if (b.kalin?.[p.id]) { p.style.fill = p.style.stroke = '#211305'; p.style.strokeWidth = b.kalin[p.id]; } });
          return yukle('data:image/svg+xml;charset=utf-8,' + encodeURIComponent(new XMLSerializer().serializeToString(e)));
        };
        K = [await katman('alt'), await katman('sivi'), await katman('ust')];
      } else {
        const i = await yukle('data:image/png;base64,' + veri), [a, ag] = tuval(i.width, i.height), [c, cg] = tuval(i.width, i.height), [u] = tuval(i.width, i.height); ag.drawImage(i, 0, 0); const v = ag.getImageData(0, 0, i.width, i.height), p = v.data, w = cg.createImageData(i.width, i.height), q = w.data;
        for (let k = 0; k < p.length; k += 4) if (p[k + 3] > 0 && p[k] - p[k + 2] > 22 && p[k] > p[k + 1] * 1.5) { q[k] = q[k + 1] = q[k + 2] = Math.min(255, 255 * (.62 + p[k] / 255 * .75)); q[k + 3] = p[k + 3]; p[k] = p[k + 1] = p[k + 2] = 120; }
        ag.putImageData(v, 0, 0); cg.putImageData(w, 0, 0); K = [a, c, u];
      }
      const W = K[0].width, H = K[0].height, [t, g] = tuval(W, H); for (const k of K) g.drawImage(k, 0, 0); const p = g.getImageData(0, 0, W, H).data; let x1 = W, y1 = H, x2 = 0, y2 = 0;
      for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) if (p[(y * W + x) * 4 + 3] > 20) { x1 = Math.min(x1, x); x2 = Math.max(x2, x); y1 = Math.min(y1, y); y2 = Math.max(y2, y); }
      const pay = 8, oran = (BOY - 2 * pay) / (y2 - y1 + 1), w = Math.round((x2 - x1 + 1) * oran) + 2 * pay, kucult = k => { const [c, g] = tuval(w, BOY); g.imageSmoothingQuality = 'high'; g.drawImage(k, x1, y1, x2 - x1 + 1, y2 - y1 + 1, pay, pay, w - 2 * pay, BOY - 2 * pay); return [c, g]; };
      const R = K.map(k => kucult(k));
      if (b.hale) {   // koyu çizgili bardak koyu masaüstünde de seçilsin: arkasına ince açık kenar
        const [tam] = kucult(t), [c, g] = tuval(w, BOY); g.filter = 'drop-shadow(0 0 3px #fff2dc) drop-shadow(0 0 3px #fff2dc)'; g.drawImage(tam, 0, 0); g.filter = 'none'; g.globalCompositeOperation = 'destination-out'; g.drawImage(tam, 0, 0); g.globalCompositeOperation = 'source-over'; g.drawImage(R[0][0], 0, 0); R[0] = [c, g];
      }
      return { w, K: R.map(k => k[0].toDataURL('image/png')) };
    }, b, fs.readFileSync(D + b.f).toString('base64'), BOY);
    ['alt', 'sivi', 'ust'].forEach((k, i) => fs.writeFileSync(CIK + b.ad + '-' + k + '.png', Buffer.from(r.K[i].split(',')[1], 'base64'))); liste.push([b.ad, b.tr, b.en, r.w, BOY, ...b.buhar].join('|'));
  }
  const svg = (yol, W, H, pay, hale) => s.evaluate(async (v, W, H, pay, hale) => {   // SVG'yi verilen boyda çizer; W yoksa orandan
    const e = new DOMParser().parseFromString(atob(v), 'image/svg+xml').documentElement, [, , w, h] = e.getAttribute('viewBox').split(' ').map(Number); W ??= Math.round((H - 2 * pay) * w / h) + 2 * pay; e.setAttribute('width', W - 2 * pay); e.setAttribute('height', H - 2 * pay);
    const i = new Image(); i.src = 'data:image/svg+xml;charset=utf-8,' + encodeURIComponent(new XMLSerializer().serializeToString(e)); await i.decode(); const c = document.createElement('canvas'); c.width = W; c.height = H; const g = c.getContext('2d'); if (hale) g.filter = 'drop-shadow(0 0 3px #fff2dc) drop-shadow(0 0 3px #fff2dc)'; g.drawImage(i, pay, pay); return [W, c.toDataURL('image/png').split(',')[1]];
  }, fs.readFileSync(yol).toString('base64'), W, H, pay, hale);
  for (const [ad, tr, en] of TEK) { const [w, v] = await svg(path.join(__dirname, 'sekiller', ad + '.svg'), null, BOY, 8, true); fs.writeFileSync(CIK + ad + '.png', Buffer.from(v, 'base64')); liste.push([ad, tr, en, w, BOY].join('|')); }
  fs.writeFileSync(CIK + 'liste.txt', liste.join('\n') + '\n');
  const logo = path.join(__dirname, 'logo', /^logo=(.*?)\r?$/m.exec(fs.readFileSync(path.join(__dirname, '../kimlik.txt'), 'utf8'))[1] + '.svg'), B = [];
  for (const n of [16, 20, 24, 32, 40, 48, 64, 256]) B.push([n, Buffer.from((await svg(n < 24 && fs.existsSync(logo.replace('.svg', '-kucuk.svg')) ? logo.replace('.svg', '-kucuk.svg') : logo, n, n, 0))[1], 'base64')]);
  await br.close(); fs.writeFileSync(path.join(__dirname, '../simge.png'), B.at(-1)[1]);
  let o = 6 + 16 * B.length; const h = Buffer.alloc(o); h.writeUInt16LE(1, 2); h.writeUInt16LE(B.length, 4); B.forEach(([n, b], i) => { const p = 6 + 16 * i; h[p] = h[p + 1] = n % 256; h.writeUInt16LE(1, p + 4); h.writeUInt16LE(32, p + 6); h.writeUInt32LE(b.length, p + 8); h.writeUInt32LE(o, p + 12); o += b.length; }); fs.writeFileSync(path.join(__dirname, '../uygulama/simge.ico'), Buffer.concat([h, ...B.map(x => x[1])]));
  console.log(execFileSync('python', [path.join(__dirname, 'paketle.py')]).toString().trim(), liste.join('  '));
})().catch(e => { console.error(e); process.exit(1); });
