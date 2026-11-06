import express from 'express';
import cors from 'cors';
import helmet from 'helmet';
import cookieParser from 'cookie-parser';
import {rateLimit} from 'express-rate-limit';
import {hash,compare} from 'bcryptjs';
import {SignJWT,jwtVerify} from 'jose';
import {randomBytes,createHash} from 'node:crypto';
import {z} from 'zod';
import multer from 'multer';
import {createClient} from 'redis';
import {db,transaction} from './db.js';
import {CEFR,nextLevel,placementResult,checkAnswer,replenish,studyStreak,weekStart,publicQuestion} from './domain.js';

const secret=process.env.JWT_SECRET;
if(!secret||secret.length<32) throw Error('JWT_SECRET must contain at least 32 characters');
const jwtKey=new TextEncoder().encode(secret);
const origin=process.env.CLIENT_ORIGIN??'http://localhost:3000';
const app=express();
app.disable('x-powered-by');
app.use(helmet(),cors({origin,credentials:true}),express.json({limit:'64kb'}),cookieParser());
app.use('/api',rateLimit({windowMs:60000,limit:120}));
const authLimit=rateLimit({windowMs:900000,limit:20});
const digest=v=>createHash('sha256').update(v).digest('hex');
const fail=(status,code,message)=>{throw Object.assign(Error(message),{status,code});};
const credentials=z.object({email:z.email().max(254).transform(v=>v.toLowerCase()),password:z.string().min(10).refine(v=>Buffer.byteLength(v,'utf8')<=72,'Password exceeds bcrypt byte limit')});
const cookieOptions={httpOnly:true,sameSite:'lax',secure:process.env.NODE_ENV==='production',path:'/api/auth',maxAge:7*86400000};
const brief=u=>({id:u.id,name:u.name,email:u.email,role:u.role});
async function issue(user,res,tx=db) {
  const refresh=randomBytes(48).toString('base64url');
  await tx.refreshToken.create({data:{hash:digest(refresh),userId:user.id,expiresAt:new Date(Date.now()+7*86400000)}});
  res.cookie('ktb_refresh',refresh,cookieOptions);
  return {user:brief(user),accessToken:await new SignJWT({role:user.role}).setProtectedHeader({alg:'HS256'}).setSubject(user.id).setIssuer('ktb-api').setAudience('ktb-client').setIssuedAt().setExpirationTime('15m').sign(jwtKey)};
}
async function auth(req,res,next){
  try {
    const raw=req.headers.authorization?.match(/^Bearer (.+)$/)?.[1];
    if(!raw) return fail(401,'UNAUTHORIZED','Vui lòng đăng nhập.');
    const {payload}=await jwtVerify(raw,jwtKey,{algorithms:['HS256'],issuer:'ktb-api',audience:'ktb-client'});
    req.user=await db.user.findUnique({where:{id:payload.sub}});
    if(!req.user) return fail(401,'UNAUTHORIZED','Tài khoản không tồn tại.');
    next();
  } catch(e){next(e.status?e:Object.assign(Error('Phiên đăng nhập hết hạn.'),{status:401,code:'UNAUTHORIZED'}));}
}
const admin=(req,res,next)=>req.user.role==='admin'?next():next(Object.assign(Error('Cần quyền quản trị.'),{status:403,code:'FORBIDDEN'}));
function csrf(req,res,next){if(req.headers.origin!==origin)return next(Object.assign(Error('Origin không hợp lệ.'),{status:403,code:'ORIGIN'}));next();}
app.get('/api/health',async(req,res)=>{await db.$queryRaw`SELECT 1`;res.json({status:'ok'});});
app.post('/api/auth/register',authLimit,async(req,res)=>{
  const input=credentials.extend({name:z.string().trim().min(1).max(80)}).parse(req.body);
  const user=await db.user.create({data:{name:input.name,email:input.email,passwordHash:await hash(input.password,12)}});
  res.status(201).json(await issue(user,res));
});
app.post('/api/auth/login',authLimit,async(req,res)=>{
  const input=credentials.parse(req.body); const user=await db.user.findUnique({where:{email:input.email}});
  if(!user||!await compare(input.password,user.passwordHash))return fail(401,'LOGIN_FAILED','Email hoặc mật khẩu không đúng.');
  res.json(await issue(user,res));
});
app.post('/api/auth/refresh',authLimit,csrf,async(req,res)=>{
  if(!req.cookies.ktb_refresh)return fail(401,'UNAUTHORIZED','Không có phiên đăng nhập.');
  const result=await transaction(async tx=>{
    const token=await tx.refreshToken.findUnique({where:{hash:digest(req.cookies.ktb_refresh)},include:{user:true}});
    if(!token||token.expiresAt<new Date())return fail(401,'UNAUTHORIZED','Phiên đăng nhập đã hết hạn.');
    await tx.refreshToken.delete({where:{hash:token.hash}});
    return issue(token.user,res,tx);
  });res.json(result);
});
app.post('/api/auth/logout',csrf,async(req,res)=>{
  if(req.cookies.ktb_refresh)await db.refreshToken.deleteMany({where:{hash:digest(req.cookies.ktb_refresh)}});
  res.clearCookie('ktb_refresh',cookieOptions).json({ok:true});
});
app.use('/api',auth);
async function stats(tx,userId){
  const user=await tx.user.findUniqueOrThrow({where:{id:userId}});const regen=replenish(user);
  const fresh=await tx.user.update({where:{id:userId},data:regen});
  const weekly=await tx.xpEvent.aggregate({where:{userId,createdAt:{gte:weekStart()}},_sum:{amount:true}});
  return {streak:fresh.streak,hearts:fresh.hearts,maxHearts:5,xp:fresh.xp,weeklyXp:weekly._sum.amount??0,nextHeartAt:fresh.hearts<5?new Date(+fresh.heartUpdatedAt+1800000).toISOString():null};
}
app.get('/api/me',async(req,res)=>res.json({...brief(req.user),cefr:req.user.cefr,stats:await transaction(tx=>stats(tx,req.user.id))}));
app.get('/api/courses',async(req,res)=>{
  const courses=await db.course.findMany({include:{lessons:{include:{progress:{where:{userId:req.user.id}}}}}});
  res.json({courses:courses.map(({lessons,...course})=>({...course,lessonCount:lessons.length,completedCount:lessons.filter(l=>l.progress.length).length}))});
});
async function courseData(id,userId,tx=db){
  const course=await tx.course.findUnique({where:{id},include:{lessons:{orderBy:{order:'asc'},include:{progress:{where:{userId}}}}}});
  if(!course)return fail(404,'NOT_FOUND','Không tìm thấy khóa học.');
  const unlockedLevel=CEFR.indexOf((await tx.user.findUniqueOrThrow({where:{id:userId}})).cefr);
  const levelLocked=CEFR.indexOf(course.cefr)>unlockedLevel;
  return {course:{id:course.id,title:course.title,track:course.track,cefr:course.cefr,description:course.description},lessons:course.lessons.map((l,i)=>({id:l.id,title:l.title,order:l.order,type:l.type,completed:!!l.progress.length,locked:levelLocked||(i>0&&!course.lessons[i-1].progress.length)}))};
}
app.get('/api/courses/:id',async(req,res)=>res.json(await courseData(req.params.id,req.user.id)));
async function lessonAllowed(tx,id,userId){
  const lesson=await tx.lesson.findUnique({where:{id},include:{questions:true}});
  if(!lesson)return fail(404,'NOT_FOUND','Không tìm thấy bài học.');
  const course=await courseData(lesson.courseId,userId,tx);
  if(course.lessons.find(l=>l.id===id)?.locked)return fail(403,'LESSON_LOCKED','Hoàn thành bài trước hoặc kiểm tra đầu vào.');
  return lesson;
}
app.get('/api/lessons/:id',async(req,res)=>{
  const lesson=await lessonAllowed(db,req.params.id,req.user.id);res.json({id:lesson.id,title:lesson.title,questions:lesson.questions.map(publicQuestion)});
});
app.post('/api/lessons/:id/answers',async(req,res)=>{
  const input=z.object({questionId:z.string().max(100),answer:z.union([z.string().max(2000),z.array(z.string().max(100)).max(30),z.record(z.string(),z.string().max(100))]),attemptId:z.uuid()}).parse(req.body);
  const result=await transaction(async tx=>{
    const lesson=await lessonAllowed(tx,req.params.id,req.user.id);
    const q=lesson.questions.find(q=>q.id===input.questionId);if(!q)return fail(400,'INVALID_QUESTION','Câu hỏi không thuộc bài học.');
    const prior=await tx.attempt.findUnique({where:{userId_requestId:{userId:req.user.id,requestId:input.attemptId}}});
    if(prior&&(prior.questionId!==q.id||prior.lessonId!==lesson.id))return fail(409,'REQUEST_REUSED','Mã lượt làm đã được dùng cho câu khác.');
    if(prior)return {correct:prior.correct,explanation:q.explanation,stats:await stats(tx,req.user.id)};
    const review=await tx.userProgress.findUnique({where:{userId_lessonId:{userId:req.user.id,lessonId:lesson.id}}});
    const s=await stats(tx,req.user.id);if(s.hearts===0&&!review)return fail(409,'HEARTS_EMPTY','Đã hết tim. Tim hồi sau mỗi 30 phút hoặc ôn bài đã hoàn thành.');
    const correct=checkAnswer(q,input.answer);
    await tx.attempt.create({data:{userId:req.user.id,lessonId:lesson.id,questionId:q.id,requestId:input.attemptId,correct}});
    if(!correct&&!review)await tx.user.update({where:{id:req.user.id},data:{hearts:{decrement:1},...(s.hearts===5?{heartUpdatedAt:new Date()}: {})}});
    return {correct,explanation:q.explanation,stats:await stats(tx,req.user.id)};
  });res.json(result);
});
app.post('/api/lessons/:id/complete',async(req,res)=>{
  const result=await transaction(async tx=>{
    const lesson=await lessonAllowed(tx,req.params.id,req.user.id);
    const progress=await tx.userProgress.findUnique({where:{userId_lessonId:{userId:req.user.id,lessonId:lesson.id}}});
    let xpAwarded=0;
    if(!progress){
      const answered=await tx.attempt.findMany({where:{userId:req.user.id,lessonId:lesson.id,correct:true},distinct:['questionId']});
      if(!lesson.questions.length||answered.length!==lesson.questions.length)return fail(409,'INCOMPLETE','Hoàn thành đúng tất cả câu hỏi trước.');
      await tx.userProgress.create({data:{userId:req.user.id,lessonId:lesson.id}});xpAwarded=30;
      const u=await tx.user.findUniqueOrThrow({where:{id:req.user.id}});
      await tx.user.update({where:{id:u.id},data:{xp:{increment:xpAwarded},...studyStreak(u)}});
      await tx.xpEvent.create({data:{userId:u.id,amount:xpAwarded}});
    }
    const course=await courseData(lesson.courseId,req.user.id,tx);
    return {completed:true,xpAwarded,unlockedLessonId:course.lessons.find(l=>!l.completed&&!l.locked)?.id??null,stats:await stats(tx,req.user.id)};
  });await clearRankingCache();res.json(result);
});
app.post('/api/review/complete',async(req,res)=>{
  const input=z.object({lessonId:z.string().max(100)}).parse(req.body);
  res.json(await transaction(async tx=>{
    const user=await tx.user.findUniqueOrThrow({where:{id:req.user.id}});const now=new Date();
    if(user.lastReviewAt&&now-user.lastReviewAt<1800000)return fail(429,'REVIEW_COOLDOWN','Mỗi 30 phút chỉ nhận tim ôn tập một lần.');
    const progress=await tx.userProgress.findUnique({where:{userId_lessonId:{userId:user.id,lessonId:input.lessonId}}});
    if(!progress)return fail(403,'REVIEW_LOCKED','Chỉ ôn tập bài đã hoàn thành.');
    const lesson=await lessonAllowed(tx,input.lessonId,user.id);
    const since=new Date(Math.max(+progress.completedAt,+(user.lastReviewAt??new Date(+now-1800000))));
    const attempts=await tx.attempt.findMany({where:{userId:user.id,lessonId:lesson.id,correct:true,createdAt:{gt:since}},distinct:['questionId']});
    if(!lesson.questions.length||attempts.length!==lesson.questions.length)return fail(409,'INCOMPLETE','Trả lời đúng tất cả câu hỏi trong lượt ôn tập mới.');
    const before=await stats(tx,user.id);if(before.hearts===5)return fail(409,'HEARTS_FULL','Bạn đã đủ tim.');
    await tx.user.update({where:{id:user.id},data:{hearts:{increment:1},lastReviewAt:now}});
    return {heartsRestored:1,stats:await stats(tx,user.id)};
  }));
});
async function chooseQuestion(tx,level,used=[]){
  const q=await tx.question.findFirst({where:{placement:true,level,id:{notIn:used}},orderBy:{id:'asc'}});
  if(!q)return fail(503,'QUESTION_POOL_EMPTY','Ngân hàng câu hỏi chưa đủ.');return q;
}
app.post('/api/placement',async(req,res)=>{
  const q=await chooseQuestion(db,3);const session=await db.placementTestResult.create({data:{userId:req.user.id,currentQuestionId:q.id}});
  res.status(201).json({sessionId:session.id,total:12,index:1,question:publicQuestion(q),level:3});
});
app.post('/api/placement/:id/answers',async(req,res)=>{
  const input=z.object({questionId:z.string().max(100),answer:z.string().max(2000)}).parse(req.body);
  res.json(await transaction(async tx=>{
    const s=await tx.placementTestResult.findFirst({where:{id:req.params.id,userId:req.user.id}});
    if(!s)return fail(404,'NOT_FOUND','Không tìm thấy phiên kiểm tra.');
    if(s.result||input.questionId!==s.currentQuestionId)return fail(409,'STALE_QUESTION','Câu hỏi đã trả lời hoặc phiên đã hoàn tất.');
    const q=await tx.question.findUniqueOrThrow({where:{id:s.currentQuestionId}});const correct=checkAnswer(q,input.answer);
    const history=[...s.history,{questionId:q.id,level:s.level,correct}];const level=nextLevel(s.level,correct);
    if(history.length===12){
      const result=placementResult(history);await tx.placementTestResult.update({where:{id:s.id},data:{history,result,currentQuestionId:null}});
      await tx.user.update({where:{id:req.user.id},data:{cefr:result.cefr}});return {correct,index:12,total:12,level,result};
    }
    const next=await chooseQuestion(tx,level,history.map(a=>a.questionId));
    await tx.placementTestResult.update({where:{id:s.id},data:{history,level,currentQuestionId:next.id}});
    return {correct,index:history.length+1,total:12,level,nextQuestion:publicQuestion(next)};
  }));
});
const redis=process.env.REDIS_URL?createClient({url:process.env.REDIS_URL,socket:{reconnectStrategy:false}}):null;
redis?.on('error',()=>console.warn('Redis unavailable; using database ranking.'));
if(redis)try{await redis.connect();}catch{console.warn('Redis connection failed; database ranking remains available.');}
const rankingKey=()=>`ktb:ranking:${weekStart().toISOString()}`;
async function clearRankingCache(){if(redis?.isReady)try{await redis.del(rankingKey());}catch{ /* DB remains authoritative */ }}
app.get('/api/leaderboard',async(req,res)=>{
  const start=weekStart();let entries;
  if(redis?.isReady)try{const cached=await redis.get(rankingKey());if(cached)entries=JSON.parse(cached);}catch{ /* fallback to DB */ }
  if(!entries){const rows=await db.xpEvent.groupBy({by:['userId'],where:{createdAt:{gte:start}},_sum:{amount:true},orderBy:{_sum:{amount:'desc'}}});
    const users=await db.user.findMany({where:{id:{in:rows.map(r=>r.userId)}},select:{id:true,name:true}});
    entries=rows.map((r,i)=>({rank:i+1,userId:r.userId,name:users.find(u=>u.id===r.userId)?.name??'Học viên',xp:r._sum.amount??0}));
    if(redis?.isReady)try{await redis.set(rankingKey(),JSON.stringify(entries),{EX:30});}catch{ /* cache is optional */ }
  }res.json({weekStart:start,entries:entries.slice(0,100),currentUserRank:entries.find(e=>e.userId===req.user.id)?.rank??null});
});
const aiLimit=rateLimit({windowMs:60000,limit:8,keyGenerator:req=>req.user.id});
const upload=multer({storage:multer.memoryStorage(),limits:{fileSize:10*1024*1024,files:1},fileFilter:(req,file,cb)=>cb(null,['audio/webm','audio/wav','audio/mpeg','audio/mp4','audio/ogg'].includes(file.mimetype))});
async function aiRequest(req,path,body){
  const response=await fetch(`${process.env.AI_SERVICE_URL??'http://localhost:8000'}/${path}`,{method:'POST',headers:{'x-service-key':process.env.AI_SERVICE_KEY??'',...(body instanceof FormData?{}:{'content-type':'application/json'})},body:body instanceof FormData?body:JSON.stringify(body),signal:AbortSignal.timeout(60000)});
  if(!response.ok)return fail(502,'AI_UNAVAILABLE','Dịch vụ AI chưa sẵn sàng. Vui lòng thử lại.');
  const result=await response.json();await db.aiEvaluationLog.create({data:{userId:req.user.id,kind:path,mode:result.mode,summary:{cefr:result.cefr,scores:result.scores}}});return result;
}
const coachInput=z.object({text:z.string().trim().min(10).max(10000),exam:z.enum(['general','ielts','toeic']).default('general')});
app.post('/api/coach/writing',aiLimit,async(req,res)=>res.json(await aiRequest(req,'writing',coachInput.parse(req.body))));
app.post('/api/coach/speaking',aiLimit,upload.single('audio'),async(req,res)=>{
  if(req.is('application/json'))return res.json(await aiRequest(req,'speaking/text',coachInput.parse(req.body)));
  if(!req.file)return fail(400,'AUDIO_REQUIRED','Cần tệp âm thanh hợp lệ, tối đa 10 MB.');
  const exam=z.enum(['general','ielts','toeic']).default('general').parse(req.body.exam);
  const form=new FormData();form.append('audio',new Blob([req.file.buffer],{type:req.file.mimetype}),'recording');form.append('exam',exam);
  res.json(await aiRequest(req,'speaking/audio',form));
});
app.use('/api/admin',admin);
app.get('/api/admin/stats',async(req,res)=>res.json({users:await db.user.count(),courses:await db.course.count(),questions:await db.question.count(),completedLessons:await db.userProgress.count()}));
const courseInput=z.object({title:z.string().trim().min(1).max(150),track:z.enum(['general','toeic','ielts']),cefr:z.enum(CEFR),description:z.string().max(2000)});
const questionInput=z.object({lessonId:z.string().nullable().optional(),level:z.number().int().min(1).max(6),type:z.enum(['mcq','fill','order','matching','listening']),prompt:z.string().min(1).max(2000),options:z.array(z.string()).optional(),tokens:z.array(z.string()).optional(),pairs:z.record(z.string(),z.string()).optional(),audioText:z.string().optional(),answer:z.union([z.string(),z.record(z.string(),z.string())]),explanation:z.string().min(1).max(2000),placement:z.boolean().default(false)});
for(const [path,model,input] of [['courses','course',courseInput],['questions','question',questionInput]]){
  app.get(`/api/admin/${path}`,async(req,res)=>res.json({[path]:await db[model].findMany({take:200})}));
  app.post(`/api/admin/${path}`,async(req,res)=>res.status(201).json(await db[model].create({data:input.parse(req.body)})));
  app.patch(`/api/admin/${path}/:id`,async(req,res)=>res.json(await db[model].update({where:{id:req.params.id},data:input.partial().parse(req.body)})));
  app.delete(`/api/admin/${path}/:id`,async(req,res)=>{
    if(model==='question'){
      const placements=await db.placementTestResult.findMany({select:{currentQuestionId:true,history:true}});
      if(placements.some(p=>p.currentQuestionId===req.params.id||p.history.some(a=>a.questionId===req.params.id)))return fail(409,'QUESTION_IN_USE','Câu hỏi đã dùng trong bài kiểm tra.');
    }
    await db[model].delete({where:{id:req.params.id}});res.status(204).end();
  });
}
app.use((req,res)=>res.status(404).json({error:{code:'NOT_FOUND',message:'Không tìm thấy API.'}}));
app.use((err,req,res,next)=>{
  const status=err instanceof z.ZodError?400:err.code==='P2002'?409:err.code==='P2025'?404:err.code==='P2003'?409:err.code==='LIMIT_FILE_SIZE'?413:err.status??500;
  if(status>=500)console.error('Request failed:',err.code??err.name);
  res.status(status).json({error:{code:status===500?'INTERNAL':String(err.code??'INVALID_INPUT'),message:status>=500?'Dịch vụ tạm thời không sẵn sàng.':err instanceof z.ZodError?'Dữ liệu không hợp lệ.':err.message}});
});
const server=app.listen(Number(process.env.PORT??4000),'0.0.0.0',()=>console.log('KTB API listening on port',server.address().port));
for(const signal of ['SIGINT','SIGTERM'])process.once(signal,()=>server.close(async()=>{await db.$disconnect();if(redis?.isOpen)await redis.quit();process.exit(0);}));
