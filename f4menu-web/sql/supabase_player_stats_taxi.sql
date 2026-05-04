-- Taxi stats: trips, total earnings, average passenger rating.
-- Run once in Supabase SQL Editor if column is missing.

alter table public.player_stats
  add column if not exists taxi_stats jsonb not null default '{}'::jsonb;

comment on column public.player_stats.taxi_stats is
  'Taxi stats: { Trips, TotalEarned, AverageRating } merged by game POST /api/player-stats/:steamId/taxi-ride';
