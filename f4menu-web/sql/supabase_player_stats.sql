create table if not exists public.player_stats (
  steam_id text primary key not null check (steam_id <> '90071996842377216'),
  total_time double precision not null default 0,
  max_speed_kmh double precision not null default 0,
  money bigint not null default 5000,
  onb integer not null default 0 check (onb between 0 and 3),
  soundcloud_playlist_url text null,
  updated_at bigint not null default (extract(epoch from now())::bigint)
);

create index if not exists player_stats_updated_at_idx on public.player_stats (updated_at desc);

alter table public.player_stats enable row level security;

-- Optional: also run sql/supabase_player_stats_vehicle_cloud.sql (idempotent adds).
alter table public.player_stats
  add column if not exists vehicle_tunes jsonb not null default '{}'::jsonb;
alter table public.player_stats
  add column if not exists vehicle_tune_presets jsonb not null default '[]'::jsonb;
alter table public.player_stats
  add column if not exists vehicle_dragy jsonb not null default '{}'::jsonb;
