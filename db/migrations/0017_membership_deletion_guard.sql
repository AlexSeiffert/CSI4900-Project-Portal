create or replace function public.check_inquiry_membership()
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
