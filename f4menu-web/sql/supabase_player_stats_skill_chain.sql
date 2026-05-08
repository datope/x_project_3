-- Skill Chain PB JSON column on player_stats (single run in Supabase SQL Editor).
-- Safe to re-run: IF NOT EXISTS on column and index.

-- Highest completed skill chain per player:
-- { "Score", "Multiplier", "EventsCount", "Money", "VehicleId" }.
alter table public.player_stats
  add column if not exists skill_chain_record jsonb not null default '{}'::jsonb;

comment on column public.player_stats.skill_chain_record is
  'Best completed skill chain: { "Score", "Multiplier", "EventsCount", "Money", "VehicleId" } - server keeps maximum Score';

create index if not exists player_stats_skill_chain_record_gin
  on public.player_stats using gin (skill_chain_record jsonb_path_ops);
