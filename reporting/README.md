# Optional damage gap reports

Under /hanirotation → Diagnostics, each player can opt in. No login is required.
The plugin watches for 1.5 seconds of missing, blocked or unmatched damage prompts in combat.
It skips inactive rotations, intentional pauses, healing and mitigation prompts, and invalid targets.
Changing enemies resets the timer. Target IDs stay in memory and are never uploaded.
The last incident and up to 50 pending samples live in memory only. Disabling reporting
clears this queue. Unloading the plugin loses unsent samples. Uploads start outside combat,
with a minute between retries. A lost acknowledgement can increase the incident count.

The module in worker.mjs accepts POST /v1/gap only. Bind DB to the private D1 database
hani-rotation-gaps initialized from schema.sql. Bind LIMIT to a Workers rate limiter
(30 requests per minute per connecting IP per location). Disable Worker logs and previews.
Schedule 5 0 * * * UTC to remove buckets aged 30 days. Cloudflare processes network
metadata. The database stores no IPs, names, chat, user IDs, or exact timestamps.
Provider backups may outlive deleted rows. The public endpoint accepts untrusted data.
Do not interpret counts as unique players or confirmed bugs.

D1 groups by UTC day, version, job, level, mode, reason and action. The longest sample
contains previous and recovery recommendations (zero when unknown), secondary action,
duration and sampled recast in ms, estimated distance in yalms, action status, MP,
up to 16 player status IDs and one job resource where available (see CombatState.Capture).
Reason 1 means blocked, 2 means no matching visible slot, 3 means the rotation returned no action. No public read route exists.
Use the authenticated D1 console to review reports.

```sql
SELECT day,version,job,reason,action,count,longest_ms,sample
FROM gaps ORDER BY day DESC,count DESC LIMIT 50;
```
