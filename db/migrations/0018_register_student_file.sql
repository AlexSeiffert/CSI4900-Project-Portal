create function public.register_student_file(p_storage_path text, p_kind public.attachment_kind, p_mime_type text, p_size_bytes integer)
returns setof public.student_files
language plpgsql security definer set search_path = pg_catalog, public
as $$
declare
  caller uuid := auth.uid();
  object_metadata jsonb;
  prefix text;
begin
  if caller is null or public.current_user_role() is distinct from 'student' then
    raise exception 'Only students can register profile files' using errcode = '42501';
  end if;
  prefix := caller::text || '/profile/' || p_kind::text || '-';
  if p_kind is null or p_storage_path is null or p_storage_path !~ ('^' || prefix || '[0-9a-f]{32}\.pdf$')
    or p_mime_type is distinct from 'application/pdf' or p_size_bytes is null or p_size_bytes not between 1 and 2097152 then
    raise exception 'Invalid profile PDF' using errcode = '23514';
  end if;
  select metadata into object_metadata from storage.objects
    where bucket_id = 'inquiry-attachments' and name = p_storage_path for share;
  if not found or object_metadata->>'mimetype' is distinct from 'application/pdf'
    or object_metadata->>'size' is distinct from p_size_bytes::text then
    raise exception 'Upload a matching PDF before registering it' using errcode = '23514';
  end if;
  return query insert into public.student_files (student_id, kind, storage_path, mime_type, size_bytes)
    values (caller, p_kind, p_storage_path, p_mime_type, p_size_bytes)
    on conflict (student_id, kind) do update set storage_path = excluded.storage_path,
      mime_type = excluded.mime_type, size_bytes = excluded.size_bytes, created_at = now()
    returning *;
end;
$$;
revoke all on function public.register_student_file(text, public.attachment_kind, text, integer) from public, anon;
grant execute on function public.register_student_file(text, public.attachment_kind, text, integer) to authenticated;
