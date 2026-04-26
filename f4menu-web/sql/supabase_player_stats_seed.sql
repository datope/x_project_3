create table if not exists public.player_stats (
  steam_id text primary key not null check (steam_id <> '90071996842377216'),
  total_time double precision not null default 0,
  max_speed_kmh double precision not null default 0,
  money bigint not null default 5000,
  onb integer not null default 0 check (onb between 0 and 3),
  soundcloud_playlist_url text null,
  updated_at bigint not null default (extract(epoch from now())::bigint)
);

create index if not exists player_stats_updated_at_idx on public.player_stats (updated_at desc);

alter table public.player_stats enable row level security;

insert into public.player_stats (steam_id, total_time, max_speed_kmh, money, onb, updated_at)
values
  ('76561197999199044', 30.000496, 0, 5000, 3, extract(epoch from now())::bigint),
  ('76561198089429852', 566.77057, 128, 5001, 3, extract(epoch from now())::bigint),
  ('76561198146628824', 447.29272, 0, 5000, 3, extract(epoch from now())::bigint),
  ('76561198729323124', 4311.384, 10, 5000, 3, extract(epoch from now())::bigint)
on conflict (steam_id) do update set
  total_time = excluded.total_time,
  max_speed_kmh = excluded.max_speed_kmh,
  money = excluded.money,
  onb = excluded.onb,
  updated_at = excluded.updated_at;
