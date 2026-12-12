// Tiny Rex logo options. Letters are real font outlines (opentype.js), so each letter can bounce and tilt and get a
// 3D extrusion, an ink outline, a glossy rim, dino spots and back plates.
// Usage (from Tools/StoreArt after `npm install`): node logo.js <outDir> [A|B|C]
// (module.exports also gives the lettering helpers to shots.js)
//   no letter: renders all three options + a comparison sheet; a letter: also writes it as the game logo
//   (Assets/_Game/Art/Loading/Logo.png) for storeart.js to use.
const fs = require('fs');
const path = require('path');
const opentype = require('opentype.js');
const { Resvg } = require('@resvg/resvg-js');

const ROOT = path.resolve(__dirname, '../..');
const ART = path.join(ROOT, 'Assets/_Game/Art');
const RENDERS = path.join(ROOT, 'StoreArt/renders');
const [outDir = path.join(ROOT, 'StoreArt/logo'), pick] = process.argv.slice(2);
fs.mkdirSync(outDir, { recursive: true });

const FONTS = {
  lucky: opentype.loadSync(path.join(__dirname, 'fonts/LuckiestGuy-Regular.ttf')),
  lilita: opentype.loadSync(path.join(__dirname, 'fonts/LilitaOne-Regular.ttf')),
};
const uri = f => 'data:image/png;base64,' + fs.readFileSync(f).toString('base64');
// hi-res hero render when it exists (Tiny Rex → Store Shots → Render), else the 384 px game portrait
const dinoImg = name => {
  const big = path.join(RENDERS, name + '.png');
  const small = path.join(ART, 'UI/Dinos', (name === 'Dino_Guide' ? 'GuideFull' : name) + '.png');
  return uri(fs.existsSync(big) ? big : small);
};
const INK = '#3A2618';
let uid = 0;

// ---------- lettering ----------
// Lays out a word: per-letter bounce (alternating up/down), tilt, an optional arc. Returns letter shapes.
function word(font, text, size, cx, baseY, o = {}) {
  const { tracking = 0, arc = 0, tilt = 0, bounce = 0, scaleEvery = null } = o;
  const glyphs = font.stringToGlyphs(text);
  const k = size / font.unitsPerEm;
  const advs = glyphs.map((g, i) => g.advanceWidth * k + (i < glyphs.length - 1 ? font.getKerningValue(g, glyphs[i + 1]) * k : 0) + tracking);
  const total = advs.reduce((a, b) => a + b, 0) - tracking;
  let x = cx - total / 2;
  return glyphs.map((g, i) => {
    const s = scaleEvery ? scaleEvery(i) : 1;
    const p = g.getPath(0, 0, size * s);
    const w = g.advanceWidth * k * s;
    const t = glyphs.length > 1 ? i / (glyphs.length - 1) : 0.5; // 0..1 across the word
    const dy = -arc * (1 - Math.pow(2 * t - 1, 2)) + (i % 2 ? bounce : -bounce);
    const rot = (t - 0.5) * 2 * tilt + (i % 2 ? 1 : -1) * (tilt ? 1.5 : 0);
    const shape = { d: p.toPathData(2), w, x: x + (advs[i] - w) / 2, y: baseY + dy, rot, char: text[i], h: size * s };
    x += advs[i];
    return shape;
  }).filter(s => s.char !== ' ');
}
const tf = s => `translate(${(s.x + s.w / 2).toFixed(1)},${s.y.toFixed(1)}) rotate(${s.rot.toFixed(2)}) translate(${(-s.w / 2).toFixed(1)},0)`;
const shapes = (letters, attrs, dx = 0, dy = 0) =>
  letters.map(s => `<path d="${s.d}" transform="translate(${dx},${dy}) ${tf(s)}" ${attrs}/>`).join('');

// Full chunky letter stack: drop shadow, 3D extrusion, thick ink outline, gradient face, glossy rim, extras.
function lettering(letters, st) {
  const id = 'w' + (uid++);
  const { face, side, outline = 20, depth = 18, spots = null, gloss = true, rim = '#FFFFFF' } = st;
  let s = `<clipPath id="${id}c">${shapes(letters, '')}</clipPath>`;
  s += `<g opacity="0.28">${shapes(letters, `fill="${INK}" stroke="${INK}" stroke-width="${outline * 2}" stroke-linejoin="round"`, 0, depth + 14)}</g>`;
  for (let d = depth; d > 0; d -= 3) s += shapes(letters, `fill="${INK}" stroke="${INK}" stroke-width="${outline * 2}" stroke-linejoin="round"`, 0, d);
  s += shapes(letters, `fill="${INK}" stroke="${INK}" stroke-width="${outline * 2}" stroke-linejoin="round"`);
  for (let d = depth; d > 0; d -= 2) s += shapes(letters, `fill="${side}"`, 0, d);
  s += shapes(letters, `fill="${face}"`);
  if (spots) s += `<g clip-path="url(#${id}c)">${spots}</g>`;
  if (gloss) {
    // light rim along the top edges: the same letter, white, cut by the letter moved down a little
    s += `<g clip-path="url(#${id}c)" opacity="0.55">${shapes(letters, `fill="none" stroke="${rim}" stroke-width="10"`, 0, 7)}</g>`;
    s += `<g clip-path="url(#${id}c)">${shapes(letters, `fill="${side}" opacity="0.35"`, 0, -0)}${shapes(letters, `fill="${face}"`, 0, -6)}</g>`;
    s += `<g clip-path="url(#${id}c)" opacity="0.5">${letters.map(l => `<ellipse cx="${l.x + l.w * 0.38}" cy="${l.y - l.h * 0.6}" rx="${l.w * 0.18}" ry="${l.h * 0.07}" fill="#FFFFFF" transform="rotate(-20 ${l.x + l.w * 0.38} ${l.y - l.h * 0.6})"/>`).join('')}</g>`;
  }
  return s;
}

// back plates (stego) / spikes (rex) poking out above the letters
function plates(letters, color, stroke, k = 1) {
  return letters.map((l, i) => {
    const cx = l.x + l.w / 2, top = l.y - l.h * 0.72, h = l.h * 0.36 * k * (i % 2 ? 0.85 : 1.05), w = l.w * 0.5 * k;
    return `<path d="M${cx - w / 2},${top + h * 0.55} Q${cx - w * 0.42},${top - h * 0.2} ${cx},${top - h * 0.55} Q${cx + w * 0.42},${top - h * 0.2} ${cx + w / 2},${top + h * 0.55} Z"
      transform="rotate(${l.rot} ${cx} ${l.y})" fill="${color}" stroke="${stroke}" stroke-width="12" stroke-linejoin="round"/>
      <path d="M${cx - w * 0.18},${top + h * 0.2} Q${cx - w * 0.1},${top - h * 0.18} ${cx},${top - h * 0.34}" transform="rotate(${l.rot} ${cx} ${l.y})" fill="none" stroke="#FFFFFF" stroke-opacity="0.5" stroke-width="8" stroke-linecap="round"/>`;
  }).join('');
}

const sparkle = (x, y, r, c = '#FFFFFF', o = 1) => {
  const q = r * 0.2;
  return `<path d="M${x},${y - r} Q${x + q},${y - q} ${x + r},${y} Q${x + q},${y + q} ${x},${y + r} Q${x - q},${y + q} ${x - r},${y} Q${x - q},${y - q} ${x},${y - r} Z" fill="${c}" opacity="${o}" stroke="${INK}" stroke-width="${r * 0.12}" stroke-opacity="0.35"/>`;
};

function spotsFor(letters, color) {
  let s = '';
  letters.forEach((l, i) => {
    const pts = [[0.3, 0.35, 0.09], [0.66, 0.6, 0.07], [0.42, 0.78, 0.05], [0.72, 0.25, 0.05]];
    pts.forEach(([u, v, r], j) => {
      if ((i + j) % 3 === 2) return;
      const cx = l.x + l.w * u, cy = l.y - l.h * 0.72 * (1 - v);
      s += `<ellipse cx="${cx}" cy="${cy}" rx="${l.h * r}" ry="${l.h * r * 0.8}" fill="${color}" transform="rotate(${l.rot} ${l.x + l.w / 2} ${l.y})"/>`;
    });
  });
  return s;
}

// wooden sign plank with "DINO TOWN"
function plank(cx, cy, w, h, label, font, size) {
  const id = 'p' + (uid++);
  const L = cx - w / 2, T = cy - h / 2;
  let s = `<defs><linearGradient id="${id}g" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#F2B66E"/><stop offset="1" stop-color="#B9733A"/></linearGradient></defs>`;
  s += `<path d="M${L},${T + 10} Q${cx},${T - 14} ${L + w},${T + 10} L${L + w - 8},${T + h} Q${cx},${T + h - 18} ${L + 8},${T + h} Z" fill="${INK}" transform="translate(0,14)" opacity="0.9"/>`;
  s += `<path d="M${L},${T + 10} Q${cx},${T - 14} ${L + w},${T + 10} L${L + w - 8},${T + h} Q${cx},${T + h - 18} ${L + 8},${T + h} Z" fill="url(#${id}g)" stroke="${INK}" stroke-width="12" stroke-linejoin="round"/>`;
  for (let i = 1; i <= 2; i++) s += `<path d="M${L + 40},${T + h * i / 3 + 4} Q${cx},${T + h * i / 3 - 14} ${L + w - 40},${T + h * i / 3 + 4}" fill="none" stroke="#9A5C2C" stroke-width="4" opacity="0.5"/>`;
  [L + 34, L + w - 34].forEach(x => { s += `<circle cx="${x}" cy="${cy}" r="11" fill="#7A4B27" stroke="${INK}" stroke-width="5"/><circle cx="${x - 3}" cy="${cy - 3}" r="3" fill="#FFF" opacity="0.6"/>`; });
  const letters = word(font, label, size, cx, cy + size * 0.36, { tracking: size * 0.08, arc: h * 0.12 });
  s += shapes(letters, `fill="${INK}" stroke="${INK}" stroke-width="16" stroke-linejoin="round"`, 0, 6);
  s += shapes(letters, `fill="${INK}" stroke="${INK}" stroke-width="16" stroke-linejoin="round"`);
  s += shapes(letters, `fill="#FFF4D6"`);
  return s;
}

// green ribbon with folded tails
function ribbon(cx, cy, w, h, label, font, size, c1 = '#8FDB5C', c2 = '#4C9E33', dark = '#2F6E21') {
  const id = 'r' + (uid++);
  const L = cx - w / 2, T = cy - h / 2;
  let s = `<defs><linearGradient id="${id}g" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="${c1}"/><stop offset="1" stop-color="${c2}"/></linearGradient></defs>`;
  const tail = (x, dir) => `<path d="M${x},${T + 34} L${x + dir * 120},${T + 34} L${x + dir * 80},${T + 34 + h / 2} L${x + dir * 120},${T + h + 34} L${x},${T + h + 34} Z" fill="${dark}" stroke="${INK}" stroke-width="12" stroke-linejoin="round"/>`;
  s += tail(L + 40, -1) + tail(L + w - 40, 1);
  s += `<path d="M${L},${T} Q${cx},${T - 50} ${L + w},${T} L${L + w},${T + h} Q${cx},${T + h - 50} ${L},${T + h} Z" fill="url(#${id}g)" stroke="${INK}" stroke-width="12" stroke-linejoin="round"/>`;
  s += `<path d="M${L + 24},${T + 18} Q${cx},${T - 26} ${L + w - 24},${T + 18}" fill="none" stroke="#FFFFFF" stroke-width="9" stroke-linecap="round" opacity="0.4"/>`;
  const letters = word(font, label, size, cx, cy + size * 0.34 - 18, { tracking: size * 0.1, arc: 34 });
  s += shapes(letters, `fill="${INK}" stroke="${INK}" stroke-width="16" stroke-linejoin="round"`, 0, 6);
  s += shapes(letters, `fill="${INK}" stroke="${INK}" stroke-width="16" stroke-linejoin="round"`);
  s += shapes(letters, `fill="#FFF8E4"`);
  return s;
}

// cracked egg (back half + front half) around a dino
function egg(cx, cy, w, inner) {
  const h = w * 1.25, L = cx - w / 2, T = cy - h / 2;
  const zig = Array.from({ length: 9 }, (_, i) => `${L + w * 0.04 + i * w * 0.115},${T + h * 0.42 + (i % 2 ? -1 : 1) * h * 0.06}`).join(' L');
  const back = `<path d="M${L + w * 0.04},${T + h * 0.42} C${L},${T + h * 0.1} ${L + w * 0.25},${T - h * 0.02} ${cx},${T - h * 0.02} C${L + w * 0.75},${T - h * 0.02} ${L + w},${T + h * 0.1} ${L + w * 0.96},${T + h * 0.42} Z" fill="#EBDDC2" stroke="${INK}" stroke-width="12"/>`;
  const front = `<path d="M${zig} C${L + w * 1.02},${T + h * 0.7} ${L + w * 0.82},${T + h} ${cx},${T + h} C${L + w * 0.18},${T + h} ${L - w * 0.02},${T + h * 0.7} ${L + w * 0.04},${T + h * 0.42} Z"
    fill="#FFF7E6" stroke="${INK}" stroke-width="12" stroke-linejoin="round"/>`;
  const dots = [[0.28, 0.66, 0.07], [0.62, 0.8, 0.09], [0.74, 0.58, 0.05], [0.42, 0.88, 0.05]]
    .map(([u, v, r]) => `<ellipse cx="${L + w * u}" cy="${T + h * v}" rx="${w * r}" ry="${w * r * 0.8}" fill="#FFB25B"/>`).join('');
  const shine = `<path d="M${L + w * 0.18},${T + h * 0.62} Q${L + w * 0.16},${T + h * 0.8} ${L + w * 0.3},${T + h * 0.9}" fill="none" stroke="#FFFFFF" stroke-width="12" stroke-linecap="round" opacity="0.8"/>`;
  return back + inner + front + dots + shine;
}

const glow = (cx, cy, rx, ry, c = '#FFF3C4', o = 0.8) => `<ellipse cx="${cx}" cy="${cy}" rx="${rx}" ry="${ry}" fill="url(#softGlow)" opacity="${o}"/>`;
const svgOpen = (W, H) => `<svg xmlns="http://www.w3.org/2000/svg" width="${W}" height="${H}" viewBox="0 0 ${W} ${H}"><defs>
  <radialGradient id="softGlow"><stop offset="0" stop-color="#FFF6D2" stop-opacity="1"/><stop offset="1" stop-color="#FFF6D2" stop-opacity="0"/></radialGradient>
  <linearGradient id="greenFace" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#C4F27F"/><stop offset="0.45" stop-color="#74C94A"/><stop offset="1" stop-color="#3F9A33"/></linearGradient>
  <linearGradient id="goldFace" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#FFF39A"/><stop offset="0.5" stop-color="#FFC233"/><stop offset="1" stop-color="#FF8A1F"/></linearGradient>
  <linearGradient id="skyFace" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#C9F1FF"/><stop offset="0.5" stop-color="#6CCBF5"/><stop offset="1" stop-color="#3A8FD8"/></linearGradient>
  <linearGradient id="plateFace" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#FFC56B"/><stop offset="1" stop-color="#FF8442"/></linearGradient>
</defs>`;

// ---------- option A: "Dino Skin" (green spotted letters with back plates, rex hugging the X, wooden sign) ----------
function optionA() {
  const W = 1400, H = 900;
  const L = word(FONTS.lucky, 'TINY REX', 240, 590, 470, { tracking: 6, arc: 40, tilt: 3, bounce: 10 });
  const rex = dinoImg('Dino_Rex_0');
  return svgOpen(W, H) + glow(W / 2, 400, 640, 330, '#FFF3C4', 0.9) +
    `<image href="${rex}" x="1000" y="150" width="400" height="400"/>` + // stands right behind the X, peeking over it
    plates(L, 'url(#plateFace)', INK) +
    lettering(L, { face: 'url(#greenFace)', side: '#2C6B22', outline: 18, depth: 22, spots: spotsFor(L, '#3E8F2D') }) +
    plank(W / 2 - 30, 690, 720, 150, 'DINO TOWN', FONTS.lucky, 104) +
    sparkle(120, 170, 40, '#FFF6C8') + sparkle(190, 95, 20) + sparkle(1280, 640, 30, '#FFF6C8') + sparkle(80, 640, 22) + '</svg>';
}

// ---------- option B: "Hatch!" (golden REX, sky-blue TINY, baby rex bursting out of a cracked egg) ----------
function optionB() {
  const W = 1400, H = 980;
  const tiny = word(FONTS.lilita, 'TINY', 190, 470, 300, { tracking: 4, tilt: 6, bounce: 8 });
  const rexW = word(FONTS.lilita, 'REX', 330, 520, 600, { tracking: 8, tilt: 4, bounce: 12 });
  const baby = dinoImg('Dino_Rex_0');
  // flying shell pieces: little curved shards with a zigzag edge and an orange dot
  const shard = (x, y, s, r) => `<g transform="translate(${x},${y}) rotate(${r}) scale(${s})">
    <path d="M-40,10 Q-36,-30 0,-38 Q36,-30 40,10 L28,0 L16,14 L4,0 L-8,14 L-20,0 L-30,14 Z" fill="#FFF7E6" stroke="${INK}" stroke-width="9" stroke-linejoin="round"/>
    <ellipse cx="6" cy="-18" rx="9" ry="7" fill="#FFB25B"/></g>`;
  const shells = shard(1260, 150, 1.1, 28) + shard(980, 110, 0.85, -24) + shard(1320, 330, 0.7, 70);
  return svgOpen(W, H) + glow(700, 470, 680, 380, '#FFF3C4', 0.95) +
    egg(1100, 470, 330, `<image href="${baby}" x="905" y="160" width="390" height="390"/>`) + shells +
    lettering(tiny, { face: 'url(#skyFace)', side: '#2A6AA8', outline: 16, depth: 16 }) +
    lettering(rexW, { face: 'url(#goldFace)', side: '#B4471B', outline: 20, depth: 26 }) +
    ribbon(W / 2, 800, 860, 140, 'DINO TOWN', FONTS.lilita, 96) +
    sparkle(130, 250, 40, '#FFF6C8') + sparkle(1290, 690, 34, '#FFF6C8') + sparkle(820, 160, 22) + sparkle(210, 620, 24) + '</svg>';
}

// ---------- option C: "Town Badge" (round sky emblem with the town, arched title, ribbon) ----------
function optionC() {
  const W = 1400, H = 1100, cx = 700, cy = 520, R = 330;
  const town = uri(path.join(ART, 'UI/Buildings/nursery.png'));
  const pip = dinoImg('Dino_Guide');
  const tri = dinoImg('Dino_Trike_0');
  let rays = '';
  for (let i = 0; i < 16; i++) {
    const a0 = i / 16 * Math.PI * 2, a1 = a0 + Math.PI / 16;
    rays += `<path d="M${cx},${cy} L${cx + Math.cos(a0) * R * 1.4},${cy + Math.sin(a0) * R * 1.4} L${cx + Math.cos(a1) * R * 1.4},${cy + Math.sin(a1) * R * 1.4} Z" fill="#FFFFFF" opacity="0.18"/>`;
  }
  const badge = `<clipPath id="disc"><circle cx="${cx}" cy="${cy}" r="${R}"/></clipPath>
    <circle cx="${cx}" cy="${cy + 16}" r="${R + 34}" fill="${INK}"/>
    <circle cx="${cx}" cy="${cy}" r="${R + 34}" fill="#F2B66E" stroke="${INK}" stroke-width="12"/>
    <circle cx="${cx}" cy="${cy}" r="${R + 34}" fill="none" stroke="#FFE3B0" stroke-width="6" stroke-dasharray="4 22" stroke-linecap="round" transform="scale(0.94) translate(${cx * 0.064},${cy * 0.064})"/>
    <g clip-path="url(#disc)">
      <rect x="${cx - R}" y="${cy - R}" width="${2 * R}" height="${2 * R}" fill="#FFC489"/>
      <rect x="${cx - R}" y="${cy - R}" width="${2 * R}" height="${R}" fill="#FFAE70"/>
      ${rays}
      <ellipse cx="${cx}" cy="${cy + R * 0.95}" rx="${R * 1.3}" ry="${R * 0.62}" fill="#74C94A" stroke="${INK}" stroke-width="10"/>
      <image href="${town}" x="${cx - 260}" y="${cy - 250}" width="520" height="520"/>
      <image href="${tri}" x="${cx + 60}" y="${cy + 20}" width="300" height="300"/>
      <image href="${pip}" x="${cx - 330}" y="${cy + 10}" width="330" height="330"/>
    </g>
    <circle cx="${cx}" cy="${cy}" r="${R}" fill="none" stroke="${INK}" stroke-width="12"/>`;
  const title = word(FONTS.lucky, 'TINY REX', 210, cx, 250, { tracking: 6, arc: 70, tilt: 4, bounce: 6 });
  return svgOpen(W, H) + glow(cx, cy, 640, 520, '#FFF3C4', 0.8) + badge +
    plates(title, 'url(#plateFace)', INK, 0.8) +
    lettering(title, { face: 'url(#goldFace)', side: '#B4471B', outline: 18, depth: 20 }) +
    ribbon(cx, 900, 900, 150, 'DINO TOWN', FONTS.lucky, 100) +
    sparkle(220, 470, 40, '#FFF6C8') + sparkle(1180, 520, 34, '#FFF6C8') + sparkle(1210, 330, 22) + '</svg>';
}

function render(svg, file, width) {
  const png = new Resvg(svg, { fitTo: width ? { mode: 'width', value: width } : undefined, font: { loadSystemFonts: false } }).render().asPng();
  fs.writeFileSync(file, png);
  console.log('wrote', file);
  return file;
}

module.exports = { FONTS, INK, word, shapes, lettering, plates, ribbon, plank, sparkle, svgOpen, dinoImg, uri };
if (require.main !== module) return;

const OPTIONS = { A: optionA, B: optionB, C: optionC };
const files = {};
for (const [k, fn] of Object.entries(OPTIONS)) files[k] = render(fn(), path.join(outDir, `Logo_${k}.png`));

if (pick && OPTIONS[pick]) {
  fs.copyFileSync(files[pick], path.join(ART, 'Loading/Logo.png'));
  fs.mkdirSync(path.join(ROOT, 'StoreArt/logo'), { recursive: true });
  fs.copyFileSync(files[pick], path.join(ROOT, 'StoreArt/logo/chosen.png')); // storeart.js + shots.js use this one
  console.log('Logo', pick, 'is now the game logo (Assets/_Game/Art/Loading/Logo.png)');
} else {
  // comparison sheet on a warm sky and a dark background (how it reads on both)
  const cell = (k, x, y, bg) => `<rect x="${x}" y="${y}" width="900" height="640" rx="24" fill="${bg}"/>
    <image href="${uri(files[k])}" x="${x + 20}" y="${y + 20}" width="860" height="600" preserveAspectRatio="xMidYMid meet"/>
    <text x="${x + 30}" y="${y + 60}" font-size="44" font-family="sans-serif" font-weight="bold" fill="#2B2420">${k}</text>`;
  const sheet = `<svg xmlns="http://www.w3.org/2000/svg" width="2800" height="1360" viewBox="0 0 2800 1360">
    <rect width="2800" height="1360" fill="#EDE3D3"/>
    ${['A', 'B', 'C'].map((k, i) => cell(k, 20 + i * 920, 20, '#FFD9AE')).join('')}
    ${['A', 'B', 'C'].map((k, i) => cell(k, 20 + i * 920, 700, '#3B2E57')).join('')}
  </svg>`;
  new Resvg(sheet, { font: { loadSystemFonts: true } }).render().asPng();
  fs.writeFileSync(path.join(outDir, 'LogoOptions.png'), new Resvg(sheet, { font: { loadSystemFonts: true } }).render().asPng());
  console.log('wrote', path.join(outDir, 'LogoOptions.png'));
}
