import express from 'express';
import cors from 'cors';
import fs from 'fs';
import path from 'path';
import { fileURLToPath } from 'url';
import play from 'play-dl';
import fetch from 'node-fetch';
import { createPlayerStatsStore } from './lib/playerStatsDb.js';
import { tryCreateRatingVotesStore } from './lib/ratingVotesDb.js';
import { tryCreatePlayerBansStore } from './lib/playerBansDb.js';

const __filename = fileURLToPath(import.meta.url);
const __dirname = path.dirname(__filename);

const app = express();
const port = process.env.PORT || 3000;
const DB_FILE = path.join(__dirname, 'ratings.json');
const PLAYER_STATS_SECRET = process.env.PLAYER_STATS_SECRET || '';
const MAX_SPEED_KMH = 1000;
const LEADERBOARD_PAGE_CACHE_MS = 10_000;
const BOT_STEAM_ID_SENTINEL = '90071996842377216';

app.use(cors());
app.use(express.json());

function requirePlayerStatsWrite(req, res, next) {
  if (!PLAYER_STATS_SECRET) return next();
  const h = req.get('X-Player-Stats-Secret');
  if (h !== PLAYER_STATS_SECRET) {
    return res.status(401).json({ error: 'Invalid or missing X-Player-Stats-Secret' });
  }
  return next();
}

// Load ratings from local file
function loadRatings() {
  if (!fs.existsSync(DB_FILE)) return {};
  try {
    const data = fs.readFileSync(DB_FILE, 'utf-8');
    return JSON.parse(data);
  } catch (err) {
    console.error('Error reading ratings DB:', err);
    return {};
  }
}

// Save ratings to file
function saveRatings(ratings) {
  try {
    fs.writeFileSync(DB_FILE, JSON.stringify(ratings, null, 2));
  } catch (err) {
    console.error('Error saving ratings DB:', err);
  }
}

function registerRatingsRoutesFromFile() {
  app.get('/api/ratings/:steamId', (req, res) => {
    const ratings = loadRatings();
    res.json(
      ratings[req.params.steamId] || {
        love: 0,
        funny: 0,
        cool: 0,
        shitty: 0,
        gay: 0,
        voters: [],
      }
    );
  });

  app.post('/api/ratings/:steamId', (req, res) => {
    const ratings = loadRatings();
    const steamId = req.params.steamId;
    const ratingType = req.body.type;
    const voterId = req.body.voterId;

    if (!ratings[steamId]) {
      ratings[steamId] = {
        love: 0,
        funny: 0,
        cool: 0,
        shitty: 0,
        gay: 0,
        voters: [],
      };
    }

    if (!ratings[steamId].voters) ratings[steamId].voters = [];

    const voteKey = `${voterId}:${ratingType}`;
    const alreadyVoted = ratings[steamId].voters.includes(voteKey);

    if (ratings[steamId].hasOwnProperty(ratingType)) {
      if (alreadyVoted) {
        ratings[steamId][ratingType] = Math.max(0, ratings[steamId][ratingType] - 1);
        ratings[steamId].voters = ratings[steamId].voters.filter((v) => v !== voteKey);
      } else {
        ratings[steamId][ratingType]++;
        ratings[steamId].voters.push(voteKey);
      }
      saveRatings(ratings);
      res.json({ success: true, ratings: ratings[steamId], toggled: !alreadyVoted });
    } else {
      res.status(400).json({ error: 'Invalid rating type' });
    }
  });
}

async function main() {
  const playerStatsStore = await createPlayerStatsStore();
  const ratingVotesStore = await tryCreateRatingVotesStore();
  const playerBansStore = await tryCreatePlayerBansStore();
  let playerStatsMergeQueue = Promise.resolve();
  const leaderboardPageCache = new Map();

  function queuePlayerStatsMerge(work) {
    const queued = playerStatsMergeQueue.then(work, work);
    playerStatsMergeQueue = queued.catch(() => {});
    return queued;
  }

  function readLeaderboardInt(value, fallback, min, max) {
    const n = Number(value);
    if (!Number.isFinite(n)) return fallback;
    return Math.max(min, Math.min(max, Math.floor(n)));
  }

  function isLeaderboardSteamId(steamId) {
    const sid = String(steamId || '').trim();
    return sid.length > 0 && !sid.startsWith('9');
  }

  function readNumber(value) {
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

  function getLeaderboardEntry(kind, key, steamId, player) {
    if (!player || typeof player !== 'object') return null;

    switch (kind) {
      case 'playtime':
        return {
          value: readNumber(player.TotalTime),
          detail: String(readNumber(player.FirstJoin)),
          vehicleId: '',
          include: true,
        };
      case 'speed':
        return {
          value: readNumber(player.MaxSpeedKmh),
          detail: String(player.MaxSpeedVehicleId || ''),
          vehicleId: String(player.MaxSpeedVehicleId || ''),
          include: true,
        };
      case 'money':
        return {
          value: readNumber(player.Money),
          detail: '',
          vehicleId: '',
          include: readNumber(player.Money) > 0,
        };
      case 'speedtrap': {
        const record = player.SpeedtrapRecords?.[key];
        const speed = readRecordNumber(record, 'SpeedKmh');
        return speed > 0
          ? { value: speed, detail: readRecordVehicleId(record), vehicleId: readRecordVehicleId(record), include: true }
          : null;
      }
      case 'timetrial': {
        const record = player.TimeTrialRecords?.[key];
        const seconds = readRecordNumber(record, 'TotalSeconds');
        return seconds > 0
          ? { value: seconds, detail: readRecordVehicleId(record), vehicleId: readRecordVehicleId(record), include: true }
          : null;
      }
      case 'drag': {
        const record = player.DragRecords?.[key];
        const seconds = readRecordNumber(record, 'TotalSeconds');
        return seconds > 0
          ? { value: seconds, detail: readRecordVehicleId(record), vehicleId: readRecordVehicleId(record), include: true }
          : null;
      }
      case 'skillchain': {
        const record = player.SkillChainRecord;
        const score = readRecordNumber(record, 'Score');
        return score > 0
          ? { value: score, detail: readRecordVehicleId(record), vehicleId: readRecordVehicleId(record), include: true }
          : null;
      }
      case 'dragy': {
        let bestSeconds = 0;
        let bestVehicleId = '';
        const dragy = player.VehicleDragy;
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
        const cakes = Array.isArray(player.CollectedCakes) ? player.CollectedCakes : [];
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

  function buildLeaderboardPage(snapshot, kind, key, page, pageSize, selfSteamId) {
    const players = snapshot?.Players || {};
    const rows = [];

    for (const [steamId, player] of Object.entries(players)) {
      if (!isLeaderboardSteamId(steamId)) continue;
      const entry = getLeaderboardEntry(kind, key, steamId, player);
      if (!entry?.include) continue;
      rows.push({
        steamId,
        displayName: `#${steamId}`,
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

    const withPlaces = rows.map((row, index) => ({
      place: index + 1,
      ...row,
    }));

    const totalRows = withPlaces.length;
    const totalPages = totalRows === 0 ? 0 : Math.ceil(totalRows / pageSize);
    const safePage = totalPages === 0 ? 0 : Math.max(0, Math.min(page, totalPages - 1));
    const start = safePage * pageSize;
    const pageRows = withPlaces.slice(start, start + pageSize);
    const selfRow = selfSteamId && isLeaderboardSteamId(selfSteamId)
      ? withPlaces.find((row) => row.steamId === String(selfSteamId))
      : null;

    return {
      kind,
      key,
      page: safePage,
      pageSize,
      totalRows,
      totalPages,
      rows: pageRows,
      selfRow: selfRow || null,
    };
  }

  if (ratingVotesStore) {
    app.get('/api/ratings/:steamId', async (req, res) => {
      try {
        const data = await ratingVotesStore.getRatingsForTarget(req.params.steamId);
        res.json(data);
      } catch (e) {
        console.error(e);
        res.status(500).json({ error: String(e.message || e) });
      }
    });
    app.post('/api/ratings/:steamId', async (req, res) => {
      try {
        const { ratings, toggled } = await ratingVotesStore.toggleRating(
          req.params.steamId,
          String(req.body.voterId),
          req.body.type
        );
        res.json({ success: true, ratings, toggled });
      } catch (e) {
        console.error(e);
        res.status(400).json({ error: String(e.message || e) });
      }
    });
    console.log('[ratings] Supabase table player_rating_votes');
  } else {
    registerRatingsRoutesFromFile();
    console.log('[ratings] file ratings.json (set SUPABASE_* for DB)');
  }

  if (playerBansStore) {
    app.get('/api/player-bans', async (req, res) => {
      try {
        res.json({ bans: await playerBansStore.listActiveBans() });
      } catch (e) {
        console.error(e);
        res.status(500).json({ error: String(e.message || e) });
      }
    });

    app.get('/api/player-bans/:steamId/status', async (req, res) => {
      try {
        const steamId = String(req.params.steamId || '').trim();
        if (!steamId || steamId === BOT_STEAM_ID_SENTINEL) {
          return res.status(400).json({ error: 'Invalid steamId' });
        }
        res.json(await playerBansStore.getBanStatus(steamId));
      } catch (e) {
        console.error(e);
        res.status(500).json({ error: String(e.message || e) });
      }
    });

    app.post('/api/player-bans/:steamId', requirePlayerStatsWrite, async (req, res) => {
      try {
        const steamId = String(req.params.steamId || '').trim();
        if (!steamId || steamId === BOT_STEAM_ID_SENTINEL) {
          return res.status(400).json({ error: 'Invalid steamId' });
        }
        const body = req.body || {};
        const reason = body.reason != null ? String(body.reason) : '';
        const rawMin = body.durationMinutes;
        const rawDh = body.durationHours;
        const minNum = rawMin == null || rawMin === '' ? null : Number(rawMin);
        const dhNum = rawDh == null || rawDh === '' ? null : Number(rawDh);
        let durationMinutes = null;
        if (minNum != null && Number.isFinite(minNum) && minNum > 0) {
          durationMinutes = minNum;
        } else if (dhNum != null && Number.isFinite(dhNum) && dhNum > 0) {
          durationMinutes = dhNum * 60;
        }
        const merged = await playerBansStore.upsertBan(steamId, {
          reason,
          durationMinutes,
        });
        res.json({ ok: true, ...merged });
      } catch (e) {
        console.error(e);
        res.status(400).json({ error: String(e.message || e) });
      }
    });

    app.delete('/api/player-bans/:steamId', requirePlayerStatsWrite, async (req, res) => {
      try {
        const steamId = String(req.params.steamId || '').trim();
        if (!steamId || steamId === BOT_STEAM_ID_SENTINEL) {
          return res.status(400).json({ error: 'Invalid steamId' });
        }
        res.json(await playerBansStore.removeBan(steamId));
      } catch (e) {
        console.error(e);
        res.status(400).json({ error: String(e.message || e) });
      }
    });
    console.log('[bans] Supabase table player_bans');
  } else {
    console.log('[bans] disabled (set SUPABASE_* for bans)');
  }

  // --- Player stats (Supabase): same JSON shape for s&box ---

  app.get('/api/player-stats/:steamId', async (req, res) => {
    try {
      const steamId = String(req.params.steamId || '').trim();
      if (!steamId || steamId === BOT_STEAM_ID_SENTINEL) {
        return res.status(400).json({ error: 'Invalid steamId' });
      }

      res.json(await playerStatsStore.loadPlayerStatsBySteamId(steamId));
    } catch (e) {
      console.error(e);
      res.status(500).json({ error: String(e.message || e) });
    }
  });

  app.post('/api/player-stats/:steamId/taxi-ride', requirePlayerStatsWrite, async (req, res) => {
    try {
      const steamId = String(req.params.steamId || '').trim();
      if (!steamId || steamId === BOT_STEAM_ID_SENTINEL) {
        return res.status(400).json({ error: 'Invalid steamId' });
      }
      await playerStatsStore.recordTaxiRideDelta(steamId, req.body || {});
      leaderboardPageCache.clear();
      const merged = await playerStatsStore.loadPlayerStatsFor([steamId]);
      res.json({ ok: true, ...merged });
    } catch (e) {
      console.error(e);
      res.status(400).json({ error: String(e.message || e) });
    }
  });

  app.post('/api/player-stats/:steamId/trucker-job', requirePlayerStatsWrite, async (req, res) => {
    try {
      const steamId = String(req.params.steamId || '').trim();
      if (!steamId || steamId === BOT_STEAM_ID_SENTINEL) {
        return res.status(400).json({ error: 'Invalid steamId' });
      }
      await playerStatsStore.recordTruckerJobDelta(steamId, req.body || {});
      leaderboardPageCache.clear();
      const merged = await playerStatsStore.loadPlayerStatsFor([steamId]);
      res.json({ ok: true, ...merged });
    } catch (e) {
      console.error(e);
      res.status(400).json({ error: String(e.message || e) });
    }
  });

  app.post('/api/player-stats/:steamId/onboarding-reset', requirePlayerStatsWrite, async (req, res) => {
    try {
      const steamId = String(req.params.steamId || '').trim();
      if (!steamId || steamId === BOT_STEAM_ID_SENTINEL) {
        return res.status(400).json({ error: 'Invalid steamId' });
      }

      res.json({ ok: true, ...(await playerStatsStore.resetOnboardingStep(steamId)) });
    } catch (e) {
      console.error(e);
      res.status(400).json({ error: String(e.message || e) });
    }
  });

  app.post('/api/player-stats/:steamId/tune-stage-purchase', requirePlayerStatsWrite, async (req, res) => {
    try {
      const steamId = String(req.params.steamId || '').trim();
      if (!steamId || steamId === BOT_STEAM_ID_SENTINEL) {
        return res.status(400).json({ error: 'Invalid steamId' });
      }

      const result = await playerStatsStore.purchaseTuneStage({
        steamId,
        vehicleId: req.body?.vehicleId,
        stage: req.body?.stage,
      });
      leaderboardPageCache.clear();
      const stats = await playerStatsStore.loadPlayerStatsBySteamId(steamId);
      res.json({ ok: true, ...result, ...stats });
    } catch (e) {
      console.error(e);
      res.status(400).json({ error: String(e.message || e) });
    }
  });

  app.get('/api/player-stats', async (req, res) => {
    res.status(410).json({ error: 'Full player stats snapshot is disabled. Use /api/player-stats/:steamId.' });
  });

  app.get('/api/leaderboards/:kind', async (req, res) => {
    try {
      const kind = String(req.params.kind || '').trim().toLowerCase();
      const key = String(req.query.key || '').trim();
      const pageSize = readLeaderboardInt(req.query.limit, 15, 1, 50);
      const page = readLeaderboardInt(req.query.page, 0, 0, 100000);
      const offset = readLeaderboardInt(req.query.offset, page * pageSize, 0, 5_000_000);
      const offsetPage = Math.floor(offset / pageSize);
      const selfSteamId = String(req.query.steamId || '').trim();

      const knownKinds = new Set(['playtime', 'speed', 'money', 'speedtrap', 'timetrial', 'drag', 'skillchain', 'dragy', 'cakes']);
      if (!knownKinds.has(kind)) {
        return res.status(400).json({ error: 'Unknown leaderboard kind' });
      }
      if (['speedtrap', 'timetrial', 'drag', 'dragy'].includes(kind) && !key) {
        return res.status(400).json({ error: 'Missing key query parameter' });
      }

      const cacheKey = `${kind}:${key}:${offsetPage}:${pageSize}:${selfSteamId}`;
      const cached = leaderboardPageCache.get(cacheKey);
      const now = Date.now();
      if (cached && now - cached.at < LEADERBOARD_PAGE_CACHE_MS) {
        return res.json(cached.payload);
      }

      const payload = await playerStatsStore.loadLeaderboardPage(kind, key, offsetPage, pageSize, selfSteamId);
      leaderboardPageCache.set(cacheKey, { at: now, payload });
      res.json(payload);
    } catch (e) {
      console.error(e);
      res.status(500).json({ error: String(e.message || e) });
    }
  });

  app.post('/api/economy/transactions', requirePlayerStatsWrite, async (req, res) => {
    try {
      const body = req.body || {};
      const result = await playerStatsStore.applyEconomyTransaction({
        transactionId: body.transactionId,
        steamId: body.steamId,
        delta: body.delta,
        source: body.source,
        meta: body.meta,
      });
      leaderboardPageCache.clear();
      const stats = await playerStatsStore.loadPlayerStatsBySteamId(result.steamId);
      res.json({ ok: true, ...result, ...stats });
    } catch (e) {
      console.error(e);
      res.status(400).json({ error: String(e.message || e) });
    }
  });

  app.post('/api/player-stats', requirePlayerStatsWrite, async (req, res) => {
    try {
      const body = req.body || { Players: {} };
      const keys = Object.keys(body.Players || {});
      await queuePlayerStatsMerge(() =>
        playerStatsStore.mergePlayerStats(body, MAX_SPEED_KMH)
      );
      leaderboardPageCache.clear();
      const merged = await playerStatsStore.loadPlayerStatsFor(keys);
      res.json({ ok: true, ...merged });
    } catch (e) {
      console.error(e);
      res.status(400).json({ error: String(e.message || e) });
    }
  });

  // --- SoundCloud API ---
  app.get('/api/sc-stream', async (req, res) => {
    const scUrl = req.query.url;
    const startTime = parseFloat(req.query.startTime || '0');
    
    if (!scUrl) return res.status(400).json({ error: 'Missing url parameter' });
    try {
      // Инициализируем ClientID если не задан
      const clientID = await play.getFreeClientID();
      await play.setToken({ soundcloud: { client_id: clientID } });

      const info = await play.soundcloud(scUrl);
      let trackInfo = info;

      // Если это плейлист, берем первый трек
      if (info.type === 'playlist') {
          const tracks = await info.all_tracks();
          if (!tracks || tracks.length === 0) {
              return res.status(404).json({ error: 'Playlist is empty' });
          }
          // Получаем детальную инфу первого трека
          trackInfo = await play.soundcloud(tracks[0].url);
      }

      // Не возвращаем streamInfo напрямую, а отдаём ссылку на наш прокси
      const host = req.get('host');
      const protocol = req.secure || req.headers['x-forwarded-proto'] === 'https' ? 'https' : 'http';
      const proxyUrl = `${protocol}://${host}/api/sc-proxy/stream.mp3?url=${encodeURIComponent(trackInfo.url)}&startTime=${startTime}`;

      res.json({ streamUrl: proxyUrl });
    } catch (e) {
      console.error('SoundCloud stream extraction error:', e);
      res.status(500).json({ error: String(e.message || e) });
    }
  });

  // Эндпоинт: ручная склейка HLS-кусков (Live Radio)
  app.get('/api/sc-proxy/stream.mp3', async (req, res) => {
    const scUrl = req.query.url;
    const startTime = parseFloat(req.query.startTime || '0');

    if (!scUrl) return res.status(400).send('Missing url');

    try {
      const clientID = await play.getFreeClientID();
      await play.setToken({ soundcloud: { client_id: clientID } });

      const info = await play.soundcloud(scUrl);
      const streamInfo = await play.stream_from_info(info);
      const m3u8Url = streamInfo.url;

      res.writeHead(200, {
        'Content-Type': 'audio/mpeg',
        'Cache-Control': 'no-cache, no-store, must-revalidate',
        'Pragma': 'no-cache',
        'Expires': '0',
        'Connection': 'close'
      });

      if (!m3u8Url.includes('.m3u8')) {
        // Если вдруг вернулся прогрессивный MP3 (очень редко бывает)
        const progressiveRes = await fetch(m3u8Url);
        progressiveRes.body.pipe(res);
        return;
      }

      // Скачиваем m3u8 плейлист
      const m3u8Res = await fetch(m3u8Url);
      if (!m3u8Res.ok) {
        throw new Error('Failed to fetch m3u8 playlist');
      }

      const m3u8Text = await m3u8Res.text();
      const lines = m3u8Text.split('\n');
      
      const segments = [];
      let currentTotalTime = 0;
      
      for (let i = 0; i < lines.length; i++) {
        const line = lines[i].trim();
        if (line.startsWith('#EXTINF:')) {
          const durationStr = line.substring(8).split(',')[0];
          const duration = parseFloat(durationStr);
          const segUrl = lines[i + 1].trim();
          
          if (currentTotalTime + duration > startTime) {
            segments.push(segUrl);
          }
          currentTotalTime += duration;
          i++; // пропускаем следующую строку (URL), так как мы её уже обработали
        }
      }

      // Последовательно скачиваем и льём куски клиенту (S&box)
      for (const segUrl of segments) {
        try {
          const segRes = await fetch(segUrl);
          if (segRes.ok) {
            const arrayBuffer = await segRes.arrayBuffer();
            res.write(Buffer.from(arrayBuffer));
          }
        } catch (e) {
          console.error('Segment fetch error:', e);
          break; // Если ошибка сети, прерываем этот стрим
        }
      }
      res.end(); // Закрываем соединение, когда трек закончился

    } catch (e) {
      console.error('Proxy stream error:', e);
      if (!res.headersSent) res.status(500).send(String(e.message || e));
      else res.end();
    }
  });

  // Serve static files from Vite build
  app.use(express.static(path.join(__dirname, 'dist')));

  // SPA Fallback
  app.get('*', (req, res) => {
    res.sendFile(path.join(__dirname, 'dist', 'index.html'));
  });

  app.listen(port, () => {
    console.log(`Server running at http://localhost:${port}`);
  });
}

main().catch((err) => {
  console.error(err);
  process.exit(1);
});
