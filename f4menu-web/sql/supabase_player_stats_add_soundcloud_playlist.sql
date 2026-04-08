-- Run once in Supabase SQL Editor after public.player_stats exists.
-- Stores default SoundCloud playlist URL chosen in F4 menu (same pipeline as time/speed/money).

alter table public.player_stats
  add column if not exists soundcloud_playlist_url text null;

comment on column public.player_stats.soundcloud_playlist_url is 'SoundCloud playlist/embed URL from F4 settings; merged from game POST /api/player-stats';
