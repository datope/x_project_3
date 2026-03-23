-- Player scoreboard ratings (love, funny, cool, shitty, gay).
-- One row = one active vote: voter gave that rating type to target.
-- Toggle off = DELETE the row (same semantics as ratings.json + PlayerData.Voters).
--
-- Game client must NOT hit Supabase directly — only your Railway service (service_role).

-- Optional: same bot guard as player_stats (adjust id if yours differs)
create table if not exists public.player_rating_votes (
  target_steam_id text not null
    check (target_steam_id <> '90071996842377216'),
  voter_steam_id text not null
    check (voter_steam_id <> '90071996842377216'),
  rating_type text not null
    check (rating_type in ('love', 'funny', 'cool', 'shitty', 'gay')),
  created_at timestamptz not null default now(),
  primary key (target_steam_id, voter_steam_id, rating_type)
);

create index if not exists player_rating_votes_target_idx
  on public.player_rating_votes (target_steam_id);

create index if not exists player_rating_votes_voter_idx
  on public.player_rating_votes (voter_steam_id);

-- Fast aggregates for GET /api/ratings/:steamId (Railway builds voters[] from raw rows or joins this view)
create or replace view public.player_rating_totals as
select
  target_steam_id,
  count(*) filter (where rating_type = 'love')::integer as love,
  count(*) filter (where rating_type = 'funny')::integer as funny,
  count(*) filter (where rating_type = 'cool')::integer as cool,
  count(*) filter (where rating_type = 'shitty')::integer as shitty,
  count(*) filter (where rating_type = 'gay')::integer as gay
from public.player_rating_votes
group by target_steam_id;

alter table public.player_rating_votes enable row level security;

-- No policies: anon/authenticated cannot read/write. Railway service_role bypasses RLS.
-- If you later need read-only public leaderboards, add SELECT policies on the view or a safe RPC.
