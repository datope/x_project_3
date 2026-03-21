# f4menu-web

Express + Vite UI for F4 / scoreboard. Deployed on [Railway](https://railway.app).

## Player stats API (s&box leaderboard)

- **GET** `/api/player-stats` — JSON `{ "Players": { "<steamId>": { "SteamId", "TotalTime", "MaxSpeedKmh" } } }`
- **POST** `/api/player-stats` — merge into SQLite (max time / max speed per SteamId).  
  If env **`PLAYER_STATS_SECRET`** is set, send header **`X-Player-Stats-Secret`**.  
  If unset, POST is open (dev only).

**Storage:** SQLite file via [`sql.js`](https://github.com/sql-js/sql.js) (no native addons — works on Windows/Linux/Node 20+).  
Table `player_stats` (`steam_id`, `total_time`, `max_speed_kmh`, `updated_at`).  
Schema in repo: [`sql/player_stats_schema.sql`](sql/player_stats_schema.sql).  
Runtime DB: `data/leaderboard.db` (gitignored). Optional env **`DATABASE_PATH`** for a mounted volume on Railway.

JSON `Players` keys are the canonical SteamId strings; each value may use `SteamId: 0` (the s&box client overwrites from the key).

On first start, if the DB is empty and `player_stats.json` exists, rows are imported once (legacy seed).

### Railway

- Set **`PLAYER_STATS_SECRET`** for production (and the same value in the game `PlayerStatsCloudSync.SharedSecret`).
- For persistent stats across deploys, attach a volume and set **`DATABASE_PATH`** to a file on that volume.
- Redeploy after updating `server.js` / dependencies.

## Git

See [docs/GITHUB_AUTH.md](docs/GITHUB_AUTH.md).
