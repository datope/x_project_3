-- Speedtrap + time-trial JSON columns on player_stats (single run in Supabase SQL Editor).
-- Requires public.player_stats (see supabase_player_stats.sql / seed).
-- Safe to re-run: IF NOT EXISTS on columns and indexes.

-- Max speed per trap id; values are either legacy number (km/h) or { "SpeedKmh", "VehicleId" }.
alter table public.player_stats
  add column if not exists speedtrap_records jsonb not null default '{}'::jsonb;

comment on column public.player_stats.speedtrap_records is
  'Per-speedtrap PB: { "trap_1": { "SpeedKmh", "VehicleId" } } — legacy plain numbers allowed; API normalizes';

create index if not exists player_stats_speedtrap_records_gin
  on public.player_stats using gin (speedtrap_records jsonb_path_ops);

-- Best total per trial id + splits + car: { "tt_1": { "TotalSeconds", "Splits", "VehicleId" } }.
alter table public.player_stats
  add column if not exists time_trial_records jsonb not null default '{}'::jsonb;

comment on column public.player_stats.time_trial_records is
  'Per time-trial id: best TotalSeconds (min), Splits[], VehicleId (e.g. lada2107)';

create index if not exists player_stats_time_trial_records_gin
  on public.player_stats using gin (time_trial_records jsonb_path_ops);
