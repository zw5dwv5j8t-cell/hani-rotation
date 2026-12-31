CREATE TABLE IF NOT EXISTS pvp_gaps (
  day TEXT NOT NULL, version TEXT NOT NULL, job INTEGER NOT NULL, level INTEGER NOT NULL,
  aoe INTEGER NOT NULL, reason INTEGER NOT NULL, action INTEGER NOT NULL,
  count INTEGER NOT NULL, longest_ms INTEGER NOT NULL, sample TEXT NOT NULL,
  PRIMARY KEY(day, version, job, level, aoe, reason, action)
) WITHOUT ROWID;
