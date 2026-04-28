import express from 'express';
import cors from 'cors';
import fs from 'fs';
import path from 'path';
import { fileURLToPath } from 'url';
import play from 'play-dl';
import fetch from 'node-fetch';
import { createPlayerStatsStore } from './lib/playerStatsDb.js';
import { tryCreateRatingVotesStore } from './lib/ratingVotesDb.js';

const __filename = fileURLToPath(import.meta.url);
const __dirname = path.dirname(__filename);

const app = express();
const port = process.env.PORT || 3000;
const DB_FILE = path.join(__dirname, 'ratings.json');
const PLAYER_STATS_SECRET = process.env.PLAYER_STATS_SECRET || '';
const MAX_SPEED_KMH = 1000;
const PLAYER_STATS_SNAPSHOT_REFRESH_MS = 30_000;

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
  let playerStatsSnapshot = null;
  let playerStatsSnapshotRefresh = null;
  let playerStatsMergeQueue = Promise.resolve();

  async function refreshPlayerStatsSnapshot() {
    if (playerStatsSnapshotRefresh) return playerStatsSnapshotRefresh;

    playerStatsSnapshotRefresh = playerStatsStore
      .loadPlayerStats()
      .then((snapshot) => {
        playerStatsSnapshot = snapshot;
        return snapshot;
      })
      .finally(() => {
        playerStatsSnapshotRefresh = null;
      });

    return playerStatsSnapshotRefresh;
  }

  function queuePlayerStatsMerge(work) {
    const queued = playerStatsMergeQueue.then(work, work);
    playerStatsMergeQueue = queued.catch(() => {});
    return queued;
  }

  refreshPlayerStatsSnapshot().catch((e) => {
    console.error('[player_stats] initial snapshot refresh failed:', e);
  });

  setInterval(() => {
    refreshPlayerStatsSnapshot().catch((e) => {
      console.error('[player_stats] scheduled snapshot refresh failed:', e);
    });
  }, PLAYER_STATS_SNAPSHOT_REFRESH_MS).unref?.();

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

  // --- Player stats (Supabase): same JSON shape for s&box ---

  app.get('/api/player-stats', async (req, res) => {
    try {
      const snapshot = playerStatsSnapshot || await refreshPlayerStatsSnapshot();
      res.json(snapshot);
    } catch (e) {
      console.error(e);
      res.status(500).json({ error: String(e.message || e) });
    }
  });

  app.post('/api/player-stats', requirePlayerStatsWrite, async (req, res) => {
    try {
      await queuePlayerStatsMerge(() =>
        playerStatsStore.mergePlayerStats(req.body || { Players: {} }, MAX_SPEED_KMH)
      );
      res.json({ ok: true });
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
