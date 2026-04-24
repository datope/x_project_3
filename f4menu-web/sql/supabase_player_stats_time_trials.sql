-- Time trial PBs: per-trial total time (seconds) + cumulative splits (JSON array).
-- Run once in Supabase SQL Editor after public.player_stats exists.

alter table public.player_stats
  add column if not exists time_trial_records jsonb not null default '{}'::jsonb;

comment on column public.player_stats.time_trial_records is
  'Per time-trial id: { "tt_1": { "TotalSeconds", "Splits", "VehicleId" (e.g. lada2107) } } — server keeps minimum TotalSeconds';

create index if not exists player_stats_time_trial_records_gin
  on public.player_stats using gin (time_trial_records jsonb_path_ops);
