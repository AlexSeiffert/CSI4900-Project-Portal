begin;
select no_plan();
insert into auth.users(id,email,raw_user_meta_data) values
 ('00000000-0000-0000-0000-000000000aa1','register-student@test.dev','{"role":"student"}'),
 ('00000000-0000-0000-0000-000000000bb1','register-supervisor@test.dev','{"role":"supervisor"}');
insert into storage.objects(bucket_id,name,metadata) values
 ('inquiry-attachments','00000000-0000-0000-0000-000000000aa1/profile/resume-11111111111111111111111111111111.pdf','{"mimetype":"application/pdf","size":100}'),
 ('inquiry-attachments','00000000-0000-0000-0000-000000000aa1/profile/resume-22222222222222222222222222222222.pdf','{"mimetype":"application/pdf","size":200}'),
 ('inquiry-attachments','00000000-0000-0000-0000-000000000aa1/profile/resume-33333333333333333333333333333333.pdf','{"mimetype":"text/plain","size":100}');
set local role authenticated;
set local request.jwt.claims = '{"sub":"00000000-0000-0000-0000-000000000aa1","role":"authenticated"}';
select is((select count(*)::int from storage.objects),0,'unregistered objects remain unreadable');
select is((select size_bytes from public.register_student_file('00000000-0000-0000-0000-000000000aa1/profile/resume-11111111111111111111111111111111.pdf','resume','application/pdf',100)),100,'registered metadata matches uploaded object');
select throws_ok($$select * from public.register_student_file('00000000-0000-0000-0000-000000000aa1/profile/resume-44444444444444444444444444444444.pdf','resume','application/pdf',100)$$,'23514',null,'missing object rejected');
select throws_ok($$select * from public.register_student_file('00000000-0000-0000-0000-000000000aa1/profile/resume-22222222222222222222222222222222.pdf','resume','application/pdf',100)$$,'23514',null,'incorrect size rejected');
select throws_ok($$select * from public.register_student_file('00000000-0000-0000-0000-000000000aa1/profile/resume-33333333333333333333333333333333.pdf','resume','application/pdf',100)$$,'23514',null,'incorrect object MIME type rejected');
select is((select size_bytes from public.student_files),100,'failed replacement preserves previous document');
create temporary table original_id as select id from public.student_files;
select is((select size_bytes from public.register_student_file('00000000-0000-0000-0000-000000000aa1/profile/resume-22222222222222222222222222222222.pdf','resume','application/pdf',200)),200,'replacement succeeds');
select is((select id from public.student_files),(select id from original_id),'replacement preserves file identity');
select is((select count(*)::int from public.student_files),1,'replacement preserves one current file');
select is((select count(*)::int from storage.objects),1,'only current document is readable');
select throws_ok($$select * from public.register_student_file('00000000-0000-0000-0000-000000000bb1/profile/resume-11111111111111111111111111111111.pdf','resume','application/pdf',100)$$,'23514',null,'another owner path is rejected');
set local request.jwt.claims = '{"sub":"00000000-0000-0000-0000-000000000bb1","role":"authenticated"}';
select throws_ok($$select * from public.register_student_file('00000000-0000-0000-0000-000000000aa1/profile/resume-11111111111111111111111111111111.pdf','resume','application/pdf',100)$$,'42501',null,'supervisors cannot register files');
select * from finish();
rollback;
