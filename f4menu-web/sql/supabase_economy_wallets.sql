-- Economy storage separate from player_stats.
-- Safe to run multiple times in Supabase SQL editor.

create table if not exists public.player_wallets (
  steam_id text primary key not null check (steam_id <> '90071996842377216'),
  balance bigint not null default 0,
  updated_at bigint not null default (extract(epoch from now())::bigint)
);

create table if not exists public.economy_transactions (
  transaction_id text primary key not null,
  steam_id text not null references public.player_wallets(steam_id) on delete cascade,
  delta bigint not null check (delta <> 0),
  source text not null,
  balance_after bigint not null,
  meta jsonb not null default '{}'::jsonb,
  created_at timestamptz not null default now()
);

create index if not exists player_wallets_balance_idx
  on public.player_wallets (balance desc);

create index if not exists economy_transactions_steam_id_created_at_idx
  on public.economy_transactions (steam_id, created_at desc);

alter table public.player_wallets enable row level security;
alter table public.economy_transactions enable row level security;

create or replace function public.apply_economy_transaction(
  p_transaction_id text,
  p_steam_id text,
  p_delta bigint,
  p_source text,
  p_meta jsonb default '{}'::jsonb
)
returns table (
  steam_id text,
  balance bigint,
  transaction_id text,
  applied boolean
)
language plpgsql
security definer
set search_path = public
as $$
declare
  existing economy_transactions%rowtype;
  next_balance bigint;
begin
  p_transaction_id := trim(coalesce(p_transaction_id, ''));
  p_steam_id := trim(coalesce(p_steam_id, ''));
  p_source := trim(coalesce(p_source, ''));
  p_meta := coalesce(p_meta, '{}'::jsonb);

  if p_transaction_id = '' then
    raise exception 'Missing transactionId';
  end if;
  if p_steam_id = '' or p_steam_id = '90071996842377216' then
    raise exception 'Invalid steamId';
  end if;
  if p_delta = 0 then
    raise exception 'Invalid delta';
  end if;
  if p_source = '' then
    raise exception 'Missing source';
  end if;

  select *
  into existing
  from public.economy_transactions
  where economy_transactions.transaction_id = p_transaction_id;

  if found then
    if existing.steam_id <> p_steam_id or existing.delta <> p_delta or existing.source <> p_source then
      raise exception 'Transaction id conflict';
    end if;

    return query
    select existing.steam_id, existing.balance_after, existing.transaction_id, false;
    return;
  end if;

  insert into public.player_wallets (steam_id, balance, updated_at)
  values (p_steam_id, 0, extract(epoch from now())::bigint)
  on conflict on constraint player_wallets_pkey do nothing;

  update public.player_wallets
  set balance = player_wallets.balance + p_delta,
      updated_at = extract(epoch from now())::bigint
  where player_wallets.steam_id = p_steam_id
  returning player_wallets.balance into next_balance;

  if next_balance < 0 then
    raise exception 'Insufficient funds';
  end if;

  insert into public.economy_transactions (transaction_id, steam_id, delta, source, balance_after, meta)
  values (p_transaction_id, p_steam_id, p_delta, p_source, next_balance, p_meta);

  return query
  select p_steam_id, next_balance, p_transaction_id, true;
end;
$$;

-- Money is no longer part of player_stats. Balances start at 0 for everyone.
insert into public.player_wallets (steam_id, balance, updated_at)
select steam_id, 0, extract(epoch from now())::bigint
from public.player_stats
where steam_id <> '90071996842377216'
on conflict (steam_id) do nothing;

alter table public.player_stats
  drop column if exists money;
