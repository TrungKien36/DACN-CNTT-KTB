import {test} from 'node:test';
import assert from 'node:assert/strict';
import {encodeSqlData,decodeSqlResult,wrapSqlServer} from '../src/sqlserver-codec.js';
test('SQL Server codec roundtrips string answers, maps, optional JSON and Unicode',()=>{
  const input={answer:'học',options:['one','two'],pairs:{learn:'học'},tokens:null};
  assert.deepEqual(decodeSqlResult(encodeSqlData('question',input)),input);
  assert.equal(input.answer,'học');
});
test('SQL Server nested result decoding preserves dates and scalar metadata',()=>{
  const createdAt=new Date();const result=decodeSqlResult({lessons:[{questions:[{answer:'"yes"',options:'["yes","no"]'}]}],createdAt,name:'User'});
  assert.equal(result.createdAt,createdAt);assert.equal(result.lessons[0].questions[0].answer,'yes');
});
test('SQL Server writes and transaction delegates use the same JSON codec',async()=>{
  let stored;const native={question:{create:async args=>{stored=args.data;return args.data;}},$transaction:async fn=>fn(native),$disconnect:async()=>true};
  const db=wrapSqlServer(native);
  const answer=await db.$transaction(tx=>tx.question.create({data:{answer:{a:'b'}}}));
  assert.equal(stored.answer,'{"a":"b"}');assert.deepEqual(answer.answer,{a:'b'});assert.equal(await db.$disconnect(),true);
});
test('SQL Server placement default history and result decode correctly',()=>{
  assert.deepEqual(decodeSqlResult({history:'[]',result:null}),{history:[],result:null});
  assert.throws(()=>decodeSqlResult({history:'corrupt'}));
});
