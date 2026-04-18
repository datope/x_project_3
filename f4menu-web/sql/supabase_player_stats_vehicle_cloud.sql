-- Per-player JSON: vehicle id -> tune (WheelTune-style fields) and dragy best times.
-- Run once in Supabase SQL Editor after public.player_stats exists.

alter table public.player_stats
  add column if not exists vehicle_tunes jsonb not null default '{}'::jsonb;

alter table public.player_stats
  add column if not exists vehicle_dragy jsonb not null default '{}'::jsonb;

comment on column public.player_stats.vehicle_tunes is
  'Per-vehicle suspension and powertrain tune: { "lada2108": { "springStiffness": ..., "maxPowerKw": ... }, ... }';

comment on column public.player_stats.vehicle_dragy is
  'Per-vehicle Dragy PB (seconds): { "lada2108": { "0_60": 2.03, "0_100": 4.15, "0_400": 8.76, "0_500": 10.92 }, ... }';

create index if not exists player_stats_vehicle_tunes_gin
  on public.player_stats using gin (vehicle_tunes jsonb_path_ops);

create index if not exists player_stats_vehicle_dragy_gin
  on public.player_stats using gin (vehicle_dragy jsonb_path_ops);
