// Tiny Rex: Dino Town: logo, loading screen, app icon, Google Play feature graphic and store screenshots,
// composed from the game's own renders (Assets/_Game/Art/UI) and font. No stock or AI images.
//
// Usage: cd Tools/StoreArt && npm install (once) && node storeart.js
// Logo: pick one with `node logo.js <dir> A|B|C` first. Screenshots: shots.js (called from here).
// Writes:
//   Assets/_Game/Art/Loading/  LoadingBackground.png, Logo.png, BarTrack.png, BarFill.png  (wired by Update Project)
//   Assets/_Game/Art/Icon/     Icon.png (1024), IconBackground.png + IconForeground.png (432, Android adaptive layers)
//   StoreArt/GooglePlay/       icon-512.png, feature-graphic.png (1024x500), screenshots/01..05.png (1080x1920)
// Store screenshots: put real in-game captures in StoreArt/raw (01.png … 05.png; F12 in Play mode saves them there).
// Without a capture, that screenshot shows a scene made of the game's room and dino renders instead.
const fs = require('fs');
const path = require('path');
const { Resvg } = require('@resvg/resvg-js');

const ROOT = path.resolve(__dirname, '../..');
const ART = path.join(ROOT, 'Assets/_Game/Art');
const FONT = path.join(ART, 'Fonts/TinyRexRounded-Bold.ttf');
const OUT_LOADING = path.join(ART, 'Loading');
const OUT_ICON = path.join(ART, 'Icon');
const OUT_STORE = path.join(ROOT, 'StoreArt/GooglePlay');
const RAW = path.join(ROOT, 'StoreArt/raw');
const PREVIEW = process.argv[2]; // optional folder for a contact sheet
for (const d of [OUT_LOADING, OUT_ICON, OUT_STORE, path.join(OUT_STORE, 'screenshots'), RAW]) fs.mkdirSync(d, { recursive: true });

const uri = file => 'data:image/png;base64,' + fs.readFileSync(file).toString('base64');
const art = rel => uri(path.join(ART, rel));
const IMG = {
  rex: art('UI/Dinos/Dino_Rex_0.png'), rex2: art('UI/Dinos/Dino_Rex_1.png'),
  trike: art('UI/Dinos/Dino_Trike_0.png'), longneck: art('UI/Dinos/Dino_Longneck_0.png'),
  stego: art('UI/Dinos/Dino_Stego_0.png'), golden: art('UI/Dinos/Dino_GoldenRex.png'),
  pip: art('UI/Dinos/GuideFull.png'),
  nursery: art('UI/Buildings/nursery.png'), cafe: art('UI/Buildings/cafe.png'),
  playground: art('UI/Buildings/playground.png'), school: art('UI/Buildings/school.png'),
  bakery: art('UI/Buildings/bakery.png'), toyshop: art('UI/Buildings/toyshop.png'),
  pool: art('UI/Buildings/pool.png'), library: art('UI/Buildings/library.png'),
  eggTop: art('UI/EggTop.png'), eggBottom: art('UI/EggBottom.png'), coin: art('UI/IconCoin.png'), gem: art('UI/IconGem.png'),
};
const INK = '#4E3A2E';

function render(svg, file, width) {
  const png = new Resvg(svg, {
    font: { fontFiles: [FONT], loadSystemFonts: false, defaultFontFamily: 'Tiny Rex Rounded Bold' },
    fitTo: width ? { mode: 'width', value: width } : undefined,
  }).render().asPng();
  fs.writeFileSync(file, png);
  console.log('wrote', path.relative(ROOT, file));
  return file;
}

// ---------- shared pieces ----------
const defs = `
  <linearGradient id="sky" x1="0" y1="0" x2="0" y2="1">
    <stop offset="0" stop-color="#FFB37E"/><stop offset="0.45" stop-color="#FFD9AE"/><stop offset="1" stop-color="#FFF0D6"/></linearGradient>
  <radialGradient id="sun" cx="0.5" cy="0.5" r="0.5">
    <stop offset="0" stop-color="#FFFBEA" stop-opacity="1"/><stop offset="0.35" stop-color="#FFF1C4" stop-opacity="0.8"/>
    <stop offset="1" stop-color="#FFE2A8" stop-opacity="0"/></radialGradient>
  <linearGradient id="hillBack" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#A9D98C"/><stop offset="1" stop-color="#8CCB74"/></linearGradient>
  <linearGradient id="hillFront" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#86C96A"/><stop offset="1" stop-color="#5FAE4E"/></linearGradient>
  <linearGradient id="grass" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#8ED173"/><stop offset="1" stop-color="#6BBB59"/></linearGradient>
  <linearGradient id="cliff" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#D9A877"/><stop offset="1" stop-color="#A97850"/></linearGradient>
  <linearGradient id="logoFill" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#FFE985"/><stop offset="0.55" stop-color="#FFC24A"/><stop offset="1" stop-color="#FF9A35"/></linearGradient>
  <linearGradient id="ribbon" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#7FD05A"/><stop offset="1" stop-color="#4E9E37"/></linearGradient>
  <linearGradient id="ribbonDark" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#4A9233"/><stop offset="1" stop-color="#346E24"/></linearGradient>
  <linearGradient id="bottomShade" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#5A3B26" stop-opacity="0"/><stop offset="1" stop-color="#5A3B26" stop-opacity="0.55"/></linearGradient>
  <linearGradient id="paper" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#FFF8E8"/><stop offset="1" stop-color="#F6E3C0"/></linearGradient>
  <radialGradient id="shadow" cx="0.5" cy="0.5" r="0.5"><stop offset="0" stop-color="#3B5A2A" stop-opacity="0.35"/><stop offset="1" stop-color="#3B5A2A" stop-opacity="0"/></radialGradient>
  <radialGradient id="rayFade" cx="0.5" cy="0.5" r="0.5"><stop offset="0" stop-color="#fff"/><stop offset="1" stop-color="#000"/></radialGradient>
  <filter id="blur8" x="-50%" y="-50%" width="200%" height="200%"><feGaussianBlur stdDeviation="8"/></filter>
  <filter id="blur20" x="-50%" y="-50%" width="200%" height="200%"><feGaussianBlur stdDeviation="20"/></filter>
  <filter id="drop" x="-20%" y="-20%" width="140%" height="160%"><feDropShadow dx="0" dy="10" stdDeviation="10" flood-color="#4E3A2E" flood-opacity="0.35"/></filter>`;

const img = (href, x, y, w, h, extra = '') => `<image href="${href}" x="${x}" y="${y}" width="${w}" height="${h ?? w}" ${extra}/>`;

function rays(cx, cy, r, n, opacity) {
  let s = '';
  for (let i = 0; i < n; i++) {
    const a0 = (i / n) * Math.PI * 2, a1 = a0 + Math.PI / n * 0.9;
    s += `<path d="M${cx},${cy} L${cx + Math.cos(a0) * r},${cy + Math.sin(a0) * r} L${cx + Math.cos(a1) * r},${cy + Math.sin(a1) * r} Z" fill="#FFFFFF" opacity="${opacity}"/>`;
  }
  // fades out away from the sun (a blur filter over such a big area crashes resvg)
  return `<mask id="rm${cx | 0}_${cy | 0}"><circle cx="${cx}" cy="${cy}" r="${r}" fill="url(#rayFade)"/></mask><g mask="url(#rm${cx | 0}_${cy | 0})">${s}</g>`;
}

function cloud(x, y, k, o = 0.95) {
  const c = [[0, 0, 60], [55, -25, 70], [120, 0, 58], [65, 18, 62], [-45, 14, 42], [165, 18, 40]];
  const shade = c.map(([cx, cy, r]) => `<circle cx="${x + cx * k}" cy="${y + (cy + 10) * k}" r="${r * k}" fill="#FFD8BE"/>`).join('');
  const body = c.map(([cx, cy, r]) => `<circle cx="${x + cx * k}" cy="${y + cy * k}" r="${r * k}" fill="#FFFFFF"/>`).join('');
  return `<g opacity="${o}">${shade}${body}</g>`;
}

function sparkle(x, y, r, color = '#FFFFFF', o = 0.9) {
  const q = r * 0.22;
  return `<path d="M${x},${y - r} Q${x + q},${y - q} ${x + r},${y} Q${x + q},${y + q} ${x},${y + r} Q${x - q},${y + q} ${x - r},${y} Q${x - q},${y - q} ${x},${y - r} Z" fill="${color}" opacity="${o}"/>`;
}

// a dino render standing on the ground with a soft shadow (portraits are 384 square, feet ~ 92% down)
function dino(href, cx, footY, size, flip = false) {
  const x = cx - size / 2, y = footY - size * 0.93;
  const sh = `<ellipse cx="${cx}" cy="${footY - size * 0.02}" rx="${size * 0.28}" ry="${size * 0.06}" fill="url(#shadow)"/>`;
  const t = flip ? `transform="translate(${2 * cx},0) scale(-1,1)"` : '';
  return sh + `<g ${t}>${img(href, x, y, size)}</g>`;
}

// chunky storybook title text: brown outline + drop, golden fill, little shine
function title(text, x, y, size, fill = 'url(#logoFill)', stroke = size * 0.11, spacing = 0) {
  const base = `x="${x}" y="${y}" font-family="Tiny Rex Rounded Bold" font-size="${size}" text-anchor="middle" letter-spacing="${spacing}"`;
  return `<text ${base} transform="translate(0,${size * 0.07})" fill="${INK}" stroke="${INK}" stroke-width="${stroke * 2}" stroke-linejoin="round" opacity="0.55">${text}</text>
    <text ${base} fill="${INK}" stroke="${INK}" stroke-width="${stroke * 2}" stroke-linejoin="round">${text}</text>
    <text ${base} fill="${fill}">${text}</text>
    <text ${base} fill="#FFFFFF" opacity="0.35" clip-path="url(#topHalf)">${text}</text>`;
}

// ---------- logo (transparent, 1200 x 760) ----------
function logoSvg() {
  const W = 1200, H = 760;
  // ribbon: middle band with folded tails
  const rb = { x: 210, y: 470, w: 780, h: 150 };
  const ribbon = `
    <path d="M${rb.x - 90},${rb.y + 40} L${rb.x + 30},${rb.y + 40} L${rb.x + 30},${rb.y + rb.h + 40} L${rb.x - 90},${rb.y + rb.h + 40} L${rb.x - 40},${rb.y + 40 + rb.h / 2} Z" fill="url(#ribbonDark)" stroke="${INK}" stroke-width="10" stroke-linejoin="round"/>
    <path d="M${rb.x + rb.w + 90},${rb.y + 40} L${rb.x + rb.w - 30},${rb.y + 40} L${rb.x + rb.w - 30},${rb.y + rb.h + 40} L${rb.x + rb.w + 90},${rb.y + rb.h + 40} L${rb.x + rb.w + 40},${rb.y + 40 + rb.h / 2} Z" fill="url(#ribbonDark)" stroke="${INK}" stroke-width="10" stroke-linejoin="round"/>
    <path d="M${rb.x},${rb.y} Q${W / 2},${rb.y - 40} ${rb.x + rb.w},${rb.y} L${rb.x + rb.w},${rb.y + rb.h} Q${W / 2},${rb.y + rb.h - 40} ${rb.x},${rb.y + rb.h} Z" fill="url(#ribbon)" stroke="${INK}" stroke-width="10" stroke-linejoin="round"/>
    <path d="M${rb.x + 20},${rb.y + 22} Q${W / 2},${rb.y - 14} ${rb.x + rb.w - 20},${rb.y + 22}" fill="none" stroke="#FFFFFF" stroke-width="8" stroke-linecap="round" opacity="0.35"/>`;
  const curve = `<path id="arc" d="M${rb.x + 40},${rb.y + 110} Q${W / 2},${rb.y + 70} ${rb.x + rb.w - 40},${rb.y + 110}" fill="none"/>`;
  const ribbonText = `
    <text font-family="Tiny Rex Rounded Bold" font-size="96" letter-spacing="14" fill="${INK}" stroke="${INK}" stroke-width="16" stroke-linejoin="round" text-anchor="middle"><textPath href="#arc" startOffset="50%">DINO TOWN</textPath></text>
    <text font-family="Tiny Rex Rounded Bold" font-size="96" letter-spacing="14" fill="#FFF6DF" text-anchor="middle"><textPath href="#arc" startOffset="50%">DINO TOWN</textPath></text>`;
  return `<svg xmlns="http://www.w3.org/2000/svg" width="${W}" height="${H}" viewBox="0 0 ${W} ${H}">
    <defs>${defs}<clipPath id="topHalf"><rect x="0" y="0" width="${W}" height="300"/></clipPath>${curve}</defs>
    <ellipse cx="${W / 2}" cy="${H / 2}" rx="560" ry="300" fill="#FFF4D8" opacity="0.55" filter="url(#blur20)"/>
    ${dino(IMG.rex, 1050, 250, 240, true)}
    ${title('Tiny Rex', W / 2, 410, 240, 'url(#logoFill)', 26, 2)}
    ${ribbon}${ribbonText}
    ${sparkle(150, 150, 34, '#FFF6C8')}${sparkle(205, 95, 18, '#FFFFFF')}${sparkle(1110, 470, 26, '#FFF6C8')}
  </svg>`;
}

// ---------- a little town on an island (used by the loading screen and the feature graphic) ----------
function island(cx, cy, k) {
  // grass top as a flattened diamond-ish blob, cliff under it
  const w = 980 * k, h = 470 * k;
  const top = `M${cx - w / 2},${cy} Q${cx - w / 2},${cy - h * 0.18} ${cx - w * 0.2},${cy - h * 0.42} Q${cx},${cy - h * 0.55} ${cx + w * 0.2},${cy - h * 0.42} Q${cx + w / 2},${cy - h * 0.18} ${cx + w / 2},${cy} Q${cx + w / 2},${cy + h * 0.2} ${cx + w * 0.2},${cy + h * 0.4} Q${cx},${cy + h * 0.5} ${cx - w * 0.2},${cy + h * 0.4} Q${cx - w / 2},${cy + h * 0.2} ${cx - w / 2},${cy} Z`;
  const cliff = `M${cx - w / 2},${cy} L${cx - w / 2 + 30 * k},${cy + 150 * k} Q${cx},${cy + h * 0.5 + 230 * k} ${cx + w / 2 - 30 * k},${cy + 150 * k} L${cx + w / 2},${cy} Q${cx + w / 2},${cy + h * 0.2} ${cx + w * 0.2},${cy + h * 0.4} Q${cx},${cy + h * 0.5} ${cx - w * 0.2},${cy + h * 0.4} Q${cx - w / 2},${cy + h * 0.2} ${cx - w / 2},${cy} Z`;
  return `<path d="${cliff}" fill="url(#cliff)" stroke="${INK}" stroke-width="${6 * k}" stroke-linejoin="round"/>
    <path d="${top}" fill="url(#grass)" stroke="${INK}" stroke-width="${6 * k}" stroke-linejoin="round"/>`;
}

function tree(x, y, k) {
  return `<rect x="${x - 9 * k}" y="${y - 40 * k}" width="${18 * k}" height="${46 * k}" rx="${6 * k}" fill="#9B6B45" stroke="${INK}" stroke-width="${4 * k}"/>
    <circle cx="${x}" cy="${y - 78 * k}" r="${52 * k}" fill="#5FAE4E" stroke="${INK}" stroke-width="${4 * k}"/>
    <circle cx="${x - 16 * k}" cy="${y - 94 * k}" r="${20 * k}" fill="#8ED173" opacity="0.8"/>`;
}

function townScene(cx, cy, k) {
  return `${island(cx, cy, k)}
    ${tree(cx - 400 * k, cy - 20 * k, k)}${tree(cx + 410 * k, cy - 10 * k, k * 0.9)}${tree(cx - 330 * k, cy + 130 * k, k * 0.8)}
    ${img(IMG.cafe, cx - 470 * k, cy - 330 * k, 420 * k)}
    ${img(IMG.playground, cx + 50 * k, cy - 330 * k, 420 * k)}
    ${img(IMG.nursery, cx - 230 * k, cy - 200 * k, 460 * k)}
    ${tree(cx + 340 * k, cy + 150 * k, k * 0.85)}`;
}

// ---------- loading screen key art (1080 x 2340; any phone crops its edges) ----------
function loadingSvg() {
  const W = 1080, H = 2340;
  return `<svg xmlns="http://www.w3.org/2000/svg" width="${W}" height="${H}" viewBox="0 0 ${W} ${H}">
    <defs>${defs}</defs>
    <rect width="${W}" height="${H}" fill="url(#sky)"/>
    ${rays(W / 2, 640, 1500, 18, 0.16)}
    <circle cx="${W / 2}" cy="640" r="520" fill="url(#sun)"/>
    ${cloud(90, 330, 1.1)}${cloud(760, 250, 0.9)}${cloud(-60, 900, 0.8, 0.85)}${cloud(820, 980, 1.0, 0.85)}
    <path d="M0,1250 Q270,1110 560,1190 T1080,1160 L1080,2340 L0,2340 Z" fill="url(#hillBack)"/>
    <path d="M0,1400 Q300,1290 620,1370 T1080,1330 L1080,2340 L0,2340 Z" fill="url(#hillFront)" opacity="0.9"/>
    ${townScene(W / 2, 1220, 1.0)}
    <path d="M0,1660 Q300,1580 560,1630 T1080,1600 L1080,2340 L0,2340 Z" fill="url(#grass)"/>
    ${dino(IMG.longneck, 230, 1650, 380)}${dino(IMG.stego, 860, 1660, 360, true)}
    ${dino(IMG.trike, 770, 1740, 400, true)}${dino(IMG.rex, 300, 1750, 400)}
    ${dino(IMG.pip, W / 2, 1760, 470)}
    ${img(IMG.eggBottom, 120, 1700, 120)}${img(IMG.eggTop, 120, 1670, 120)}
    ${sparkle(150, 1180, 26)}${sparkle(940, 1240, 20)}${sparkle(980, 760, 30, '#FFF6C8')}${sparkle(90, 700, 22, '#FFF6C8')}
    <rect y="1700" width="${W}" height="${H - 1700}" fill="url(#bottomShade)"/>
  </svg>`;
}

// ---------- loading bar pieces (sliced in Unity) ----------
const barTrackSvg = () => `<svg xmlns="http://www.w3.org/2000/svg" width="168" height="84" viewBox="0 0 168 84"><defs>${defs}</defs>
  <rect x="3" y="3" width="162" height="78" rx="39" fill="url(#paper)" stroke="${INK}" stroke-width="6"/>
  <rect x="12" y="14" width="144" height="56" rx="28" fill="#5A3B26" opacity="0.18"/></svg>`;
const barFillSvg = () => `<svg xmlns="http://www.w3.org/2000/svg" width="120" height="60" viewBox="0 0 120 60">
  <defs><linearGradient id="g" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#9BE36F"/><stop offset="1" stop-color="#4FA53A"/></linearGradient></defs>
  <rect x="0" y="0" width="120" height="60" rx="30" fill="url(#g)"/>
  <rect x="14" y="8" width="92" height="14" rx="7" fill="#FFFFFF" opacity="0.45"/></svg>`;

// ---------- app icon ----------
function iconBack(S) {
  return `<radialGradient id="ib" cx="0.5" cy="0.38" r="0.75"><stop offset="0" stop-color="#FFE9A8"/><stop offset="0.55" stop-color="#FFB766"/><stop offset="1" stop-color="#F48A43"/></radialGradient>
    </defs><rect width="${S}" height="${S}" fill="url(#ib)"/>${rays(S / 2, S * 0.42, S, 16, 0.22)}
    <path d="M0,${S * 0.8} Q${S * 0.5},${S * 0.68} ${S},${S * 0.8} L${S},${S} L0,${S} Z" fill="url(#grass)"/>`;
}
function iconFront(S, k) {
  // the hero rex big in the middle (inside Android's safe circle), a sparkle and an egg
  const size = S * 0.88 * k;
  return `${dino(IMG.rex, S / 2, S * 0.5 + size * 0.46, size)}
    ${sparkle(S * 0.22, S * 0.24, S * 0.05, '#FFFFFF')}${sparkle(S * 0.8, S * 0.3, S * 0.035, '#FFFFFF')}`;
}
const iconSvg = S => `<svg xmlns="http://www.w3.org/2000/svg" width="${S}" height="${S}" viewBox="0 0 ${S} ${S}"><defs>${defs}${iconBack(S)}${iconFront(S, 1)}</svg>`;
const iconBackSvg = S => `<svg xmlns="http://www.w3.org/2000/svg" width="${S}" height="${S}" viewBox="0 0 ${S} ${S}"><defs>${defs}${iconBack(S)}</svg>`;
// adaptive foreground: content must sit in the middle 66% (the rest can be cut by the launcher's mask)
const iconFrontSvg = S => `<svg xmlns="http://www.w3.org/2000/svg" width="${S}" height="${S}" viewBox="0 0 ${S} ${S}"><defs>${defs}</defs>${iconFront(S, 0.7)}</svg>`;

// ---------- feature graphic (1024 x 500) ----------
function featureSvg(logoUri) {
  const W = 1024, H = 500;
  return `<svg xmlns="http://www.w3.org/2000/svg" width="${W}" height="${H}" viewBox="0 0 ${W} ${H}">
    <defs>${defs}</defs>
    <rect width="${W}" height="${H}" fill="url(#sky)"/>
    ${rays(720, 160, 900, 18, 0.16)}<circle cx="720" cy="160" r="260" fill="url(#sun)"/>
    ${cloud(40, 70, 0.55)}${cloud(860, 50, 0.5)}
    <path d="M0,380 Q260,320 520,360 T1024,340 L1024,500 L0,500 Z" fill="url(#hillFront)"/>
    ${townScene(740, 300, 0.42)}
    ${dino(IMG.trike, 900, 470, 190, true)}${dino(IMG.pip, 750, 480, 230)}${dino(IMG.rex, 610, 480, 190)}
    ${img(logoUri, 10, 60, 520, 520 * 760 / 1200)}
    ${sparkle(560, 90, 16)}${sparkle(980, 250, 12)}
  </svg>`;
}

// ---------- store screenshots (1080 x 1920) ----------
const SHOTS = [
  { head: 'Hatch cute baby dinos!', sub: 'Every egg is a surprise', scene: 'hatch' },
  { head: 'Build a cozy dino town', sub: '16+ places to open', scene: 'town' },
  { head: 'Decorate every room', sub: 'Beds, toys, walls and more', scene: 'room' },
  { head: 'Earn while you relax', sub: 'Hire managers, collect coins', scene: 'coins' },
  { head: 'Dress up your dinos', sub: 'Hats, capes, bikes and crowns', scene: 'dress' },
];

function shotScene(kind, x, y, w, h) {
  // used only when there's no real capture in StoreArt/raw
  const cx = x + w / 2, bg = `<rect x="${x}" y="${y}" width="${w}" height="${h}" fill="url(#sky)"/>
    <path d="M${x},${y + h * 0.62} Q${cx},${y + h * 0.52} ${x + w},${y + h * 0.6} L${x + w},${y + h} L${x},${y + h} Z" fill="url(#grass)"/>`;
  if (kind === 'hatch') return `<rect x="${x}" y="${y}" width="${w}" height="${h}" fill="#5B4A9E"/>
    ${rays(cx, y + h * 0.45, h, 18, 0.12)}<circle cx="${cx}" cy="${y + h * 0.45}" r="${w * 0.45}" fill="url(#sun)" opacity="0.7"/>
    ${dino(IMG.golden, cx, y + h * 0.66, w * 0.7)}
    ${img(IMG.eggBottom, x + w * 0.08, y + h * 0.72, w * 0.22)}${img(IMG.eggTop, x + w * 0.08, y + h * 0.68, w * 0.22)}
    ${img(IMG.eggBottom, x + w * 0.7, y + h * 0.74, w * 0.2)}${img(IMG.eggTop, x + w * 0.7, y + h * 0.705, w * 0.2)}
    ${sparkle(x + w * 0.2, y + h * 0.25, 30, '#FFF6C8')}${sparkle(x + w * 0.82, y + h * 0.3, 24)}${sparkle(x + w * 0.7, y + h * 0.15, 18)}`;
  if (kind === 'town') return bg + townScene(cx, y + h * 0.5, w / 1000) +
    dino(IMG.pip, cx, y + h * 0.9, w * 0.42) + dino(IMG.trike, x + w * 0.22, y + h * 0.88, w * 0.32) + dino(IMG.stego, x + w * 0.8, y + h * 0.87, w * 0.3, true);
  if (kind === 'room') return bg + img(IMG.nursery, x - w * 0.05, y + h * 0.12, w * 1.1) +
    dino(IMG.rex2, x + w * 0.3, y + h * 0.88, w * 0.36) + dino(IMG.longneck, x + w * 0.72, y + h * 0.9, w * 0.38, true);
  if (kind === 'coins') {
    let coins = '';
    for (let i = 0; i < 9; i++) coins += img(IMG.coin, x + w * (0.1 + (i * 0.37) % 0.8), y + h * (0.08 + (i * 0.13) % 0.3), w * 0.12);
    return bg + img(IMG.cafe, x + w * 0.02, y + h * 0.2, w * 0.96) + coins + dino(IMG.trike, cx, y + h * 0.9, w * 0.42);
  }
  return bg + `<circle cx="${cx}" cy="${y + h * 0.45}" r="${w * 0.42}" fill="url(#sun)"/>` +
    dino(IMG.golden, cx, y + h * 0.82, w * 0.62) + dino(IMG.rex, x + w * 0.2, y + h * 0.92, w * 0.34) + dino(IMG.trike, x + w * 0.8, y + h * 0.92, w * 0.34, true) +
    sparkle(x + w * 0.25, y + h * 0.2, 26, '#FFF6C8') + sparkle(x + w * 0.78, y + h * 0.24, 20);
}

function screenshotSvg(i, shot, logoUri) {
  const W = 1080, H = 1920;
  const raw = ['png', 'jpg'].map(e => path.join(RAW, `0${i + 1}.${e}`)).find(f => fs.existsSync(f));
  // phone frame with the capture (rounded screen, ink bezel)
  const fx = 150, fy = 470, fw = 780, fh = 1386, r = 70, bez = 22;
  const screen = raw
    ? `<image href="${uri(raw)}" x="${fx}" y="${fy}" width="${fw}" height="${fh}" preserveAspectRatio="xMidYMid slice" clip-path="url(#scr)"/>`
    : `<g clip-path="url(#scr)">${shotScene(shot.scene, fx, fy, fw, fh)}</g>`;
  return `<svg xmlns="http://www.w3.org/2000/svg" width="${W}" height="${H}" viewBox="0 0 ${W} ${H}">
    <defs>${defs}<clipPath id="topHalf"><rect x="0" y="0" width="${W}" height="200"/></clipPath>
      <clipPath id="scr"><rect x="${fx}" y="${fy}" width="${fw}" height="${fh}" rx="${r - bez}"/></clipPath></defs>
    <rect width="${W}" height="${H}" fill="url(#sky)"/>
    ${rays(W / 2, 380, 1800, 20, 0.14)}<circle cx="${W / 2}" cy="380" r="520" fill="url(#sun)"/>
    ${cloud(-30, 320, 0.8, 0.8)}${cloud(860, 360, 0.75, 0.8)}
    <path d="M0,1500 Q540,1380 1080,1500 L1080,1920 L0,1920 Z" fill="url(#hillFront)"/>
    ${title(shot.head, W / 2, 215, Math.min(96, Math.floor(1700 / shot.head.length)), 'url(#logoFill)', 10)}
    <text x="${W / 2}" y="320" font-family="Tiny Rex Rounded Bold" font-size="54" text-anchor="middle" fill="${INK}" stroke="#FFF6DF" stroke-width="12" stroke-linejoin="round">${shot.sub}</text>
    <text x="${W / 2}" y="320" font-family="Tiny Rex Rounded Bold" font-size="54" text-anchor="middle" fill="${INK}">${shot.sub}</text>
    <g filter="url(#drop)"><rect x="${fx - bez}" y="${fy - bez}" width="${fw + 2 * bez}" height="${fh + 2 * bez}" rx="${r}" fill="${INK}"/></g>
    ${screen}
    <rect x="${fx}" y="${fy}" width="${fw}" height="${fh}" rx="${r - bez}" fill="none" stroke="#FFFFFF" stroke-opacity="0.25" stroke-width="4"/>
  </svg>`;
}

// ---------- run ----------
// the logo picked with logo.js (StoreArt/logo/chosen.png) wins over the simple built-in one
const chosenLogo = path.join(ROOT, 'StoreArt/logo/chosen.png');
const logoFile = fs.existsSync(chosenLogo) ? chosenLogo : render(logoSvg(), path.join(OUT_LOADING, 'Logo.png'));
if (logoFile === chosenLogo) fs.copyFileSync(chosenLogo, path.join(OUT_LOADING, 'Logo.png'));
const logoUri = uri(logoFile);
render(loadingSvg(), path.join(OUT_LOADING, 'LoadingBackground.png'));
render(barTrackSvg(), path.join(OUT_LOADING, 'BarTrack.png'));
render(barFillSvg(), path.join(OUT_LOADING, 'BarFill.png'));
render(iconSvg(1024), path.join(OUT_ICON, 'Icon.png'));
render(iconBackSvg(432), path.join(OUT_ICON, 'IconBackground.png'));
render(iconFrontSvg(432), path.join(OUT_ICON, 'IconForeground.png'));
render(iconSvg(512), path.join(OUT_STORE, 'icon-512.png'));
render(featureSvg(logoUri), path.join(OUT_STORE, 'feature-graphic.png'));
require('./shots.js'); // store screenshots from the real captures (StoreArt/raw)

// optional contact sheet for a quick look: node storeart.js <folder>
if (PREVIEW) {
  fs.mkdirSync(PREVIEW, { recursive: true });
  const f = n => uri(path.join(OUT_STORE, n));
  const sheet = `<svg xmlns="http://www.w3.org/2000/svg" width="2400" height="1700" viewBox="0 0 2400 1700">
    <rect width="2400" height="1700" fill="#2B2420"/>
    ${img(uri(path.join(OUT_LOADING, 'LoadingBackground.png')), 30, 30, 520, 1127)}
    ${img(logoUri, 60, 120, 460, 291)}
    ${img(f('feature-graphic.png'), 590, 30, 1024, 500)}
    ${img(f('icon-512.png'), 1650, 30, 300, 300)}
    ${img(uri(path.join(OUT_ICON, 'IconForeground.png')), 1980, 30, 300, 300)}
    ${fs.readdirSync(path.join(OUT_STORE, 'screenshots')).filter(n => n.endsWith('.png')).slice(0, 5).map((n, i) => img(f(`screenshots/${n}`), 590 + i * 360, 600, 340, 604)).join('')}
  </svg>`;
  render(sheet, path.join(PREVIEW, 'StoreSheet.png'));
}
