import { DatabaseSync } from 'node:sqlite';
import { fileURLToPath } from 'node:url';

const file = process.env.ROW_DB || fileURLToPath(new URL('../Records/game-records.sqlite', import.meta.url));
const db = new DatabaseSync(file, { readOnly: true });
const code = process.argv[2];
try {
  const query = 'SELECT id, missionCode, concept, question, options, answer, explanation FROM missions';
  const rows = code
    ? db.prepare(query + ' WHERE missionCode = ? ORDER BY id').all(code)
    : db.prepare(query + ' ORDER BY missionCode, id').all();
  let lastCode;
  for (const row of rows) {
    if (row.missionCode !== lastCode) {
      console.log('\n## ' + row.missionCode);
      lastCode = row.missionCode;
    }
    const options = JSON.parse(row.options);
    console.log('\n[' + row.id + '] ' + row.concept + ' · ' + row.question);
    console.log('1. ' + options[0] + '\n2. ' + options[1]);
    console.log('정답: ' + (row.answer + 1) + '번 · ' + options[row.answer]);
    console.log('해설: ' + row.explanation);
  }
  console.log('\n총 ' + rows.length + '문항');
} finally {
  db.close();
}
