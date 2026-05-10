import fs from 'fs';
import path from 'path';
import { createClient } from '@supabase/supabase-js';
import { fileURLToPath } from 'url';

const __dirname = path.dirname(fileURLToPath(import.meta.url));

const DEFAULT_MONEY = 0;
/** s&box bot placeholder (STEAM_0:0:0) — not a real Steam64 id; never persist. */
const BOT_STEAM_ID_SENTINEL = '90071996842377216';
/** Default playlist shipped with the game; never overwrite a custom saved URL with this. */
const DEFAULT_PLAYLIST_URL = 'https://soundcloud.com/slicemane/sets/night-drive-phonk-2';
const ONBOARDING_COMPLETED = 5;
const DEFAULT_MAX_SPEED_VEHICLE_ID = 'lada2107';
const MAX_TUNE_STAGE = 5;
const TUNE_STAGE_PRICES = [0, 2000, 5000, 10000, 25000, 50000];

const DRAGY_KEYS = ['0_60', '0_100', '0_200', '0_300', '0_400', '0_500'];

/**
 * Shallow-merge per vehicle id: incoming tune replaces keys for that car.
 */
function mergeVehicleTunes(prevJ, incomingJ) {
  const a = prevJ && typeof prevJ === 'object' ? { ...prevJ } : {};
  if (!incomingJ || typeof incomingJ !== 'object') return a;
  for (const [vid, tune] of Object.entries(incomingJ)) {
    if (tune && typeof tune === 'object') {
      const merged = { ...(a[vid] || {}), ...tune };
      const stageRaw = tune.tuneStage ?? tune.TuneStage;
      delete merged.TuneStage;
      if (stageRaw == null || stageRaw === '') {
        delete merged.tuneStage;
      } else {
        const stage = Math.max(0, Math.min(MAX_TUNE_STAGE, Math.floor(Number(stageRaw))));
        if (Number.isFinite(stage)) merged.tuneStage = stage;
      }
      a[vid] = merged;
    }
  }
  return a;
}

function mergeVehicleTuneStages(prevJ, incomingJ) {
  const out = prevJ && typeof prevJ === 'object' && !Array.isArray(prevJ) ? { ...prevJ } : {};
  if (!incomingJ || typeof incomingJ !== 'object' || Array.isArray(incomingJ)) return out;

  for (const [vehicleIdRaw, stageRaw] of Object.entries(incomingJ)) {
    const vehicleId = String(vehicleIdRaw || '').trim();
    const stageNum = Number(stageRaw);
    if (!vehicleId || !Number.isFinite(stageNum)) continue;
    const stage = Math.max(0, Math.min(MAX_TUNE_STAGE, Math.floor(stageNum)));
    const prevStage = Number(out[vehicleId]);
    out[vehicleId] = Math.max(Number.isFinite(prevStage) ? prevStage : 0, stage);
  }

  return out;
}

function normalizeOnboardingStep(value) {
  const n = Number(value);
  if (!Number.isFinite(n)) return 0;
  return Math.max(0, Math.min(ONBOARDING_COMPLETED, Math.floor(n)));
}

/** Accept legacy total_time number or { TotalTime, FirstJoin }. */
function normalizeTotalTimeValue(raw, defaultFirstJoin) {
  if (typeof raw === 'number' && Number.isFinite(raw)) {
    return { TotalTime: raw, FirstJoin: defaultFirstJoin };
  }

  if (raw && typeof raw === 'object' && !Array.isArray(raw)) {
    const total = Number(raw.TotalTime ?? raw.totalTime ?? raw.Time ?? raw.time);
    const firstJoin = Number(raw.FirstJoin ?? raw.firstJoin);
    return {
      TotalTime: Number.isFinite(total) ? total : 0,
      FirstJoin: Number.isFinite(firstJoin) && firstJoin > 0 ? Math.floor(firstJoin) : defaultFirstJoin,
    };
  }

  return { TotalTime: 0, FirstJoin: defaultFirstJoin };
}

/** Accept legacy max_speed_kmh number or { SpeedKmh, VehicleId }. */
function normalizeMaxSpeedValue(raw) {
  if (typeof raw === 'number' && Number.isFinite(raw)) {
    return { SpeedKmh: raw, VehicleId: DEFAULT_MAX_SPEED_VEHICLE_ID };
  }

  if (raw && typeof raw === 'object' && !Array.isArray(raw)) {
    const speed = Number(raw.SpeedKmh ?? raw.speedKmh ?? raw.MaxSpeedKmh ?? raw.maxSpeedKmh);
    const vehicleId = String(raw.VehicleId ?? raw.vehicleId ?? '').trim();
    return {
      SpeedKmh: Number.isFinite(speed) ? speed : 0,
      VehicleId: vehicleId || DEFAULT_MAX_SPEED_VEHICLE_ID,
    };
  }

  return { SpeedKmh: 0, VehicleId: DEFAULT_MAX_SPEED_VEHICLE_ID };
}

/** Taxi aggregate: trips, sum of payouts, weighted average rating (1–5). */
function normalizeTaxiStats(raw) {
  if (!raw || typeof raw !== 'object' || Array.isArray(raw)) {
    return { Trips: 0, TotalEarned: 0, AverageRating: 0 };
  }
  const trips = Number(raw.Trips ?? raw.trips ?? 0);
  const totalEarned = Number(raw.TotalEarned ?? raw.totalEarned ?? 0);
  const avg = Number(raw.AverageRating ?? raw.averageRating ?? 0);
  const av = Number.isFinite(avg) && avg >= 0 ? avg : 0;
  return {
    Trips: Number.isFinite(trips) && trips >= 0 ? Math.floor(trips) : 0,
    TotalEarned: Number.isFinite(totalEarned) && totalEarned >= 0 ? Math.floor(totalEarned) : 0,
    AverageRating: Math.round(av * 100) / 100,
  };
}

/**
 * Incoming = one ride: Trips (usually 1), TotalEarned = this payout, AverageRating = this ride average.
 */
function mergeTaxiStats(prevJ, incomingJ) {
  const prev = normalizeTaxiStats(prevJ);
  if (!incomingJ || typeof incomingJ !== 'object' || Array.isArray(incomingJ)) {
    return prev;
  }
  const inc = normalizeTaxiStats(incomingJ);
  const newTrips = prev.Trips + inc.Trips;
  const newTotalEarned = prev.TotalEarned + inc.TotalEarned;
  let newAvg = prev.AverageRating;
  if (inc.Trips > 0 && newTrips > 0) {
    newAvg = (prev.AverageRating * prev.Trips + inc.AverageRating * inc.Trips) / newTrips;
  }
  return {
    Trips: newTrips,
    TotalEarned: newTotalEarned,
    AverageRating: Math.round(newAvg * 100) / 100,
  };
}

/** Trucker aggregate: delivered cargo props, job success/fail counts, sum of payouts. */
function normalizeTruckerStats(raw) {
  if (!raw || typeof raw !== 'object' || Array.isArray(raw)) {
    return { DeliveredCargo: 0, SuccessfulJobs: 0, FailedJobs: 0, TotalEarned: 0 };
  }
  const deliveredCargo = Number(raw.DeliveredCargo ?? raw.deliveredCargo ?? 0);
  const successfulJobs = Number(raw.SuccessfulJobs ?? raw.successfulJobs ?? 0);
  const failedJobs = Number(raw.FailedJobs ?? raw.failedJobs ?? 0);
  const totalEarned = Number(raw.TotalEarned ?? raw.totalEarned ?? 0);
  return {
    DeliveredCargo: Number.isFinite(deliveredCargo) && deliveredCargo >= 0 ? Math.floor(deliveredCargo) : 0,
    SuccessfulJobs: Number.isFinite(successfulJobs) && successfulJobs >= 0 ? Math.floor(successfulJobs) : 0,
    FailedJobs: Number.isFinite(failedJobs) && failedJobs >= 0 ? Math.floor(failedJobs) : 0,
    TotalEarned: Number.isFinite(totalEarned) && totalEarned >= 0 ? Math.floor(totalEarned) : 0,
  };
}

/**
 * Incoming = one job delta: delivered props, successful jobs, failed jobs, payout.
 */
function mergeTruckerStats(prevJ, incomingJ) {
  const prev = normalizeTruckerStats(prevJ);
  if (!incomingJ || typeof incomingJ !== 'object' || Array.isArray(incomingJ)) {
    return prev;
  }
  const inc = normalizeTruckerStats(incomingJ);
  return {
    DeliveredCargo: prev.DeliveredCargo + inc.DeliveredCargo,
    SuccessfulJobs: prev.SuccessfulJobs + inc.SuccessfulJobs,
    FailedJobs: prev.FailedJobs + inc.FailedJobs,
    TotalEarned: prev.TotalEarned + inc.TotalEarned,
  };
}

/**
 * Per-player preset slots, merged by vehicle id + slot.
 */
function mergeVehicleTunePresets(prevJ, incomingJ) {
  // Client always sends the full authoritative preset list, so incoming replaces prev entirely.
  // Merging with prev would resurrect deleted slots.
  if (!Array.isArray(incomingJ)) return Array.isArray(prevJ) ? prevJ : [];

  const byKey = new Map();
  for (const preset of incomingJ) {
    if (!preset || typeof preset !== 'object') continue;
    const vehicleId = String(preset.vehicleId || preset.VehicleId || '').trim();
    const slot = Number(preset.slot ?? preset.Slot);
    const name = String(preset.name || preset.Name || '').trim();
    const tune = preset.tune || preset.Tune;
    const stageRaw = preset.tuneStage ?? preset.TuneStage;
    const tuneStage = stageRaw == null || stageRaw === ''
      ? null
      : Math.max(0, Math.min(MAX_TUNE_STAGE, Math.floor(Number(stageRaw))));
    if (!vehicleId || !Number.isInteger(slot) || slot < 1 || slot > 10) continue;
    if (!name || !tune || typeof tune !== 'object') continue;
    byKey.set(`${vehicleId}:${slot}`, {
      vehicleId,
      slot,
      name,
      tuneStage: Number.isFinite(tuneStage) ? tuneStage : null,
      tune: { ...tune },
    });
  }

  return Array.from(byKey.values()).sort((a, b) => {
    const vidCmp = a.vehicleId.localeCompare(b.vehicleId);
    if (vidCmp !== 0) return vidCmp;
    return a.slot - b.slot;
  });
}

/**
 * Per-vehicle, per-metric: keep fastest time (minimum seconds).
 */
function mergeVehicleDragy(prevJ, incomingJ) {
  const a =
    prevJ && typeof prevJ === 'object'
      ? JSON.parse(JSON.stringify(prevJ))
      : {};
  if (!incomingJ || typeof incomingJ !== 'object') return a;
  for (const [vid, inc] of Object.entries(incomingJ)) {
    if (!inc || typeof inc !== 'object') continue;
    const prevV = a[vid] && typeof a[vid] === 'object' ? { ...a[vid] } : {};
    for (const m of DRAGY_KEYS) {
      const pn = Number(prevV[m]);
      const nn = Number(inc[m]);
      if (Number.isFinite(nn)) {
        if (!Number.isFinite(pn) || nn < pn) prevV[m] = nn;
      }
    }
    a[vid] = prevV;
  }
  return a;
}

/** Accept legacy value: plain number or { SpeedKmh, VehicleId }. */
function normalizeSpeedtrapEntry(e) {
  if (e == null) return null;
  if (typeof e === 'number' && Number.isFinite(e)) {
    return { SpeedKmh: e, VehicleId: '' };
  }
  if (typeof e === 'object' && !Array.isArray(e)) {
    const sp = Number(e.SpeedKmh ?? e.speedKmh);
    const vid = String(e.VehicleId ?? e.vehicleId ?? '').trim();
    if (Number.isFinite(sp)) {
      return { SpeedKmh: sp, VehicleId: vid };
    }
  }
  return null;
}

function normalizeSpeedtrapMap(raw) {
  if (!raw || typeof raw !== 'object') return {};
  const out = {};
  for (const [k, v] of Object.entries(raw)) {
    const n = normalizeSpeedtrapEntry(v);
    if (n) out[k] = n;
  }
  return out;
}

/**
 * Per-speedtrap, keep best run (maximum speed km/h); store VehicleId from the improving client.
 */
function mergeSpeedtrapRecords(prevJ, incomingJ) {
  const a = {};
  for (const [k, v] of Object.entries(
    prevJ && typeof prevJ === 'object' ? prevJ : {}
  )) {
    const n = normalizeSpeedtrapEntry(v);
    if (n) a[k] = n;
  }
  if (!incomingJ || typeof incomingJ !== 'object') return a;
  for (const [trapId, incVal] of Object.entries(incomingJ)) {
    const inc = normalizeSpeedtrapEntry(incVal);
    if (!inc) continue;
    const prevE = a[trapId];
    const pn = prevE ? Number(prevE.SpeedKmh) : NaN;
    const nn = inc.SpeedKmh;
    if (Number.isFinite(nn)) {
      if (!Number.isFinite(pn) || nn > pn) {
        a[trapId] = {
          SpeedKmh: nn,
          VehicleId: inc.VehicleId || '',
        };
      }
    }
  }
  return a;
}

/**
 * Per time-trial id: keep best (minimum) TotalSeconds; replace Splits when improved.
 */
function mergeTimeTrialRecords(prevJ, incomingJ) {
  const a =
    prevJ && typeof prevJ === 'object'
      ? JSON.parse(JSON.stringify(prevJ))
      : {};
  if (!incomingJ || typeof incomingJ !== 'object') return a;
  for (const [trialId, inc] of Object.entries(incomingJ)) {
    if (!inc || typeof inc !== 'object') continue;
    const incTotal = Number(inc.TotalSeconds ?? inc.totalSeconds);
    if (!Number.isFinite(incTotal)) continue;
    const prevE = a[trialId] && typeof a[trialId] === 'object' ? a[trialId] : {};
    const prevTotal = Number(prevE.TotalSeconds ?? prevE.totalSeconds);
    const incSplits = Array.isArray(inc.Splits)
      ? inc.Splits.map((x) => Number(x))
      : Array.isArray(inc.splits)
        ? inc.splits.map((x) => Number(x))
        : [];
    const incVid = String(inc.VehicleId ?? inc.vehicleId ?? '').trim();
    if (!Number.isFinite(prevTotal) || incTotal < prevTotal) {
      a[trialId] = {
        TotalSeconds: incTotal,
        Splits: incSplits.filter((x) => Number.isFinite(x)),
        VehicleId: incVid,
      };
    }
  }
  return a;
}

function normalizeDragEntry(e) {
  if (!e || typeof e !== 'object' || Array.isArray(e)) return null;
  const total = Number(e.TotalSeconds ?? e.totalSeconds);
  if (!Number.isFinite(total)) return null;
  const splits = Array.isArray(e.Splits)
    ? e.Splits.map((x) => Number(x)).filter((x) => Number.isFinite(x))
    : Array.isArray(e.splits)
      ? e.splits.map((x) => Number(x)).filter((x) => Number.isFinite(x))
      : [];
  const vid = String(e.VehicleId ?? e.vehicleId ?? '').trim();
  const distanceKey = String(e.DistanceKey ?? e.distanceKey ?? '').trim();
  return { TotalSeconds: total, Splits: splits, DistanceKey: distanceKey, VehicleId: vid };
}

function normalizeDragMap(raw) {
  if (!raw || typeof raw !== 'object') return {};
  const out = {};
  for (const [k, v] of Object.entries(raw)) {
    const n = normalizeDragEntry(v);
    if (n) out[k] = n;
  }
  return out;
}

/**
 * Collected cake IDs: union (never remove once collected).
 */
function mergeCollectedCakes(prevJ, incomingJ) {
  const set = new Set();
  if (Array.isArray(prevJ)) prevJ.forEach((id) => { if (Number.isInteger(id)) set.add(id); });
  if (Array.isArray(incomingJ)) incomingJ.forEach((id) => { if (Number.isInteger(id)) set.add(id); });
  return Array.from(set).sort((a, b) => a - b);
}

/**
 * Per drag record id: keep best (minimum) TotalSeconds; replace distance splits when improved.
 */
function mergeDragRecords(prevJ, incomingJ) {
  const a = normalizeDragMap(prevJ);
  if (!incomingJ || typeof incomingJ !== 'object') return a;
  for (const [recordId, incVal] of Object.entries(incomingJ)) {
    const inc = normalizeDragEntry(incVal);
    if (!inc) continue;
    const prevE = a[recordId] && typeof a[recordId] === 'object' ? a[recordId] : {};
    const prevTotal = Number(prevE.TotalSeconds ?? prevE.totalSeconds);
    if (!Number.isFinite(prevTotal) || inc.TotalSeconds < prevTotal) {
      a[recordId] = inc;
    }
  }
  return a;
}

function normalizeSkillChainRecord(raw) {
  if (!raw || typeof raw !== 'object' || Array.isArray(raw)) return null;
  const score = Number(raw.Score ?? raw.score);
  if (!Number.isFinite(score) || score <= 0) return null;

  const multiplier = Number(raw.Multiplier ?? raw.multiplier);
  const eventsCount = Number(raw.EventsCount ?? raw.eventsCount);
  const money = Number(raw.Money ?? raw.money);
  const vehicleId = String(raw.VehicleId ?? raw.vehicleId ?? '').trim();
  return {
    Score: Math.floor(score),
    Multiplier: Number.isFinite(multiplier) && multiplier > 0 ? Math.round(multiplier * 100) / 100 : 1,
    EventsCount: Number.isFinite(eventsCount) && eventsCount > 0 ? Math.floor(eventsCount) : 0,
    Money: Number.isFinite(money) && money > 0 ? Math.floor(money) : 0,
    VehicleId: vehicleId,
  };
}

function mergeSkillChainRecord(prevJ, incomingJ) {
  const prev = normalizeSkillChainRecord(prevJ);
  const inc = normalizeSkillChainRecord(incomingJ);
  if (!inc) return prev || {};
  if (!prev || inc.Score > prev.Score) return inc;
  return prev;
}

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
      rows.push({
        steam_id: sid,
        total_time: {
          TotalTime: Number(row.TotalTime) || 0,
          FirstJoin: now,
        },
        max_speed_kmh: {
          SpeedKmh: Number(row.MaxSpeedKmh) || 0,
          VehicleId: DEFAULT_MAX_SPEED_VEHICLE_ID,
        },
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

  function normalizeTimeTrialEntry(e) {
    if (!e || typeof e !== 'object' || Array.isArray(e)) return null;
    const total = Number(e.TotalSeconds ?? e.totalSeconds);
    if (!Number.isFinite(total)) return null;
    const splits = Array.isArray(e.Splits)
      ? e.Splits.map((x) => Number(x)).filter((x) => Number.isFinite(x))
      : Array.isArray(e.splits)
        ? e.splits.map((x) => Number(x)).filter((x) => Number.isFinite(x))
        : [];
    const vid = String(e.VehicleId ?? e.vehicleId ?? '').trim();
    return { TotalSeconds: total, Splits: splits, VehicleId: vid };
  }

  function normalizeTimeTrialMap(raw) {
    if (!raw || typeof raw !== 'object') return {};
    const out = {};
    for (const [k, v] of Object.entries(raw)) {
      const n = normalizeTimeTrialEntry(v);
      if (n) out[k] = n;
    }
    return out;
  }

  const FULL_SELECT =
    'steam_id, total_time, max_speed_kmh, onb, soundcloud_playlist_url, vehicle_tunes, vehicle_tune_presets, vehicle_tune_stages, vehicle_dragy, speedtrap_records, time_trial_records, drag_records, skill_chain_record, collected_cakes, taxi_stats, trucker_stats';

  function createEmptyStatsRow(steamId) {
    return {
      steam_id: String(steamId || '').trim(),
      total_time: 0,
      max_speed_kmh: 0,
      onb: 0,
      soundcloud_playlist_url: null,
      vehicle_tunes: {},
      vehicle_tune_presets: [],
      vehicle_tune_stages: {},
      vehicle_dragy: {},
      speedtrap_records: {},
      time_trial_records: {},
      drag_records: {},
      skill_chain_record: {},
      collected_cakes: [],
      taxi_stats: {},
      trucker_stats: {},
    };
  }

  function rowToPlayer(r, money = DEFAULT_MONEY) {
    const now = Math.floor(Date.now() / 1000);
    const totalTime = normalizeTotalTimeValue(r.total_time, now);
    const maxSpeed = normalizeMaxSpeedValue(r.max_speed_kmh);
    return {
      SteamId: 0,
      TotalTime: totalTime.TotalTime,
      FirstJoin: totalTime.FirstJoin,
      MaxSpeedKmh: maxSpeed.SpeedKmh,
      MaxSpeedVehicleId: maxSpeed.VehicleId,
      Money: Number.isFinite(Number(money)) ? Math.floor(Number(money)) : DEFAULT_MONEY,
      OnboardingStep: normalizeOnboardingStep(r.onb),
      SoundCloudPlaylistUrl: r.soundcloud_playlist_url
        ? String(r.soundcloud_playlist_url)
        : '',
      VehicleTunes: r.vehicle_tunes && typeof r.vehicle_tunes === 'object' ? r.vehicle_tunes : {},
      VehicleTunePresets: Array.isArray(r.vehicle_tune_presets) ? r.vehicle_tune_presets : [],
      VehicleTuneStages: r.vehicle_tune_stages && typeof r.vehicle_tune_stages === 'object' ? r.vehicle_tune_stages : {},
      VehicleDragy: r.vehicle_dragy && typeof r.vehicle_dragy === 'object' ? r.vehicle_dragy : {},
      SpeedtrapRecords: normalizeSpeedtrapMap(r.speedtrap_records),
      TimeTrialRecords: normalizeTimeTrialMap(r.time_trial_records),
      DragRecords: normalizeDragMap(r.drag_records),
      SkillChainRecord: normalizeSkillChainRecord(r.skill_chain_record) || null,
      CollectedCakes: Array.isArray(r.collected_cakes) ? r.collected_cakes.filter(Number.isInteger) : [],
      TaxiStats: normalizeTaxiStats(r.taxi_stats),
      TruckerStats: normalizeTruckerStats(r.trucker_stats),
    };
  }

  async function loadWalletBalances(steamIds = null) {
    let q = supabase.from('player_wallets').select('steam_id, balance');
    const ids = steamIds
      ? [...new Set(steamIds.map((x) => String(x).trim()).filter(Boolean))]
          .filter((x) => x !== BOT_STEAM_ID_SENTINEL)
      : null;
    if (ids) {
      if (ids.length === 0) return new Map();
      q = q.in('steam_id', ids);
    }

    const { data, error } = await q;
    if (error) throw error;

    const balances = new Map();
    for (const r of data || []) {
      balances.set(String(r.steam_id), Number.isFinite(Number(r.balance)) ? Math.floor(Number(r.balance)) : DEFAULT_MONEY);
    }
    return balances;
  }

  async function loadPlayerStats() {
    const { data, error } = await supabase
      .from('player_stats')
      .select(FULL_SELECT)
      .order('steam_id', { ascending: true });
    if (error) throw error;
    const balances = await loadWalletBalances();
    const Players = {};
    for (const r of data || []) {
      if (r.steam_id === BOT_STEAM_ID_SENTINEL) continue;
      Players[r.steam_id] = rowToPlayer(r, balances.get(r.steam_id) ?? DEFAULT_MONEY);
    }
    for (const [steamId, balance] of balances) {
      if (!Players[steamId] && steamId !== BOT_STEAM_ID_SENTINEL) {
        Players[steamId] = rowToPlayer(createEmptyStatsRow(steamId), balance);
      }
    }
    return { Players };
  }

  async function loadPlayerStatsFor(steamIds) {
    const ids = [...new Set((steamIds || []).map((x) => String(x).trim()).filter(Boolean))]
      .filter((x) => x !== BOT_STEAM_ID_SENTINEL);
    if (ids.length === 0) return { Players: {} };

    const { data, error } = await supabase
      .from('player_stats')
      .select(FULL_SELECT)
      .in('steam_id', ids);
    if (error) throw error;

    const balances = await loadWalletBalances(ids);
    const bySteam = new Map();
    for (const r of data || []) {
      if (r.steam_id !== BOT_STEAM_ID_SENTINEL) {
        bySteam.set(r.steam_id, r);
      }
    }

    const Players = {};
    for (const steamId of ids) {
      const row = bySteam.get(steamId) || createEmptyStatsRow(steamId);
      Players[steamId] = rowToPlayer(row, balances.get(steamId) ?? DEFAULT_MONEY);
    }
    return { Players };
  }

  async function loadPlayerStatsBySteamId(steamId) {
    return loadPlayerStatsFor([steamId]);
  }

  function isLeaderboardSteamId(steamId) {
    const sid = String(steamId || '').trim();
    return sid.length > 0 && !sid.startsWith('9');
  }

  function readLeaderboardNumber(value) {
    const n = Number(value);
    return Number.isFinite(n) ? n : 0;
  }

  function readRecordNumber(record, field) {
    if (record == null) return null;
    if (typeof record === 'number') return Number.isFinite(record) ? record : null;
    if (typeof record !== 'object' || Array.isArray(record)) return null;
    const n = Number(record[field] ?? record[field.charAt(0).toLowerCase() + field.slice(1)]);
    return Number.isFinite(n) ? n : null;
  }

  function readRecordVehicleId(record) {
    if (!record || typeof record !== 'object' || Array.isArray(record)) return '';
    return String(record.VehicleId ?? record.vehicleId ?? '').trim();
  }

  function readDragyMetric(record, metric) {
    if (!record || typeof record !== 'object' || Array.isArray(record)) return null;
    const n = Number(record[metric]);
    return Number.isFinite(n) ? n : null;
  }

  function leaderboardSelect(kind) {
    switch (kind) {
      case 'playtime': return 'steam_id, total_time';
      case 'speed': return 'steam_id, max_speed_kmh';
      case 'speedtrap': return 'steam_id, speedtrap_records';
      case 'timetrial': return 'steam_id, time_trial_records';
      case 'drag': return 'steam_id, drag_records';
      case 'skillchain': return 'steam_id, skill_chain_record';
      case 'dragy': return 'steam_id, vehicle_dragy';
      case 'cakes': return 'steam_id, collected_cakes';
      default: return 'steam_id';
    }
  }

  function getLeaderboardEntryFromDbRow(kind, key, r) {
    switch (kind) {
      case 'playtime': {
        const total = normalizeTotalTimeValue(r.total_time, 0);
        return { value: total.TotalTime, detail: String(total.FirstJoin), vehicleId: '', include: true };
      }
      case 'speed': {
        const speed = normalizeMaxSpeedValue(r.max_speed_kmh);
        return { value: speed.SpeedKmh, detail: speed.VehicleId, vehicleId: speed.VehicleId, include: true };
      }
      case 'speedtrap': {
        const record = normalizeSpeedtrapMap(r.speedtrap_records)[key];
        return record?.SpeedKmh > 0
          ? { value: record.SpeedKmh, detail: record.VehicleId || '', vehicleId: record.VehicleId || '', include: true }
          : null;
      }
      case 'timetrial': {
        const record = normalizeTimeTrialMap(r.time_trial_records)[key];
        return record?.TotalSeconds > 0
          ? { value: record.TotalSeconds, detail: record.VehicleId || '', vehicleId: record.VehicleId || '', include: true }
          : null;
      }
      case 'drag': {
        const record = normalizeDragMap(r.drag_records)[key];
        return record?.TotalSeconds > 0
          ? { value: record.TotalSeconds, detail: record.VehicleId || '', vehicleId: record.VehicleId || '', include: true }
          : null;
      }
      case 'skillchain': {
        const record = normalizeSkillChainRecord(r.skill_chain_record);
        return record?.Score > 0
          ? { value: record.Score, detail: record.VehicleId || '', vehicleId: record.VehicleId || '', include: true }
          : null;
      }
      case 'dragy': {
        let bestSeconds = 0;
        let bestVehicleId = '';
        const dragy = r.vehicle_dragy;
        if (!dragy || typeof dragy !== 'object' || Array.isArray(dragy)) return null;
        for (const [vehicleId, record] of Object.entries(dragy)) {
          const seconds = readDragyMetric(record, key);
          if (!(seconds > 0)) continue;
          if (bestSeconds <= 0 || seconds < bestSeconds) {
            bestSeconds = seconds;
            bestVehicleId = String(vehicleId || '').trim();
          }
        }
        return bestSeconds > 0
          ? { value: bestSeconds, detail: bestVehicleId, vehicleId: bestVehicleId, include: true }
          : null;
      }
      case 'cakes': {
        const cakes = Array.isArray(r.collected_cakes) ? r.collected_cakes : [];
        const count = new Set(cakes.filter((id) => Number.isInteger(id) && id >= 1 && id <= 33)).size;
        return count > 0 ? { value: count, detail: '', vehicleId: '', include: true } : null;
      }
      default:
        return null;
    }
  }

  function isAscendingLeaderboard(kind) {
    return kind === 'timetrial' || kind === 'drag' || kind === 'dragy';
  }

  async function loadLeaderboardPage(kind, key, page, pageSize, selfSteamId) {
    const sourceTable = kind === 'money' ? 'player_wallets' : 'player_stats';
    const sourceSelect = kind === 'money' ? 'steam_id, balance' : leaderboardSelect(kind);
    let query = supabase
      .from(sourceTable)
      .select(sourceSelect);

    if (kind === 'money') {
      query = query.gt('balance', 0);
    }

    const { data, error } = await query;
    if (error) throw error;

    const rows = [];
    for (const r of data || []) {
      if (!isLeaderboardSteamId(r.steam_id)) continue;
      const entry = kind === 'money'
        ? { value: readLeaderboardNumber(r.balance), detail: '', vehicleId: '', include: readLeaderboardNumber(r.balance) > 0 }
        : getLeaderboardEntryFromDbRow(kind, key, r);
      if (!entry?.include) continue;
      rows.push({
        steamId: r.steam_id,
        displayName: `#${r.steam_id}`,
        value: entry.value,
        detail: entry.detail || '',
        vehicleId: entry.vehicleId || '',
      });
    }

    const asc = isAscendingLeaderboard(kind);
    rows.sort((a, b) => {
      const byValue = asc ? a.value - b.value : b.value - a.value;
      return byValue !== 0 ? byValue : a.steamId.localeCompare(b.steamId);
    });

    const withPlaces = rows.map((row, index) => ({ place: index + 1, ...row }));
    const totalRows = withPlaces.length;
    const totalPages = totalRows === 0 ? 0 : Math.ceil(totalRows / pageSize);
    const safePage = totalPages === 0 ? 0 : Math.max(0, Math.min(page, totalPages - 1));
    const start = safePage * pageSize;
    const self = selfSteamId && isLeaderboardSteamId(selfSteamId)
      ? withPlaces.find((row) => row.steamId === String(selfSteamId))
      : null;

    return {
      kind,
      key,
      page: safePage,
      pageSize,
      totalRows,
      totalPages,
      rows: withPlaces.slice(start, start + pageSize),
      selfRow: self || null,
    };
  }

  /**
   * One completed ride: read taxi_stats, merge, update (or insert row).
   * Body: { averageRating, payout } or camelCase / TotalEarned aliases.
   */
  async function recordTaxiRideDelta(steamId, delta) {
    const sid = String(steamId || '').trim();
    if (!sid || sid === BOT_STEAM_ID_SENTINEL) {
      throw new Error('Invalid steamId');
    }
    const ar = Number(delta?.averageRating ?? delta?.AverageRating);
    const payoutRaw = Number(delta?.payout ?? delta?.payoutDollars ?? delta?.TotalEarned);
    if (!Number.isFinite(ar) || ar < 1 || ar > 5) {
      throw new Error('Invalid averageRating');
    }
    if (!Number.isFinite(payoutRaw) || payoutRaw < 0) {
      throw new Error('Invalid payout');
    }
    const ratingRounded = Math.round(ar * 100) / 100;
    const earned = Math.min(Number.MAX_SAFE_INTEGER, Math.floor(payoutRaw));

    const { data: existing, error: selErr } = await supabase
      .from('player_stats')
      .select('taxi_stats')
      .eq('steam_id', sid)
      .maybeSingle();
    if (selErr) throw selErr;

    const prevTaxi = existing?.taxi_stats || {};
    const merged = mergeTaxiStats(prevTaxi, {
      Trips: 1,
      TotalEarned: earned,
      AverageRating: ratingRounded,
    });

    const now = Math.floor(Date.now() / 1000);
    const { data: updated, error: upErr } = await supabase
      .from('player_stats')
      .update({ taxi_stats: merged, updated_at: now })
      .eq('steam_id', sid)
      .select('steam_id');
    if (upErr) throw upErr;

    if (!updated || updated.length === 0) {
      const { error: insErr } = await supabase.from('player_stats').insert({
        steam_id: sid,
        taxi_stats: merged,
        updated_at: now,
      });
      if (insErr) throw insErr;
    }
  }

  /**
   * One truck job result: read trucker_stats, merge, update (or insert row).
   * Body: { success, deliveredCargo, payout }.
   */
  async function recordTruckerJobDelta(steamId, delta) {
    const sid = String(steamId || '').trim();
    if (!sid || sid === BOT_STEAM_ID_SENTINEL) {
      throw new Error('Invalid steamId');
    }
    const success = Boolean(delta?.success ?? delta?.Success);
    const deliveredRaw = Number(delta?.deliveredCargo ?? delta?.DeliveredCargo ?? 0);
    const payoutRaw = Number(delta?.payout ?? delta?.TotalEarned ?? 0);
    if (!Number.isFinite(deliveredRaw) || deliveredRaw < 0) {
      throw new Error('Invalid deliveredCargo');
    }
    if (!Number.isFinite(payoutRaw) || payoutRaw < 0) {
      throw new Error('Invalid payout');
    }

    const deliveredCargo = Math.min(Number.MAX_SAFE_INTEGER, Math.floor(deliveredRaw));
    const earned = Math.min(Number.MAX_SAFE_INTEGER, Math.floor(payoutRaw));

    const { data: existing, error: selErr } = await supabase
      .from('player_stats')
      .select('trucker_stats')
      .eq('steam_id', sid)
      .maybeSingle();
    if (selErr) throw selErr;

    const prevTrucker = existing?.trucker_stats || {};
    const merged = mergeTruckerStats(prevTrucker, {
      DeliveredCargo: success ? deliveredCargo : 0,
      SuccessfulJobs: success ? 1 : 0,
      FailedJobs: success ? 0 : 1,
      TotalEarned: success ? earned : 0,
    });

    const now = Math.floor(Date.now() / 1000);
    const { data: updated, error: upErr } = await supabase
      .from('player_stats')
      .update({ trucker_stats: merged, updated_at: now })
      .eq('steam_id', sid)
      .select('steam_id');
    if (upErr) throw upErr;

    if (!updated || updated.length === 0) {
      const { error: insErr } = await supabase.from('player_stats').insert({
        steam_id: sid,
        trucker_stats: merged,
        updated_at: now,
      });
      if (insErr) throw insErr;
    }
  }

  async function resetOnboardingStep(steamId) {
    const sid = String(steamId || '').trim();
    if (!sid || sid === BOT_STEAM_ID_SENTINEL) return { Players: {} };

    const now = Math.floor(Date.now() / 1000);
    const patch = { onb: 0, updated_at: now };
    const { data: updated, error: updateErr } = await supabase
      .from('player_stats')
      .update(patch)
      .eq('steam_id', sid)
      .select('steam_id');
    if (updateErr) throw updateErr;

    if (!updated || updated.length === 0) {
      const { error: insertErr } = await supabase.from('player_stats').insert({
        steam_id: sid,
        onb: 0,
        updated_at: now,
      });
      if (insertErr) throw insertErr;
    }

    return loadPlayerStatsBySteamId(sid);
  }

  /** @param {number} maxSpeedKmhCap */
  async function mergePlayerStats(incoming, maxSpeedKmhCap = 1000) {
    const incomingMap = incoming.Players || {};
    const keys = Object.keys(incomingMap);
    if (keys.length === 0) return;

    const { data: existingRows, error: selErr } = await supabase
      .from('player_stats')
      .select(
        FULL_SELECT
      )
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
        onb: 0,
        soundcloud_playlist_url: null,
        vehicle_tunes: {},
        vehicle_tune_presets: [],
        vehicle_tune_stages: {},
        vehicle_dragy: {},
        speedtrap_records: {},
        time_trial_records: {},
        drag_records: {},
        skill_chain_record: {},
        collected_cakes: [],
        taxi_stats: {},
        trucker_stats: {},
      };

      const prevTotalTime = normalizeTotalTimeValue(prev.total_time, now);
      const prevMaxSpeed = normalizeMaxSpeedValue(prev.max_speed_kmh);
      const prevSpeed = prevMaxSpeed.SpeedKmh;
      const incRaw = Number(row.MaxSpeedKmh);
      const incSpeed = Number.isFinite(incRaw) ? incRaw : 0;
      const cap = maxSpeedKmhCap;
      // Never persist above cap; never zero the PB — ignore illegal incoming; clamp corrupt DB rows to cap.
      const prevBounded = Number.isFinite(prevSpeed)
        ? Math.min(Math.max(0, prevSpeed), cap)
        : 0;
      const incUsable =
        Number.isFinite(incSpeed) && incSpeed >= 0 && incSpeed <= cap;
      const spd = incUsable ? Math.max(prevBounded, incSpeed) : prevBounded;
      const incSpeedVehicleId = String(row.MaxSpeedVehicleId ?? row.maxSpeedVehicleId ?? '').trim();
      const mergedMaxSpeedVehicleId =
        incUsable && incSpeed > prevSpeed
          ? (incSpeedVehicleId || DEFAULT_MAX_SPEED_VEHICLE_ID)
          : (prevMaxSpeed.VehicleId || DEFAULT_MAX_SPEED_VEHICLE_ID);
      const t = Math.max(
        prevTotalTime.TotalTime,
        Number(row.TotalTime) || 0
      );
      const prevFirstJoin = prevTotalTime.FirstJoin;
      const incFirstJoin = Number(row.FirstJoin ?? row.firstJoin) || 0;
      const firstJoinCandidates = [prevFirstJoin, incFirstJoin].filter((x) => x > 0);
      const firstJoin = firstJoinCandidates.length > 0 ? Math.min(...firstJoinCandidates) : now;
      const mergedOnb = Math.max(
        normalizeOnboardingStep(prev.onb),
        normalizeOnboardingStep(row.OnboardingStep ?? row.onboardingStep ?? row.onb)
      );

      const incUrl =
        row.SoundCloudPlaylistUrl != null && row.SoundCloudPlaylistUrl !== undefined
          ? String(row.SoundCloudPlaylistUrl).trim()
          : '';
      const prevUrl =
        prev.soundcloud_playlist_url != null
          ? String(prev.soundcloud_playlist_url).trim()
          : '';
      const incIsCustom = incUrl.length > 0 && incUrl !== DEFAULT_PLAYLIST_URL;
      const mergedUrl = incIsCustom ? incUrl : (prevUrl.length > 0 ? prevUrl : incUrl);

      const prevTunes = prev.vehicle_tunes || {};
      const prevPresetSlots = prev.vehicle_tune_presets || [];
      const prevTuneStages = prev.vehicle_tune_stages || {};
      const prevDragy = prev.vehicle_dragy || {};
      const prevSpeedtraps = prev.speedtrap_records || {};
      const prevTimeTrials = prev.time_trial_records || {};
      const prevDragRecords = prev.drag_records || {};
      const prevSkillChainRecord = prev.skill_chain_record || {};
      const prevCollectedCakes = prev.collected_cakes || [];
      const prevTaxiStats = prev.taxi_stats || {};
      const prevTruckerStats = prev.trucker_stats || {};
      const incTunes = row.VehicleTunes;
      const incPresetSlots = row.VehicleTunePresets;
      const incTuneStages = row.VehicleTuneStages;
      const incDragy = row.VehicleDragy;
      const incSpeedtraps = row.SpeedtrapRecords;
      const incTimeTrials = row.TimeTrialRecords;
      const incDragRecords = row.DragRecords;
      const incSkillChainRecord = row.SkillChainRecord;
      const incCollectedCakes = row.CollectedCakes;
      const incTaxiStats = row.TaxiStats;
      const incTruckerStats = row.TruckerStats;
      const mergedTunes =
        incTunes != null && typeof incTunes === 'object'
          ? mergeVehicleTunes(prevTunes, incTunes)
          : prevTunes;
      const mergedPresetSlots =
        incPresetSlots != null
          ? mergeVehicleTunePresets(prevPresetSlots, incPresetSlots)
          : prevPresetSlots;
      const mergedTuneStages =
        incTuneStages != null && typeof incTuneStages === 'object'
          ? mergeVehicleTuneStages(prevTuneStages, incTuneStages)
          : prevTuneStages;
      const mergedDragy =
        incDragy != null && typeof incDragy === 'object'
          ? mergeVehicleDragy(prevDragy, incDragy)
          : prevDragy;
      const mergedSpeedtraps =
        incSpeedtraps != null && typeof incSpeedtraps === 'object'
          ? mergeSpeedtrapRecords(prevSpeedtraps, incSpeedtraps)
          : prevSpeedtraps;
      const mergedTimeTrials =
        incTimeTrials != null && typeof incTimeTrials === 'object'
          ? mergeTimeTrialRecords(prevTimeTrials, incTimeTrials)
          : prevTimeTrials;
      const mergedDragRecords =
        incDragRecords != null && typeof incDragRecords === 'object'
          ? mergeDragRecords(prevDragRecords, incDragRecords)
          : prevDragRecords;
      const mergedSkillChainRecord =
        incSkillChainRecord != null && typeof incSkillChainRecord === 'object'
          ? mergeSkillChainRecord(prevSkillChainRecord, incSkillChainRecord)
          : (normalizeSkillChainRecord(prevSkillChainRecord) || {});
      const mergedCollectedCakes =
        Array.isArray(incCollectedCakes)
          ? mergeCollectedCakes(prevCollectedCakes, incCollectedCakes)
          : prevCollectedCakes;
      const mergedTaxiStats =
        incTaxiStats != null && typeof incTaxiStats === 'object'
          ? mergeTaxiStats(prevTaxiStats, incTaxiStats)
          : normalizeTaxiStats(prevTaxiStats);
      const mergedTruckerStats =
        incTruckerStats != null && typeof incTruckerStats === 'object'
          ? mergeTruckerStats(prevTruckerStats, incTruckerStats)
          : normalizeTruckerStats(prevTruckerStats);

      rows.push({
        steam_id: sidStr,
        total_time: {
          TotalTime: t,
          FirstJoin: firstJoin,
        },
        max_speed_kmh: {
          SpeedKmh: spd,
          VehicleId: mergedMaxSpeedVehicleId,
        },
        onb: mergedOnb,
        soundcloud_playlist_url: mergedUrl.length > 0 ? mergedUrl : null,
        vehicle_tunes: mergedTunes,
        vehicle_tune_presets: mergedPresetSlots,
        vehicle_tune_stages: mergedTuneStages,
        vehicle_dragy: mergedDragy,
        speedtrap_records: mergedSpeedtraps,
        time_trial_records: mergedTimeTrials,
        drag_records: mergedDragRecords,
        skill_chain_record: mergedSkillChainRecord,
        collected_cakes: mergedCollectedCakes,
        taxi_stats: mergedTaxiStats,
        trucker_stats: mergedTruckerStats,
        updated_at: now,
      });
    }

    const { error: upErr } = await supabase.from('player_stats').upsert(rows, {
      onConflict: 'steam_id',
    });
    if (upErr) throw upErr;
  }

  async function applyEconomyTransaction({ transactionId, steamId, delta, source, meta }) {
    const txId = String(transactionId || '').trim();
    const sid = String(steamId || '').trim();
    const change = Number(delta);
    const src = String(source || '').trim();
    if (!txId) throw new Error('Missing transactionId');
    if (!sid || sid === BOT_STEAM_ID_SENTINEL) throw new Error('Invalid steamId');
    if (!Number.isSafeInteger(change) || change === 0) throw new Error('Invalid delta');
    if (!src) throw new Error('Missing source');

    const { data, error } = await supabase.rpc('apply_economy_transaction', {
      p_transaction_id: txId,
      p_steam_id: sid,
      p_delta: change,
      p_source: src,
      p_meta: meta && typeof meta === 'object' && !Array.isArray(meta) ? meta : {},
    });
    if (error) throw error;

    const row = Array.isArray(data) ? data[0] : data;
    return {
      steamId: row?.steam_id ?? sid,
      balance: Number.isFinite(Number(row?.balance)) ? Math.floor(Number(row.balance)) : DEFAULT_MONEY,
      transactionId: row?.transaction_id ?? txId,
      applied: Boolean(row?.applied),
    };
  }

  async function purchaseTuneStage({ steamId, vehicleId, stage }) {
    const sid = String(steamId || '').trim();
    const vid = String(vehicleId || '').trim();
    const targetStage = Number(stage);
    if (!sid || sid === BOT_STEAM_ID_SENTINEL) throw new Error('Invalid steamId');
    if (!vid) throw new Error('Missing vehicleId');
    if (!Number.isInteger(targetStage) || targetStage < 1 || targetStage > MAX_TUNE_STAGE) {
      throw new Error('Invalid stage');
    }

    const { data: existing, error: selErr } = await supabase
      .from('player_stats')
      .select('vehicle_tune_stages')
      .eq('steam_id', sid)
      .maybeSingle();
    if (selErr) throw selErr;

    const prevStages = existing?.vehicle_tune_stages && typeof existing.vehicle_tune_stages === 'object'
      ? existing.vehicle_tune_stages
      : {};
    const ownedStage = Math.max(0, Math.min(MAX_TUNE_STAGE, Math.floor(Number(prevStages[vid]) || 0)));
    if (targetStage <= ownedStage) {
      return { applied: false };
    }
    if (targetStage !== ownedStage + 1) {
      throw new Error('Stage must be bought in order');
    }

    const price = TUNE_STAGE_PRICES[targetStage];
    const tx = await applyEconomyTransaction({
      transactionId: `tune-stage:${sid}:${vid}:${targetStage}`,
      steamId: sid,
      delta: -price,
      source: 'tune_stage_purchase',
      meta: { vehicleId: vid, stage: targetStage },
    });

    const mergedStages = mergeVehicleTuneStages(prevStages, { [vid]: targetStage });
    const now = Math.floor(Date.now() / 1000);
    const { error: upErr } = await supabase.from('player_stats').upsert({
      steam_id: sid,
      vehicle_tune_stages: mergedStages,
      updated_at: now,
    }, {
      onConflict: 'steam_id',
    });
    if (upErr) throw upErr;

    return tx;
  }

  return {
    loadPlayerStats,
    loadPlayerStatsFor,
    loadPlayerStatsBySteamId,
    loadLeaderboardPage,
    resetOnboardingStep,
    recordTaxiRideDelta,
    recordTruckerJobDelta,
    mergePlayerStats,
    applyEconomyTransaction,
    purchaseTuneStage,
  };
}
