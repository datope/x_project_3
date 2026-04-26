# f4menu-web

Express + Vite UI for F4 / scoreboard. Deployed on [Railway](https://railway.app).

## Player stats API (s&box leaderboard)

- **GET** `/api/player-stats` — JSON `{ "Players": { "<steamId>": { "SteamId", "TotalTime", "MaxSpeedKmh", "Money", "OnboardingStep", "SoundCloudPlaylistUrl", "VehicleTunes", "VehicleTunePresets", "VehicleDragy" } } }`
- **POST** `/api/player-stats` — merge into **Supabase** (max time / max speed / max money / onboarding progress; playlist URL; optional `VehicleTunes` / `VehicleTunePresets` / `VehicleDragy` JSON).  
  If env **`PLAYER_STATS_SECRET`** is set, send header **`X-Player-Stats-Secret`**.  
  If unset, POST is open (dev only).

**Storage:** [Supabase](https://supabase.com) Postgres. The game **never** talks to Supabase directly — only this server (see `Code/Player/PlayerStatsHttp.cs` → your Railway URL).

**RLS:** `player_stats` has **Row Level Security** enabled and **no policies** for `anon` / `authenticated`, so the public PostgREST API cannot read or write rows with the anon key. The Node server uses the **service role** key, which **bypasses RLS** (required for `/api/player-stats`).

1. In Supabase: **SQL Editor** → run once [`sql/supabase_player_stats_seed.sql`](sql/supabase_player_stats_seed.sql) (creates table + seeds rows; safe to re-run). Or only schema: [`sql/supabase_player_stats.sql`](sql/supabase_player_stats.sql).
2. In Railway (or local): set **`SUPABASE_URL`** and **`SUPABASE_SERVICE_ROLE_KEY`** (Settings → API → *service role* — server only, never ship to clients).
3. Optional: copy [`.env.example`](.env.example) to `.env` for local `npm start`.

On first deploy, if the table is empty and `player_stats.json` is present in the repo, rows are **upserted once** as a seed.

### Railway

- **`SUPABASE_URL`**, **`SUPABASE_SERVICE_ROLE_KEY`** (required for player stats).
- **`PLAYER_STATS_SECRET`** for production (same value as game `PlayerStatsCloudSync.SharedSecret`).
- **`DATABASE_PATH`** is no longer used (was SQLite file).

## Git

See [docs/GITHUB_AUTH.md](docs/GITHUB_AUTH.md).

Minor maintenance updates are committed directly in this repository.

