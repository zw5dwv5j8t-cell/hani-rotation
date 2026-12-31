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
