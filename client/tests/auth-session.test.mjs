import {test} from 'node:test';
import assert from 'node:assert/strict';
import axios from 'axios';
import {beginSession,commitAccessToken,sessionGeneration} from '../src/services/auth-session.ts';
import {attemptTokenRefresh,apiClient} from '../src/services/api-client.ts';
import {LiveApiService} from '../src/services/live-api.ts';

const entries=new Map();
globalThis.window={};
globalThis.sessionStorage={getItem:k=>entries.get(k)??null,setItem:(k,v)=>entries.set(k,v),removeItem:k=>entries.delete(k)};
const deferred=()=>{let resolve,reject;const promise=new Promise((a,b)=>{resolve=a;reject=b;});return {promise,resolve,reject};};

test('late refresh cannot restore token after logout or demo switch',async()=>{
  for(const mode of ['logout','demo']){
    beginSession(true);const task=deferred();const old=axios.post;axios.post=()=>task.promise;
    try{const pending=attemptTokenRefresh();beginSession(false);task.resolve({data:{accessToken:'obsolete-'+mode}});assert.equal(await pending,null);assert.equal(sessionStorage.getItem('accessToken'),null);assert.equal(await attemptTokenRefresh(),null);}finally{axios.post=old;}
  }
});
test('old refresh failure cannot clear new login token',async()=>{
  beginSession(true);const task=deferred();const old=axios.post;axios.post=()=>task.promise;
  try{const pending=attemptTokenRefresh();const version=beginSession(true);commitAccessToken('new-user',version);task.reject(Error('old failure'));assert.equal(await pending,null);assert.equal(sessionStorage.getItem('accessToken'),'new-user');}finally{axios.post=old;}
});
test('concurrent refresh is single flight and current generation succeeds',async()=>{
  beginSession(true);const task=deferred();const old=axios.post;let calls=0;axios.post=()=>{calls++;return task.promise;};
  try{const first=attemptTokenRefresh();const second=attemptTokenRefresh();task.resolve({data:{accessToken:'fresh'}});assert.deepEqual(await Promise.all([first,second]),['fresh','fresh']);assert.equal(calls,1);assert.equal(sessionStorage.getItem('accessToken'),'fresh');}finally{axios.post=old;}
});
test('late login HTTP response rejects and cannot write credentials',async()=>{
  beginSession(true);const task=deferred();const old=apiClient.defaults.adapter;let config;
  apiClient.defaults.adapter=c=>{config=c;return task.promise;};
  try{const pending=new LiveApiService().login('user@example.test','test-password');const rejected=assert.rejects(pending,e=>e.error?.code==='SESSION_CHANGED');await new Promise(resolve=>setImmediate(resolve));beginSession(false);task.resolve({data:{accessToken:'stale-login',user:{id:'old'}},status:200,statusText:'OK',headers:{},config});await rejected;assert.equal(sessionStorage.getItem('accessToken'),null);}finally{apiClient.defaults.adapter=old;}
});
test('stale HTTP success cannot populate user query cache after identity change',async()=>{
  beginSession(true);const task=deferred();const old=apiClient.defaults.adapter;let config;
  apiClient.defaults.adapter=c=>{config=c;return task.promise;};
  try{const pending=apiClient.get('/me');const rejected=assert.rejects(pending,e=>e.error?.code==='SESSION_CHANGED');await new Promise(resolve=>setImmediate(resolve));beginSession(true);task.resolve({data:{id:'old-user'},status:200,statusText:'OK',headers:{},config});await rejected;assert.ok(sessionGeneration()>0);}finally{apiClient.defaults.adapter=old;}
});
test('invalid refreshed credentials retry once then clear the session',async()=>{
  beginSession(true);commitAccessToken('expired',sessionGeneration());
  const oldAdapter=apiClient.defaults.adapter;const oldPost=axios.post;let requests=0;let refreshes=0;
  apiClient.defaults.adapter=async config=>{requests++;throw Object.assign(Error('Unauthorized'),{config,response:{status:401,data:{error:{code:'UNAUTHORIZED'}}}});};
  axios.post=async()=>{refreshes++;return {data:{accessToken:'also-invalid'}};};
  try {await assert.rejects(apiClient.get('/me'));assert.equal(requests,2);assert.equal(refreshes,1);assert.equal(sessionStorage.getItem('accessToken'),null);}finally{apiClient.defaults.adapter=oldAdapter;axios.post=oldPost;}
});
test('demo-only mode blocks all live HTTP calls and refreshes',async()=>{
  beginSession(true);process.env.NEXT_PUBLIC_DEMO_ONLY='true';
  const old=apiClient.defaults.adapter;let calls=0;apiClient.defaults.adapter=async()=>{calls++;throw Error('Must not use network');};
  try{assert.equal(await attemptTokenRefresh(),null);await assert.rejects(apiClient.get('/me'),e=>e.error?.code==='DEMO_ONLY');assert.equal(calls,0);}finally{apiClient.defaults.adapter=old;delete process.env.NEXT_PUBLIC_DEMO_ONLY;}
});
