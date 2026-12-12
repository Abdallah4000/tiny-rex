// Google Play screenshots from real game captures (Tiny Rex → Store Shots saves them in StoreArt/raw).
// Each screenshot: the capture fills the whole picture, a warm glow at the top carries a big 3D caption in the logo's
// lettering, a hero dino pops in from a corner, sparkles. 1080x1920 (Google Play phone size).
// Usage: node shots.js [previewDir]
//   raw files by name: town.png, hatch.png, bedroom.png, cafe.png, wardrobe.png (or 01..05.png in that order).
//   A missing capture shows a grey "capture <name> here" card, so the layout can be checked before capturing.
const fs = require('fs');
const path = require('path');
const { Resvg } = require('@resvg/resvg-js');
const L = require('./logo.js');

const ROOT = path.resolve(__dirname, '../..');
const RAW = path.join(ROOT, 'StoreArt/raw');
const OUT = path.join(ROOT, 'StoreArt/GooglePlay/screenshots');
const LOGO = [path.join(ROOT, 'StoreArt/logo/chosen.png'), path.join(ROOT, 'Assets/_Game/Art/Loading/Logo.png')].find(f => fs.existsSync(f));
fs.mkdirSync(OUT, { recursive: true });

const SHOTS = [
  { raw: 'town', big: 'BUILD YOUR', small: 'DREAM DINO TOWN!', tint: '#FF9A4A', hero: 'Dino_Guide', heroSide: 'right', logo: true },
  { raw: 'hatch', big: 'HATCH', small: 'ADORABLE BABY DINOS', tint: '#7B5CD6', hero: null },
  { raw: 'bedroom', big: 'SWEET DREAMS', small: 'COZY ROOMS FOR NAP TIME', tint: '#6C8EF0', hero: 'Dino_Rex_0', heroSide: 'left' },
  { raw: 'cafe', big: 'DECORATE', small: 'EVERY ROOM YOUR WAY', tint: '#F07A9A', hero: 'Dino_Trike_0', heroSide: 'right' },
  { raw: 'wardrobe', big: 'DRESS UP', small: 'HATS, CAPES & LITTLE BIKES', tint: '#3FB27F', hero: 'Dino_GoldenRex', heroSide: 'left' },
];

function rawFor(shot, i) {
  for (const n of [shot.raw, String(i + 1).padStart(2, '0')])
    for (const e of ['png', 'jpg']) {
      const f = path.join(RAW, `${n}.${e}`);
      if (fs.existsSync(f)) return f;
    }
  return null;
}

function rays(cx, cy, r, n, o) {
  let s = '';
  for (let i = 0; i < n; i++) {
    const a0 = (i / n) * Math.PI * 2, a1 = a0 + Math.PI / n * 0.85;
    s += `<path d="M${cx},${cy} L${cx + Math.cos(a0) * r},${cy + Math.sin(a0) * r} L${cx + Math.cos(a1) * r},${cy + Math.sin(a1) * r} Z" fill="#FFFFFF"/>`;
  }
  return `<g opacity="${o}" mask="url(#rayMask)">${s}</g>`;
}

function shotSvg(shot, i) {
  const W = 1080, H = 1920;
  const raw = rawFor(shot, i);
  const capture = raw
    ? `<image href="${L.uri(raw)}" x="0" y="0" width="${W}" height="${H}" preserveAspectRatio="xMidYMid slice"/>`
    : `<rect width="${W}" height="${H}" fill="#8F8A86"/><text x="${W / 2}" y="${H / 2}" font-size="54" text-anchor="middle" fill="#FFFFFF" font-family="sans-serif">capture "${shot.raw}" here</text>`;
  // caption: small line above, big line below (or the logo on the first shot)
  const capY = shot.logo ? 700 : 330;
  const bigSize = Math.min(190, Math.floor(1500 / shot.big.length));
  const big = L.word(L.FONTS.lucky, shot.big, bigSize, W / 2, capY, { tracking: 4, arc: 26, tilt: 2.5, bounce: 6 });
  const small = L.word(L.FONTS.lucky, shot.small, 70, W / 2, capY + 110, { tracking: 3, arc: 10 });
  let caption = L.lettering(big, { face: 'url(#goldFace)', side: '#B4471B', outline: 16, depth: 18 });
  caption += L.lettering(small, { face: '#FFFFFF', side: '#C9B8A8', outline: 12, depth: 8, gloss: false });
  const logo = shot.logo && LOGO ? `<image href="${L.uri(LOGO)}" x="${W / 2 - 400}" y="20" width="800" height="${800 * 0.64}" preserveAspectRatio="xMidYMid meet"/>` : '';
  // hero dino popping in over the bottom corner
  let hero = '';
  if (shot.hero) {
    const size = 620, x = shot.heroSide === 'left' ? -110 : W - size + 110, y = H - size + 60;
    const flip = shot.heroSide === 'left' ? '' : `transform="translate(${2 * x + size},0) scale(-1,1)"`;
    hero = `<ellipse cx="${x + size / 2}" cy="${H - 40}" rx="${size * 0.42}" ry="${size * 0.3}" fill="url(#heroGlow)"/>
      <g ${flip}><image href="${L.dinoImg(shot.hero)}" x="${x}" y="${y}" width="${size}" height="${size}"/></g>`;
  }
  const top = shot.logo ? 1100 : 720;
  return L.svgOpen(W, H) + `<defs>
      <linearGradient id="topFade" x1="0" y1="0" x2="0" y2="1">
        <stop offset="0" stop-color="${shot.tint}" stop-opacity="0.96"/><stop offset="0.55" stop-color="${shot.tint}" stop-opacity="0.7"/>
        <stop offset="1" stop-color="${shot.tint}" stop-opacity="0"/></linearGradient>
      <radialGradient id="rayFade" cx="0.5" cy="0.5" r="0.5"><stop offset="0" stop-color="#fff"/><stop offset="1" stop-color="#000"/></radialGradient>
      <mask id="rayMask"><rect width="${W}" height="${top}" fill="url(#topMaskG)"/></mask>
      <linearGradient id="topMaskG" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#fff"/><stop offset="1" stop-color="#000"/></linearGradient>
      <radialGradient id="heroGlow"><stop offset="0" stop-color="#FFF6D2" stop-opacity="0.85"/><stop offset="1" stop-color="#FFF6D2" stop-opacity="0"/></radialGradient>
      <linearGradient id="bottomFade" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#2A1A10" stop-opacity="0"/><stop offset="1" stop-color="#2A1A10" stop-opacity="0.35"/></linearGradient>
    </defs>
    ${capture}
    <rect width="${W}" height="${top}" fill="url(#topFade)"/>
    ${rays(W / 2, capY - 120, 1100, 22, 0.16)}
    <rect y="${H - 420}" width="${W}" height="420" fill="url(#bottomFade)"/>
    ${logo}${caption}${hero}
    ${L.sparkle(90, capY - bigSize * 0.9, 34, '#FFF6C8')}${L.sparkle(W - 100, capY - bigSize * 0.5, 26)}${L.sparkle(W - 170, capY + 150, 18, '#FFF6C8')}
  </svg>`;
}

function render(svg, file, width) {
  fs.writeFileSync(file, new Resvg(svg, { fitTo: width ? { mode: 'width', value: width } : undefined, font: { loadSystemFonts: true } }).render().asPng());
  console.log('wrote', path.relative(ROOT, file));
}

const files = SHOTS.map((s, i) => {
  const f = path.join(OUT, `0${i + 1}_${s.raw}.png`);
  render(shotSvg(s, i), f);
  return f;
});
// old numbered files from the first version
for (let i = 1; i <= 5; i++) { const old = path.join(OUT, `0${i}.png`); if (fs.existsSync(old)) fs.unlinkSync(old); }

const previewDir = process.argv[2];
if (previewDir) {
  fs.mkdirSync(previewDir, { recursive: true });
  const sheet = `<svg xmlns="http://www.w3.org/2000/svg" width="2780" height="1000" viewBox="0 0 2780 1000"><rect width="2780" height="1000" fill="#2B2420"/>
    ${files.map((f, i) => `<image href="${L.uri(f)}" x="${20 + i * 552}" y="20" width="532" height="946"/>`).join('')}</svg>`;
  render(sheet, path.join(previewDir, 'ShotsSheet.png'));
}
