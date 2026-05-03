-- Onboarding progress for first-time players.
-- 0 = spawn LADA, 1 = tune LADA, 2 = finish dragstrip,
-- 3 = become taxi driver, 4 = complete first taxi fare, 5 = completed.
do $$
begin
  if not exists (
    select 1
    from information_schema.columns
    where table_schema = 'public'
      and table_name = 'player_stats'
      and column_name = 'onb'
  ) then
    alter table public.player_stats
      add column onb integer not null default 0;

    -- Existing rows are old players, so mark them completed once during migration.
    update public.player_stats
    set onb = 3;
  end if;
end $$;

alter table public.player_stats
  drop constraint if exists player_stats_onb_range;

alter table public.player_stats
  add constraint player_stats_onb_range check (onb between 0 and 5);

comment on column public.player_stats.onb is
  'Onboarding progress: 0 spawn LADA, 1 tune LADA, 2 finish dragstrip, 3 become taxi driver, 4 complete first taxi fare, 5 completed.';
