-- Per-Steam bans for hosting checks (game hits Railway /api/player-bans/**).
-- banned_until IS NULL means permanent. Expired rows may be deleted by GET status.

create table if not exists public.player_bans (
  steam_id text not null primary key
    check (steam_id <> '90071996842377216'),
  banned_from timestamptz not null default now(),
  banned_until timestamptz null,
  reason text not null default '',
  updated_at timestamptz not null default now()
);

create index if not exists player_bans_until_idx
  on public.player_bans (banned_until);

alter table public.player_bans enable row level security;

-- No policies: anon/authenticated cannot read/write. Railway service_role bypasses RLS.
