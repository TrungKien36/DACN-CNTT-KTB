import {spawn} from 'node:child_process';
import {existsSync} from 'node:fs';
import {fileURLToPath} from 'node:url';
const client=fileURLToPath(new URL('../client/',import.meta.url));
const next=fileURLToPath(new URL('../client/node_modules/next/dist/bin/next',import.meta.url));
if(!existsSync(next)){
  console.error('Run npm run setup once to install the frontend dependencies.');
  process.exitCode=1;
}else{
  console.log('Demo only: no SQL Server, backend, AI key or Antigravity required.');
  console.log('Open http://localhost:3000 — use Ctrl+C to stop.');
  const child=spawn(process.execPath,[next,'dev','-p','3000'],{cwd:client,stdio:'inherit',env:{...process.env,NEXT_PUBLIC_DEMO_ONLY:'true',NEXT_BUILD_DIR:'.next-demo'}});
  child.on('error',error=>{console.error(error.message);process.exitCode=1;});
  child.on('exit',code=>{process.exitCode=code??0;});
  for(const signal of ['SIGINT','SIGTERM'])process.once(signal,()=>child.kill(signal));
}
