# Optional damage gap reports

Under /hanirotation → Diagnostics, each player can opt in. No login is required.
The plugin watches for a missing main damage prompt even when a weave or support cue is visible.
A matching approach cue for the main action counts as guidance. Standalone transitions,
reserved shields, intentional pauses and invalid targets do not require a main prompt.
Each reason, channel and requested/adjusted action must stay missing through an observed
1,500 ms before its segment qualifies. Recovery can close a segment but cannot qualify it.
A change starts a fresh segment. A draw interruption over one second closes at the last observation.
Detailed decision checks, combo state, support visibility and mixed incident
summaries stay local under Damage → Show damage diagnostics. Only damage gaps are sent.
PvE damage diagnostics show the hitbox-adjusted distance and action reach in yalms.
When the game returns 565 despite an in-range estimate, the last main-action mismatch
stays visible locally while diagnostics are enabled. A usable action gets an orange
cue in this case. Code 562 means blocked line of sight. Neither the local history
nor the new decimal measurements are added to uploads.
In PvE, Down for the Count (783) and Fetters (930) pause guidance and gap
tracking until both effects clear. Already qualified reports stay queued.
Action status 579 alone does not suppress a report.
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

Starting with 0.8.0.9 the sample also includes adjusted (resolved action ID),
rangeResult (raw range or line-of-sight result, zero for clear, null if unchecked),
casting (boolean) and castAction (current cast ID, zero when inactive).
These describe the first qualifying frame at or after 1,500 ms. A change in
range result, status or cast alone does not split a segment. Older samples lack
these fields. The database still keeps only the longest sample per group.

Deploy the backward-compatible Worker before distributing 0.8.0.9. The old
Worker rejects expanded reports. No D1 migration is needed. Keep the compatible
Worker if rolling the plugin back while newer clients are still installed.
Run from the checkout with Bash and pipefail enabled to test without uploading.

    HANI_SYNTHETIC=1 python3 -B tests/check.py | node reporting/worker.test.mjs

## PvP reporting

Apply pvp.sql to the same D1 database before rolling out the updated Worker.
Existing gaps records and old clients remain PvE. Deploy the Worker before
the client. Keep both tables and the compatible Worker on a client rollback.
The local Worker integration tests require Node with node:sqlite.

The same opt-in, 1.5-second threshold, post-combat queue and 30-day cleanup
apply to PvP. Mode changes close the prior incident. PvP sends pvp=true,
aoe=0 and gauge=0. All 21 supported job IDs are accepted. Target IDs never leave the
client. Unmatched ready cues include priority defenses. When no primary cue
is available, a blocked or unresolved in-range Jolt III/Grand Impact can
qualify. For Red Mage, a displayed orange Jolt III or Grand Impact range
warning counts as guidance even when the estimated distance is short.
An unmatched range button can still be reported. Guard, casting, ordinary shared cooldowns and movement that precludes
Jolt are intentional pauses. These reports do not capture every failed ability
or exceptions. Inspect the PvP table independently with the authenticated query

    SELECT day,version,job,reason,action,count,longest_ms,sample
    FROM pvp_gaps ORDER BY day DESC,count DESC LIMIT 50;
