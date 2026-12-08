// "Tiny Rex Rounded": the game's own monoline rounded typeface (based on the studio's Mochiplop generator).
// Every glyph is a skeleton of strokes (lines, soft squircle arcs, dots) expanded to an outline with round ends,
// so the whole alphabet shares one soft, friendly, premium look. Softer bowls than Mochiplop (SQUIRCLE 2.2).
//
// Usage (from this folder): npm install, then
//   node rexfont.js "../../Assets/_Game/Art/Fonts"
// Writes TinyRexRounded-Regular.ttf (body text) and TinyRexRounded-Bold.ttf (titles, buttons, numbers).
const fs = require('fs');
const path = require('path');
let opentype;
try { opentype = require('opentype.js'); }
catch { opentype = require('D:/studio projects/Mochiplop/Tools/FontGenerator/node_modules/opentype.js'); }

const STEPS = 96;   // segments per full ellipse
const CAP = 20;     // segments per round end cap
let SB = 48;        // side bearing, font units (set per weight)

// ---------- outline geometry ----------
function area(pts) {
  let a = 0;
  for (let i = 0; i < pts.length; i++) {
    const p = pts[i], q = pts[(i + 1) % pts.length];
    a += p[0] * q[1] - q[0] * p[1];
  }
  return a / 2;
}
// TrueType: filled contours clockwise (negative area in y-up), holes counter-clockwise.
const cw = pts => (area(pts) > 0 ? pts.slice().reverse() : pts);
const ccw = pts => (area(pts) < 0 ? pts.slice().reverse() : pts);

function capsule(x1, y1, x2, y2, h) {
  let dx = x2 - x1, dy = y2 - y1;
  const len = Math.hypot(dx, dy);
  if (len < 1e-6) { dx = 1; dy = 0; } else { dx /= len; dy /= len; }
  const th = Math.atan2(dx, -dy); // angle of the normal (-dy, dx)
  const pts = [];
  for (let i = 0; i <= CAP; i++) { const a = th + Math.PI * i / CAP; pts.push([x1 + h * Math.cos(a), y1 + h * Math.sin(a)]); }
  for (let i = 0; i <= CAP; i++) { const a = th + Math.PI + Math.PI * i / CAP; pts.push([x2 + h * Math.cos(a), y2 + h * Math.sin(a)]); }
  return [cw(pts)];
}

function dot(cx, cy, r) {
  const pts = [];
  for (let i = 0; i < STEPS; i++) { const a = 2 * Math.PI * i / STEPS; pts.push([cx + r * Math.cos(a), cy + r * Math.sin(a)]); }
  return [cw(pts)];
}

// Bowls are soft squircles: a little squarer than a circle, friendly but modern. 2 = plain ellipse.
const SQUIRCLE = 2.2;
const sq = u => Math.sign(u) * Math.pow(Math.abs(u), 2 / SQUIRCLE);

// Squircle arc stroke from a0 to a1 degrees (counter-clockwise, 0 = right). >= 360 = closed ring.
function arc(cx, cy, rx, ry, a0, a1, h) {
  const P = t => [cx + rx * sq(Math.cos(t)), cy + ry * sq(Math.sin(t))];
  const N = t => {
    const e = 1e-4, p1 = P(t - e), p2 = P(t + e);
    const tx = p2[0] - p1[0], ty = p2[1] - p1[1], l = Math.hypot(tx, ty) || 1;
    return [ty / l, -tx / l];
  };
  const span = a1 - a0;
  if (span >= 359.9) {
    const outer = [], inner = [];
    for (let i = 0; i < STEPS; i++) {
      const t = 2 * Math.PI * i / STEPS, p = P(t), n = N(t);
      outer.push([p[0] + h * n[0], p[1] + h * n[1]]);
      inner.push([p[0] - h * n[0], p[1] - h * n[1]]);
    }
    return [cw(outer), ccw(inner)];
  }
  const t0 = a0 * Math.PI / 180, t1 = a1 * Math.PI / 180;
  const steps = Math.max(8, Math.ceil(STEPS * span / 360));
  const outer = [], inner = [];
  for (let i = 0; i <= steps; i++) {
    const t = t0 + (t1 - t0) * i / steps, p = P(t), n = N(t);
    outer.push([p[0] + h * n[0], p[1] + h * n[1]]);
    inner.push([p[0] - h * n[0], p[1] - h * n[1]]);
  }
  const pts = outer.slice();
  { const p = P(t1), n = N(t1), b = Math.atan2(n[1], n[0]);
    for (let i = 1; i < CAP; i++) { const a = b + Math.PI * i / CAP; pts.push([p[0] + h * Math.cos(a), p[1] + h * Math.sin(a)]); } }
  pts.push(...inner.reverse());
  { const p = P(t0), n = N(t0), b = Math.atan2(-n[1], -n[0]);
    for (let i = 1; i < CAP; i++) { const a = b + Math.PI * i / CAP; pts.push([p[0] + h * Math.cos(a), p[1] + h * Math.sin(a)]); } }
  return [cw(pts)];
}

// ---------- the alphabet ----------
function glyphs(H, xh, cap) {
  const B = H, C = cap - H, X = xh - H, A = cap + 40 - H, D = -200 + H;
  const XM = (B + X) / 2, CM = (B + C) / 2;
  const L = (x1, y1, x2, y2) => ['L', x1, y1, x2, y2];
  const E = (cx, cy, rx, ry, a0, a1) => ['E', cx, cy, rx, ry, a0, a1];
  const O = (cx, cy, r) => ['O', cx, cy, r];
  const dotR = H * 1.22;
  const XR = (X - B) / 2;

  const g = {};
  g.a = [E(180, XM, 180, XR, 0, 360), L(360, X, 360, B)];
  g.b = [L(0, A, 0, B), E(180, XM, 180, XR, 0, 360)];
  g.c = [E(190, XM, 190, XR, 42, 318)];
  g.d = [E(180, XM, 180, XR, 0, 360), L(360, A, 360, B)];
  g.e = [L(0, XM + 6, 380, XM + 6), E(190, XM, 190, XR, 0, 322)];
  g.f = [L(120, B, 120, A - 80), E(240, A - 80, 120, 80, 25, 180), L(0, X, 260, X)];
  g.g = [E(180, XM, 180, XR, 0, 360), L(360, X, 360, D + 120), E(180, D + 120, 180, 120, 195, 360)];
  g.h = [L(0, A, 0, B), E(180, XM + 30, 180, XR - 30, 0, 180), L(360, XM + 30, 360, B)];
  g.i = [L(0, X, 0, B), O(0, X + H + 110, dotR)];
  g.j = [L(160, X, 160, D + 110), E(50, D + 110, 110, 110, 195, 360), O(160, X + H + 110, dotR)];
  g.k = [L(0, A, 0, B), L(0, 180, 320, X), L(110, 290, 340, B)];
  g.l = [L(0, A, 0, B + 40), E(110, B + 40, 110, 40, 180, 270)];
  g.m = [L(0, X, 0, B), E(135, XM + 30, 135, XR - 30, 0, 180), L(270, XM + 30, 270, B),
         E(405, XM + 30, 135, XR - 30, 0, 180), L(540, XM + 30, 540, B)];
  g.n = [L(0, X, 0, B), E(180, XM + 30, 180, XR - 30, 0, 180), L(360, XM + 30, 360, B)];
  g.o = [E(200, XM, 200, XR, 0, 360)];
  g.p = [L(0, X, 0, D), E(180, XM, 180, XR, 0, 360)];
  g.q = [E(180, XM, 180, XR, 0, 360), L(360, X, 360, D)];
  g.r = [L(0, X, 0, B), E(160, XM + 30, 160, XR - 30, 55, 180)];
  g.s = [E(150, XM + XR / 2, 150, XR / 2, 25, 270), E(150, XM - XR / 2, 150, XR / 2, 205, 450)];
  g.t = [L(110, A - 60, 110, B + 120), E(230, B + 120, 120, 120, 180, 300), L(0, X, 260, X)];
  g.u = [L(0, X, 0, XM - 30), E(180, XM - 30, 180, XR - 30, 180, 360), L(360, X, 360, B)];
  g.v = [L(0, X, 180, B), L(180, B, 360, X)];
  g.w = [L(0, X, 130, B), L(130, B, 260, X - 40), L(260, X - 40, 390, B), L(390, B, 520, X)];
  g.x = [L(0, X, 340, B), L(340, X, 0, B)];
  g.y = [L(0, X, 185, B + 40), L(370, X, 120, D)];
  g.z = [L(0, X, 340, X), L(340, X, 0, B), L(0, B, 340, B)];
  g['é'] = g.e.concat([L(160, X + 90, 250, X + 210)]);
  g['è'] = g.e.concat([L(230, X + 90, 140, X + 210)]);

  const CR = (C - B) / 2;
  g.A = [L(0, B, 215, C), L(215, C, 430, B), L(75, B + 170, 355, B + 170)];
  g.B = [L(0, C, 0, B), L(0, C, 190, C), E(190, CM + CR / 2 + 8, 150, CR / 2 - 8, -90, 90), L(0, CM + 16, 200, CM + 16),
         E(200, (CM + 16 + B) / 2, 170, (CM + 16 - B) / 2, -90, 90), L(0, B, 200, B)];
  g.C = [E(250, CM, 250, CR, 45, 315)];
  g.D = [L(0, C, 0, B), L(0, C, 150, C), E(150, CM, 240, CR, -90, 90), L(0, B, 150, B)];
  g.E = [L(0, C, 0, B), L(0, C, 340, C), L(0, CM, 300, CM), L(0, B, 340, B)];
  g.F = [L(0, C, 0, B), L(0, C, 340, C), L(0, CM, 300, CM)];
  g.G = [E(250, CM, 250, CR, 40, 360), L(500, CM, 320, CM)];
  g.H = [L(0, C, 0, B), L(400, C, 400, B), L(0, CM, 400, CM)];
  g.I = [L(0, C, 0, B)];
  g.J = [L(300, C, 300, B + 150), E(150, B + 150, 150, 150, 180, 360)];
  g.K = [L(0, C, 0, B), L(0, 220, 360, C), L(140, 340, 390, B)];
  g.L = [L(0, C, 0, B), L(0, B, 320, B)];
  g.M = [L(0, B, 0, C), L(0, C, 250, B + 170), L(250, B + 170, 500, C), L(500, C, 500, B)];
  g.N = [L(0, B, 0, C), L(0, C, 400, B), L(400, B, 400, C)];
  g.O = [E(265, CM, 265, CR, 0, 360)];
  g.P = [L(0, C, 0, B), L(0, C, 190, C), E(190, C - 145, 160, 145, -90, 90), L(0, C - 290, 190, C - 290)];
  g.Q = [E(265, CM, 265, CR, 0, 360), L(390, B + 130, 540, B - 30)];
  g.R = [L(0, C, 0, B), L(0, C, 190, C), E(190, C - 145, 160, 145, -90, 90), L(0, C - 290, 190, C - 290), L(190, C - 290, 380, B)];
  g.S = [E(200, CM + CR / 2, 190, CR / 2, 25, 270), E(200, CM - CR / 2, 200, CR / 2, 205, 450)];
  g.T = [L(0, C, 420, C), L(210, C, 210, B)];
  g.U = [L(0, C, 0, B + 200), E(200, B + 200, 200, 200, 180, 360), L(400, B + 200, 400, C)];
  g.V = [L(0, C, 215, B), L(215, B, 430, C)];
  g.W = [L(0, C, 150, B), L(150, B, 300, C - 120), L(300, C - 120, 450, B), L(450, B, 600, C)];
  g.X = [L(0, C, 400, B), L(400, C, 0, B)];
  g.Y = [L(0, C, 210, CM), L(420, C, 210, CM), L(210, CM, 210, B)];
  g.Z = [L(0, C, 380, C), L(380, C, 0, B), L(0, B, 380, B)];
  g['É'] = g.E.concat([L(150, C + 90, 250, C + 200)]);

  g['0'] = [E(190, CM, 190, CR, 0, 360)];
  g['1'] = [L(150, C, 150, B), L(150, C, 30, C - 110)];
  g['2'] = [E(180, C - 160, 180, 160, -38, 165), L(180 + 180 * Math.cos(-38 * Math.PI / 180), C - 160 + 160 * Math.sin(-38 * Math.PI / 180), 0, B),
            L(0, B, 370, B)];
  g['3'] = [E(170, C - 140, 170, 140, -90, 160), E(175, B + 145, 190, 145, -160, 90)];
  g['4'] = [L(290, C, 290, B), L(290, C, 0, B + 170), L(0, B + 170, 380, B + 170)];
  g['5'] = [L(340, C, 30, C), L(30, C, 15, CM + 20), E(185, B + 160, 190, 160, 200, 500)];
  g['6'] = [E(190, B + 160, 190, 160, 0, 360), E(230, CM, 220, CR, 62, 190)];
  g['7'] = [L(0, C, 370, C), L(370, C, 120, B)];
  g['8'] = [E(190, C - 135, 165, 135, 0, 360), E(190, B + 150, 190, 150, 0, 360)];
  g['9'] = [E(190, C - 160, 190, 160, 0, 360), E(150, CM, 220, CR, 242, 370)];

  g['.'] = [O(0, B + 16, dotR)];
  g[','] = [O(0, B + 16, dotR), L(0, B + 16, -40, B - 170)];
  g[':'] = [O(0, B + 16, dotR), O(0, X - 16, dotR)];
  g[';'] = [O(0, B + 16, dotR), L(0, B + 16, -40, B - 170), O(0, X - 16, dotR)];
  g['!'] = [L(0, C, 0, B + 200), O(0, B + 16, dotR)];
  g['?'] = [E(170, C - 150, 170, 150, -55, 165), L(170 + 170 * Math.cos(-55 * Math.PI / 180), C - 150 + 150 * Math.sin(-55 * Math.PI / 180), 170, B + 210),
            O(170, B + 16, dotR)];
  g["'"] = [L(0, C, 0, C - 190)];
  g['"'] = [L(0, C, 0, C - 190), L(170, C, 170, C - 190)];
  g['’'] = [O(30, C - 30, dotR), L(30, C - 30, -10, C - 200)];
  g['‘'] = [O(0, C - 140, dotR), L(0, C - 140, 40, C + 30)];
  g['”'] = [O(30, C - 30, dotR), L(30, C - 30, -10, C - 200), O(200, C - 30, dotR), L(200, C - 30, 160, C - 200)];
  g['“'] = [O(0, C - 140, dotR), L(0, C - 140, 40, C + 30), O(170, C - 140, dotR), L(170, C - 140, 210, C + 30)];
  g['-'] = [L(0, 300, 220, 300)];
  g['–'] = [L(0, 300, 380, 300)];
  g['—'] = [L(0, 300, 760, 300)];
  g['('] = [E(240, CM - 10, 220, CR + 90, 118, 242)];
  g[')'] = [E(-120, CM - 10, 220, CR + 90, -62, 62)];
  g['['] = [L(0, C + 60, 0, B - 120), L(0, C + 60, 130, C + 60), L(0, B - 120, 130, B - 120)];
  g[']'] = [L(130, C + 60, 130, B - 120), L(0, C + 60, 130, C + 60), L(0, B - 120, 130, B - 120)];
  g['/'] = [L(0, B - 80, 300, C + 60)];
  g['\\'] = [L(0, C + 60, 300, B - 80)];
  g['+'] = [L(0, 300, 320, 300), L(160, 140, 160, 460)];
  g['='] = [L(0, 380, 320, 380), L(0, 220, 320, 220)];
  g['<'] = [L(300, 470, 0, 300), L(0, 300, 300, 130)];
  g['>'] = [L(0, 470, 300, 300), L(300, 300, 0, 130)];
  g['›'] = [L(0, 450, 160, 300), L(160, 300, 0, 150)];
  g['‹'] = [L(160, 450, 0, 300), L(0, 300, 160, 150)];
  g['_'] = [L(0, -110, 420, -110)];
  g['×'] = [L(0, 170, 260, 430), L(0, 430, 260, 170)];
  g['·'] = [O(0, 300, dotR * 0.8)];
  g['•'] = [O(0, 300, dotR * 1.3)];
  g['…'] = [O(0, B + 16, dotR), O(230, B + 16, dotR), O(460, B + 16, dotR)];
  g['%'] = [O(0, C - 90, dotR * 1.25), O(380, B + 90, dotR * 1.25), L(360, C, 20, B)];
  g['#'] = [L(110, C - 40, 70, B + 20), L(290, C - 40, 250, B + 20), L(0, 470, 380, 470), L(-20, 290, 360, 290)];
  g['$'] = [E(200, CM + CR / 2 - 20, 170, CR / 2 - 20, 25, 270), E(200, CM - CR / 2 + 20, 180, CR / 2 - 20, 205, 450), L(200, C + 50, 200, B - 50)];
  g['&'] = [E(170, C - 120, 120, 120, -40, 220), L(170 + 120 * Math.cos(-40 * Math.PI / 180), C - 120 + 120 * Math.sin(-40 * Math.PI / 180), 0, B + 160 - 60),
            E(170, B + 160, 170, 160, 160, 330), L(170 + 170 * Math.cos(330 * Math.PI / 180), B + 160 + 160 * Math.sin(330 * Math.PI / 180), 430, B)];
  g['*'] = [L(150, 600, 150, 340), L(37, 535, 263, 405), L(37, 405, 263, 535)];
  g['@'] = [E(320, CM - 40, 320, CR + 40, 20, 345), E(300, CM - 40, 120, 130, 0, 360), L(420, CM + 90, 430, CM - 140)];
  return { glyphs: g, tabular: ['0', '1', '2', '3', '4', '5', '6', '7', '8', '9'] };
}

function shapeContours(s, h) {
  switch (s[0]) {
    case 'L': return capsule(s[1], s[2], s[3], s[4], h);
    case 'E': return arc(s[1], s[2], s[3], s[4], s[5], s[6], h);
    case 'O': return dot(s[1], s[2], s[3]);
  }
  return [];
}

// H = half stroke, xh = x-height, cap = cap height (font units).
function buildFont(H, xh, cap, familyName, styleName, weightClass, outFile) {
  SB = Math.round(34 + H * 0.33);
  const { glyphs: defs, tabular } = glyphs(H, xh, cap);
  const list = [new opentype.Glyph({ name: '.notdef', unicode: 0, advanceWidth: 500, path: new opentype.Path() })];
  list.push(new opentype.Glyph({ name: 'space', unicode: 32, advanceWidth: 250, path: new opentype.Path() }));
  list.push(new opentype.Glyph({ name: 'nbspace', unicode: 160, advanceWidth: 250, path: new opentype.Path() }));
  const digitWidth = 380 + 2 * H + 2 * SB;

  for (const ch of Object.keys(defs)) {
    let contours = [];
    for (const s of defs[ch]) contours = contours.concat(shapeContours(s, H));
    let minX = Infinity, maxX = -Infinity;
    for (const c of contours) for (const p of c) { minX = Math.min(minX, p[0]); maxX = Math.max(maxX, p[0]); }
    const inkW = maxX - minX;
    const tab = tabular.includes(ch);
    const adv = Math.round(tab ? digitWidth : inkW + 2 * SB);
    const shift = (tab ? (digitWidth - inkW) / 2 : SB) - minX;
    const p = new opentype.Path();
    for (const c of contours) {
      c.forEach((pt, i) => {
        const x = Math.round(pt[0] + shift), y = Math.round(pt[1]);
        if (i === 0) p.moveTo(x, y); else p.lineTo(x, y);
      });
      p.close();
    }
    const code = ch.codePointAt(0);
    list.push(new opentype.Glyph({ name: 'uni' + code.toString(16).toUpperCase().padStart(4, '0'), unicode: code, advanceWidth: adv, path: p }));
  }

  const font = new opentype.Font({
    familyName, styleName, unitsPerEm: 1000, ascender: 900, descender: -260,
    designer: 'Plunkiva Studio', manufacturer: 'Plunkiva Studio', copyright: 'Copyright 2026 Plunkiva Studio',
    version: '1.000', glyphs: list,
  });
  font.tables.os2 = Object.assign(font.tables.os2 || {}, { usWeightClass: weightClass });
  fs.mkdirSync(path.dirname(outFile), { recursive: true });
  fs.writeFileSync(outFile, Buffer.from(font.toArrayBuffer()));
  console.log('wrote', outFile, list.length, 'glyphs');
}

if (require.main === module) {
  const outDir = process.argv[2] || '.';
  buildFont(46, 530, 700, 'Tiny Rex Rounded', 'Regular', 400, path.join(outDir, 'TinyRexRounded-Regular.ttf'));
  buildFont(68, 545, 712, 'Tiny Rex Rounded Bold', 'Bold', 700, path.join(outDir, 'TinyRexRounded-Bold.ttf'));
}
