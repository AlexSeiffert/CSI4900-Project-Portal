begin;
select no_plan();
insert into auth.users (id, email, raw_user_meta_data) values
  ('00000000-0000-0000-0000-0000000000a1', 's1@t.dev', '{"role":"student"}'),
  ('00000000-0000-0000-0000-0000000000a2', 's2@t.dev', '{"role":"student"}'),
  ('00000000-0000-0000-0000-0000000000a3', 's3@t.dev', '{"role":"student"}'),
  ('00000000-0000-0000-0000-0000000000b1', 'p1@t.dev', '{"role":"supervisor"}'),
  ('00000000-0000-0000-0000-0000000000b2', 'p2@t.dev', '{"role":"supervisor"}'),
  ('00000000-0000-0000-0000-0000000000c1', 'admin@t.dev', '{"role":"admin"}');
insert into public.inquiries (id, student_id, supervisor_id) values ('00000000-0000-0000-0000-0000000000e1', '00000000-0000-0000-0000-0000000000a1', '00000000-0000-0000-0000-0000000000b1');
insert into public.inquiry_members (inquiry_id, student_id) values ('00000000-0000-0000-0000-0000000000e1', '00000000-0000-0000-0000-0000000000a1'), ('00000000-0000-0000-0000-0000000000e1', '00000000-0000-0000-0000-0000000000a2');
insert into public.inquiry_attachments (inquiry_id, student_id, kind, storage_path, mime_type, size_bytes) values ('00000000-0000-0000-0000-0000000000e1', '00000000-0000-0000-0000-0000000000a1', 'resume', '00000000-0000-0000-0000-0000000000a1/00000000-0000-0000-0000-0000000000e1/file.pdf', 'application/pdf', 100);
insert into storage.objects(bucket_id, name) values ('inquiry-attachments', '00000000-0000-0000-0000-0000000000a1/00000000-0000-0000-0000-0000000000e1/file.pdf');
insert into public.inquiry_attachments (inquiry_id, student_id, kind, storage_path, mime_type, size_bytes) values ('00000000-0000-0000-0000-0000000000e1', '00000000-0000-0000-0000-0000000000a2', 'transcript', '00000000-0000-0000-0000-0000000000a2/00000000-0000-0000-0000-0000000000e1/file.pdf', 'application/pdf', 100);
insert into storage.objects(bucket_id, name) values ('inquiry-attachments', '00000000-0000-0000-0000-0000000000a2/00000000-0000-0000-0000-0000000000e1/file.pdf');
reset role;
set local role authenticated;
set local request.jwt.claims = '{"sub":"00000000-0000-0000-0000-0000000000a1","role":"authenticated"}';
select is((select count(*)::int from public.inquiry_attachments ), 1, 'a student sees only their own legacy metadata');
select is((select count(*)::int from storage.objects where bucket_id = 'inquiry-attachments'), 1, 'a student sees only their own legacy PDF');
select throws_ok($$ insert into public.inquiry_attachments (inquiry_id, student_id, kind, storage_path, mime_type, size_bytes) values ('00000000-0000-0000-0000-0000000000e1', '00000000-0000-0000-0000-0000000000a1', 'resume', '00000000-0000-0000-0000-0000000000a1/00000000-0000-0000-0000-0000000000e1/new.pdf', 'application/pdf', 100) $$, '42501', null, 'new inquiry attachments are disabled');
select throws_ok($$ insert into storage.objects(bucket_id,name) values ('inquiry-attachments','00000000-0000-0000-0000-0000000000a1/00000000-0000-0000-0000-0000000000e1/new.pdf') $$, '42501', null, 'legacy storage uploads are disabled');
reset role;
set local role authenticated;
set local request.jwt.claims = '{"sub":"00000000-0000-0000-0000-0000000000b1","role":"authenticated"}';
select is((select count(*)::int from public.inquiry_attachments ), 0, 'supervisors cannot read draft legacy files');
reset role;
set local request.jwt.claims = '{}';
update public.inquiries set status = 'sent' where id = '00000000-0000-0000-0000-0000000000e1';
reset role;
set local role authenticated;
set local request.jwt.claims = '{"sub":"00000000-0000-0000-0000-0000000000a2","role":"authenticated"}';
select is((select count(*)::int from public.inquiry_attachments ), 1, 'partner sees only their own metadata');
select is((select count(*)::int from storage.objects where bucket_id = 'inquiry-attachments'), 1, 'partner sees only their own in storage');
reset role;
set local role authenticated;
set local request.jwt.claims = '{"sub":"00000000-0000-0000-0000-0000000000b1","role":"authenticated"}';
select is((select count(*)::int from public.inquiry_attachments ), 2, 'receiving supervisor sees group files metadata');
select is((select count(*)::int from storage.objects where bucket_id = 'inquiry-attachments'), 2, 'receiving supervisor sees group files in storage');
reset role;
set local role authenticated;
set local request.jwt.claims = '{"sub":"00000000-0000-0000-0000-0000000000b2","role":"authenticated"}';
select is((select count(*)::int from public.inquiry_attachments ), 0, 'unrelated supervisor sees no files metadata');
select is((select count(*)::int from storage.objects where bucket_id = 'inquiry-attachments'), 0, 'unrelated supervisor sees no files in storage');
reset role;
set local role authenticated;
set local request.jwt.claims = '{"sub":"00000000-0000-0000-0000-0000000000a3","role":"authenticated"}';
select is((select count(*)::int from public.inquiry_attachments ), 0, 'unrelated student sees no files metadata');
select is((select count(*)::int from storage.objects where bucket_id = 'inquiry-attachments'), 0, 'unrelated student sees no files in storage');
reset role;
set local role authenticated;
set local request.jwt.claims = '{"sub":"00000000-0000-0000-0000-0000000000c1","role":"authenticated"}';
select is((select count(*)::int from public.inquiry_attachments ), 0, 'administrator sees no files metadata');
select is((select count(*)::int from storage.objects where bucket_id = 'inquiry-attachments'), 0, 'administrator sees no files in storage');
reset role;
delete from public.inquiry_members where inquiry_id = '00000000-0000-0000-0000-0000000000e1' and student_id = '00000000-0000-0000-0000-0000000000a2';
reset role;
set local role authenticated;
set local request.jwt.claims = '{"sub":"00000000-0000-0000-0000-0000000000b1","role":"authenticated"}';
select is((select count(*)::int from public.inquiry_attachments ), 1, 'leaving removes legacy attachment access');
select is((select count(*)::int from storage.objects where bucket_id = 'inquiry-attachments'), 1, 'leaving removes legacy storage access');
reset role;
select * from finish();
rollback;
