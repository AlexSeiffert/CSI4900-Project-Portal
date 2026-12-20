begin;
select no_plan();

insert into auth.users(id, email, raw_user_meta_data) values
 ('60000000-0000-0000-0000-000000000001', 'decline-creator@test.dev', '{"role":"student"}'),
 ('60000000-0000-0000-0000-000000000002', 'decline-partner@test.dev', '{"role":"student"}'),
 ('60000000-0000-0000-0000-000000000003', 'decline-supervisor@test.dev', '{"role":"supervisor"}');
insert into public.inquiries(id, student_id, supervisor_id, status) values
 ('60000000-0000-0000-0000-000000000004', '60000000-0000-0000-0000-000000000001', '60000000-0000-0000-0000-000000000003', 'offered');
insert into public.inquiry_members(inquiry_id, student_id) values
 ('60000000-0000-0000-0000-000000000004', '60000000-0000-0000-0000-000000000001'),
 ('60000000-0000-0000-0000-000000000004', '60000000-0000-0000-0000-000000000002');

set local role authenticated;
set local request.jwt.claims = '{"sub":"60000000-0000-0000-0000-000000000002","role":"authenticated"}';
select throws_ok($$delete from public.inquiry_members where inquiry_id = '60000000-0000-0000-0000-000000000004' and student_id = auth.uid()$$, '42501', null, 'pending members must answer an offer before leaving');
select is((select count(*)::int from public.inquiry_members where inquiry_id = '60000000-0000-0000-0000-000000000004'), 2, 'rejected deletion preserves the group');
select is(public.respond_to_inquiry_with_status('60000000-0000-0000-0000-000000000004', false)::text, 'offered', 'declining partner receives the outcome after leaving');
select is((select count(*)::int from public.inquiries), 0, 'declining partner no longer has inquiry read access');
select throws_ok($$select public.respond_to_inquiry_with_status('60000000-0000-0000-0000-000000000004', false)$$, '23505', null, 'an outsider cannot use the result wrapper to read outcomes');
reset role;
set local role authenticated;
set local request.jwt.claims = '{"sub":"60000000-0000-0000-0000-000000000001","role":"authenticated"}';
select is(public.respond_to_inquiry_with_status('60000000-0000-0000-0000-000000000004', false)::text, 'closed', 'last decline receives the closed outcome');
reset role;
set local role anon;
select throws_ok($$select public.respond_to_inquiry_with_status('60000000-0000-0000-0000-000000000004', false)$$, '42501', null, 'anonymous callers cannot answer or read outcomes');
select * from finish();
rollback;
