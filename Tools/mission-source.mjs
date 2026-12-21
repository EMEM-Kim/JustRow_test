import { DatabaseSync } from 'node:sqlite';
import { readFileSync } from 'node:fs';
import { fileURLToPath } from 'node:url';
import { homedir } from 'node:os';
import { join } from 'node:path';
import { createRequire } from 'node:module';
import { setupSources, saveSources, approve } from '../Records/mission-source.mjs';

const site = 'https://mission-checklist-ten.vercel.app';
async function collect() {
  if (!process.env.MISSION_CHECKLIST_PASSWORD) throw Error('MISSION_CHECKLIST_PASSWORD 설정이 필요합니다.');
  const require = createRequire(join(homedir(),'.cache','justrow-source','package.json'));
  const browser = await require('playwright').chromium.launch();
  try {
    const page = await browser.newPage();
    await page.goto(site);
    const password = page.locator('input[type=password]');
    await password.waitFor();
    if (new URL(page.url()).origin !== site) throw Error('미션지 로그인 주소를 확인하세요.');
    await password.fill(process.env.MISSION_CHECKLIST_PASSWORD);
    await password.press('Enter');
    const groups = new Map();
    for (const category of ['도구학습','심화과정']) {
      await page.getByRole('button',{name:category,exact:true}).click();
      const cards = page.getByRole('button',{name:/\b[A-Z]+\d+-\d+\b/});
      await cards.first().waitFor();
      for (const card of await cards.all()) {
        const code = (await card.innerText()).match(/\b[A-Z]+\d+-\d+\b/)[0];
        await card.click();
        const panel = page.locator('.modal-panel');
        const title = await panel.getByRole('heading').innerText();
        const checklist = await panel.getByRole('checkbox').evaluateAll(boxes => boxes.map(box =>
          [...(box.labels || [])].map(label=>label.innerText.trim()).join(' ') || box.getAttribute('aria-label') || ''));
        if (checklist.some(text=>!text)) throw Error(code+' 체크리스트를 읽을 수 없습니다.');
        const concepts = panel.getByRole('button',{name:'개념',exact:true});
        let notes = '';
        if (await concepts.count() && await concepts.isEnabled()) {
          await concepts.click();
          notes = (await panel.locator('.concept-list').allInnerTexts()).join('\n');
        }
        groups.set(code,{code,title,body:[...checklist,notes].filter(Boolean).join('\n')});
        await panel.getByRole('button',{name:'닫기'}).click();
      }
    }
    await page.getByRole('link',{name:'심화과정 미션보기'}).click();
    const links = page.locator('a[href^="/advanced/"]');
    await links.first().waitFor();
    const paths = await links.evaluateAll(a=>a.map(link=>link.pathname));
    for (const path of paths) {
      const code = decodeURIComponent(path.split('/').pop());
      await page.goto(site+path);
      const body = await page.locator('article').innerText();
      const title = await page.getByRole('heading',{level:1}).innerText();
      const prior = groups.get(code);
      groups.set(code,{code,title,body:[prior?.body,body].filter(Boolean).join('\n\n')});
    }
    return [...groups.values()];
  } finally { await browser.close(); }
}

const db = new DatabaseSync(process.env.ROW_DB || fileURLToPath(new URL('../Records/game-records.sqlite',import.meta.url)));
db.exec('PRAGMA busy_timeout=5000');
try {
  setupSources(db);
  const [action,arg] = process.argv.slice(2);
  if (action==='sync') {
    const last = db.prepare('SELECT success FROM mission_sync WHERE id=1').get();
    if (arg!=='--if-due' || !last || Date.now()-last.success>=86400000) {
      console.log('원문 추가·변경', saveSources(db,await collect()));
    }
  } else if (action==='approve') {
    console.log('승인된 신규 문항',approve(db,JSON.parse(readFileSync(arg,'utf8'))));
  } else if (arg) {
    const source = db.prepare('SELECT code,title,body,revision FROM mission_sources WHERE code=?').get(arg);
    if (source) console.log(`${source.code} · ${source.title}\nrevision: ${source.revision}\n\n${source.body}`);
    else console.log('원문이 없습니다.');
  } else {
    console.table(db.prepare("SELECT code,title,CASE WHEN revision=approvedRevision THEN '검토 완료' ELSE '검토 대기' END AS 상태 FROM mission_sources ORDER BY code").all());
  }
} finally { db.close(); }
