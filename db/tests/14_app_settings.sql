begin;
select plan(10);

insert into auth.users (id, email, raw_user_meta_data) values
  ('00000000-0000-0000-0000-0000000000a1', 's1@t.dev', '{"role":"student"}'),
  ('00000000-0000-0000-0000-0000000000a2', 's2@t.dev', '{"role":"student"}'),
  ('00000000-0000-0000-0000-0000000000a3', 's3@t.dev', '{"role":"student"}'),
  ('00000000-0000-0000-0000-0000000000a4', 's4@t.dev', '{"role":"student"}'),
  ('00000000-0000-0000-0000-0000000000b1', 'p1@t.dev', '{"role":"supervisor"}'),
  ('00000000-0000-0000-0000-0000000000c1', 'adm@t.dev', '{"role":"admin"}');
insert into public.inquiries (id, student_id, supervisor_id) values ('00000000-0000-0000-0000-0000000000e1', '00000000-0000-0000-0000-0000000000a1', '00000000-0000-0000-0000-0000000000b1');
insert into public.inquiry_members (inquiry_id, student_id) values ('00000000-0000-0000-0000-0000000000e1', '00000000-0000-0000-0000-0000000000a1');

select is((select max_group_size from public.app_settings), 3, 'the group size starts at 3');
select throws_ok($$ insert into public.app_settings (id) values (2) $$, '23514', null, 'there can only be one settings row');
select throws_ok($$ update public.app_settings set max_group_size = 0 $$, '23514', null, 'a group size below 1 is rejected');
select throws_ok($$ update public.app_settings set max_group_size = 11 $$, '23514', null, 'a group size above 10 is rejected');

set local role authenticated;
set local request.jwt.claims = '{"sub":"00000000-0000-0000-0000-0000000000a1","role":"authenticated"}';
select is((select max_group_size from public.app_settings), 3, 'a student can read the settings');
update public.app_settings set max_group_size = 5;
reset role;
select is((select max_group_size from public.app_settings), 3, 'a student cannot change them');

set local role authenticated;
set local request.jwt.claims = '{"sub":"00000000-0000-0000-0000-0000000000b1","role":"authenticated"}';
update public.app_settings set max_group_size = 5;
reset role;
select is((select max_group_size from public.app_settings), 3, 'a supervisor cannot change them');

set local role authenticated;
set local request.jwt.claims = '{"sub":"00000000-0000-0000-0000-0000000000c1","role":"authenticated"}';
update public.app_settings set max_group_size = 2;
reset role;
select is((select max_group_size from public.app_settings), 2, 'an admin can change them');

insert into public.inquiry_members (inquiry_id, student_id) values ('00000000-0000-0000-0000-0000000000e1', '00000000-0000-0000-0000-0000000000a2');
select throws_ok($$ insert into public.inquiry_members (inquiry_id, student_id) values ('00000000-0000-0000-0000-0000000000e1', '00000000-0000-0000-0000-0000000000a3') $$, '23514', null, 'a lower limit stops a third member');

update public.app_settings set max_group_size = 4;
insert into public.inquiry_members (inquiry_id, student_id) values ('00000000-0000-0000-0000-0000000000e1', '00000000-0000-0000-0000-0000000000a3'), ('00000000-0000-0000-0000-0000000000e1', '00000000-0000-0000-0000-0000000000a4');
select is((select count(*)::int from public.inquiry_members where inquiry_id = '00000000-0000-0000-0000-0000000000e1'), 4, 'a higher limit allows a larger group');

select * from finish();
rollback;
