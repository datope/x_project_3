import { createClient } from '@supabase/supabase-js';

/** Same sentinel as player_stats (bot / placeholder). */
const BOT_STEAM_ID_SENTINEL = '90071996842377216';

/**
 * @param {import('@supabase/supabase-js').SupabaseClient} supabase
 */
export function createPlayerBansStore(supabase) {
  function rowToBan(r) {
    return {
      steamId: r.steam_id,
      bannedFrom: r.banned_from,
      bannedUntil: r.banned_until,
      reason: r.reason ?? '',
      minutesLeft: r.minutes_left ?? null,
    };
  }

  /**
   * @param {string} steamId
   */
  async function getBanStatus(steamId) {
    const sid = String(steamId || '').trim();
    if (!sid || sid === BOT_STEAM_ID_SENTINEL) {
      return { banned: false };
    }

    const { data, error } = await supabase
      .from('player_bans_with_status')
      .select('steam_id,banned_from,banned_until,reason,ban_expired,minutes_left')
      .eq('steam_id', sid)
      .maybeSingle();
    if (error) throw error;
    if (!data) return { banned: false };

    if (data.ban_expired) {
      await supabase.from('player_bans').delete().eq('steam_id', sid);
      return { banned: false };
    }

    return {
      banned: true,
      bannedFrom: data.banned_from,
      bannedUntil: data.banned_until,
      reason: data.reason ?? '',
      minutesLeft: data.minutes_left ?? null,
    };
  }

  async function listActiveBans() {
    const { data, error } = await supabase
      .from('player_bans_with_status')
      .select('steam_id,banned_from,banned_until,reason,ban_expired,minutes_left')
      .eq('ban_expired', false)
      .order('banned_from', { ascending: false });
    if (error) throw error;

    return (data || [])
      .filter((r) => r.steam_id !== BOT_STEAM_ID_SENTINEL)
      .map(rowToBan);
  }

  /**
   * @param {string} steamId
   * @param {object} opts
   * @param {string} [opts.reason]
   * @param {number|null} [opts.durationMinutes] positive = timed; null/undefined/<=0 = permanent
   * @param {number|null} [opts.durationHours] legacy; converted to minutes if durationMinutes missing
   */
  async function upsertBan(steamId, opts = {}) {
    const sid = String(steamId || '').trim();
    if (!sid || sid === BOT_STEAM_ID_SENTINEL) {
      throw new Error('Invalid steam id');
    }
    const reason = String(opts.reason ?? '').slice(0, 500);
    let minutes = null;
    const dm = opts.durationMinutes;
    if (dm != null && Number.isFinite(dm) && dm > 0) {
      minutes = dm;
    } else {
      const dh = opts.durationHours;
      if (dh != null && Number.isFinite(dh) && dh > 0) minutes = dh * 60;
    }
    let bannedUntil = null;
    if (minutes != null && minutes > 0) {
      bannedUntil = new Date(Date.now() + minutes * 60 * 1000).toISOString();
    }
    const bannedFrom = new Date().toISOString();
    const { error } = await supabase.from('player_bans').upsert(
      {
        steam_id: sid,
        banned_from: bannedFrom,
        banned_until: bannedUntil,
        reason,
        updated_at: bannedFrom,
      },
      { onConflict: 'steam_id' }
    );
    if (error) throw error;
    return getBanStatus(sid);
  }

  /**
   * @param {string} steamId
   */
  async function removeBan(steamId) {
    const sid = String(steamId || '').trim();
    if (!sid || sid === BOT_STEAM_ID_SENTINEL) {
      throw new Error('Invalid steam id');
    }
    const { error } = await supabase.from('player_bans').delete().eq('steam_id', sid);
    if (error) throw error;
    return { ok: true };
  }

  return { getBanStatus, listActiveBans, upsertBan, removeBan };
}

/** @returns {Promise<ReturnType<typeof createPlayerBansStore> | null>} */
export async function tryCreatePlayerBansStore() {
  const url = process.env.SUPABASE_URL?.trim();
  const serviceKey = process.env.SUPABASE_SERVICE_ROLE_KEY?.trim();
  if (!url || !serviceKey) return null;

  const supabase = createClient(url, serviceKey, {
    auth: { persistSession: false, autoRefreshToken: false },
  });
  return createPlayerBansStore(supabase);
}
