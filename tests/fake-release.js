// 업데이트 시험용 가짜 GitHub Release 서버 (이 PC 안에서만, 127.0.0.1)
//   node fake-release.js <포트> <폴더> <태그> [처음 실패할 횟수]
//   <폴더>의 PeekabooFriends.exe 와 PeekabooFriends.exe.sha256 을 GitHub 과 같은 모양으로 내준다.
//   /latest → GitHub API 의 releases/latest 와 같은 JSON
//   [처음 실패할 횟수] 만큼은 /latest 에 503 으로 답한다 (인터넷이 아직 안 붙은 상황 흉내)
'use strict';
const http = require('http'), fs = require('fs'), path = require('path');
const [port, dir, tag, failArg] = process.argv.slice(2);
let failLeft = Number(failArg || 0);
const base = `http://127.0.0.1:${port}`;
const assets = ['PeekabooFriends.exe', 'PeekabooFriends.exe.sha256'];

http.createServer((req, res) => {
  const url = req.url.split('?')[0];
  if (url === '/ping') { res.writeHead(200); return res.end('ok'); } // 서버가 켜졌는지 (실패 횟수와 무관)
  if (url === '/latest') {
    if (failLeft > 0) { failLeft--; res.writeHead(503); return res.end(); }
    const body = JSON.stringify({
      tag_name: tag, html_url: base + '/page', body: '업데이트 시험이에요.',
      assets: assets.filter(a => fs.existsSync(path.join(dir, a))).map(a => ({ name: a, browser_download_url: `${base}/${a}` })),
    });
    res.writeHead(200, { 'Content-Type': 'application/json; charset=utf-8' });
    return res.end(body);
  }
  const name = decodeURIComponent(url.slice(1));
  if (assets.includes(name) && fs.existsSync(path.join(dir, name))) {
    res.writeHead(200, { 'Content-Type': 'application/octet-stream' });
    return fs.createReadStream(path.join(dir, name)).pipe(res);
  }
  res.writeHead(404); res.end();
}).listen(Number(port), '127.0.0.1', () => console.log('listening ' + base));
