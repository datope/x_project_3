-- Allow the extended onboarding flow to persist taxi steps.
-- Safe to run multiple times in Supabase SQL editor.

alter table public.player_stats
  drop constraint if exists player_stats_onb_range;

alter table public.player_stats
  add constraint player_stats_onb_range check (onb between 0 and 5);

comment on column public.player_stats.onb is
  'Onboarding progress: 0 spawn LADA, 1 tune LADA, 2 finish dragstrip, 3 become taxi driver, 4 complete first taxi fare, 5 completed.';
