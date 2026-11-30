// 빌드용: 친구 목록(mdata.js)을 앱이 읽을 리소스(friends.tsv.gz)로 묶는다.
// 그림은 앱 안의 Mochi.cs 가 실행할 때 그린다. 여기서는 친구 정의만 넘긴다.
// 사용: node gen-data.js <출력 경로> [검증용 기준 그림 경로]
//   두 번째 경로를 주면 mochi.js 로 그린 그림을 전부 적어 둔다 (Mochi.cs 가 같은 그림을 그리는지 확인용).
'use strict';
const fs = require('fs'), path = require('path'), zlib = require('zlib');
require(path.join(__dirname, 'mochi.js'));
require(path.join(__dirname, 'mdata.js'));
const M = globalThis.Mochi, F = globalThis.MochiFriends, CATS = globalThis.MochiCats;

const josa = (w, a, b) => { const c = w.charCodeAt(w.length - 1); return w + ((c >= 0xAC00 && c <= 0xD7A3 && (c - 0xAC00) % 28) ? a : b); };
const HAT = { santa: '산타 모자', beanie: '털모자', elf: '요정 모자', antlerband: '루돌프 머리띠', earmuff: '귀마개', crown: '왕관', halo: '천사 고리', tophat: '실크 모자', beret: '베레모', chef: '요리사 모자', wizard: '마법사 모자', shako: '병정 모자', bow: '리본', holly: '호랑가시 장식' };
const WEAR = { antlerband: 1, earmuff: 1, bow: 1, holly: 1, halo: 1 };
const NECK = { scarf: '목도리', bell: '방울 목걸이', bowtie: '나비넥타이', ribbon: '리본' };
const ITEM = { gift: '선물 상자', mug: '코코아', carrot: '당근', cane: '지팡이 사탕', fish: '생선', snowball: '눈뭉치', cookie: '쿠키', wand: '별 지팡이', lantern: '등불', acorn: '도토리', honey: '꿀단지', book: '노래책', ornament: '오너먼트', letter: '편지', bellItem: '방울' };
const OBJ = { snowman: '눈사람', ginger: '진저쿠키', tree: '트리', gift: '선물상자', ball: '오너먼트', bell: '방울', star: '별', candle: '초', mug: '머그컵' };
const catName = Object.fromEntries(CATS.map(c => [c.id, c.n]));
const clean = s => String(s).replace(/[\t\r\n]+/g, ' ');

// 친구 정의 → "키=값&키=값" (값은 URL 인코딩, true 는 1, false·빈 값은 뺌)
const def = f => Object.keys(f).filter(k => k !== 'd' && f[k] !== false && f[k] !== null && f[k] !== undefined && f[k] !== '')
  .map(k => k + '=' + encodeURIComponent(f[k] === true ? '1' : String(f[k]))).join('&');

const out = [], ref = [];
CATS.forEach(c => out.push(['C', c.id, c.n].join('\t')));
M.GESTURES.forEach(g => out.push(['G', g.id, g.n, g.when, g.needItem ? 1 : 0].join('\t')));
let svgCount = 0;
F.forEach((f, i) => {
  const kind = f.k === 'h' ? '사람' : f.k === 'o' ? OBJ[f.s] : M.SP[f.s].n;
  const tags = [catName[f.c], kind, f.hat && HAT[f.hat], f.neck && NECK[f.neck], f.item && ITEM[f.item]].filter(Boolean);
  let d = f.d;
  if (!d) {
    const bits = [];
    if (f.hat) bits.push(josa(HAT[f.hat], '을', '를') + (WEAR[f.hat] ? ' 하고' : ' 쓰고'));
    if (f.neck && !f.item) bits.push(josa(NECK[f.neck], '을', '를') + ' 하고');
    d = f.item ? (bits.join(' ') + ' ' + josa(ITEM[f.item], '을', '를') + ' 꼭 쥐고 있어요.').trim()
      : bits.length ? bits.join(' ') + ' 놀러 왔어요.' : '작업표시줄 위에서 조용히 지켜봐 줄게요.';
  }
  out.push(['F', i, clean(f.n), f.c, clean(d), clean(tags.join(' · ')), f.item ? 1 : 0].join('\t'));
  out.push(['D', i, def(f)].join('\t'));
  if (process.argv[3]) {
    ref.push(['D', i, def(f)].join('\t'));
    M.GESTURES.forEach(g => {
      if (g.needItem && !f.item) return;
      const svg = M.render(f, g.id, 'u');
      if (/[\t\r\n]/.test(svg)) throw new Error('svg에 줄바꿈이 있음: ' + f.n);
      ref.push(['S', i, g.id, svg].join('\t'));
      svgCount++;
    });
  }
});
const raw = Buffer.from(out.join('\n'), 'utf8');
fs.writeFileSync(process.argv[2], zlib.gzipSync(raw, { level: 9 }));
if (process.argv[3]) fs.writeFileSync(process.argv[3], ref.join('\n'), 'utf8');
console.log(`친구 ${F.length}명 → ${(fs.statSync(process.argv[2]).size / 1024).toFixed(0)}KB` + (process.argv[3] ? `, 기준 그림 ${svgCount}장` : ''));
