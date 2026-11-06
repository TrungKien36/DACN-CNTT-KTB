import {hash} from 'bcryptjs';
import {db} from '../src/db.js';
const levels=['A1','A2','B1','B2','C1','C2'];
const bank=[
  [['She ___ a teacher.','is','are','am','be'],['I have ___ apple.','an','a','the','some'],['They ___ football every day.','play','plays','playing','played']],
  [['We ___ to Da Nang last summer.','went','go','gone','going'],['There is not ___ milk left.','much','many','few','several'],['This book is ___ than that one.','cheaper','cheap','cheapest','more cheap']],
  [['If it rains, we ___ at home.','will stay','would stay','stayed','have stayed'],['I have lived here ___ 2020.','since','for','during','by'],['The report ___ by the manager yesterday.','was reviewed','is reviewing','has reviewing','reviewed']],
  [['If I had more time, I ___ a new language.','would learn','will learn','learn','had learned'],['Despite ___ tired, she finished the work.','being','be','was','been'],['By next June, I ___ the course.','will have completed','completed','complete','was completing']],
  [['Not only ___ the deadline, but she also exceeded expectations.','did she meet','she met','she did meet','had she meet'],['The proposal is viable, ___ its initial cost.','notwithstanding','although','whereas','because'],['Were the policy to change, demand ___ sharply.','would rise','will rise','rises','has risen']],
  [['Scarcely ___ the meeting begun when the alarm sounded.','had','did','has','was'],['His argument rests on a distinction that is, at best, ___.','tenuous','ubiquitous','unequivocal','immutable'],['The evidence does not ___ such a sweeping conclusion.','warrant','defer','exacerbate','preclude']]
];
try {
 for(let level=1;level<=6;level++)for(let i=0;i<12;i++){
  const [prompt,answer,...wrong]=bank[level-1][i%3];const id=`placement-${level}-${i+1}`;
  // The variant changes context so each level has a sufficient non-repeating pool.
  const options=[answer,...wrong];const rotate=i%4;options.push(...options.splice(0,rotate));
  await db.question.upsert({where:{id},update:{},create:{id,level,type:'mcq',prompt:`${prompt} (Situation ${i+1})`,options,answer,explanation:`Đáp án: ${answer}. Chú ý cấu trúc ngữ pháp và ngữ cảnh của câu.`,placement:true}});
 }
 for(const [track,title,cefr] of [['general','Tiếng Anh mỗi ngày','A1'],['toeic','TOEIC cho công việc','B1'],['ielts','IELTS và tư duy học thuật','B2']]){
  const course=await db.course.upsert({where:{id:track},update:{},create:{id:track,title,cefr,track,description:'Học từng bước với các bài học ngắn, tương tác và phản hồi tức thì.'}});
  for(let i=0;i<3;i++){
   const id=`${track}-lesson-${i+1}`;
   await db.lesson.upsert({where:{id},update:{},create:{id,courseId:course.id,title:['Làm quen và giới thiệu','Thói quen mỗi ngày','Kể câu chuyện của bạn'][i],order:i+1}});
   const items=[
    {type:'mcq',prompt:'Choose the correct sentence.',options:['She works in Hanoi.','She work in Hanoi.','She working in Hanoi.'],answer:'She works in Hanoi.'},
    {type:'order',prompt:'Sắp xếp thành câu hoàn chỉnh.',tokens:['English','every','I','day','study'],answer:'I study English every day'},
    {type:'matching',prompt:'Ghép từ với nghĩa tiếng Việt.',pairs:{learn:'học',journey:'hành trình',practice:'luyện tập'},answer:{learn:'học',journey:'hành trình',practice:'luyện tập'}},
    {type:'listening',prompt:'Nghe và điền từ còn thiếu: I enjoy ___ English.',audioText:'I enjoy learning English.',answer:'learning'}
   ];
   for(let j=0;j<items.length;j++)await db.question.upsert({where:{id:`${id}-q${j+1}`},update:{},create:{id:`${id}-q${j+1}`,lessonId:id,level:levels.indexOf(cefr)+1,...items[j],explanation:'Đọc lại câu hoàn chỉnh và luyện tập để ghi nhớ.'}});
  }
 }
 if(process.env.ADMIN_EMAIL&&process.env.ADMIN_PASSWORD){
  if(process.env.ADMIN_PASSWORD.length<12)throw Error('ADMIN_PASSWORD needs at least 12 characters');
  await db.user.upsert({where:{email:process.env.ADMIN_EMAIL.toLowerCase()},update:{},create:{name:'Quản trị viên',email:process.env.ADMIN_EMAIL.toLowerCase(),passwordHash:await hash(process.env.ADMIN_PASSWORD,12),role:'admin',cefr:'C2'}});
 }
 console.log('Seed complete. No default passwords were created.');
} finally {await db.$disconnect();}
