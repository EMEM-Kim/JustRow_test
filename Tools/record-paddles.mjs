import {riverAt} from '../NetworkLab/courses.mjs';
// Test driver: uses only the same two paddle commands as the keyboard.
export function paddles(s,course){
  const b=s.boats[0],q=course.quizzes[b.quizIndex];
  if (b.song) return [];
  const near=q && b.z>q.activate-5;
  const target=near?(q.answer?4.5:-4.5):riverAt(course,b.z+7).x;
  const desired=Math.max(-36,Math.min(36,Math.atan2(target-b.x,6)*180/Math.PI));
  const error=desired-b.heading-b.turn*.36;
  if(error>5)return [0];
  if(error< -5)return [1];
  return [0,1];
}
