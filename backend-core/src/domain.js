export const CEFR = ['A1','A2','B1','B2','C1','C2'];
export const clamp = n => Math.max(1,Math.min(6,n));
export const nextLevel = (level,correct) => clamp(level+(correct?1:-1));
export function placementResult(history) {
  if(history.length!==12) throw Error('Placement requires exactly 12 answers');
  const level=clamp(Math.round(history.reduce((sum,a)=>sum+a.level+(a.correct?0.5:-0.5),0)/history.length));
  const toeic=[[10,250],[255,400],[405,600],[605,780],[785,900],[905,990]][level-1];
  const ielts=[[1,2],[2.5,3.5],[4,5],[5.5,6.5],[7,8],[8.5,9]][level-1];
  return {level,cefr:CEFR[level-1],toeicEstimate:{min:toeic[0],max:toeic[1]},ieltsEstimate:{min:ielts[0],max:ielts[1]},recommendedTrack:level>=4?'ielts':'general',history,disclaimer:'Ước lượng học tập, không thay thế bài thi chứng chỉ chính thức.'};
}
const normalize = v => typeof v==='string'?v.trim().replace(/\s+/g,' ').toLowerCase():JSON.stringify(v);
export function checkAnswer(question,answer) {
  if(question.type==='order' && Array.isArray(answer)) answer=answer.join(' ');
  if(question.type==='matching') return JSON.stringify(Object.entries(answer??{}).sort())===JSON.stringify(Object.entries(question.answer).sort());
  return normalize(answer)===normalize(question.answer);
}
export function replenish(user,now=new Date()) {
  const elapsed=Math.max(0,now-new Date(user.heartUpdatedAt));
  const gained=Math.floor(elapsed/1800000);
  const hearts=Math.min(5,user.hearts+gained);
  return {hearts,heartUpdatedAt:hearts===5?now:new Date(+new Date(user.heartUpdatedAt)+gained*1800000)};
}
export function studyStreak(user,now=new Date()) {
  const today=now.toISOString().slice(0,10);
  const yesterday=new Date(+now-86400000).toISOString().slice(0,10);
  return {lastStudyDay:today,streak:user.lastStudyDay===today?user.streak:user.lastStudyDay===yesterday?user.streak+1:1};
}
export function weekStart(now=new Date()) {
  const d=new Date(now); d.setUTCHours(0,0,0,0); d.setUTCDate(d.getUTCDate()-(d.getUTCDay()+6)%7); return d;
}
export function publicQuestion(q) {
  return Object.fromEntries(['id','type','prompt','options','tokens','pairs','audioText'].filter(k=>q[k]!=null).map(k=>[k,q[k]]));
}
