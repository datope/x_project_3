import { createClient } from '@supabase/supabase-js';

const VALID_TYPES = new Set(['love', 'funny', 'cool', 'shitty', 'gay']);
/** Same sentinel as player_stats (bot / placeholder). */
const BOT_STEAM_ID_SENTINEL = '90071996842377216';

function emptyRatingsShape() {
  return { love: 0, funny: 0, cool: 0, shitty: 0, gay: 0, voters: [] };
}

/**
 * Scoreboard ratings backed by public.player_rating_votes (see sql/supabase_player_rating_votes.sql).
 * @param {import('@supabase/supabase-js').SupabaseClient} supabase
 */
export function createRatingVotesStore(supabase) {
  /**
   * @param {string} targetSteamId
   */
  async function getRatingsForTarget(targetSteamId) {
    const tid = String(targetSteamId);
    if (tid === BOT_STEAM_ID_SENTINEL) return emptyRatingsShape();

    const { data, error } = await supabase
      .from('player_rating_votes')
      .select('voter_steam_id, rating_type')
      .eq('target_steam_id', tid);
    if (error) throw error;

    const o = emptyRatingsShape();
    for (const row of data || []) {
      const rt = row.rating_type;
      if (!VALID_TYPES.has(rt)) continue;
      o[rt]++;
      o.voters.push(`${row.voter_steam_id}:${rt}`);
    }
    return o;
  }

  async function toggleRating(targetSteamId, voterId, ratingType) {
    const tid = String(targetSteamId);
    const vid = String(voterId);
    if (tid === BOT_STEAM_ID_SENTINEL || vid === BOT_STEAM_ID_SENTINEL) {
      throw new Error('Invalid steam id');
    }
    if (!VALID_TYPES.has(ratingType)) {
      throw new Error('Invalid rating type');
    }

    const { data: existing, error: selErr } = await supabase
      .from('player_rating_votes')
      .select('target_steam_id')
      .eq('target_steam_id', tid)
      .eq('voter_steam_id', vid)
      .eq('rating_type', ratingType)
      .limit(1);
    if (selErr) throw selErr;

    const alreadyVoted = Array.isArray(existing) && existing.length > 0;

    if (alreadyVoted) {
      const { error: delErr } = await supabase
        .from('player_rating_votes')
        .delete()
        .eq('target_steam_id', tid)
        .eq('voter_steam_id', vid)
        .eq('rating_type', ratingType);
      if (delErr) throw delErr;
    } else {
      const { error: insErr } = await supabase.from('player_rating_votes').insert({
        target_steam_id: tid,
        voter_steam_id: vid,
        rating_type: ratingType,
      });
      if (insErr) throw insErr;
    }

    const ratings = await getRatingsForTarget(tid);
    return { ratings, toggled: !alreadyVoted };
  }

  return { getRatingsForTarget, toggleRating };
}

/** @returns {Promise<ReturnType<typeof createRatingVotesStore> | null>} */
export async function tryCreateRatingVotesStore() {
  const url = process.env.SUPABASE_URL?.trim();
  const serviceKey = process.env.SUPABASE_SERVICE_ROLE_KEY?.trim();
  if (!url || !serviceKey) return null;

  const supabase = createClient(url, serviceKey, {
    auth: { persistSession: false, autoRefreshToken: false },
  });
  return createRatingVotesStore(supabase);
}
