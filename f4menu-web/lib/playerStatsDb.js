import fs from 'fs';
import path from 'path';
import { createClient } from '@supabase/supabase-js';
import { fileURLToPath } from 'url';

const __dirname = path.dirname(fileURLToPath(import.meta.url));

const DEFAULT_MONEY = 5000;
const SUPERADMIN_STEAM_ID = '76561198089429852';
const SUPERADMIN_MONEY = 5001;
/** s&box bot placeholder (STEAM_0:0:0) — not a real Steam64 id; never persist. */
const BOT_STEAM_ID_SENTINEL = '90071996842377216';
/** Default playlist shipped with the game; never overwrite a custom saved URL with this. */
const DEFAULT_PLAYLIST_URL = 'https://soundcloud.com/slicemane/sets/night-drive-phonk-2';

/**
 * Player stats backed by Supabase Postgres. The game only talks to this repo's HTTP API.
 * @param {object} [options]
 * @param {string} [options.legacyJsonPath] — one-time seed when table is empty
 */
export async function createPlayerStatsStore(options = {}) {
  const url = process.env.SUPABASE_URL?.trim();
  const serviceKey = process.env.SUPABASE_SERVICE_ROLE_KEY?.trim();
  if (!url || !serviceKey) {
    throw new Error(
      '[player_stats] Set SUPABASE_URL and SUPABASE_SERVICE_ROLE_KEY (service role; server only).'
    );
  }

  const supabase = createClient(url, serviceKey, {
    auth: { persistSession: false, autoRefreshToken: false },
  });

  const legacyJsonPath =
    options.legacyJsonPath || path.join(__dirname, '..', 'player_stats.json');

  async function seedFromJsonIfEmpty() {
    const { count, error: cErr } = await supabase
      .from('player_stats')
      .select('*', { count: 'exact', head: true });
    if (cErr) throw cErr;
    if ((count ?? 0) > 0) return;
    if (!fs.existsSync(legacyJsonPath)) return;

    const raw = fs.readFileSync(legacyJsonPath, 'utf-8');
    const parsed = JSON.parse(raw);
    const now = Math.floor(Date.now() / 1000);
    const rows = [];
    for (const [key, row] of Object.entries(parsed.Players || {})) {
      const sid = String(key);
      if (sid === BOT_STEAM_ID_SENTINEL) continue;
      const money =
        sid === SUPERADMIN_STEAM_ID
          ? SUPERADMIN_MONEY
          : Number(row.Money) >= 0 && Number.isFinite(Number(row.Money))
            ? Math.floor(Number(row.Money))
            : DEFAULT_MONEY;
      rows.push({
        steam_id: sid,
        total_time: Number(row.TotalTime) || 0,
        max_speed_kmh: Number(row.MaxSpeedKmh) || 0,
        money,
        soundcloud_playlist_url: row.SoundCloudPlaylistUrl
          ? String(row.SoundCloudPlaylistUrl)
          : null,
        updated_at: now,
      });
    }
    if (!rows.length) return;
    const { error } = await supabase.from('player_stats').upsert(rows, {
      onConflict: 'steam_id',
    });
    if (error) throw error;
    console.log('[player_stats] seeded from', path.basename(legacyJsonPath));
  }

  await seedFromJsonIfEmpty();

  async function loadPlayerStats() {
    const { data, error } = await supabase
      .from('player_stats')
      .select('steam_id, total_time, max_speed_kmh, money, soundcloud_playlist_url')
      .order('steam_id', { ascending: true });
    if (error) throw error;
    const Players = {};
    for (const r of data || []) {
      if (r.steam_id === BOT_STEAM_ID_SENTINEL) continue;
      Players[r.steam_id] = {
        SteamId: 0,
        TotalTime: Number(r.total_time) || 0,
        MaxSpeedKmh: Number(r.max_speed_kmh) || 0,
        Money: Number(r.money) || DEFAULT_MONEY,
        SoundCloudPlaylistUrl: r.soundcloud_playlist_url
          ? String(r.soundcloud_playlist_url)
          : '',
      };
    }
    return { Players };
  }

  /** @param {number} maxSpeedKmhCap */
  async function mergePlayerStats(incoming, maxSpeedKmhCap = 1000) {
    const incomingMap = incoming.Players || {};
    const keys = Object.keys(incomingMap);
    if (keys.length === 0) return;

    const { data: existingRows, error: selErr } = await supabase
      .from('player_stats')
      .select('steam_id, total_time, max_speed_kmh, money, soundcloud_playlist_url')
      .in('steam_id', keys);
    if (selErr) throw selErr;

    const prevMap = new Map();
    for (const r of existingRows || []) {
      prevMap.set(r.steam_id, r);
    }

    const now = Math.floor(Date.now() / 1000);
    const rows = [];

    for (const key of keys) {
      const sidStr = String(key);
      if (sidStr === BOT_STEAM_ID_SENTINEL) continue;
      const row = incomingMap[key];
      const prev = prevMap.get(sidStr) || {
        total_time: 0,
        max_speed_kmh: 0,
        money: DEFAULT_MONEY,
        soundcloud_playlist_url: null,
      };

      let spd = Math.max(
        Number(prev.max_speed_kmh) || 0,
        Number(row.MaxSpeedKmh) || 0
      );
      if (spd > maxSpeedKmhCap) spd = 0;
      const t = Math.max(
        Number(prev.total_time) || 0,
        Number(row.TotalTime) || 0
      );
      let incM = Number(row.Money);
      if (!Number.isFinite(incM)) incM = DEFAULT_MONEY;
      incM = Math.floor(incM);
      let mergedM = Math.max(
        prev.money != null && Number.isFinite(Number(prev.money))
          ? Math.floor(Number(prev.money))
          : DEFAULT_MONEY,
        incM
      );
      if (sidStr === SUPERADMIN_STEAM_ID) mergedM = SUPERADMIN_MONEY;

      const incUrl =
        row.SoundCloudPlaylistUrl != null && row.SoundCloudPlaylistUrl !== undefined
          ? String(row.SoundCloudPlaylistUrl).trim()
          : '';
      const prevUrl =
        prev.soundcloud_playlist_url != null
          ? String(prev.soundcloud_playlist_url).trim()
          : '';
      // Prefer incoming if it's a custom (non-default) URL.
      // If incoming is the default or empty, keep the existing custom URL from DB.
      // This protects against a race condition on join where the game sends the default
      // before the player's saved URL has been loaded from the cloud.
      const incIsCustom = incUrl.length > 0 && incUrl !== DEFAULT_PLAYLIST_URL;
      const mergedUrl = incIsCustom ? incUrl : (prevUrl.length > 0 ? prevUrl : incUrl);

      rows.push({
        steam_id: sidStr,
        total_time: t,
        max_speed_kmh: spd,
        money: mergedM,
        soundcloud_playlist_url: mergedUrl.length > 0 ? mergedUrl : null,
        updated_at: now,
      });
    }

    const { error: upErr } = await supabase.from('player_stats').upsert(rows, {
      onConflict: 'steam_id',
    });
    if (upErr) throw upErr;
  }

  return { loadPlayerStats, mergePlayerStats };
}
