begin;
select no_plan();

insert into auth.users (id, email, raw_user_meta_data) values
  ('50000000-0000-0000-0000-000000000001', 'workflow-one@test.dev', '{"role":"student"}'),
  ('50000000-0000-0000-0000-000000000002', 'workflow-two@test.dev', '{"role":"student"}'),
  ('50000000-0000-0000-0000-000000000003', 'workflow-three@test.dev', '{"role":"student"}'),
  ('50000000-0000-0000-0000-000000000011', 'workflow-supervisor@test.dev', '{"role":"supervisor"}'),
  ('50000000-0000-0000-0000-000000000012', 'workflow-other@test.dev', '{"role":"supervisor"}');
insert into public.inquiries (id, student_id, supervisor_id, request_key) values
  ('50000000-0000-0000-0000-000000000021', '50000000-0000-0000-0000-000000000001', '50000000-0000-0000-0000-000000000011', '50000000-0000-0000-0000-000000000031'),
  ('50000000-0000-0000-0000-000000000022', '50000000-0000-0000-0000-000000000001', '50000000-0000-0000-0000-000000000012', null),
  ('50000000-0000-0000-0000-000000000023', '50000000-0000-0000-0000-000000000001', '50000000-0000-0000-0000-000000000012', null),
  ('50000000-0000-0000-0000-000000000024', '50000000-0000-0000-0000-000000000001', '50000000-0000-0000-0000-000000000011', null);
insert into public.inquiry_members (inquiry_id, student_id) values
  ('50000000-0000-0000-0000-000000000021', '50000000-0000-0000-0000-000000000001'),
  ('50000000-0000-0000-0000-000000000021', '50000000-0000-0000-0000-000000000002'),
  ('50000000-0000-0000-0000-000000000022', '50000000-0000-0000-0000-000000000001'),
  ('50000000-0000-0000-0000-000000000022', '50000000-0000-0000-0000-000000000003'),
  ('50000000-0000-0000-0000-000000000023', '50000000-0000-0000-0000-000000000001'),
  ('50000000-0000-0000-0000-000000000023', '50000000-0000-0000-0000-000000000003'),
  ('50000000-0000-0000-0000-000000000024', '50000000-0000-0000-0000-000000000001');

set local role authenticated;
set local request.jwt.claims = '{"sub":"50000000-0000-0000-0000-000000000011","role":"authenticated"}';
select is((select count(*)::int from public.inquiries), 0, 'supervisor cannot list drafts');
select is((select count(*)::int from public.inquiry_members), 0, 'supervisor cannot read draft members');
select is((select count(*)::int from public.inquiry_member_emails('50000000-0000-0000-0000-000000000021')), 0, 'draft emails remain private');
select throws_ok($$select public.offer_inquiry('50000000-0000-0000-0000-000000000021')$$, '42501', null, 'supervisor cannot offer draft');
with changed as (update public.inquiries set status = 'closed' where id = '50000000-0000-0000-0000-000000000021' returning id) select is(count(*)::int, 0, 'supervisor cannot close draft') from changed;
reset role;
set local role authenticated;
set local request.jwt.claims = '{"sub":"50000000-0000-0000-0000-000000000001","role":"authenticated"}';
select throws_ok($$insert into public.inquiries(student_id, supervisor_id, sent_at) values (auth.uid(), '50000000-0000-0000-0000-000000000011', now())$$, '42501', null, 'draft creation cannot forge confirmation metadata');
select public.confirm_inquiry_sent('50000000-0000-0000-0000-000000000021');
select public.confirm_inquiry_sent('50000000-0000-0000-0000-000000000021');
select ok((select sent_at is not null and sent_by_student_id = auth.uid() from public.inquiries where id = '50000000-0000-0000-0000-000000000021'), 'confirmation records sender and time');
select public.confirm_inquiry_sent('50000000-0000-0000-0000-000000000022');
select public.confirm_inquiry_sent('50000000-0000-0000-0000-000000000023');
select public.confirm_inquiry_sent('50000000-0000-0000-0000-000000000024');
select throws_ok($$update public.inquiries set sent_at = now() + interval '1 day' where id = '50000000-0000-0000-0000-000000000021'$$, '42501', null, 'confirmation metadata is immutable');
select throws_ok($$insert into public.inquiries(student_id, supervisor_id, request_key) values (auth.uid(), '50000000-0000-0000-0000-000000000011', '50000000-0000-0000-0000-000000000031')$$, '23505', null, 'creation keys are unique per creator');
reset role;
set local role authenticated;
set local request.jwt.claims = '{"sub":"50000000-0000-0000-0000-000000000011","role":"authenticated"}';
select public.offer_inquiry('50000000-0000-0000-0000-000000000021');
reset role;
set local role authenticated;
set local request.jwt.claims = '{"sub":"50000000-0000-0000-0000-000000000012","role":"authenticated"}';
select public.offer_inquiry('50000000-0000-0000-0000-000000000022');
reset role;
set local role authenticated;
set local request.jwt.claims = '{"sub":"50000000-0000-0000-0000-000000000001","role":"authenticated"}';
select public.respond_to_inquiry('50000000-0000-0000-0000-000000000021', true);
select ok(public.student_is_committed(auth.uid()), 'acceptance creates a permanent commitment');
select is((select response::text from public.inquiry_members where inquiry_id = '50000000-0000-0000-0000-000000000022' and student_id = auth.uid()), 'ineligible', 'other offer retains ineligible membership');
select is((select status::text from public.inquiries where id = '50000000-0000-0000-0000-000000000022'), 'offered', 'other eligible group member may still answer');
select throws_ok($$select public.respond_to_inquiry('50000000-0000-0000-0000-000000000022', true)$$, '23505', null, 'a committed student cannot accept another offer');
select throws_ok($$delete from public.inquiry_members where inquiry_id = '50000000-0000-0000-0000-000000000021' and student_id = auth.uid()$$, '42501', null, 'accepted membership cannot be deleted');
select throws_ok($$update public.inquiry_members set response = 'pending' where inquiry_id = '50000000-0000-0000-0000-000000000021' and student_id = auth.uid()$$, '42501', null, 'acceptance cannot be reset');
reset role;
set local role authenticated;
set local request.jwt.claims = '{"sub":"50000000-0000-0000-0000-000000000011","role":"authenticated"}';
update public.inquiries set status = 'closed' where id = '50000000-0000-0000-0000-000000000021';
select throws_ok($$select public.offer_inquiry('50000000-0000-0000-0000-000000000024')$$, '23505', null, 'an entirely committed group cannot receive an offer');
select ok(public.can_read_student_file('50000000-0000-0000-0000-000000000001'), 'another sent inquiry independently retains document access');
update public.inquiries set status = 'closed' where id = '50000000-0000-0000-0000-000000000024';
select ok(not public.can_read_student_file('50000000-0000-0000-0000-000000000001'), 'closing all qualifying inquiries revokes document access');
select ok(not public.can_read_legacy_attachment('50000000-0000-0000-0000-000000000021', '50000000-0000-0000-0000-000000000001'), 'closed legacy documents are inaccessible');
reset role;
set local role authenticated;
set local request.jwt.claims = '{"sub":"50000000-0000-0000-0000-000000000001","role":"authenticated"}';
select ok(public.student_is_committed(auth.uid()), 'closure never releases the commitment');
select throws_ok($$insert into public.inquiries(student_id, supervisor_id) values (auth.uid(), '50000000-0000-0000-0000-000000000011')$$, '42501', null, 'committed students cannot create requests directly');
select throws_ok($$insert into public.inquiry_members(inquiry_id, student_id) values ('50000000-0000-0000-0000-000000000023', auth.uid())$$, '23505', null, 'committed students cannot be attached through direct writes');
select ok(public.can_read_student_file(auth.uid()), 'owner retains profile document access');
select lives_ok($$select public.confirm_inquiry_sent('50000000-0000-0000-0000-000000000021')$$, 'late confirmation retry succeeds');
select is((select status::text from public.inquiries where id = '50000000-0000-0000-0000-000000000021'), 'closed', 'confirmation retry does not reopen inquiry');
reset role;
set local role authenticated;
set local request.jwt.claims = '{"sub":"50000000-0000-0000-0000-000000000012","role":"authenticated"}';
select public.offer_inquiry('50000000-0000-0000-0000-000000000023');
select is((select response::text from public.inquiry_members where inquiry_id = '50000000-0000-0000-0000-000000000023' and student_id = '50000000-0000-0000-0000-000000000001'), 'ineligible', 'late offer excludes permanently committed student');
reset role;
set local role authenticated;
set local request.jwt.claims = '{"sub":"50000000-0000-0000-0000-000000000003","role":"authenticated"}';
select public.respond_to_inquiry('50000000-0000-0000-0000-000000000023', true);
select is((select status::text from public.inquiries where id = '50000000-0000-0000-0000-000000000023'), 'matched', 'eligible member can accept without waiting for ineligible member');
select is((select status::text from public.inquiries where id = '50000000-0000-0000-0000-000000000022'), 'closed', 'all-ineligible other offer closes automatically');

reset role;
set local role authenticated;
set local request.jwt.claims = '{}';
select throws_ok($$select public.confirm_inquiry_sent('50000000-0000-0000-0000-000000000021')$$, '42501', null, 'missing identity cannot confirm sending');
select throws_ok($$select public.offer_inquiry('50000000-0000-0000-0000-000000000023')$$, '42501', null, 'missing identity cannot offer');
select throws_ok($$select public.respond_to_inquiry('50000000-0000-0000-0000-000000000023', null)$$, '23514', null, 'a null answer is rejected');
select * from finish();
rollback;
