import {test} from 'node:test';
import assert from 'node:assert/strict';
import {spawn} from 'node:child_process';
test('HTTP boundaries reject anonymous, malformed and cross-origin requests before database access',async()=>{
  const child=spawn(process.execPath,['src/server.js'],{cwd:new URL('..',import.meta.url),env:{...process.env,PORT:'0',DATABASE_URL:'postgresql://unused:unused@127.0.0.1:1/unused',JWT_SECRET:'test-only-secret-32-characters-long-not-for-production',REDIS_URL:'',CLIENT_ORIGIN:'http://localhost:3000'},stdio:['ignore','pipe','pipe']});
  let logs='';child.stderr.on('data',chunk=>{logs+=chunk;});
  try {
    const port=await new Promise((resolve,reject)=>{
      const timer=setTimeout(()=>reject(Error('Server did not start: '+logs)),15000);
      child.once('exit',code=>{clearTimeout(timer);reject(Error('Server exited '+code+': '+logs));});
      child.stdout.on('data',chunk=>{const match=String(chunk).match(/listening on port (\d+)/);if(match){clearTimeout(timer);resolve(match[1]);}});
    });
    const base=`http://127.0.0.1:${port}/api`;
    for(const path of ['/me','/courses','/leaderboard','/admin/stats'])assert.equal((await fetch(base+path)).status,401,path);
    assert.equal((await fetch(base+'/me',{headers:{authorization:'Bearer forged.token.value'}})).status,401);
    assert.equal((await fetch(base+'/auth/register',{method:'POST',headers:{'content-type':'application/json'},body:JSON.stringify({email:'invalid',password:'short',name:''})})).status,400);
    assert.equal((await fetch(base+'/auth/refresh',{method:'POST',headers:{origin:'https://attacker.invalid'}})).status,403);
    assert.equal((await fetch(base+'/auth/logout',{method:'POST',headers:{origin:'https://attacker.invalid'}})).status,403);
    assert.equal((await fetch(base+'/auth/refresh',{method:'POST',headers:{origin:'http://localhost:3000'}})).status,401);
  } finally {child.kill();}
});
