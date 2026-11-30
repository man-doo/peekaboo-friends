/* 빼꼼 친구들 — 말랑 찹쌀떡 그림체 엔진
   viewBox 0 0 160 160, 바닥 y=150. 머리와 몸이 하나인 떡 모양 + 몸에 콩 붙은 짧은 손.
   render(friend, gestureId, uid) → <svg> 문자열. 움직임은 CSS 클래스(bob, blink, wave …)로 준다. */
(function (root) {
  'use strict';

  // ── 색 ──
  const hx = c => [1, 3, 5].map(i => parseInt(c.substr(i, 2), 16));
  const mix = (a, b, t) => { const x = hx(a), y = hx(b); return '#' + x.map((v, i) => Math.round(v + (y[i] - v) * t).toString(16).padStart(2, '0')).join(''); };
  const lt = (c, t) => mix(c, '#ffffff', t), dk = (c, t) => mix(c, '#000000', t);
  const lum = c => { const [r, g, b] = hx(c); return (0.299 * r + 0.587 * g + 0.114 * b) / 255; };
  const isWhite = c => lum(c) > .93;
  const EYE = '#3A2E2A', PINK = '#FFB3C1', RED = '#F26B6B', GOLD = '#FFCF5C', BLUE = '#7FB2F0', GREEN = '#5DBE7E';

  // ── 도형 ──
  const el = (t, a) => `<${t} ${a}/>`;
  const P = (d, f, x = '') => el('path', `d="${d}" fill="${f}" ${x}`);
  const E = (cx, cy, rx, ry, f, x = '') => el('ellipse', `cx="${cx}" cy="${cy}" rx="${rx}" ry="${ry}" fill="${f}" ${x}`);
  const C = (cx, cy, r, f, x = '') => el('circle', `cx="${cx}" cy="${cy}" r="${r}" fill="${f}" ${x}`);
  const R = (x0, y, w, h, rx, f, x = '') => el('rect', `x="${x0}" y="${y}" width="${w}" height="${h}" rx="${rx}" fill="${f}" ${x}`);
  const L = (d, c, w, x = '') => el('path', `d="${d}" fill="none" stroke="${c}" stroke-width="${w}" stroke-linecap="round" stroke-linejoin="round" ${x}`);
  const G = (cls, ox, oy, inner) => `<g class="${cls}" style="transform-origin:${ox}px ${oy}px">${inner}</g>`;
  const MIR = s => `<g transform="matrix(-1 0 0 1 160 0)">${s}</g>`;
  const pair = s => s + MIR(s);
  const rot = (deg, x, y) => `transform="rotate(${deg} ${x} ${y})"`;

  // ── 몸 모양 ──
  const GEO = {
    round: { path: 'M 28,130 C 24,96 44,58 80,58 C 116,58 136,96 132,130 C 130,148 30,148 28,130 Z', top: 58, eyeY: 100, eyeDX: 14, mouthY: 107, blushY: 107, blushDX: 26, earX: 48, earY: 72, neckY: 118, neckL: 30, neckR: 130, side: 30, belly: [80, 124, 22, 14] },
    flat: { path: 'M 18,132 C 16,106 42,80 80,80 C 118,80 144,106 142,132 C 140,148 20,148 18,132 Z', top: 80, eyeY: 110, eyeDX: 16, mouthY: 117, blushY: 117, blushDX: 31, earX: 42, earY: 92, neckY: 124, neckL: 20, neckR: 140, side: 20, belly: [80, 130, 28, 11] },
    box: { path: 'M 34,140 L 34,84 Q 34,76 42,76 L 118,76 Q 126,76 126,84 L 126,140 Q 126,146 120,146 L 40,146 Q 34,146 34,140 Z', top: 76, eyeY: 104, eyeDX: 14, mouthY: 111, blushY: 111, blushDX: 26, earX: 50, earY: 86, neckY: 122, neckL: 34, neckR: 126, side: 34, belly: null },
    ball: { path: 'M 80,62 C 106,62 126,82 126,108 C 126,134 106,148 80,148 C 54,148 34,134 34,108 C 34,82 54,62 80,62 Z', top: 62, eyeY: 102, eyeDX: 14, mouthY: 109, blushY: 109, blushDX: 26, earX: 50, earY: 74, neckY: 120, neckL: 36, neckR: 124, side: 34, belly: null },
    bell: { path: 'M 80,64 C 104,64 112,86 114,112 C 116,128 124,134 130,140 Q 132,146 124,146 L 36,146 Q 28,146 30,140 C 36,134 44,128 46,112 C 48,86 56,64 80,64 Z', top: 64, eyeY: 102, eyeDX: 13, mouthY: 109, blushY: 109, blushDX: 24, earX: 52, earY: 76, neckY: 120, neckL: 44, neckR: 116, side: 38, belly: null },
    tree: { path: 'M 80,40 C 92,56 116,92 130,128 C 134,140 130,146 120,146 L 40,146 C 30,146 26,140 30,128 C 44,92 68,56 80,40 Z', top: 44, eyeY: 108, eyeDX: 14, mouthY: 115, blushY: 115, blushDX: 26, earX: 56, earY: 70, neckY: 124, neckL: 34, neckR: 126, side: 32, belly: null },
    mug: { path: 'M 38,140 L 38,80 Q 38,74 44,74 L 116,74 Q 122,74 122,80 L 122,140 Q 122,146 116,146 L 44,146 Q 38,146 38,140 Z', top: 74, eyeY: 106, eyeDX: 14, mouthY: 113, blushY: 113, blushDX: 26, earX: 52, earY: 84, neckY: 124, neckL: 38, neckR: 122, side: 38, belly: null },
    candle: { path: 'M 50,140 L 50,82 Q 50,72 60,72 L 100,72 Q 110,72 110,82 L 110,140 Q 110,146 104,146 L 56,146 Q 50,146 50,140 Z', top: 72, eyeY: 104, eyeDX: 12, mouthY: 111, blushY: 111, blushDX: 21, earX: 58, earY: 80, neckY: 124, neckL: 50, neckR: 110, side: 50, belly: null },
    star: { path: '', top: 46, eyeY: 100, eyeDX: 12, mouthY: 107, blushY: 107, blushDX: 23, earX: 56, earY: 70, neckY: 120, neckL: 50, neckR: 110, side: 36, belly: null },
  };
  // 별 모양(모서리 둥글게)
  (function () { let d = ''; for (let i = 0; i < 10; i++) { const t = -Math.PI / 2 + i * Math.PI / 5, r = i % 2 ? 30 : 64; d += (i ? ' L ' : 'M ') + (80 + Math.cos(t) * r).toFixed(1) + ',' + (104 + Math.sin(t) * r).toFixed(1); } GEO.star.path = d + ' Z'; })();

  // ── 귀 (왼쪽 기준, 오른쪽은 거울) ──
  const EARS = {
    cat: (g, c, i) => pair(P(`M ${g.earX - 14},${g.earY + 10} Q ${g.earX - 15},${g.earY - 20} ${g.earX - 5},${g.earY - 27} Q ${g.earX + 1},${g.earY - 30} ${g.earX + 7},${g.earY - 23} L ${g.earX + 18},${g.earY + 2} Z`, c) + P(`M ${g.earX - 7},${g.earY} Q ${g.earX - 8},${g.earY - 15} ${g.earX - 3},${g.earY - 19} L ${g.earX + 7},${g.earY - 6} Z`, i)),
    big: (g, c, i) => pair(P(`M ${g.earX - 18},${g.earY + 12} Q ${g.earX - 22},${g.earY - 26} ${g.earX - 8},${g.earY - 34} Q ${g.earX},${g.earY - 37} ${g.earX + 6},${g.earY - 28} L ${g.earX + 20},${g.earY} Z`, c) + P(`M ${g.earX - 10},${g.earY + 2} Q ${g.earX - 13},${g.earY - 20} ${g.earX - 6},${g.earY - 25} L ${g.earX + 8},${g.earY - 6} Z`, i)),
    small: (g, c, i) => pair(P(`M ${g.earX - 6},${g.earY + 8} Q ${g.earX - 8},${g.earY - 12} ${g.earX},${g.earY - 17} Q ${g.earX + 5},${g.earY - 19} ${g.earX + 9},${g.earY - 13} L ${g.earX + 18},${g.earY + 2} Z`, c) + P(`M ${g.earX},${g.earY + 2} Q ${g.earX - 1},${g.earY - 8} ${g.earX + 2},${g.earY - 11} L ${g.earX + 10},${g.earY - 2} Z`, i)),
    round: (g, c, i) => pair(C(g.earX, g.earY - 6, 12.5, c) + C(g.earX, g.earY - 6, 6.5, i)),
    roundS: (g, c, i) => pair(C(g.earX + 4, g.earY - 4, 9, c) + C(g.earX + 4, g.earY - 4, 4.6, i)),
    mouse: (g, c, i) => pair(C(g.earX - 4, g.earY - 8, 17, c) + C(g.earX - 4, g.earY - 8, 10, i)),
    koala: (g, c, i) => pair(C(g.earX - 8, g.earY - 2, 16, c) + C(g.earX - 7, g.earY - 1, 9.5, '#F4F1F4')),
    long: (g, c, i) => pair(E(g.earX + 10, g.earY - 26, 9.5, 25, c, rot(-8, g.earX + 10, g.earY - 26)) + E(g.earX + 10, g.earY - 24, 4.5, 17, i, rot(-8, g.earX + 10, g.earY - 24))),
    longS: (g, c, i) => pair(E(g.earX + 6, g.earY - 16, 7, 15, c, rot(-14, g.earX + 6, g.earY - 16)) + E(g.earX + 6, g.earY - 15, 3.2, 9, i, rot(-14, g.earX + 6, g.earY - 15))),
    deer: (g, c, i) => pair(E(g.earX - 6, g.earY + 6, 11, 5.5, c, rot(-25, g.earX - 6, g.earY + 6)) + E(g.earX - 6, g.earY + 6, 6, 2.6, i, rot(-25, g.earX - 6, g.earY + 6))),
    pig: (g, c, i) => pair(P(`M ${g.earX - 4},${g.earY + 6} Q ${g.earX - 10},${g.earY - 14} ${g.earX + 4},${g.earY - 16} Q ${g.earX + 14},${g.earY - 8} ${g.earX + 16},${g.earY + 2} Z`, c) + P(`M ${g.earX},${g.earY + 2} Q ${g.earX - 3},${g.earY - 9} ${g.earX + 5},${g.earY - 10} Q ${g.earX + 10},${g.earY - 5} ${g.earX + 11},${g.earY + 1} Z`, i)),
    side: (g, c, i) => pair(E(g.earX - 14, g.earY + 16, 12, 6, c, rot(-18, g.earX - 14, g.earY + 16)) + E(g.earX - 14, g.earY + 16, 6.5, 3, i, rot(-18, g.earX - 14, g.earY + 16))),
    owl: (g, c) => pair(P(`M ${g.earX},${g.earY + 4} L ${g.earX - 2},${g.earY - 16} L ${g.earX + 14},${g.earY - 2} Z`, c)),
    monkey: (g, c, i) => pair(C(g.side - 2, g.eyeY - 2, 10, c) + C(g.side - 2, g.eyeY - 2, 5.5, i)),
    none: () => '',
  };
  // 앞으로 늘어진 귀 (몸 위에 그림)
  const FRONT_EARS = {
    floppy: (g, c) => pair(G('flop', g.earX, g.earY, E(g.earX - 10, g.earY + 18, 10, 19, c, rot(14, g.earX - 10, g.earY + 18)))),
    lop: (g, c, i) => pair(E(g.earX - 12, g.earY + 20, 9.5, 22, c, rot(10, g.earX - 12, g.earY + 20)) + E(g.earX - 12, g.earY + 22, 4.5, 15, i, rot(10, g.earX - 12, g.earY + 22))),
    sheep: (g, c, i) => pair(E(g.earX - 14, g.earY + 22, 11, 5.5, c, rot(20, g.earX - 14, g.earY + 22)) + E(g.earX - 14, g.earY + 22, 6, 2.6, i, rot(20, g.earX - 14, g.earY + 22))),
  };

  // ── 꼬리 (몸 뒤, 오른쪽에 살짝 보임) ──
  const TAILS = {
    cat: c => G('tail', 128, 132, L('M 126,134 C 144,136 152,124 148,112 C 146,106 150,102 154,104', c, 7)),
    fox: (c, l) => G('tail', 124, 136, P('M 120,140 C 146,148 162,132 156,110 C 154,102 146,98 140,102 C 146,116 140,130 122,130 Z', c) + P('M 156,110 C 154,102 146,98 140,102 C 143,106 146,110 147,115 C 151,117 154,115 156,110 Z', l)),
    squirrel: (c, l) => G('tail', 122, 136, P('M 118,140 C 150,150 168,118 158,90 C 152,74 132,74 130,86 C 142,86 148,98 144,112 C 140,126 128,130 118,130 Z', c) + L('M 136,88 C 146,92 150,106 144,118', l, 2.4, 'opacity=".7"')),
    wag: c => G('wag', 126, 128, L('M 126,128 Q 142,120 140,106', c, 7)),
    curl: c => L('M 124,128 C 142,130 148,114 138,110 C 131,107 127,116 134,119', c, 7),
    pig: c => L('M 128,128 C 136,128 139,122 135,119 C 131,116 129,122 133,123 C 137,124 141,120 140,116', dk(c, .12), 2.6),
    lion: (c, l, x) => G('tail', 126, 134, L('M 126,134 C 144,138 152,128 150,116', c, 3.4) + C(150, 112, 6, x)),
    dragon: c => G('tail', 122, 138, P('M 118,142 C 138,150 156,142 160,126 L 168,122 L 160,116 L 156,126 C 150,136 136,136 122,132 Z', c)),
    mouse: () => G('tail', 126, 138, L('M 126,138 C 150,144 158,128 150,118', '#F4A7B5', 2.6)),
    pom: (c, l) => C(130, 136, 7.5, l || '#FFFFFF'),
    none: () => '',
  };

  // ── 얼굴 ──
  function eyes(g, kind, dark) {
    const xl = 80 - g.eyeDX, xr = 80 + g.eyeDX, y = g.eyeY;
    const base = x => dark ? E(x, y, 5.6, 6.4, '#FFFFFF') : '';
    const dot = x => base(x) + E(x, y, 3.4, 4.3, EYE) + C(x + 1.2, y - 1.5, 1.15, '#fff');
    const lineC = dark ? '#FFFFFF' : EYE;
    const happy = x => L(`M ${x - 4},${y + 1} Q ${x},${y - 4} ${x + 4},${y + 1}`, lineC, 2.4);
    const closed = x => L(`M ${x - 4},${y + 1} Q ${x},${y + 4} ${x + 4},${y + 1}`, lineC, 2.2);
    if (kind === 'happy') return happy(xl) + happy(xr);
    if (kind === 'closed') return closed(xl) + closed(xr);
    if (kind === 'wink') return happy(xl) + `<g class="blink">${dot(xr)}</g>`;
    if (kind === 'look') return `<g class="look"><g class="blink">${dot(xl)}${dot(xr)}</g></g>`;
    return `<g class="blink">${dot(xl)}${dot(xr)}</g>`;
  }
  const blush = (g, big) => E(80 - g.blushDX, g.blushY, big ? 9 : 7, big ? 5.4 : 4.3, PINK, 'opacity=".75"') + E(80 + g.blushDX, g.blushY, big ? 9 : 7, big ? 5.4 : 4.3, PINK, 'opacity=".75"');
  const mouthW = (g, c = EYE) => L(`M 75,${g.mouthY} Q 77.5,${g.mouthY + 3} 80,${g.mouthY} Q 82.5,${g.mouthY + 3} 85,${g.mouthY}`, c, 1.7);
  const mouthSmile = (g, c = EYE) => L(`M 77,${g.mouthY + 1.5} Q 80,${g.mouthY + 4} 83,${g.mouthY + 1.5}`, c, 1.5);
  const mouthOpen = g => P(`M 75,${g.mouthY} Q 80,${g.mouthY + 8} 85,${g.mouthY} Z`, '#B8424F') + E(80, g.mouthY + 3.6, 2.4, 1.6, '#FF8FA3');
  const mouthO = g => E(80, g.mouthY + 2, 2.6, 3.2, '#B8424F');

  const NOSES = {
    cat: g => P(`M 77.5,${g.mouthY - 4} L 82.5,${g.mouthY - 4} L 80,${g.mouthY - 1.5} Z`, '#F58C9E'),
    muzzle: (g, f) => E(80, g.mouthY, 9.5, 6.5, f.muz || lt(f.col, .45)) + E(80, g.mouthY - 3, 3, 2.2, EYE),
    dog: (g, f) => E(80, g.mouthY - 3, 3.2, 2.3, EYE),
    red: g => C(80, g.mouthY - 1, 4.8, '#F2545F') + C(78.6, g.mouthY - 2.5, 1.3, '#fff'),
    pig: (g, f) => E(80, g.mouthY, 8, 5.5, dk(f.col, .08)) + E(77, g.mouthY, 1.4, 2, dk(f.col, .4)) + E(83, g.mouthY, 1.4, 2, dk(f.col, .4)),
    tiny: g => E(80, g.mouthY - 2.5, 2.2, 1.6, '#F58C9E'),
    beak: g => P(`M 76,${g.mouthY - 3} L 84,${g.mouthY - 3} L 80,${g.mouthY + 1.5} Z`, '#FFB54A'),
    bill: g => E(80, g.mouthY - 1, 8, 4, '#FFB54A'),
    puffin: g => P(`M 75,${g.mouthY - 4} L 85,${g.mouthY - 4} L 80,${g.mouthY + 4} Z`, '#FF7A3D') + L(`M 76,${g.mouthY - 2} L 84,${g.mouthY - 2}`, '#E8EDF3', 1.6),
    koala: g => E(80, g.mouthY - 2, 5, 6, '#4A4A56'),
    carrot: g => P(`M 80,${g.mouthY - 4} L 92,${g.mouthY - 1.5} L 80,${g.mouthY + 1} Z`, '#FF9E4A'),
    capy: g => E(80, g.mouthY - 1, 11, 7, '#B58A62') + E(76.5, g.mouthY - 2, 1.4, 2, '#5A3A26') + E(83.5, g.mouthY - 2, 1.4, 2, '#5A3A26'),
    horse: (g, f) => E(80, g.mouthY + 1, 11, 7, lt(f.col, .3)) + E(76, g.mouthY, 1.4, 2, dk(f.col, .45)) + E(84, g.mouthY, 1.4, 2, dk(f.col, .45)),
    none: () => '',
  };

  // ── 무늬 (몸 안쪽에 맞춰 자름) ──
  const PATS = {
    tabby: (g, f) => L(`M 80,${g.top + 3} L 80,${g.top + 11} M 72,${g.top + 5} L 73,${g.top + 11} M 88,${g.top + 5} L 87,${g.top + 11}`, f.x || dk(f.col, .14), 3),
    tiger: (g) => L(`M 80,${g.top + 3} L 80,${g.top + 12} M 72,${g.top + 5} L 73,${g.top + 11} M 88,${g.top + 5} L 87,${g.top + 11} M ${g.side + 2},${g.eyeY} L ${g.side + 12},${g.eyeY + 2} M ${g.side + 2},${g.eyeY + 8} L ${g.side + 11},${g.eyeY + 8} M ${158 - g.side},${g.eyeY} L ${148 - g.side},${g.eyeY + 2} M ${158 - g.side},${g.eyeY + 8} L ${149 - g.side},${g.eyeY + 8}`, '#6B4A3A', 3),
    tux: (g, f) => P(`M 20,${g.eyeY + 2} C 50,${g.eyeY + 14} 70,${g.eyeY - 6} 80,${g.eyeY - 14} C 90,${g.eyeY - 6} 110,${g.eyeY + 14} 140,${g.eyeY + 2} L 150,160 L 10,160 Z`, '#FFFFFF'),
    calico: (g, f) => E(48, g.top + 24, 26, 22, f.c1) + E(118, g.top + 18, 20, 16, f.c2),
    point: (g, f) => E(80, g.eyeY + 4, 26, 18, dk(f.col, .5), 'opacity=".45"') + E(80, g.eyeY + 4, 18, 12, dk(f.col, .5), 'opacity=".25"'),
    panda: (g, f) => E(80 - g.eyeDX, g.eyeY + 1, 8, 10, f.x, rot(25, 80 - g.eyeDX, g.eyeY + 1)) + E(80 + g.eyeDX, g.eyeY + 1, 8, 10, f.x, rot(-25, 80 + g.eyeDX, g.eyeY + 1)),
    mask: (g, f) => P(`M 34,${g.eyeY} Q 50,${g.eyeY - 12} 66,${g.eyeY - 4} Q 80,${g.eyeY + 2} 94,${g.eyeY - 4} Q 110,${g.eyeY - 12} 126,${g.eyeY} Q 122,${g.eyeY + 14} 98,${g.eyeY + 10} Q 80,${g.eyeY + 6} 62,${g.eyeY + 10} Q 38,${g.eyeY + 14} 34,${g.eyeY} Z`, f.x),
    fox: (g, f) => P(`M 20,${g.eyeY + 2} C 40,${g.eyeY + 4} 62,${g.eyeY + 8} 80,${g.mouthY + 2} C 98,${g.eyeY + 8} 120,${g.eyeY + 4} 140,${g.eyeY + 2} L 150,160 L 10,160 Z`, f.l || '#FFFFFF'),
    husky: (g, f) => P(`M 80,${g.top + 6} C 74,${g.top + 24} 54,${g.eyeY - 8} 30,${g.eyeY + 2} L 20,160 L 140,160 L 130,${g.eyeY + 2} C 106,${g.eyeY - 8} 86,${g.top + 24} 80,${g.top + 6} Z`, '#FFFFFF'),
    redpanda: (g, f) => E(80 - g.eyeDX, g.eyeY - 9, 6, 3, '#FFF5E6') + E(80 + g.eyeDX, g.eyeY - 9, 6, 3, '#FFF5E6') + E(80, g.mouthY + 1, 16, 9, '#FFF5E6') + L(`M ${80 - g.eyeDX},${g.eyeY + 6} L ${80 - g.eyeDX - 3},${g.eyeY + 18} M ${80 + g.eyeDX},${g.eyeY + 6} L ${80 + g.eyeDX + 3},${g.eyeY + 18}`, '#8E3A22', 4),
    spots: (g, f) => E(52, g.top + 26, 9, 7, f.x) + E(114, g.top + 40, 7, 6, f.x) + E(104, g.top + 14, 5, 4, f.x) + E(46, 132, 7, 6, f.x) + E(118, 128, 8, 6, f.x),
    deer: (g, f) => C(66, g.top + 14, 3, '#FFF7EC') + C(80, g.top + 9, 3.4, '#FFF7EC') + C(94, g.top + 14, 3, '#FFF7EC'),
    penguin: (g) => E(80, g.eyeY + 6, 38, 34, '#FFFFFF'),
    owl: (g, f) => C(80 - g.eyeDX, g.eyeY, 11, f.l) + C(80 + g.eyeDX, g.eyeY, 11, f.l) + L(`M 70,128 l 4,4 l 4,-4 M 82,128 l 4,4 l 4,-4 M 76,136 l 4,4 l 4,-4`, dk(f.l, .25), 1.6),
    puffin: (g) => E(80, g.eyeY + 2, 36, 22, '#FFFFFF'),
    cow: (g, f) => E(50, g.top + 22, 14, 11, f.x) + E(118, g.top + 30, 10, 8, f.x) + E(108, 132, 10, 7, f.x),
    pug: (g) => E(80, g.mouthY - 1, 16, 11, '#5A463C'),
    gingerbread: (g) => L(`M 40,${g.top + 22} Q 80,${g.top + 2} 120,${g.top + 22}`, '#FFFFFF', 2.4, 'stroke-dasharray="5 4"') + C(80, 126, 3.6, '#E85A6A') + C(80, 137, 3.6, GREEN),
  };

  // ── 털·뿔 같은 머리 위 장식 ──
  const TOPS = {
    mane: (g, f) => Array.from({ length: 12 }, (_, i) => { const t = Math.PI * (.95 + i * .1); return C((80 + Math.cos(t) * 50).toFixed(1), (100 + Math.sin(t) * 42).toFixed(1), 13, f.x); }).join(''),
    wool: (g, f) => [64, 80, 96, 72, 88].map((x, i) => C(x, g.top + (i > 2 ? -4 : 4), 11, f.w || '#FFFFFF', `stroke="${dk(f.w || '#FFFFFF', .06)}" stroke-width="1"`)).join(''),
    spikes: (g, f) => { let d = ''; for (let i = 0; i <= 18; i++) { const t = Math.PI * (1.08 + i * .84 / 18), r = i % 2 ? 58 : 46; d += (i ? ' L ' : 'M ') + (80 + Math.cos(t) * r).toFixed(1) + ',' + (104 + Math.sin(t) * r * .92).toFixed(1); } return P(d + ' Z', f.x); },
    horn: (g) => P(`M 75,${g.top + 4} L 80,${g.top - 20} L 85,${g.top + 4} Z`, GOLD) + L(`M 77,${g.top - 2} L 83,${g.top - 4} M 78,${g.top - 9} L 82,${g.top - 11}`, '#E0A92A', 1.4),
    unimane: (g, f) => C(64, g.top + 8, 9, f.x) + C(74, g.top + 2, 8, f.y) + C(56, g.top + 18, 7, f.y),
    dragon: (g, f) => pair(P(`M ${g.earX + 4},${g.top + 12} Q ${g.earX + 2},${g.top - 6} ${g.earX + 10},${g.top - 10} Q ${g.earX + 12},${g.top + 2} ${g.earX + 16},${g.top + 8} Z`, '#FFE7A8')),
    backspikes: (g, f) => [66, 80, 94].map(x => P(`M ${x - 6},${g.top + 4} L ${x},${g.top - 9} L ${x + 6},${g.top + 4} Z`, f.x)).join(''),
    frog: (g, f) => pair(C(80 - g.eyeDX - 2, g.top + 6, 15, f.col)),
    tuft: (g, f) => L(`M 78,${g.top + 2} Q 74,${g.top - 10} 80,${g.top - 14} M 81,${g.top + 2} Q 84,${g.top - 10} 90,${g.top - 10}`, dk(f.col, .12), 2.6),
    antler: (g) => pair(L(`M ${g.earX + 12},${g.earY - 4} Q ${g.earX + 6},${g.earY - 18} ${g.earX + 10},${g.earY - 30} M ${g.earX + 8},${g.earY - 16} Q ${g.earX - 2},${g.earY - 18} ${g.earX - 6},${g.earY - 25}`, '#A9764E', 4.6)),
    antlerBig: (g) => pair(L(`M ${g.earX + 12},${g.earY - 2} Q ${g.earX + 2},${g.earY - 20} ${g.earX + 8},${g.earY - 38} M ${g.earX + 6},${g.earY - 22} Q ${g.earX - 6},${g.earY - 24} ${g.earX - 12},${g.earY - 34} M ${g.earX + 8},${g.earY - 32} Q ${g.earX + 14},${g.earY - 38} ${g.earX + 18},${g.earY - 40}`, '#9A6A45', 5)),
    cowhorn: (g) => pair(P(`M ${g.earX + 6},${g.top + 8} Q ${g.earX + 2},${g.top - 4} ${g.earX + 8},${g.top - 8} Q ${g.earX + 12},${g.top} ${g.earX + 14},${g.top + 6} Z`, '#F3E3C3')),
    horsemane: (g, f) => P(`M 58,${g.top + 10} Q 76,${g.top - 8} 100,${g.top + 2} Q 90,${g.top + 6} 88,${g.top + 14} Q 80,${g.top + 6} 72,${g.top + 16} Q 66,${g.top + 8} 58,${g.top + 10} Z`, f.x),
  };

  // ── 모자·목·소품 ──
  const HATS = {
    santa: (g, c = RED) => P(`M 76,${g.top + 8} Q 88,${g.top - 22} 112,${g.top - 16} Q 119,${g.top - 10} 116,${g.top + 2} Z`, c) + R(72, g.top + 1, 46, 10, 5, '#FFFFFF', rot(16, 95, g.top + 6)) + G('pom', 112, g.top - 12, C(115, g.top - 18, 6, '#FFFFFF')),
    beanie: (g, c = BLUE) => P(`M 50,${g.top + 16} Q 50,${g.top - 16} 80,${g.top - 18} Q 110,${g.top - 16} 110,${g.top + 16} Z`, c) + L(`M 56,${g.top} L 62,${g.top - 5} L 68,${g.top} L 74,${g.top - 5} L 80,${g.top} L 86,${g.top - 5} L 92,${g.top} L 98,${g.top - 5} L 104,${g.top}`, lt(c, .45), 2) + R(46, g.top + 8, 68, 12, 6, dk(c, .1)) + G('pom', 80, g.top - 14, C(80, g.top - 19, 7.5, '#FFFFFF')),
    elf: (g, c = GREEN) => P(`M 54,${g.top + 12} Q 60,${g.top - 14} 82,${g.top - 24} Q 100,${g.top - 30} 116,${g.top - 26} Q 104,${g.top - 18} 102,${g.top - 10} Q 108,${g.top} 106,${g.top + 12} Z`, c) + R(50, g.top + 4, 60, 11, 5.5, RED) + G('pom', 116, g.top - 26, C(118, g.top - 26, 5, GOLD)),
    antlerband: (g) => L(`M 48,${g.top + 18} Q 80,${g.top - 10} 112,${g.top + 18}`, RED, 4) + pair(L(`M 62,${g.top + 4} Q 56,${g.top - 8} 60,${g.top - 18} M 59,${g.top - 6} Q 51,${g.top - 8} 48,${g.top - 14}`, '#A9764E', 4)),
    earmuff: (g, c = '#FF9EB5') => L(`M ${g.side + 4},${g.eyeY - 10} Q 80,${g.top - 30} ${156 - g.side},${g.eyeY - 10}`, c, 4) + pair(C(g.side + 4, g.eyeY - 8, 10, lt(c, .4)) + C(g.side + 4, g.eyeY - 8, 6, c)),
    crown: (g) => P(`M 64,${g.top + 6} L 66,${g.top - 12} L 73,${g.top - 3} L 80,${g.top - 16} L 87,${g.top - 3} L 94,${g.top - 12} L 96,${g.top + 6} Z`, GOLD) + C(80, g.top - 1, 2.6, RED),
    halo: (g) => G('halo', 80, g.top - 12, E(80, g.top - 12, 20, 5, 'none', `stroke="${GOLD}" stroke-width="3.6"`)),
    tophat: (g, c = RED) => E(80, g.top + 4, 26, 5, '#3C3A44') + R(64, g.top - 22, 32, 27, 3, '#3C3A44') + R(64, g.top - 6, 32, 5, 0, c),
    beret: (g, c = RED) => E(78, g.top + 2, 30, 11, c, rot(-8, 78, g.top + 2)) + C(80, g.top - 9, 3, dk(c, .1)),
    chef: (g) => C(68, g.top - 8, 12, '#FFFFFF') + C(92, g.top - 8, 12, '#FFFFFF') + C(80, g.top - 14, 14, '#FFFFFF') + R(62, g.top - 4, 36, 14, 5, '#FFFFFF', 'stroke="#EEE8EE" stroke-width="1"'),
    wizard: (g, c = '#7B5CE0') => P(`M 56,${g.top + 8} Q 70,${g.top - 10} 84,${g.top - 36} Q 88,${g.top - 12} 106,${g.top + 8} Z`, c) + E(80, g.top + 8, 32, 6, dk(c, .1)) + C(82, g.top - 12, 2.4, GOLD) + C(74, g.top - 2, 1.8, GOLD),
    shako: (g) => R(66, g.top - 22, 28, 30, 4, '#3C3A44') + R(66, g.top + 2, 28, 5, 0, GOLD) + C(80, g.top - 25, 5, RED),
    bow: (g, c = BLUE) => bow(160 - g.earX - 2, g.earY - 6, c),
    holly: (g) => E(104, g.top + 6, 7, 3.5, GREEN, rot(-30, 104, g.top + 6)) + E(114, g.top + 10, 7, 3.5, GREEN, rot(20, 114, g.top + 10)) + C(108, g.top + 10, 3, RED) + C(111, g.top + 5, 2.6, RED),
  };
  function bow(x, y, c) { return P(`M ${x},${y} C ${x - 10},${y - 9} ${x - 16},${y + 2} ${x - 8},${y + 6} C ${x - 4},${y + 8} ${x},${y + 3} ${x},${y} Z`, c) + P(`M ${x},${y} C ${x + 10},${y - 9} ${x + 16},${y + 2} ${x + 8},${y + 6} C ${x + 4},${y + 8} ${x},${y + 3} ${x},${y} Z`, c) + C(x, y + 1, 2.8, dk(c, .15)); }
  const NECKS = {
    scarf: (g, c = RED) => P(`M ${g.neckL},${g.neckY} Q 80,${g.neckY + 12} ${g.neckR},${g.neckY} L ${g.neckR + 1},${g.neckY + 9} Q 80,${g.neckY + 21} ${g.neckL - 1},${g.neckY + 9} Z`, c) + R(98, g.neckY + 10, 11, 17, 4.5, c, rot(8, 103, g.neckY + 10)),
    bell: (g, c = RED) => L(`M ${g.neckL + 8},${g.neckY + 2} Q 80,${g.neckY + 11} ${g.neckR - 8},${g.neckY + 2}`, c, 4) + G('bell', 80, g.neckY + 8, C(80, g.neckY + 11, 5, GOLD)),
    bowtie: (g, c = RED) => P(`M 80,${g.neckY + 8} L 70,${g.neckY + 2} L 70,${g.neckY + 14} Z`, c) + P(`M 80,${g.neckY + 8} L 90,${g.neckY + 2} L 90,${g.neckY + 14} Z`, c) + C(80, g.neckY + 8, 3, dk(c, .15)),
    ribbon: (g, c = '#FF9EB5') => bow(80, g.neckY + 6, c),
  };
  const ITEMS = {
    gift: (g, c = RED) => { const y = g.neckY - 6; return R(68, y, 24, 20, 3, c) + R(77.5, y, 5, 20, 0, GOLD) + R(68, y + 7.5, 24, 5, 0, GOLD) + E(75, y - 2, 5, 3.2, GOLD, rot(-20, 75, y - 2)) + E(85, y - 2, 5, 3.2, GOLD, rot(20, 85, y - 2)); },
    mug: (g, c = BLUE) => { const y = g.neckY - 6; return G('steam', 76, y - 4, L(`M 72,${y - 2} Q 69,${y - 8} 72,${y - 13} M 80,${y - 2} Q 77,${y - 8} 80,${y - 13}`, '#fff', 1.8, 'opacity=".85"')) + L(`M 90,${y + 4} Q 98,${y + 4} 98,${y + 10} Q 98,${y + 16} 90,${y + 16}`, c, 3.4) + R(66, y, 25, 22, 5, c) + E(78.5, y + 1.5, 10.5, 2.6, '#8A5A3A') + R(72, y - 3, 6, 5, 1.5, '#fff'); },
    carrot: (g) => { const y = g.neckY - 6; return P(`M 70,${y} L 94,${y + 16} Q 96,${y + 20} 90,${y + 19} L 70,${y + 8} Q 64,${y + 4} 70,${y} Z`, '#FF9E4A') + L(`M 70,${y + 1} Q 64,${y - 7} 67,${y - 12} M 71,${y} Q 72,${y - 8} 78,${y - 9}`, GREEN, 2.6); },
    cane: (g) => { const y = g.neckY - 10; return L(`M 76,${y + 28} L 78,${y + 6} Q 78,${y - 2} 85,${y - 2} Q 92,${y - 2} 92,${y + 5}`, '#fff', 5.5) + L(`M 76,${y + 28} L 78,${y + 6} Q 78,${y - 2} 85,${y - 2} Q 92,${y - 2} 92,${y + 5}`, RED, 5.5, 'stroke-dasharray="4 4"'); },
    fish: (g) => { const y = g.neckY + 4; return E(78, y, 13, 7, '#9CC9F2') + P(`M 90,${y} L 99,${y - 7} L 99,${y + 7} Z`, '#9CC9F2') + C(71, y - 2, 1.6, EYE); },
    snowball: (g) => C(80, g.neckY + 4, 11, '#FFFFFF', 'stroke="#E3E6EE" stroke-width="1.4"'),
    cookie: (g) => { const y = g.neckY + 4; return C(80, y, 11, '#E3A866') + C(76, y - 3, 1.8, '#6B4423') + C(84, y - 1, 1.8, '#6B4423') + C(79, y + 4, 1.8, '#6B4423'); },
    wand: (g) => { const y = g.neckY - 8; return L(`M 72,${y + 26} L 86,${y + 2}`, '#A9764E', 3) + G('spark', 88, y - 2, P(`M 88,${y - 10} L 91,${y - 3} L 98,${y - 2} L 92.5,${y + 2.5} L 94.5,${y + 9.5} L 88,${y + 5.5} L 81.5,${y + 9.5} L 83.5,${y + 2.5} L 78,${y - 2} L 85,${y - 3} Z`, GOLD)); },
    lantern: (g) => { const y = g.neckY - 6; return L(`M 76,${y - 2} Q 80,${y - 8} 84,${y - 2}`, '#3C3A44', 2) + G('glow', 80, y + 10, C(80, y + 10, 16, '#FFD36B', 'opacity=".35"')) + R(70, y, 20, 22, 4, '#FFD36B', 'stroke="#3C3A44" stroke-width="2.4"'); },
    acorn: (g) => { const y = g.neckY + 4; return E(80, y + 2, 9, 11, '#C98A4B') + P(`M 69,${y - 3} Q 69,${y - 13} 80,${y - 13} Q 91,${y - 13} 91,${y - 3} Z`, '#8B5E3C'); },
    honey: (g) => { const y = g.neckY - 4; return P(`M 68,${y + 2} Q 66,${y + 24} 80,${y + 24} Q 94,${y + 24} 92,${y + 2} Z`, '#F2B84B') + R(66, y - 4, 28, 7, 3, '#C98A4B'); },
    book: (g) => { const y = g.neckY - 4; return R(64, y, 32, 22, 2, RED) + R(67, y + 3, 26, 16, 1, '#FFF8EC') + L(`M 80,${y + 3} L 80,${y + 19}`, '#D9CDB8', 1.4); },
    ornament: (g, c = BLUE) => { const y = g.neckY + 4; return R(76, y - 15, 8, 5, 1.5, GOLD) + C(80, y, 11, c) + L(`M 69,${y} Q 80,${y + 5} 91,${y}`, GOLD, 2.2); },
    letter: (g) => { const y = g.neckY - 4; return R(64, y, 32, 21, 2, '#FFF8EC', 'stroke="#E3D8C6" stroke-width="1.2"') + L(`M 64,${y + 1} L 80,${y + 12} L 96,${y + 1}`, '#D9CDB8', 1.4) + C(80, y + 14, 3, RED); },
    bellItem: (g) => { const y = g.neckY - 4; return P(`M 80,${y} C 72,${y} 70,${y + 9} 69,${y + 18} L 66,${y + 22} L 94,${y + 22} L 91,${y + 18} C 90,${y + 9} 88,${y} 80,${y} Z`, GOLD) + C(80, y + 25, 3, '#E0A92A'); },
  };

  // ── 종류(동물) ──
  const SP = {
    cat: { n: '고양이', ear: 'cat', nose: 'cat', tail: 'cat' },
    dog: { n: '강아지', ear: 'none', front: 'floppy', nose: 'muzzle', tail: 'wag' },
    shiba: { n: '시바견', ear: 'small', nose: 'muzzle', tail: 'curl', pat: 'fox' },
    corgi: { n: '웰시코기', ear: 'big', nose: 'muzzle', tail: 'none', pat: 'fox' },
    wolf: { n: '늑대', ear: 'cat', nose: 'dog', tail: 'fox', pat: 'husky' },
    bear: { n: '곰', ear: 'round', nose: 'muzzle', tail: 'none' },
    panda: { n: '판다', ear: 'round', nose: 'dog', tail: 'none', pat: 'panda', earC: '#3C3A44', limb: '#3C3A44', x: '#3C3A44' },
    koala: { n: '코알라', ear: 'koala', nose: 'koala', tail: 'none' },
    bunny: { n: '토끼', ear: 'long', nose: 'tiny', tail: 'pom' },
    lop: { n: '토끼', ear: 'none', front: 'lop', nose: 'tiny', tail: 'pom' },
    fox: { n: '여우', ear: 'big', nose: 'dog', tail: 'fox', pat: 'fox' },
    raccoon: { n: '너구리', ear: 'small', nose: 'dog', tail: 'none', pat: 'mask' },
    redpanda: { n: '레서판다', ear: 'small', nose: 'dog', tail: 'fox', pat: 'redpanda' },
    squirrel: { n: '다람쥐', ear: 'small', nose: 'tiny', tail: 'squirrel' },
    deer: { n: '사슴', ear: 'deer', nose: 'muzzle', tail: 'none' },
    hedgehog: { n: '고슴도치', ear: 'roundS', nose: 'dog', tail: 'none', top: 'spikes' },
    mouse: { n: '생쥐', ear: 'mouse', nose: 'tiny', tail: 'mouse' },
    hamster: { n: '햄스터', ear: 'roundS', nose: 'tiny', tail: 'none', shape: 'flat' },
    pig: { n: '돼지', ear: 'pig', nose: 'pig', tail: 'pig' },
    cow: { n: '젖소', ear: 'side', nose: 'muzzle', tail: 'none', top: 'cowhorn', pat: 'cow' },
    sheep: { n: '양', ear: 'none', front: 'sheep', nose: 'tiny', tail: 'none', top: 'wool' },
    alpaca: { n: '알파카', ear: 'longS', nose: 'tiny', tail: 'none', top: 'wool' },
    poodle: { n: '푸들', ear: 'none', front: 'floppy', nose: 'muzzle', tail: 'pom', top: 'wool' },
    horse: { n: '망아지', ear: 'small', nose: 'horse', tail: 'none', top: 'horsemane' },
    unicorn: { n: '유니콘', ear: 'small', nose: 'horse', tail: 'none', top: 'unimane', horn: 1 },
    monkey: { n: '원숭이', ear: 'monkey', nose: 'muzzle', tail: 'none' },
    otter: { n: '수달', ear: 'roundS', nose: 'muzzle', tail: 'none' },
    seal: { n: '물범', ear: 'none', nose: 'dog', tail: 'none', shape: 'flat' },
    capy: { n: '카피바라', ear: 'roundS', nose: 'capy', tail: 'none', shape: 'flat' },
    frog: { n: '개구리', ear: 'none', nose: 'none', tail: 'none', top: 'frog', shape: 'flat' },
    tiger: { n: '호랑이', ear: 'round', nose: 'cat', tail: 'cat', pat: 'tiger' },
    lion: { n: '사자', ear: 'round', nose: 'muzzle', tail: 'lion', top: 'mane' },
    dragon: { n: '아기 용', ear: 'none', nose: 'tiny', tail: 'dragon', top: 'dragon', back: 'wings' },
    dino: { n: '아기 공룡', ear: 'none', nose: 'tiny', tail: 'dragon', top: 'backspikes' },
    penguin: { n: '펭귄', ear: 'none', nose: 'beak', tail: 'none', pat: 'penguin', limb: 'dark' },
    chick: { n: '병아리', ear: 'none', nose: 'beak', tail: 'none', top: 'tuft' },
    duck: { n: '오리', ear: 'none', nose: 'bill', tail: 'none', top: 'tuft' },
    owl: { n: '부엉이', ear: 'owl', nose: 'beak', tail: 'none', pat: 'owl' },
    puffin: { n: '퍼핀', ear: 'none', nose: 'puffin', tail: 'none', pat: 'puffin' },
    ghost: { n: '꼬마 유령', ear: 'none', nose: 'none', tail: 'none' },
  };

  // ── 손 ──
  function handKit(f, shapeLimb) {
    const c = f.hand || shapeLimb || (isWhite(f.col) ? '#F6F1F6' : dk(f.col, .05));
    const e = isWhite(c) ? '#E3D8E3' : dk(c, .16);
    const paw = (x, y, r = 0, rx = 6.6, ry = 5.6) => E(x, y, rx, ry, c, `stroke="${e}" stroke-width="1.6" ${rot(r, x, y)}`);
    return { paw, nub: (x, y, r) => paw(x, y, r, 7.2, 6), c, e };
  }
  const heart = (x, y, s = 1.3, c = '#FF7A93') => `<path d="M ${x},${y + 6 * s} C ${x - 6 * s},${y} ${x - 9 * s},${y - 4 * s} ${x - 5 * s},${y - 7 * s} C ${x - 2 * s},${y - 9 * s} ${x},${y - 6 * s} ${x},${y - 4 * s} C ${x},${y - 6 * s} ${x + 2 * s},${y - 9 * s} ${x + 5 * s},${y - 7 * s} C ${x + 9 * s},${y - 4 * s} ${x + 6 * s},${y} ${x},${y + 6 * s} Z" fill="${c}"/>`;
  const star = (x, y, r, c = GOLD) => P(`M ${x},${y - r} L ${x + r * .3},${y - r * .3} L ${x + r},${y} L ${x + r * .3},${y + r * .3} L ${x},${y + r} L ${x - r * .3},${y + r * .3} L ${x - r},${y} L ${x - r * .3},${y - r * .3} Z`, c);
  const note = (x, y) => L(`M ${x},${y} L ${x},${y - 12} L ${x + 7},${y - 14} L ${x + 7},${y - 3}`, '#8FA4C8', 1.8) + E(x - 2, y, 3, 2.3, '#8FA4C8') + E(x + 5, y - 3, 3, 2.3, '#8FA4C8');
  const zee = (x, y, s) => L(`M ${x},${y} L ${x + 7 * s},${y} L ${x},${y + 8 * s} L ${x + 7 * s},${y + 8 * s}`, '#8FA4C8', 1.8 * s);

  // ── 제스처 ──
  const GESTURES = [
    { id: 'idle', n: '기본 자세', when: '평소' },
    { id: 'hold', n: '소품 꼭 쥐기', when: '평소', needItem: true },
    { id: 'look', n: '두리번두리번', when: '평소' },
    { id: 'wave', n: '손 흔들기', when: '평소' },
    { id: 'hum', n: '콧노래', when: '가끔' },
    { id: 'cheer', n: '만세', when: '클릭' },
    { id: 'cheek', n: '볼 콕', when: '클릭' },
    { id: 'heart', n: '하트 뿅', when: '클릭' },
    { id: 'giggle', n: '키득키득', when: '클릭' },
    { id: 'clap', n: '짝짝 박수', when: '클릭' },
    { id: 'highfive', n: '하이파이브', when: '클릭' },
    { id: 'thumb', n: '엄지 척', when: '클릭' },
    { id: 'vsign', n: '브이', when: '클릭' },
    { id: 'scratch', n: '머리 긁적', when: '가끔' },
    { id: 'stretch', n: '기지개', when: '가끔' },
    { id: 'bow', n: '꾸벅 인사', when: '켤 때' },
    { id: 'sleep', n: '쿨쿨', when: '오래 가만히 있을 때' },
  ];

  function pose(id, g, h, f) {
    const sl = g.side + 3, sr = 160 - g.side - 3, hy = g.neckY;
    const sides = h.nub(sl, hy, 20) + h.nub(sr, hy, -20);
    switch (id) {
      case 'hold': return { hands: ITEMS[f.item](g, f.ic) + h.paw(65, hy + 4, 20) + h.paw(95, hy + 4, -20) };
      case 'look': return { eyes: 'look', body: 'sway', hands: sides };
      case 'wave': return { hands: h.nub(sl + 1, hy - 2, 20) + G('wave', sr - 5, hy - 6, h.nub(sr + 1, hy - 12, -30)) };
      case 'hum': return { eyes: 'closed', body: 'sway', hands: sides, over: `<g class="zz">${note(112, g.top + 14)}</g><g class="zz zz2">${note(124, g.top + 4)}</g>` };
      case 'cheer': return { eyes: 'happy', body: 'hop', mouth: 'open', hands: G('cheer', sl + 3, g.eyeY - 14, h.nub(sl + 3, g.eyeY - 14, -30)) + G('cheer', sr - 3, g.eyeY - 14, h.nub(sr - 3, g.eyeY - 14, 30)) };
      case 'cheek': return { eyes: 'happy', blush: 1, hands: h.paw(80 - g.blushDX + 2, g.blushY + 3, 25) + h.paw(80 + g.blushDX - 2, g.blushY + 3, -25) };
      case 'heart': return { eyes: 'happy', blush: 1, hands: h.paw(72, hy + 8, 20) + h.paw(88, hy + 8, -20), over: G('floatup', 80, hy - 6, heart(80, hy - 6)) };
      case 'giggle': return { eyes: 'happy', blush: 1, body: 'giggle', mouth: 'none', hands: h.nub(sl, hy, 20) + h.paw(84, g.mouthY + 3, -15) };
      case 'clap': return { eyes: 'happy', mouth: 'open', hands: G('clapL', 73, hy + 4, h.paw(73, hy + 4, 20)) + G('clapR', 87, hy + 4, h.paw(87, hy + 4, -20)), over: L(`M 64,${hy - 6} L 60,${hy - 10} M 96,${hy - 6} L 100,${hy - 10} M 80,${hy - 8} L 80,${hy - 13}`, GOLD, 2.2, 'class="spark"') };
      case 'highfive': return { mouth: 'open', hands: h.nub(sl, hy, 20) + h.paw(sr + 5, g.eyeY - 14, 20, 8, 7), over: `<g class="spark">${star(sr + 19, g.eyeY - 26, 5)}</g>` };
      case 'thumb': return { eyes: 'wink', mouth: 'open', hands: h.nub(sl, hy, 20) + h.paw(sr - 1, g.eyeY + 4, 0, 7, 6) + E(sr - 1, g.eyeY - 5, 2.8, 5, h.c, `stroke="${h.e}" stroke-width="1.4"`), over: `<g class="spark">${star(sr + 13, g.eyeY - 14, 6)}</g>` };
      case 'vsign': return { eyes: 'wink', mouth: 'open', hands: h.nub(sl, hy, 20) + G('vsign', 113, g.eyeY, E(110, g.eyeY - 12, 2.5, 5.5, h.c, `stroke="${h.e}" stroke-width="1.4" ${rot(-14, 110, g.eyeY - 12)}`) + E(117, g.eyeY - 12, 2.5, 5.5, h.c, `stroke="${h.e}" stroke-width="1.4" ${rot(14, 117, g.eyeY - 12)}`) + h.paw(113, g.eyeY - 4, 0)) };
      case 'scratch': return { eyes: 'wink', hands: h.nub(sl, hy, 20) + G('scratch', 108, g.top + 8, h.paw(108, g.top + 8, -35)), over: G('drip', 122, g.top + 24, P(`M 122,${g.top + 20} Q 126,${g.top + 26} 122,${g.top + 29} Q 118,${g.top + 26} 122,${g.top + 20} Z`, '#9CC9F2')) };
      case 'stretch': return { eyes: 'closed', body: 'stretch', mouth: 'o', hands: h.paw(42, g.top + 12, -30) + h.paw(118, g.top + 12, 30) };
      case 'bow': return { eyes: 'closed', body: 'bowdown', hands: h.paw(72, hy + 8, 20) + h.paw(88, hy + 8, -20) };
      case 'sleep': return { eyes: 'closed', body: 'breathe', mouth: 'sleep', hands: h.paw(58, g.eyeY + 16, 30) + h.nub(sr, hy, -20), over: `<g class="zz">${zee(110, g.top + 6, 1.1)}</g><g class="zz zz2">${zee(122, g.top - 4, .8)}</g>` };
      default: return { hands: sides };
    }
  }

  // ── 그리기 ──
  function render(f, gestureId, uid) {
    const sp = SP[f.s] || {};
    const kind = f.k || 'a';
    const g = GEO[f.shape || sp.shape || (kind === 'o' ? f.s : 'round')] || GEO.round;
    const col = f.col;
    const inner = f.i || PINK;
    const x = f.x || sp.x || dk(col, .4);
    const ff = Object.assign({ x }, f);
    const clipId = uid + 'b';
    const dark = lum(col) < .35 && !['penguin', 'puffin'].includes(sp.pat || '') && !f.facePatch;
    let gid = gestureId || (f.item ? 'hold' : 'idle');
    if (gid === 'hold' && !f.item) gid = 'idle';
    const limb = sp.limb === 'dark' ? dk(col, .12) : (f.limb || sp.limb);
    const h = handKit(f, f.k === 'o' && f.s === 'snowman' ? RED : limb);
    const ps = pose(gid, g, h, f);

    let back = '', body = '', face = '', top = '', front = '';
    // 뒤
    if (sp.back === 'wings' || f.wings === 'dragon') back += pair(P(`M 40,108 C 26,94 14,96 10,104 C 18,106 18,112 16,118 C 22,114 28,118 30,122 C 34,116 38,116 44,118 Z`, f.wingC || dk(col, .12)));
    if (f.wings === 'angel') back += G('flapw', 80, 110, pair(P('M 38,112 C 22,98 8,104 8,116 C 14,116 14,122 20,124 C 26,126 32,124 40,120 Z', '#FFFFFF', 'stroke="#E6E0EA" stroke-width="1.4"')));
    back += (TAILS[f.tail || sp.tail || 'none'] || TAILS.none)(f.tailC || col, f.l || '#FFFFFF', x);
    if (kind === 'a' || kind === 'h') back += (EARS[f.ear || sp.ear || 'none'] || EARS.none)(g, f.earC || sp.earC || col, inner);
    if (f.elfEars) back += pair(P(`M ${g.side + 6},${g.eyeY - 6} L ${g.side - 12},${g.eyeY - 16} L ${g.side + 4},${g.eyeY + 6} Z`, col));
    if (sp.top === 'mane') back += TOPS.mane(g, ff);
    if (sp.top === 'spikes') back += TOPS.spikes(g, ff);
    if (sp.top === 'frog') back += TOPS.frog(g, ff);
    if (sp.top === 'dragon' || sp.top === 'cowhorn') back += TOPS[sp.top](g, ff);
    if (sp.top === 'backspikes') back += TOPS.backspikes(g, ff);
    if (f.antler) back += TOPS[f.antler === 2 ? 'antlerBig' : 'antler'](g);
    if (sp.top === 'horsemane' || sp.top === 'unimane') { /* 앞쪽에 */ }

    // 발
    const footC = limb && limb !== 'dark' ? limb : (isWhite(col) ? '#EEE8EE' : dk(col, .08));
    if (!['o'].includes(kind) || ['snowman', 'ginger', 'gift', 'tree', 'mug'].includes(f.s)) {
      if (f.s !== 'ghost') body += E(62, 145, 9, 5, f.feetC || footC) + E(98, 145, 9, 5, f.feetC || footC);
    }

    // 몸
    let shapePath = g.path;
    if (f.s === 'ghost') shapePath = 'M 28,128 C 24,94 44,58 80,58 C 116,58 136,94 132,128 L 132,146 Q 124,138 116,146 Q 108,138 100,146 Q 92,138 84,146 Q 76,138 68,146 Q 60,138 52,146 Q 44,138 36,146 Q 30,140 28,146 Z';
    const stroke = isWhite(col) ? 'stroke="#E8E1EA" stroke-width="1.3"' : '';
    if (f.s === 'star') body += P(shapePath, col, `stroke="${col}" stroke-width="12" stroke-linejoin="round"`);
    else body += P(shapePath, col, stroke);
    let inside = '';
    if (f.belly) inside += E(...(g.belly || [80, 124, 22, 14]), f.belly);
    const pat = f.pat || sp.pat;
    if (pat && PATS[pat]) inside += PATS[pat](g, ff);
    if (f.clothes) inside += clothes(g, f);
    if (f.snow) inside += snowCap(g, f.s === 'tree');
    if (inside) body += `<clipPath id="${clipId}"><path d="${shapePath}"/></clipPath><g clip-path="url(#${clipId})">${inside}</g>`;
    if (f.s === 'tree') body += L('M 52,94 Q 80,104 106,90 M 40,124 Q 80,138 120,120', '#FFE38A', 1.6) + [[60, 96], [80, 99], [98, 94], [48, 126], [70, 132], [92, 132], [114, 124]].map(([a, b], i) => C(a, b, 3, [RED, GOLD, BLUE, '#FF9EB5'][i % 4], `class="tw" style="animation-delay:-${(i * .4).toFixed(1)}s"`)).join('') + G('spark', 80, 36, star(80, 36, 10));
    if (f.s === 'gift') body += R(74, 76, 12, 70, 0, f.c2 || GOLD) + R(34, 128, 92, 9, 0, f.c2 || GOLD) + G('pom', 80, 74, bow(80, 72, f.c2 || GOLD));
    if (f.s === 'ball') body += R(72, 54, 16, 10, 3, GOLD) + L('M 80,54 Q 74,44 80,40 Q 86,36 88,42', '#C9A04A', 2) + L('M 36,126 Q 80,138 124,126', f.c2 || GOLD, 5);
    if (f.s === 'bell') body += R(28, 140, 104, 8, 4, '#E8B63E') + C(80, 151, 5, '#E8B63E') + bow(80, 62, RED);
    if (f.s === 'mug') body += L('M 122,92 Q 146,92 146,112 Q 146,132 122,132', col, 9) + E(80, 78, 40, 6, f.milk ? '#FFFDF6' : '#8A5A3A') + (f.milk ? '' : R(62, 68, 14, 12, 3, '#FFFFFF') + R(82, 66, 14, 12, 3, '#FFEFF2')) + G('steam', 80, 60, L('M 68,62 Q 64,54 68,47 M 92,62 Q 88,54 92,47', '#FFFFFF', 2.4, 'opacity=".8"'));
    if (f.s === 'candle') body += P('M 50,86 Q 50,72 60,72 L 100,72 Q 110,72 110,86 Q 106,94 102,86 Q 96,98 90,86 Q 84,96 78,86 Q 70,96 64,86 Q 58,94 54,86 Z', lt(col, .5)) + L('M 80,72 L 80,64', '#3C3A44', 2) + G('glow', 80, 52, C(80, 52, 16, '#FFD36B', 'opacity=".35"')) + G('flame', 80, 64, P('M 80,40 Q 89,52 86,60 Q 83,65 80,65 Q 74,65 74,58 Q 74,50 80,40 Z', '#FFB52E') + P('M 80,50 Q 84,56 83,60 Q 82,62 80,62 Q 77,62 77,59 Q 77,55 80,50 Z', '#FFF3C0'));
    if (f.s === 'ginger') body += L('M 40,134 l 4,5 l 4,-5 l 4,5 M 112,134 l 4,5 l 4,-5 l 4,5', '#FFFFFF', 2);

    // 앞쪽 머리 장식
    if (sp.top === 'wool') top += TOPS.wool(g, ff);
    if (sp.top === 'tuft') top += TOPS.tuft(g, ff);
    if (sp.top === 'horsemane' || sp.top === 'unimane') top += TOPS[sp.top](g, ff);
    if (sp.horn) top += TOPS.horn(g);
    if (sp.front) top += FRONT_EARS[sp.front](g, f.earC || sp.earC || col, inner);
    if (f.hair) top += hair(g, f);

    // 얼굴
    const eyesKind = ps.eyes || f.eyes || 'round';
    face += eyes(g, eyesKind, dark);
    if (f.glasses) face += C(80 - g.eyeDX, g.eyeY, 8, 'none', 'stroke="#5A3A26" stroke-width="2"') + C(80 + g.eyeDX, g.eyeY, 8, 'none', 'stroke="#5A3A26" stroke-width="2"') + L(`M ${80 - g.eyeDX + 8},${g.eyeY} L ${80 + g.eyeDX - 8},${g.eyeY}`, '#5A3A26', 2);
    face += blush(g, ps.blush);
    const noseK = f.nose || sp.nose || (kind === 'o' ? (f.s === 'snowman' ? 'carrot' : 'none') : 'none');
    if (f.beard) face += P(`M 46,${g.mouthY - 6} Q 50,${g.mouthY + 30} 80,${g.mouthY + 32} Q 110,${g.mouthY + 30} 114,${g.mouthY - 6} Q 98,${g.mouthY + 2} 80,${g.mouthY} Q 62,${g.mouthY + 2} 46,${g.mouthY - 6} Z`, '#FFFFFF', 'stroke="#ECE6EE" stroke-width="1.2"') + E(72, g.mouthY, 9, 5, '#FFFFFF', 'stroke="#ECE6EE" stroke-width="1"') + E(88, g.mouthY, 9, 5, '#FFFFFF', 'stroke="#ECE6EE" stroke-width="1"') + C(80, g.mouthY - 5, 3.6, '#F0A08A');
    else face += (NOSES[noseK] || NOSES.none)(g, ff);
    const mk = ps.mouth || f.mouth;
    if (!f.beard) {
      if (mk === 'open') face += mouthOpen(g);
      else if (mk === 'o') face += mouthO(g);
      else if (mk === 'sleep') face += mouthSmile(g);
      else if (mk === 'none') face += '';
      else if (['muzzle', 'dog', 'red', 'pig', 'koala', 'capy', 'horse'].includes(noseK)) face += mouthSmile(g, noseK === 'pig' ? dk(col, .45) : EYE);
      else if (!['beak', 'bill', 'puffin'].includes(noseK)) face += noseK === 'carrot' ? [[74, 1], [77, 3], [80, 4], [83, 3], [86, 1]].map(([a, b]) => C(a, g.mouthY + 4 + b, 1.2, EYE)).join('') : mouthW(g, dark ? '#FFFFFF' : EYE);
    }
    if (f.teeth) face += R(78, g.mouthY + 2, 4, 3.4, 1, '#FFFFFF', 'stroke="#D9D0D6" stroke-width=".8"');

    // 소품
    let acc = '';
    if (f.neck) acc += NECKS[f.neck](g, f.nc);
    if (f.hat) acc += HATS[f.hat](g, f.hc);

    const bodyCls = ps.body || 'bob';
    const shadowW = f.s === 'candle' ? 30 : 44;
    return `<svg viewBox="0 0 160 160" class="art" role="img" aria-label="${f.n}"><ellipse cx="80" cy="151" rx="${shadowW}" ry="5" fill="#3A2E3A" opacity=".1"/>`
      + `<g class="${bodyCls}">${back}${body}${top}${face}${acc}${ps.hands}</g>${ps.over || ''}</svg>`;
  }

  // 머리 위에 소복이 쌓인 눈 (몸 모양에 맞춰 잘림). 트리는 가운데 가지에도 눈이 얹힘
  function snowCap(g, tree) {
    const y = g.top + (tree ? 26 : 13), t0 = g.top - 12;
    let d = `M 0,${t0} L 160,${t0} L 160,${y}`;
    for (let x = 160; x > 0; x -= 16) d += ` Q ${x - 8},${y + 6} ${x - 16},${y}`;
    let s = P(d + ' Z', '#FFFFFF');
    if (tree) for (let x = 44; x <= 116; x += 14) s += E(x, 108, 9, 4.5, '#FFFFFF');
    return s;
  }

  // 사람 친구: 살색 떡 + 아래쪽 옷 + 머리카락
  function clothes(g, f) {
    const y = g.neckY + 2, c = f.clothes;
    let s = R(0, y, 160, 60, 0, c);
    if (f.suit === 'santa') s += R(0, y, 160, 6, 0, '#FFFFFF') + R(0, y + 14, 160, 6, 0, '#3C3A44') + R(74, y + 12.5, 12, 9, 2, 'none', `stroke="${GOLD}" stroke-width="2"`);
    if (f.suit === 'elf') s += P(`M 20,${y} L 140,${y} L 136,${y + 6} L 128,${y + 1} L 120,${y + 8} L 112,${y + 1} L 104,${y + 8} L 96,${y + 1} L 88,${y + 8} L 80,${y + 1} L 72,${y + 8} L 64,${y + 1} L 56,${y + 8} L 48,${y + 1} L 40,${y + 8} L 32,${y + 1} L 24,${y + 6} Z`, RED);
    if (f.suit === 'soldier') s += L(`M 56,${y} L 104,${y + 30} M 104,${y} L 56,${y + 30}`, '#FFFFFF', 4) + C(80, y + 8, 2, GOLD) + C(80, y + 18, 2, GOLD);
    if (f.suit === 'robe') s += P(`M 52,${y} Q 80,${y + 14} 108,${y} L 104,${y + 8} Q 80,${y + 22} 56,${y + 8} Z`, '#FFFFFF');
    if (f.suit === 'knit') s += L(`M 30,${y + 10} L 36,${y + 5} L 42,${y + 10} L 48,${y + 5} L 54,${y + 10} L 60,${y + 5} L 66,${y + 10} L 72,${y + 5} L 78,${y + 10} L 84,${y + 5} L 90,${y + 10} L 96,${y + 5} L 102,${y + 10} L 108,${y + 5} L 114,${y + 10} L 120,${y + 5} L 126,${y + 10}`, '#FFFFFF', 2);
    if (f.suit === 'angel') s += L(`M 40,${y + 1} Q 80,${y + 8} 120,${y + 1}`, GOLD, 2.4);
    return s;
  }
  function hair(g, f) {
    const c = f.hairC, t = g.top;
    const cap = P(`M 34,${t + 34} C 34,${t + 4} 56,${t - 4} 80,${t - 4} C 104,${t - 4} 126,${t + 4} 126,${t + 34} Q 116,${t + 20} 102,${t + 24} Q 92,${t + 14} 80,${t + 22} Q 68,${t + 14} 58,${t + 24} Q 44,${t + 20} 34,${t + 34} Z`, c);
    switch (f.hair) {
      case 'buns': return cap + C(48, t + 4, 11, c) + C(112, t + 4, 11, c);
      case 'pigtails': return cap + pair(E(28, g.eyeY + 4, 8, 14, c, rot(15, 28, g.eyeY + 4)) + C(32, g.eyeY - 8, 3.4, RED));
      case 'curly': return [44, 58, 72, 88, 102, 116].map((cx, i) => C(cx, t + (i === 0 || i === 5 ? 22 : 8), 12, c)).join('') + C(80, t + 4, 13, c);
      case 'spiky': return P(`M 36,${t + 30} L 34,${t + 8} L 48,${t + 12} L 50,${t - 6} L 62,${t + 6} L 70,${t - 12} L 80,${t + 4} L 90,${t - 12} L 98,${t + 6} L 110,${t - 6} L 112,${t + 12} L 126,${t + 8} L 124,${t + 30} Q 104,${t + 16} 80,${t + 18} Q 56,${t + 16} 36,${t + 30} Z`, c);
      case 'white': return P(`M 34,${t + 40} C 32,${t + 10} 56,${t} 80,${t} C 104,${t} 128,${t + 10} 126,${t + 40} Q 120,${t + 24} 80,${t + 24} Q 40,${t + 24} 34,${t + 40} Z`, '#F4F1EE');
      default: return cap;
    }
  }

  root.Mochi = { render, GESTURES, SP };
})(typeof window !== 'undefined' ? window : globalThis);
