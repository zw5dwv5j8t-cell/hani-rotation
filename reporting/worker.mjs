// Public ingestion only. No account IDs, arbitrary text, headers or client timestamps in D1.
const jobs = new Set([19,20,21,22,23,24,25,27,28,30,31,32,33,34,35,37,38,39,40,41,42]);
const limits = {job:42, level:100, aoe:1, reason:3, action:100000, secondary:100000,
  previous:100000, recovery:100000, ms:600000, distance:100, recast:600000,
  status:65535, gauge:10000, mp:10000};
export function valid(x) {
  if (!x || typeof x !== 'object' || Array.isArray(x)) return false;
  if (x.reason === 4 || x.reason === 5) {
    const between = (v, min, max) => Number.isInteger(v) && v >= min && v <= max;
    return Object.keys(x).length === 13 && typeof x.version === 'string' &&
      /^\d{1,3}(\.\d{1,3}){3}$/.test(x.version) && [24,28,33,40].includes(x.job) &&
      between(x.level,10,100) && x.action === 7568 && x.aoe === 0 &&
      between(x.eligible,1,15) && between(x.next,-1,15) && between(x.click,0,2) &&
      between(x.ms,x.click ? 0 : 1500,600000) &&
      [x.banner,x.hotbar,x.locked].every(v => typeof v === 'boolean') &&
      x.reason === (x.banner && x.hotbar && x.click !== 2 ? 4 : 5);
  }
  const extra = Object.keys(x).length - Object.keys(limits).length - 2;
  const actionId = n => Number.isInteger(n) && n >= 0 && n <= 100000;
  const pvp = Object.hasOwn(x,"pvp");
  if (pvp && (x.pvp !== true || x.aoe !== 0)) return false;
  const extended = extra === (pvp ? 5 : 4) && actionId(x.adjusted) && actionId(x.castAction) &&
    typeof x.casting === 'boolean' && (x.casting || x.castAction === 0) &&
    (x.rangeResult === null || (Number.isInteger(x.rangeResult) &&
      x.rangeResult >= -2147483648 && x.rangeResult <= 4294967295)) &&
    (x.reason !== 3 || (x.adjusted === 0 && x.rangeResult === null));
  return ((!pvp && extra === 0) || extended) &&
    typeof x.version === 'string' && /^\d{1,3}(\.\d{1,3}){3}$/.test(x.version) &&
    jobs.has(x.job) && x.level && x.reason && x.ms >= 1500 &&
    (x.reason === 3 ? x.action === 0 && x.secondary === 0 && x.status === 0 && x.recast === 0 : x.action > 0) &&
    Object.entries(limits).every(([k,max]) => Number.isInteger(x[k]) && x[k]>=0 && x[k]<=max) &&
    Array.isArray(x.buffs) && x.buffs.length<=16 && x.buffs.every(n=>Number.isInteger(n)&&n>0&&n<=65535);
}
const reply = status => new Response(null,{status});
export default {
  async fetch(request,env) {
    if (new URL(request.url).pathname !== '/v1/gap') return reply(404);
    if (request.method !== 'POST') return reply(405);
    if (!/^application\/json(;|$)/i.test(request.headers.get('content-type') || '')) return reply(415);
    const length = Number(request.headers.get('content-length'));
    if (!(length>0 && length<=1024) || request.headers.has('content-encoding')) return reply(413);
    if (!(await env.LIMIT.limit({key:request.headers.get('CF-Connecting-IP') || 'unknown'})).success) return reply(429);
    const x = await request.json().catch(()=>null);
    if (!valid(x)) return reply(400);
    await env.DB.prepare(`INSERT INTO ${x.pvp === true ? "pvp_gaps" : "gaps"} VALUES(date('now'),?,?,?,?,?,?,1,?,?)
      ON CONFLICT DO UPDATE SET count=count+1,
      sample=CASE WHEN excluded.longest_ms>=longest_ms THEN excluded.sample ELSE sample END,
      longest_ms=max(longest_ms,excluded.longest_ms)`)
      .bind(x.version,x.job,x.level,x.aoe,x.reason,x.action,x.ms,JSON.stringify(x)).run();
    return reply(204);
  },
  async scheduled(event,env) {
    await env.DB.prepare("DELETE FROM gaps WHERE day <= date('now','-30 days')").run();
    await env.DB.prepare("DELETE FROM pvp_gaps WHERE day <= date('now','-30 days')").run();
  }
};
