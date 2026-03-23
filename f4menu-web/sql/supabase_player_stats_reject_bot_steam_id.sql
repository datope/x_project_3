-- s&box bot placeholder (STEAM_0:0:0) — not a valid Steam64 account; reject at DB level.
-- Run once on Supabase (SQL editor) after public.player_stats exists.

delete from public.player_stats
where steam_id = '90071996842377216';

alter table public.player_stats
  drop constraint if exists player_stats_steam_id_not_bot_sentinel;

alter table public.player_stats
  add constraint player_stats_steam_id_not_bot_sentinel
  check (steam_id <> '90071996842377216');
