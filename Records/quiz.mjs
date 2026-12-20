import {randomUUID,randomInt} from 'node:crypto';
import {startRace} from '../NetworkLab/simulation.mjs';

export class QuizSetupError extends Error {}
export function startWithQuiz(db,race,command){
  const next=startRace(race,command.auto,command.difficulty);
  if(next===race || !next.course?.quizzes?.length)return next;
  const raw=command.missionCodes;
  if(raw!==undefined && (!Array.isArray(raw)||raw.length>64||raw.some(s=>typeof s!=='string'||s.length>80))){
    throw new QuizSetupError('미션 범위를 다시 선택하세요.');
  }
  const codes=raw===undefined?db.prepare('SELECT DISTINCT missionCode FROM missions').all().map(x=>x.missionCode):[...new Set(raw)];
  const count=next.course.quizzes.length;
  const pool=db.prepare('SELECT * FROM missions WHERE missionCode IN (SELECT value FROM json_each(?)) ORDER BY random() LIMIT ?').all(JSON.stringify(codes),count);
  if(pool.length<count)throw new QuizSetupError('출항하려면 '+count+'문제가 필요합니다. 선택한 범위에는 '+pool.length+'문제가 있습니다.');
  const gates=next.course.quizzes.map(({id,z,activate},index)=>{
    const q=pool[index],options=JSON.parse(q.options),swap=randomInt(2);
    if(options.length!==2||![0,1].includes(q.answer))throw new QuizSetupError('문항 설정을 확인하세요: '+q.id);
    return {id,z,activate,questionId:q.id,missionCode:q.missionCode,concept:q.concept,question:q.question,
      options:swap?options.reverse():options,answer:swap?1-q.answer:q.answer,explanation:q.explanation};
  });
  next.roundId=randomUUID();
  db.prepare('INSERT INTO quiz_rounds VALUES(?,?,?,?,?)').run(next.roundId,next.chapter,JSON.stringify(codes),JSON.stringify(gates),Date.now());
  next.course.quizzes=gates;
  return next;
}
