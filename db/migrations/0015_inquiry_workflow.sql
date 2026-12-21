do $$
begin
  if exists (select 1 from public.inquiry_members where response = 'accepted' group by student_id having count(*) > 1) then
    raise exception 'Conflicting historical acceptances: resolve students with multiple accepted inquiries before migrating';
  end if;
end;
$$;

alter table public.inquiries
  add column request_key uuid,
  add column sent_at timestamptz,
  add column sent_by_student_id uuid,
  add constraint inquiries_request_key_unique unique (student_id, request_key);

create table public.student_commitments (
  student_id uuid primary key references public.student_profiles(user_id) on delete cascade,
  inquiry_id uuid not null,
  accepted_at timestamptz default now()
);

insert into public.student_commitments (student_id, inquiry_id, accepted_at)
select m.student_id, m.inquiry_id, null
from public.inquiry_members m join public.inquiries i on i.id = m.inquiry_id
where m.response = 'accepted';

alter table public.student_commitments enable row level security;
revoke all on public.student_commitments from anon, authenticated;
grant select on public.student_commitments to authenticated;
create policy student_commitments_read on public.student_commitments for select to authenticated
  using (student_id = auth.uid() or public.current_user_role() = 'admin');

create function public.student_is_committed(p_student_id uuid)
returns boolean language sql stable security definer set search_path = public as $$
  select exists (select 1 from public.student_commitments where student_id = p_student_id);
$$;
revoke all on function public.student_is_committed(uuid) from public, anon;
grant execute on function public.student_is_committed(uuid) to authenticated;

drop policy inquiries_insert_own on public.inquiries;
create policy inquiries_insert_own on public.inquiries for insert to authenticated with check (
  student_id = auth.uid() and public.current_user_role() = 'student' and status = 'draft'
  and not public.student_is_committed(student_id)
  and sent_at is null and sent_by_student_id is null
  and exists (select 1 from public.supervisor_profiles s where s.user_id = inquiries.supervisor_id and s.accepting_inquiries)
  and (project_id is null or exists (
    select 1 from public.projects p where p.id = inquiries.project_id and p.supervisor_id = inquiries.supervisor_id and p.status = 'available'
  ))
);

create or replace function public.is_inquiry_supervisor(p_inquiry_id uuid)
returns boolean language sql security definer stable set search_path = public as $$
  select exists (select 1 from public.inquiries where id = p_inquiry_id and supervisor_id = auth.uid() and status <> 'draft');
$$;

drop policy inquiries_select_involved on public.inquiries;
create policy inquiries_select_involved on public.inquiries for select to authenticated
  using (student_id = auth.uid() or (supervisor_id = auth.uid() and status <> 'draft') or public.is_inquiry_member(id));
drop policy inquiries_update_involved on public.inquiries;
create policy inquiries_update_involved on public.inquiries for update to authenticated
  using ((supervisor_id = auth.uid() and status <> 'draft') or public.is_inquiry_member(id))
  with check ((supervisor_id = auth.uid() and status <> 'draft') or public.is_inquiry_member(id));

drop policy student_profiles_select_inquiring on public.student_profiles;
create policy student_profiles_select_inquiring on public.student_profiles for select to authenticated using (
  exists (select 1 from public.inquiry_members m where m.student_id = student_profiles.user_id
    and (public.is_inquiry_supervisor(m.inquiry_id) or public.is_inquiry_member(m.inquiry_id)))
  or exists (select 1 from public.inquiries i where i.student_id = student_profiles.user_id
    and ((i.supervisor_id = auth.uid() and i.status <> 'draft') or public.is_inquiry_member(i.id)))
);

create or replace function public.can_read_student_file(p_student_id uuid)
returns boolean language sql stable security definer set search_path = public as $$
  select (p_student_id = auth.uid() and public.current_user_role() = 'student') or (
    public.current_user_role() = 'supervisor' and exists (
      select 1 from public.inquiries i join public.inquiry_members m on m.inquiry_id = i.id
      where m.student_id = p_student_id and i.supervisor_id = auth.uid() and i.status in ('sent', 'offered', 'matched')
    )
  );
$$;
create or replace function public.can_read_legacy_attachment(p_inquiry_id uuid, p_student_id uuid)
returns boolean language sql stable security definer set search_path = public as $$
  select (p_student_id = auth.uid() and public.current_user_role() = 'student') or (
    public.current_user_role() = 'supervisor' and exists (
      select 1 from public.inquiries i join public.inquiry_members m on m.inquiry_id = i.id
      where i.id = p_inquiry_id and i.supervisor_id = auth.uid() and i.status in ('sent', 'offered', 'matched') and m.student_id = p_student_id
    )
  );
$$;

create function public.check_inquiry_membership()
returns trigger language plpgsql security definer set search_path = public as $$
begin
  if tg_op = 'INSERT' and public.student_is_committed(new.student_id) then
    raise exception 'This student has already accepted a project' using errcode = '23505';
  end if;
  if tg_op = 'DELETE' and old.response = 'accepted' and exists (select 1 from public.inquiries where id = old.inquiry_id) and exists (select 1 from public.student_profiles where user_id = old.student_id) then
    raise exception 'Acceptance is permanent' using errcode = '42501';
  end if;
  if tg_op = 'DELETE' and old.response = 'pending'
    and exists (select 1 from public.inquiries where id = old.inquiry_id and status not in ('draft', 'sent'))
    and exists (select 1 from public.student_profiles where user_id = old.student_id) then
    raise exception 'Answer the offer before leaving the request' using errcode = '42501';
  end if;
  if tg_op = 'DELETE' then return old; end if;
  return new;
end;
$$;
create trigger inquiry_members_commitment_guard before insert or delete on public.inquiry_members
  for each row execute function public.check_inquiry_membership();

create or replace function public.limit_inquiry_member_updates()
returns trigger language plpgsql security definer set search_path = public as $$
begin
  if old.response = 'accepted' then
    raise exception 'Acceptance is permanent' using errcode = '42501';
  end if;
  if (new.inquiry_id, new.student_id) is distinct from (old.inquiry_id, old.student_id) then
    raise exception 'Membership identity cannot change' using errcode = '42501';
  end if;
  if new.response = 'ineligible' and old.response = 'pending'
    and exists (select 1 from public.student_commitments c where c.student_id = new.student_id and c.inquiry_id <> new.inquiry_id)
    and exists (select 1 from public.inquiries where id = new.inquiry_id and status in ('sent', 'offered')) then
    return new;
  end if;
  if old.response <> 'pending' or new.response not in ('accepted', 'declined')
    or (select status from public.inquiries where id = new.inquiry_id) <> 'offered' then
    raise exception 'A member can only answer an open offer, once' using errcode = '42501';
  end if;
  if new.response = 'accepted' and public.student_is_committed(new.student_id) then
    raise exception 'This student has already accepted a project' using errcode = '23505';
  end if;
  return new;
end;
$$;

create function public.record_inquiry_acceptance()
returns trigger language plpgsql security definer set search_path = public as $$
begin
  if new.response = 'accepted' then
    insert into public.student_commitments (student_id, inquiry_id) values (new.student_id, new.inquiry_id);
    update public.inquiry_members m set response = 'ineligible'
    where m.student_id = new.student_id and m.inquiry_id <> new.inquiry_id and m.response = 'pending'
      and exists (select 1 from public.inquiries i where i.id = m.inquiry_id and i.status = 'offered');
    update public.inquiries i set status = case when exists (
      select 1 from public.inquiry_members m where m.inquiry_id = i.id and m.response = 'accepted'
    ) then 'matched'::public.inquiry_status else 'closed'::public.inquiry_status end
    where i.status = 'offered' and exists (
      select 1 from public.inquiry_members m where m.inquiry_id = i.id and m.student_id = new.student_id
    ) and not exists (select 1 from public.inquiry_members m where m.inquiry_id = i.id and m.response = 'pending');
  end if;
  return new;
end;
$$;
create trigger inquiry_members_record_acceptance after insert or update of response on public.inquiry_members
  for each row execute function public.record_inquiry_acceptance();

create or replace function public.limit_inquiry_updates()
returns trigger language plpgsql security definer set search_path = public as $$
declare pending int; accepted int;
begin
  if new.request_key is distinct from old.request_key then
    raise exception 'The request key cannot change' using errcode = '42501';
  end if;
  if old.status = 'draft' and new.status = 'sent' then
    new.sent_at := now();
    new.sent_by_student_id := auth.uid();
  elsif (new.sent_at, new.sent_by_student_id) is distinct from (old.sent_at, old.sent_by_student_id) then
    raise exception 'Sending confirmation cannot change' using errcode = '42501';
  end if;
  if auth.uid() is null or public.current_user_role() = 'admin' then return new; end if;
  if (new.student_id, new.supervisor_id, new.created_at) is distinct from (old.student_id, old.supervisor_id, old.created_at)
    or (new.project_id is not null and new.project_id is distinct from old.project_id) then
    raise exception 'The inquiry target cannot change' using errcode = '42501';
  end if;
  if new.message is distinct from old.message and not (old.status = 'draft' and new.status = 'draft' and old.student_id = auth.uid()) then
    raise exception 'Only the creator can edit an unsent message' using errcode = '42501';
  end if;
  if new.status is not distinct from old.status then return new; end if;
  if old.status = 'sent' and new.status = 'offered' then
    update public.inquiry_members m set response = 'ineligible'
    where m.inquiry_id = new.id and m.response = 'pending' and public.student_is_committed(m.student_id);
    if not exists (select 1 from public.inquiry_members where inquiry_id = new.id and response = 'pending') then
      raise exception 'No eligible students remain' using errcode = '23505';
    end if;
  end if;
  select count(*) filter (where response = 'pending'), count(*) filter (where response = 'accepted')
    into pending, accepted from public.inquiry_members where inquiry_id = new.id;
  if old.supervisor_id = auth.uid() and old.status <> 'draft' then
    if (old.status = 'sent' and new.status = 'offered') or new.status = 'closed' then return new; end if;
  elsif public.is_inquiry_member(new.id) then
    if (old.status = 'draft' and new.status = 'sent')
      or (old.status in ('sent', 'offered') and new.status = 'closed' and old.student_id = auth.uid() and accepted = 0)
      or (old.status = 'offered' and pending = 0 and new.status = case when accepted > 0 then 'matched'::public.inquiry_status else 'closed'::public.inquiry_status end)
      then return new; end if;
  end if;
  raise exception 'Invalid inquiry transition' using errcode = '42501';
end;
$$;

-- Group responses touch several inquiries, so workflow functions share one transaction lock.
create function public.confirm_inquiry_sent(p_inquiry_id uuid)
returns void language plpgsql security definer set search_path = public as $$
declare i public.inquiries;
begin
  perform pg_advisory_xact_lock(4900, 1);
  select * into i from public.inquiries where id = p_inquiry_id for update;
  if i.id is null or not coalesce(public.is_inquiry_member(i.id) or public.current_user_role() = 'admin', false) then
    raise exception 'Request not found' using errcode = '42501';
  end if;
  if i.status = 'draft' then update public.inquiries set status = 'sent' where id = i.id; end if;
end;
$$;

create function public.offer_inquiry(p_inquiry_id uuid)
returns void language plpgsql security definer set search_path = public as $$
declare i public.inquiries;
begin
  perform pg_advisory_xact_lock(4900, 1);
  select * into i from public.inquiries where id = p_inquiry_id for update;
  if i.id is null or i.status = 'draft' or not coalesce(i.supervisor_id = auth.uid() or public.current_user_role() = 'admin', false) then
    raise exception 'Request not found' using errcode = '42501';
  end if;
  if i.status <> 'sent' then raise exception 'Only sent inquiries can receive offers' using errcode = '23505'; end if;
  update public.inquiry_members m set response = 'ineligible' where m.inquiry_id = i.id and m.response = 'pending' and public.student_is_committed(m.student_id);
  if not exists (select 1 from public.inquiry_members where inquiry_id = i.id and response = 'pending') then
    raise exception 'No eligible students remain' using errcode = '23505';
  end if;
  update public.inquiries set status = 'offered' where id = i.id;
end;
$$;

create function public.respond_to_inquiry(p_inquiry_id uuid, p_accept boolean)
returns void language plpgsql security definer set search_path = public as $$
declare i public.inquiries; answer public.inquiry_response;
begin
  if p_accept is null then raise exception 'An answer is required' using errcode = '23514'; end if;
  perform pg_advisory_xact_lock(4900, 1);
  select * into i from public.inquiries where id = p_inquiry_id for update;
  select response into answer from public.inquiry_members where inquiry_id = i.id and student_id = auth.uid();
  if i.status is distinct from 'offered' or answer is distinct from 'pending' then
    raise exception 'The offer is no longer open for this student' using errcode = '23505';
  end if;
  update public.inquiry_members set response = case when p_accept then 'accepted'::public.inquiry_response else 'declined'::public.inquiry_response end
    where inquiry_id = i.id and student_id = auth.uid();
  if not exists (select 1 from public.inquiry_members where inquiry_id = i.id and response = 'pending') then
    update public.inquiries set status = case when exists (
      select 1 from public.inquiry_members where inquiry_id = i.id and response = 'accepted'
    ) then 'matched'::public.inquiry_status else 'closed'::public.inquiry_status end where id = i.id;
  end if;
  if not p_accept then delete from public.inquiry_members where inquiry_id = i.id and student_id = auth.uid(); end if;
end;
$$;

revoke all on function public.confirm_inquiry_sent(uuid), public.offer_inquiry(uuid), public.respond_to_inquiry(uuid, boolean) from public, anon;
grant execute on function public.confirm_inquiry_sent(uuid), public.offer_inquiry(uuid), public.respond_to_inquiry(uuid, boolean) to authenticated;

update public.inquiry_members m set response = 'ineligible'
where m.response = 'pending' and exists (
  select 1 from public.student_commitments c where c.student_id = m.student_id and c.inquiry_id <> m.inquiry_id
) and exists (select 1 from public.inquiries i where i.id = m.inquiry_id and i.status = 'offered');
update public.inquiries i set status = case when exists (
  select 1 from public.inquiry_members m where m.inquiry_id = i.id and m.response = 'accepted'
) then 'matched'::public.inquiry_status else 'closed'::public.inquiry_status end
where i.status = 'offered' and not exists (
  select 1 from public.inquiry_members m where m.inquiry_id = i.id and m.response = 'pending'
);

create function public.respond_to_inquiry_with_status(p_inquiry_id uuid, p_accept boolean)
returns public.inquiry_status
language plpgsql security definer set search_path = public as $$
declare result public.inquiry_status;
begin
  perform public.respond_to_inquiry(p_inquiry_id, p_accept);
  select status into result from public.inquiries where id = p_inquiry_id;
  return result;
end;
$$;

revoke all on function public.respond_to_inquiry_with_status(uuid, boolean) from public, anon;
grant execute on function public.respond_to_inquiry_with_status(uuid, boolean) to authenticated;

create function public.taken_project_ids()
returns setof uuid language sql stable security definer set search_path = public as $$
  select distinct i.project_id
  from public.inquiries i
  join public.inquiry_members m on m.inquiry_id = i.id
  where i.project_id is not null and m.response = 'accepted';
$$;
revoke all on function public.taken_project_ids() from public, anon;
grant execute on function public.taken_project_ids() to authenticated;

create function public.delete_project(p_project_id uuid)
returns void language plpgsql security definer set search_path = public as $$
declare p public.projects;
begin
  perform pg_advisory_xact_lock(4900, 1);
  select * into p from public.projects where id = p_project_id for update;
  if p.id is null or not coalesce(p.supervisor_id = auth.uid() or public.current_user_role() = 'admin', false) then
    raise exception 'Project not found' using errcode = '42501';
  end if;
  delete from public.student_commitments where inquiry_id in (select id from public.inquiries where project_id = p.id);
  delete from public.inquiries where project_id = p.id;
  delete from public.projects where id = p.id;
end;
$$;
revoke all on function public.delete_project(uuid) from public, anon;
grant execute on function public.delete_project(uuid) to authenticated;
