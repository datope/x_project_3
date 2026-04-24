-- Add speedtrap_records JSON column to track player's max speed per speedtrap id
-- Run this in your Supabase SQL Editor

alter table public.player_stats
  add column if not exists speedtrap_records jsonb not null default '{}'::jsonb;

comment on column public.player_stats.speedtrap_records is
  'Per-speedtrap PB: { "trap_1": { "SpeedKmh", "VehicleId" } } — legacy values may be plain numbers; server normalizes to objects';

create index if not exists player_stats_speedtrap_records_gin
  on public.player_stats using gin (speedtrap_records jsonb_path_ops);
