import express from 'express';
import cors from 'cors';
import fs from 'fs';
import path from 'path';
import { fileURLToPath } from 'url';
import play from 'play-dl';
import { createPlayerStatsStore } from './lib/playerStatsDb.js';
import { tryCreateRatingVotesStore } from './lib/ratingVotesDb.js';

const __filename = fileURLToPath(import.meta.url);
const __dirname = path.dirname(__filename);

const app = express();
const port = process.env.PORT || 3000;
const DB_FILE = path.join(__dirname, 'ratings.json');
const PLAYER_STATS_SECRET = process.env.PLAYER_STATS_SECRET || '';
const MAX_SPEED_KMH = 1000;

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

// Load ratings from file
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
      const data = await playerStatsStore.loadPlayerStats();
      res.json(data);
    } catch (e) {
      console.error(e);
      res.status(500).json({ error: String(e.message || e) });
    }
  });

  app.post('/api/player-stats', requirePlayerStatsWrite, async (req, res) => {
    try {
      await playerStatsStore.mergePlayerStats(req.body || { Players: {} }, MAX_SPEED_KMH);
      const snapshot = await playerStatsStore.loadPlayerStats();
      res.json({ ok: true, ...snapshot });
    } catch (e) {
      console.error(e);
      res.status(400).json({ error: String(e.message || e) });
    }
  });

  // --- SoundCloud API ---
  app.get('/api/sc-stream', async (req, res) => {
    const scUrl = req.query.url;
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

      const streamInfo = await play.stream_from_info(trackInfo);
      res.json({ streamUrl: streamInfo.url });
    } catch (e) {
      console.error('SoundCloud stream extraction error:', e);
      res.status(500).json({ error: String(e.message || e) });
    }
  });

  // --- SoundCloud API Proxy (HLS/m3u8) ---
  app.get('/api/sc-stream-proxy', async (req, res) => {
    const scUrl = req.query.url;
    const start = parseFloat(req.query.start || '0');
    if (!scUrl) return res.status(400).send('Missing url parameter');

    try {
      const clientID = await play.getFreeClientID();
      await play.setToken({ soundcloud: { client_id: clientID } });

      let info = await play.soundcloud(scUrl);
      if (info.type === 'playlist') {
          const tracks = await info.all_tracks();
          if (!tracks || tracks.length === 0) return res.status(404).send('Playlist is empty');
          info = await play.soundcloud(tracks[0].url);
      }

      const streamInfo = await play.stream_from_info(info);
      const m3u8Response = await fetch(streamInfo.url);
      let m3u8Content = await m3u8Response.text();

      if (start > 0) {
          // Path A: Вставляем #EXT-X-START (если плеер движка это поддерживает)
          m3u8Content = m3u8Content.replace(
              '#EXTM3U',
              `#EXTM3U\n#EXT-X-START:TIME-OFFSET=${start},PRECISE=YES`
          );
      }

      res.setHeader('Content-Type', 'application/vnd.apple.mpegurl');
      res.send(m3u8Content);
    } catch (e) {
      console.error('SoundCloud proxy error:', e);
      res.status(500).send(String(e.message || e));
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
