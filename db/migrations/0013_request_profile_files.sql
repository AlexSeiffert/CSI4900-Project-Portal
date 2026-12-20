alter table public.inquiries drop constraint inquiries_message_check;

create table public.student_files (
  id uuid primary key default gen_random_uuid(),
  student_id uuid not null references public.student_profiles(user_id) on delete cascade,
  kind public.attachment_kind not null,
  storage_path text not null unique,
  mime_type text not null check (mime_type = 'application/pdf'),
  size_bytes integer not null check (size_bytes between 1 and 2097152),
  created_at timestamptz not null default now(),
  unique (student_id, kind),
  check (storage_path like student_id::text || '/profile/' || kind::text || '-%.pdf')
);

create function public.can_read_student_file(p_student_id uuid)
returns boolean language sql stable security definer set search_path = public as $$
  select (p_student_id = auth.uid() and public.current_user_role() = 'student') or (
    public.current_user_role() = 'supervisor' and exists (
      select 1 from public.inquiries i join public.inquiry_members m on m.inquiry_id = i.id
      where m.student_id = p_student_id and i.supervisor_id = auth.uid() and i.status <> 'draft'
    )
  );
$$;

alter table public.student_files enable row level security;
create policy student_files_read on public.student_files for select to authenticated
  using (public.can_read_student_file(student_id));
create policy student_files_insert on public.student_files for insert to authenticated
  with check (student_id = auth.uid() and public.current_user_role() = 'student');
create policy student_files_update on public.student_files for update to authenticated
  using (student_id = auth.uid() and public.current_user_role() = 'student')
  with check (student_id = auth.uid() and public.current_user_role() = 'student');
create policy student_files_delete on public.student_files for delete to authenticated
  using (student_id = auth.uid() and public.current_user_role() = 'student');
grant select, insert, update, delete on public.student_files to authenticated;

create function public.can_read_legacy_attachment(p_inquiry_id uuid, p_student_id uuid)
returns boolean language sql stable security definer set search_path = public as $$
  select (p_student_id = auth.uid() and public.current_user_role() = 'student') or (
    public.current_user_role() = 'supervisor' and exists (
      select 1 from public.inquiries i join public.inquiry_members m on m.inquiry_id = i.id
      where i.id = p_inquiry_id and i.supervisor_id = auth.uid() and i.status <> 'draft' and m.student_id = p_student_id
    )
  );
$$;

drop policy inquiry_attachments_select_involved on public.inquiry_attachments;
drop policy inquiry_attachments_admin_full_access on public.inquiry_attachments;
drop policy inquiry_attachments_insert_own on public.inquiry_attachments;
create policy inquiry_attachments_read_private on public.inquiry_attachments for select to authenticated
  using (public.can_read_legacy_attachment(inquiry_id, student_id));

drop policy inquiry_attachments_files_upload on storage.objects;
drop policy inquiry_attachments_files_read on storage.objects;
drop policy inquiry_attachments_files_admin_full_access on storage.objects;
create policy profile_files_upload on storage.objects for insert to authenticated
  with check (bucket_id = 'inquiry-attachments' and public.current_user_role() = 'student'
    and (storage.foldername(name))[1] = auth.uid()::text and (storage.foldername(name))[2] = 'profile');
create policy student_documents_read on storage.objects for select to authenticated
  using (bucket_id = 'inquiry-attachments' and (
    exists (select 1 from public.student_files f where f.storage_path = name and public.can_read_student_file(f.student_id))
    or exists (select 1 from public.inquiry_attachments a where a.storage_path = name and public.can_read_legacy_attachment(a.inquiry_id, a.student_id))
  ));

drop policy inquiries_insert_own on public.inquiries;
create policy inquiries_insert_own on public.inquiries for insert to authenticated with check (
  student_id = auth.uid() and public.current_user_role() = 'student' and status = 'draft'
  and exists (select 1 from public.supervisor_profiles s where s.user_id = inquiries.supervisor_id and s.accepting_inquiries)
  and (project_id is null or exists (
    select 1 from public.projects p where p.id = inquiries.project_id and p.supervisor_id = inquiries.supervisor_id and p.status = 'available'
  ))
);

create or replace function public.limit_inquiry_updates()
returns trigger
language plpgsql
security definer
set search_path = public
as $$
declare
  pending int;
  accepted int;
begin
  if auth.uid() is null or public.current_user_role() = 'admin' then
    return new;
  end if;

  if (new.student_id, new.supervisor_id, new.created_at)
       is distinct from (old.student_id, old.supervisor_id, old.created_at)
     or (new.project_id is not null and new.project_id is distinct from old.project_id) then
    raise exception 'only the status of an inquiry can be changed' using errcode = '42501';
  end if;

  if new.message is distinct from old.message and not (
    old.status = 'draft' and new.status = 'draft' and old.student_id = auth.uid()
  ) then
    raise exception 'only the creator can edit an unsent message' using errcode = '42501';
  end if;

  if new.status is not distinct from old.status then
    return new;
  end if;

  select count(*) filter (where response = 'pending'), count(*) filter (where response = 'accepted')
    into pending, accepted
  from public.inquiry_members where inquiry_id = new.id;

  if old.supervisor_id = auth.uid() then
    if (old.status = 'sent' and new.status = 'offered') or new.status = 'closed' then
      return new;
    end if;
  elsif exists (select 1 from public.inquiry_members where inquiry_id = new.id and student_id = auth.uid()) then
    if (old.status = 'draft' and new.status = 'sent')
       or (old.status = 'offered' and new.status = 'matched' and pending = 0 and accepted > 0)
       or (old.status = 'offered' and new.status = 'closed' and pending = 0 and accepted = 0) then
      return new;
    end if;
  end if;

  raise exception 'an inquiry cannot go from % to % here', old.status, new.status using errcode = '42501';
end;
$$;
