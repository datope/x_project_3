-- Drag race JSON column on player_stats (single run in Supabase SQL Editor).
-- Safe to re-run: IF NOT EXISTS on column and index.

-- Best total per drag record id + distance splits + car:
-- { "drag_main_1_4": { "TotalSeconds", "Splits", "DistanceKey", "VehicleId" } }.
alter table public.player_stats
  add column if not exists drag_records jsonb not null default '{}'::jsonb;

comment on column public.player_stats.drag_records is
  'Per-drag PB: { "drag_main_1_4": { "TotalSeconds", "Splits", "DistanceKey", "VehicleId" } } — server keeps minimum TotalSeconds';

create index if not exists player_stats_drag_records_gin
  on public.player_stats using gin (drag_records jsonb_path_ops);
