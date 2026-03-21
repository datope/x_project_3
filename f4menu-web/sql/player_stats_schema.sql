-- Mini leaderboard: one row per Steam user.
-- Runtime DB file: data/leaderboard.db (see lib/playerStatsDb.js)

CREATE TABLE IF NOT EXISTS player_stats (
  steam_id TEXT PRIMARY KEY NOT NULL,
  total_time REAL NOT NULL DEFAULT 0,
  max_speed_kmh REAL NOT NULL DEFAULT 0,
  updated_at INTEGER NOT NULL DEFAULT (strftime('%s','now'))
);
