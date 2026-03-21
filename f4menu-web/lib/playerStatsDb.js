import initSqlJs from 'sql.js';
import fs from 'fs';
import path from 'path';
import { fileURLToPath } from 'url';

const __dirname = path.dirname(fileURLToPath(import.meta.url));

const SCHEMA = `
CREATE TABLE IF NOT EXISTS player_stats (
  steam_id TEXT PRIMARY KEY NOT NULL,
  total_time REAL NOT NULL DEFAULT 0,
  max_speed_kmh REAL NOT NULL DEFAULT 0,
  updated_at INTEGER NOT NULL DEFAULT (strftime('%s','now'))
);
`;

function countRows(db) {
  const stmt = db.prepare('SELECT COUNT(*) AS c FROM player_stats');
  stmt.step();
  const row = stmt.getAsObject();
  stmt.free();
  return Number(row.c) || 0;
}

/**
 * @param {object} [options]
 * @param {string} [options.dbPath]
 * @param {string} [options.legacyJsonPath]
 */
export async function createPlayerStatsStore(options = {}) {
  const root = path.join(__dirname, '..');
  const dbPath = options.dbPath || path.join(root, 'data', 'leaderboard.db');
  const legacyJsonPath =
    options.legacyJsonPath || path.join(root, 'player_stats.json');

  fs.mkdirSync(path.dirname(dbPath), { recursive: true });

  const SQL = await initSqlJs();
  let db;
  if (fs.existsSync(dbPath)) {
    const buf = fs.readFileSync(dbPath);
    db = new SQL.Database(buf);
  } else {
    db = new SQL.Database();
  }

  db.run(SCHEMA);

  function persist() {
    const data = db.export();
    fs.writeFileSync(dbPath, Buffer.from(data));
  }

  function migrateFromJsonIfNeeded() {
    if (countRows(db) > 0) return;
    if (!fs.existsSync(legacyJsonPath)) return;
    try {
      const raw = fs.readFileSync(legacyJsonPath, 'utf-8');
      const parsed = JSON.parse(raw);
      const ins = db.prepare(`
        INSERT INTO player_stats (steam_id, total_time, max_speed_kmh, updated_at)
        VALUES (?, ?, ?, ?)
      `);
      const now = Math.floor(Date.now() / 1000);
      for (const [key, row] of Object.entries(parsed.Players || {})) {
        // JSON keys are the only safe SteamId strings in JS (Number loses >53 bits).
        const sid = String(key);
        ins.run([
          sid,
          Number(row.TotalTime) || 0,
          Number(row.MaxSpeedKmh) || 0,
          now,
        ]);
      }
      ins.free();
      persist();
      console.log('[player_stats] migrated from', path.basename(legacyJsonPath));
    } catch (e) {
      console.error('[player_stats] migration failed:', e);
    }
  }

  migrateFromJsonIfNeeded();

  function loadPlayerStats() {
    const stmt = db.prepare(
      'SELECT steam_id, total_time, max_speed_kmh FROM player_stats ORDER BY steam_id'
    );
    const Players = {};
    while (stmt.step()) {
      const r = stmt.getAsObject();
      // Keys are authoritative; C# PlayerStatsHttp overwrites SteamId from dictionary key.
      Players[r.steam_id] = {
        SteamId: 0,
        TotalTime: r.total_time,
        MaxSpeedKmh: r.max_speed_kmh,
      };
    }
    stmt.free();
    return { Players };
  }

  /** @param {number} maxSpeedKmhCap */
  function mergePlayerStats(incoming, maxSpeedKmhCap = 1000) {
    const now = Math.floor(Date.now() / 1000);
    const upsert = db.prepare(`
      INSERT INTO player_stats (steam_id, total_time, max_speed_kmh, updated_at)
      VALUES (?, ?, ?, ?)
      ON CONFLICT(steam_id) DO UPDATE SET
        total_time = excluded.total_time,
        max_speed_kmh = excluded.max_speed_kmh,
        updated_at = excluded.updated_at
    `);

    db.run('BEGIN');
    try {
      for (const [key, row] of Object.entries(incoming.Players || {})) {
        const sidStr = String(key);
        const sel = db.prepare(
          'SELECT total_time, max_speed_kmh FROM player_stats WHERE steam_id = ?'
        );
        sel.bind([sidStr]);
        let prev = { total_time: 0, max_speed_kmh: 0 };
        if (sel.step()) {
          const o = sel.getAsObject();
          prev = {
            total_time: o.total_time,
            max_speed_kmh: o.max_speed_kmh,
          };
        }
        sel.free();

        let spd = Math.max(
          Number(prev.max_speed_kmh) || 0,
          Number(row.MaxSpeedKmh) || 0
        );
        if (spd > maxSpeedKmhCap) spd = 0;
        const t = Math.max(
          Number(prev.total_time) || 0,
          Number(row.TotalTime) || 0
        );
        upsert.run([sidStr, t, spd, now]);
      }
      db.run('COMMIT');
      persist();
    } catch (e) {
      db.run('ROLLBACK');
      throw e;
    } finally {
      upsert.free();
    }
  }

  return { db, loadPlayerStats, mergePlayerStats };
}
