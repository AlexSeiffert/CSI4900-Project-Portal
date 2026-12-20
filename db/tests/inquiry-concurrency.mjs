import assert from 'node:assert/strict';
import { spawn } from 'node:child_process';
import { randomUUID } from 'node:crypto';
import { readFileSync } from 'node:fs';

const project = process.argv[2] ?? `supabase_db_${readFileSync('supabase/config.toml', 'utf8').match(/^project_id\s*=\s*"([^"]+)"/m)[1]}`;
if (!/^supabase_db_[\w-]+$/.test(project)) throw new Error('Supply a local Supabase database container name.');

function sql(input) {
  return new Promise((resolve, reject) => {
    const process = spawn('docker', ['exec', '-i', project, 'psql', '-U', 'postgres', '-v', 'ON_ERROR_STOP=1', '-qtAX']);
    let output = '';
    let error = '';
    process.stdout.on('data', chunk => output += chunk);
    process.stderr.on('data', chunk => error += chunk);
    process.on('error', reject);
    process.on('close', code => code === 0 ? resolve(output.trim()) : reject(new Error(error)));
    process.stdin.end(input);
  });
}

function asStudent(id, statement) {
  return sql(`begin; set local role authenticated;
    set local request.jwt.claims = '{"sub":"${id}","role":"authenticated"}';
    ${statement} commit;`);
}

async function fixture() {
  const [first, second, supervisor, one, two, draft] = Array.from({ length: 6 }, randomUUID);
  await sql(`begin; insert into auth.users(id, email, raw_user_meta_data) values
    ('${first}', '${first}@test.dev', '{"role":"student"}'),
    ('${second}', '${second}@test.dev', '{"role":"student"}'),
    ('${supervisor}', '${supervisor}@test.dev', '{"role":"supervisor"}');
    insert into public.inquiries(id, student_id, supervisor_id, status) values
    ('${one}', '${first}', '${supervisor}', 'offered'),
    ('${two}', '${first}', '${supervisor}', 'offered'),
    ('${draft}', '${first}', '${supervisor}', 'draft');
    insert into public.inquiry_members(inquiry_id, student_id)
    select i, s from unnest(array['${one}', '${two}', '${draft}']::uuid[]) i
    cross join unnest(array['${first}', '${second}']::uuid[]) s; commit;`);
  return { first, second, supervisor, one, two, draft,
    cleanup: () => sql(`delete from auth.users where id in ('${first}', '${second}', '${supervisor}');`) };
}

const sameStudent = await fixture();
try {
  const { first, second, one, two, draft } = sameStudent;
  const confirmations = await Promise.all([first, second].map(id => asStudent(id,
    `select public.confirm_inquiry_sent('${draft}');
     select sent_at::text || ':' || sent_by_student_id::text from public.inquiries where id = '${draft}';`)));
  assert.equal(confirmations[0], confirmations[1], 'concurrent confirmations preserve the original audit fields');
  const answers = await Promise.allSettled([one, two].map(id => asStudent(first,
    `select public.respond_to_inquiry('${id}', true);`)));
  assert.equal(answers.filter(result => result.status === 'fulfilled').length, 1, 'only one concurrent acceptance succeeds');
  assert.equal(await sql(`select count(*) from public.student_commitments where student_id = '${first}';`), '1');
  assert.equal(await sql(`select count(*) from public.inquiry_members where student_id = '${first}' and response = 'accepted';`), '1');
  console.log('PASS: concurrent sending confirmation and exclusive acceptance');
} finally {
  await sameStudent.cleanup();
}

const overlap = await fixture();
try {
  const { first, second, one, two } = overlap;
  await Promise.all([
    asStudent(first, `select public.respond_to_inquiry('${one}', true);`),
    asStudent(second, `select public.respond_to_inquiry('${two}', true);`),
  ]);
  assert.equal(await sql(`select count(*) from public.student_commitments where student_id in ('${first}', '${second}');`), '2');
  assert.equal(await sql(`select count(*) from public.inquiries where id in ('${one}', '${two}') and status = 'matched';`), '2');
  console.log('PASS: overlapping group acceptances settle without deadlock');
} finally {
  await overlap.cleanup();
}
