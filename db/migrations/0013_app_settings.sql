create table public.app_settings (
  id int primary key default 1 check (id = 1),
  max_group_size int not null default 3 check (max_group_size between 1 and 10),
  updated_at timestamptz not null default now()
);

insert into public.app_settings (id) values (1);

create trigger app_settings_set_updated_at
  before update on public.app_settings
  for each row execute function public.set_updated_at();

alter table public.app_settings enable row level security;

create policy app_settings_select_all
  on public.app_settings
  for select
  to authenticated
  using (true);

create policy app_settings_admin_update
  on public.app_settings
  for update
  to authenticated
  using (public.current_user_role() = 'admin')
  with check (public.current_user_role() = 'admin');

create or replace function public.limit_inquiry_members()
returns trigger
language plpgsql
security definer
set search_path = public
as $$
begin
  perform 1 from public.inquiries where id = new.inquiry_id for update;
  if (select count(*) from public.inquiry_members where inquiry_id = new.inquiry_id)
     >= (select max_group_size from public.app_settings where id = 1) then
    raise exception 'an inquiry has reached the maximum group size' using errcode = '23514';
  end if;
  if new.response <> 'pending' and auth.uid() is not null and public.current_user_role() is distinct from 'admin' then
    raise exception 'a new member starts as pending' using errcode = '42501';
  end if;
  return new;
end;
$$;
