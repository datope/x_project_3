-- Legacy reference (SQLite). Production uses Postgres on Supabase — see supabase_player_stats.sql

CREATE TABLE IF NOT EXISTS player_stats (
  steam_id TEXT PRIMARY KEY NOT NULL,
  total_time REAL NOT NULL DEFAULT 0,
  max_speed_kmh REAL NOT NULL DEFAULT 0,
  money INTEGER NOT NULL DEFAULT 5000,
  updated_at INTEGER NOT NULL DEFAULT (strftime('%s','now'))
);
