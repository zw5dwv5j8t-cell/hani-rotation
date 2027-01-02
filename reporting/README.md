# Optional damage gap reports

Under /hanirotation → Diagnostics, each player can opt in. No login is required.
The plugin watches for a missing main damage prompt even when a weave or support cue is visible.
A matching approach cue for the main action counts as guidance. Standalone transitions,
reserved shields, intentional pauses and invalid targets do not require a main prompt.
Each reason, channel and requested/adjusted action must stay missing through an observed
1,500 ms before its segment qualifies. Recovery can close a segment but cannot qualify it.
A change starts a fresh segment. A draw interruption over one second closes at the last observation.
Detailed decision checks, combo state, support visibility and mixed incident
summaries stay local under Damage → Show damage diagnostics. Only damage gaps are sent unless the player separately enables Esuna diagnostics.
PvE damage diagnostics show the hitbox-adjusted distance and action reach in yalms.
When the game returns 565 despite an in-range estimate, the last main-action mismatch
stays visible locally while diagnostics are enabled. A usable action gets an orange
cue in this case. Code 562 means blocked line of sight. Neither the local history
nor the new decimal measurements are added to uploads.
In PvE, Confused (11, 1047, 1283) and harmful statuses with the game’s LockActions flag
pause guidance and gap tracking until all such effects clear. Known IDs also work
without sheet data. Fire Toad and other known forms that replace or prevent normal job actions also pause guidance and gap tracking. Movement restrictions and intermittent Paralysis do not pause guidance.
Spell-only Silence (7, 1060, 4470) excludes blocked spells (adjusted category 2,
status 581) from gap reporting. Usable actions and unmatched cues remain eligible.
Silence 1347 is a full action lock.
Already qualified reports stay queued.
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
FROM gaps WHERE reason BETWEEN 1 AND 3 ORDER BY day DESC,count DESC LIMIT 50;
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

## Optional Esuna validation

Deploy the updated Worker before shipping this client. No schema change is needed.
Under Diagnostics, enable automatic reporting and Include Esuna diagnostics (default off).
Only live PvE combat suggestions qualify. Preview is excluded. Disabling the extra option
removes pending Esuna samples. Already delivered reports cannot be recalled.

One segment covers the same priority player, eligible count, level, job and lock state.
A click or at least 1.5 seconds qualifies it. An interruption over one second breaks continuity.
The client sends no names, actor IDs, positions or click coordinates. The existing queue,
post-combat sending, aggregation and retention rules apply. Reason 4 means both draw calls
occurred and no click mismatch was observed. Reason 5 means a missing draw or click mismatch.
The daily row retains only the longest example per group, not a sequence of casts.

- eligible counts reachable players ready for Esuna, including the displayed player.
- next is the following eligible count, 0 for no suggestion and -1 for interrupted observation.
- banner and hotbar record draw submission at least once, not actual screen visibility.
- click is 0 for none, 1 for immediate target match and 2 for any immediate mismatch.
  Target updates can lag. locked is the saved position lock.
- No sample can confirm a successful cleanse, explain why a status ended or identify a
  debuff that detection missed completely. Compare with gameplay for these questions.

```sql
SELECT day,version,job,level,reason,count,longest_ms,sample
FROM gaps WHERE reason IN (4,5) AND action=7568 ORDER BY day DESC,count DESC LIMIT 50;
```
