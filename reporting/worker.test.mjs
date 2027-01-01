// Run HANI_SYNTHETIC=1 python3 -B tests/check.py | node reporting/worker.test.mjs
import assert from 'node:assert/strict';
import {readFileSync} from 'node:fs';
import worker, {valid} from './worker.mjs';

const rows = readFileSync(0,'utf8').split('\n').filter(l=>l.startsWith('{')).map(l=>JSON.parse(l));
assert.ok(rows.length >= 6);
const cast = rows.find(x=>x.casting);
assert.equal(cast.adjusted,127);
assert.ok(rows.some(x=>x.rangeResult===0 && x.status===579));
const {adjusted,rangeResult,casting,castAction,...old} = cast;
old.version = '0.8.0.8';
for (const row of [...rows,old]) {
  const body = JSON.stringify(row);
  let stored;
  const env = {LIMIT:{limit:async()=>({success:true})},
    DB:{prepare:()=>({bind:(...args)=>({run:async()=>{stored=JSON.parse(args.at(-1));}})})}};
  const response = await worker.fetch(new Request('https://example.invalid/v1/gap',{
    method:'POST',body,headers:{'content-type':'application/json','content-length':String(Buffer.byteLength(body))}
  }),env);
  assert.equal(response.status,204);
  assert.deepEqual(stored,row);
}
for (const row of [{...old,casting:true},{...cast,name:'x'},{...cast,casting:1},
  {...cast,casting:false},{...cast,rangeResult:'566'},{...cast,rangeResult:1.5},
  {...cast,rangeResult:4294967296},{...cast,adjusted:-1},{...cast,castAction:100001},
  {...cast,reason:3,action:0},{...cast,ms:1499}]) assert.ok(!valid(row));
console.log('Worker accepted and preserved legacy and extended samples. All 11 invalid cases rejected.');

// Exercise the actual upsert and retention queries, including identical aggregation keys.
const {DatabaseSync} = await import('node:sqlite');
const db = new DatabaseSync(':memory:');
for (const file of ['schema.sql','pvp.sql','pvp.sql'])
  db.exec(readFileSync(new URL(file,import.meta.url),'utf8'));
const env = {LIMIT:{limit:async()=>({success:true})},DB:{prepare(sql){
  const stmt=db.prepare(sql);
  return {bind:(...args)=>({run:()=>stmt.run(...args)}),run:()=>stmt.run()};
}}};
const sample = rows.find(row=>row.pvp===true);
assert.ok(sample);
const {pvp,...plain} = sample;
async function post(row,expected=204){
  const body=JSON.stringify(row);
  const response=await worker.fetch(new Request('https://example.invalid/v1/gap',{
    method:'POST',body,headers:{'content-type':'application/json','content-length':String(Buffer.byteLength(body))}
  }),env);
  assert.equal(response.status,expected);
}
await post(plain);
await post(sample);
await post({...sample,ms:4200});
for(const bad of [{...sample,pvp:'true'},{...sample,pvp:false},{...sample,aoe:1},
  {...sample,job:26},{...sample,unknown:1},{...old,pvp:true}]) await post(bad,400);
for(const table of ['gaps','pvp_gaps']){
  const row=db.prepare('SELECT * FROM '+table).get();
  const isPvp=table==='pvp_gaps';
  assert.equal(row.count,isPvp?2:1);
  assert.equal(row.longest_ms,isPvp?4200:sample.ms);
  assert.equal(JSON.parse(row.sample).pvp,isPvp?true:undefined);
  db.exec("INSERT INTO "+table+" SELECT date('now','-30 days'),version,job,level,aoe,reason,action,count,longest_ms,sample FROM "+table);
}
for(const job of [19,20,21,22,23,24,25,27,28,30,31,32,33,34,37,38,39,40,41,42])
  await post({...sample,job});
assert.equal(db.prepare("SELECT COUNT(DISTINCT job) AS n FROM pvp_gaps").get().n,21);
assert.equal(db.prepare("SELECT COUNT(DISTINCT job) AS n FROM gaps").get().n,1);
const notices = rows.filter(x=>x.reason===4 || x.reason===5);
assert.equal(notices.length,3);
for (const x of notices) await post(x);
const notice=notices[0];
for (const patch of [{name:"private"},{id:42},{job:19},{pvp:true},{level:9},{eligible:0},
  {next:16},{click:3},{locked:1},{banner:false},{hotbar:false},{action:1},{click:0,ms:1499}])
  await post({...notice,...patch},400);
assert.equal(db.prepare("SELECT count FROM gaps WHERE reason=5").get().count,2);
assert.equal(db.prepare("SELECT count FROM gaps WHERE reason=4").get().count,1);
console.log("Esuna summaries, SQL aggregation and 13 invalid cases passed.");
await worker.scheduled({},env);
for(const table of ['gaps','pvp_gaps'])
  assert.deepEqual(db.prepare('SELECT DISTINCT day FROM '+table).all().map(row=>row.day),[db.prepare("SELECT date('now') AS day").get().day]);
db.close();
console.log('PvP and PvE SQL isolation, aggregation, validation and 30-day cleanup passed.');
