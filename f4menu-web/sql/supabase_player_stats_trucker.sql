-- Trucker stats: delivered cargo, job success/fail counts, total earnings.
-- Run once in Supabase SQL Editor if column is missing.

alter table public.player_stats
  add column if not exists trucker_stats jsonb not null default '{}'::jsonb;

comment on column public.player_stats.trucker_stats is
  'Trucker stats: { DeliveredCargo, SuccessfulJobs, FailedJobs, TotalEarned } merged by game POST /api/player-stats/:steamId/trucker-job';
