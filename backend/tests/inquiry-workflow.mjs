import assert from 'node:assert/strict';
import { spawn } from 'node:child_process';
import { randomUUID } from 'node:crypto';
import { writeFileSync } from 'node:fs';

const base = new URL(process.argv[2] ?? 'http://127.0.0.1:5057/api/v1/');
const container = process.argv[3];
if (!['127.0.0.1', 'localhost'].includes(base.hostname) || !/^supabase_db_[\w-]+$/.test(container ?? ''))
  throw new Error('Supply a local API URL and a disposable Supabase database container.');

function sql(input) {
  return new Promise((resolve, reject) => {
    const child = spawn('docker', ['exec', '-i', container, 'psql', '-U', 'postgres', '-v', 'ON_ERROR_STOP=1', '-qtAX']);
    let output = '', error = '';
    child.stdout.on('data', chunk => output += chunk);
    child.stderr.on('data', chunk => error += chunk);
    child.on('error', reject);
    child.on('close', code => code === 0 ? resolve(output.trim()) : reject(new Error(error)));
    child.stdin.end(input);
  });
}

let assertions = 0;
const results = [];
const scenarioFilter = new RegExp(process.env.WORKFLOW_SCENARIO ?? "");
async function call(user, method, path, body, expected = 200) {
  const response = await fetch(new URL(path, base), {
    method, headers: { 'Content-Type': 'application/json', ...(user ? { 'X-Dev-User-Id': user.id, 'X-Dev-User-Role': user.role } : {}) },
    body: body === undefined ? undefined : JSON.stringify(body),
  });
  const text = await response.text();
  const data = text ? JSON.parse(text) : null;
  assertions++;
  assert.ok([expected].flat().includes(response.status), `${method} ${path}: expected ${expected}, got ${response.status}: ${text}`);
  return data;
}

async function fixture() {
  const users = ['student','student','student','student','supervisor','supervisor','admin'].map(role => ({ id: randomUUID(), role }));
  const [creator, partner, third, outsider, supervisor, otherSupervisor, admin] = users;
  const project = randomUUID(), otherProject = randomUUID();
  await sql(`begin; insert into auth.users(id,email,raw_user_meta_data) values ${users.map(u => `('${u.id}','${u.id}@workflow.test','{"role":"${u.role}"}')`).join(',')};
    insert into public.projects(id,supervisor_id,title,description) values ('${project}','${supervisor.id}','Workflow project','Test'),('${otherProject}','${otherSupervisor.id}','Other project','Test'); commit;`);
  return { creator, partner, third, outsider, supervisor, otherSupervisor, admin, project, otherProject,
    cleanup: () => sql(`delete from storage.objects where bucket_id='inquiry-attachments' and split_part(name,'/',1) in (${users.map(u => `'${u.id}'`).join(',')}); delete from auth.users where id in (${users.map(u => `'${u.id}'`).join(',')});`) };
}
const email = user => `${user.id}@workflow.test`;
const create = (f, members = [f.creator], extra = {}) => call(f.creator, 'POST', 'inquiries', { requestKey: randomUUID(), projectId: f.project, message: 'Workflow test', partnerEmails: members.slice(1).map(email), ...extra }, 201);
const action = (user, inquiry, name, body, expected) => call(user, 'POST', `inquiries/${inquiry.id}/${name}`, body, expected);
const get = (user, inquiry, expected) => call(user, 'GET', `inquiries/${inquiry.id}`, undefined, expected);
async function offered(f, members) {
  const inquiry = await create(f, members);
  await action(f.creator, inquiry, 'send');
  return action(f.supervisor, inquiry, 'offer');
}
async function run(name, test) {
  if (!scenarioFilter.test(name)) return;
  const f = await fixture();
  const start = assertions;
  try {
    await test(f);
    results.push({ name, passed: true, assertions: assertions - start });
  } catch (error) {
    results.push({ name, passed: false, assertions: assertions - start, error: error.message });
    console.error('FAIL:', name, error.message);
  } finally { await f.cleanup(); }
}
function permutations(values) {
  return values.length ? values.flatMap((value, index) => permutations(values.filter((_, i) => i !== index)).map(rest => [value, ...rest])) : [[]];
}

for (let size = 1; size <= 3; size++) {
  for (let mask = 0; mask < 2 ** size; mask++) {
    for (const order of permutations(Array.from({ length: size }, (_, i) => i))) {
      await run(`group-${size} answers-${mask.toString(2).padStart(size,'0')} order-${order.join('')}`, async f => {
        const members = [f.creator, f.partner, f.third].slice(0, size);
        const inquiry = await create(f, members);
        assert.equal(inquiry.members.length, size);
        for (const member of members) {
          const list = await call(member, 'GET', `inquiries/students/${member.id}`);
          assert.ok(list.some(i => i.id === inquiry.id && i.status === 'draft'));
        }
        await get(f.supervisor, inquiry, 404);
        await action(members.at(-1), inquiry, 'send');
        await action(f.supervisor, inquiry, 'offer');
        let accepted = 0;
        for (const [index, memberIndex] of order.entries()) {
          const accept = Boolean(mask & (1 << memberIndex));
          accepted += Number(accept);
          const outcome = await action(members[memberIndex], inquiry, 'respond', { accept });
          const expected = index < size - 1 ? 'offered' : accepted ? 'matched' : 'closed';
          assert.equal(outcome.status, expected);
          const list = await call(members[memberIndex], 'GET', `inquiries/students/${members[memberIndex].id}`);
          assert.equal(list.some(i => i.id === inquiry.id), accept);
        }
        const final = await get(f.supervisor, inquiry);
        assert.equal(final.status, accepted ? 'matched' : 'closed');
        assert.equal(final.members.length, accepted);
        assert.ok(final.members.every(m => m.response === 'accepted'));
      });
    }
  }
}
if (!process.env.WORKFLOW_SCENARIO) console.log('Completed all 58 group outcome and response-order scenarios.');

await run('validation and atomic group creation', async f => {
  const valid = { requestKey: randomUUID(), projectId: f.project, message: 'Test', partnerEmails: [] };
  for (const invalid of [
    { requestKey: null }, { projectId: null }, { supervisorId: f.supervisor.id },
    { partnerEmails: ['unknown@workflow.test'] }, { partnerEmails: [email(f.creator)] },
    { partnerEmails: [email(f.partner), email(f.partner)] }, { partnerEmails: [email(f.supervisor)] },
    { partnerEmails: [email(f.partner), email(f.third), email(f.outsider)] }, { partnerEmails: ['invalid'] },
  ]) await call(f.creator, 'POST', 'inquiries', { ...valid, ...invalid }, 400);
  await call(f.supervisor, 'POST', 'inquiries', valid, 403);
  await call(null, 'POST', 'inquiries', valid, 401);
  assert.equal((await call(f.creator, 'GET', 'inquiries')).length, 0);
  const inquiry = await create(f, [f.creator], { studentId: f.outsider.id, partnerEmails: [` ${email(f.partner).toUpperCase()} `] });
  assert.equal(inquiry.studentId, f.creator.id);
  assert.equal(inquiry.members.length, 2);
  const direct = await create(f, [f.creator], { projectId: null, supervisorId: f.supervisor.id });
  assert.equal(direct.projectId, null);
});

await run('unavailable targets and long inquiry messages', async f => {
  await sql(`update public.projects set status='unavailable' where id='${f.project}';`);
  await call(f.creator,'POST','inquiries',{requestKey:randomUUID(),projectId:f.project,partnerEmails:[]},400);
  await sql(`update public.projects set status='available' where id='${f.project}'; update public.supervisor_profiles set accepting_inquiries=false where user_id='${f.supervisor.id}';`);
  await call(f.creator,'POST','inquiries',{requestKey:randomUUID(),projectId:f.project,partnerEmails:[]},400);
  await call(f.creator,'POST','inquiries',{requestKey:randomUUID(),supervisorId:f.supervisor.id,partnerEmails:[]},400);
  await sql(`update public.supervisor_profiles set accepting_inquiries=true where user_id='${f.supervisor.id}';`);
  const message='Long request '.repeat(2000);
  const inquiry=await create(f,[f.creator],{message});
  assert.equal((await get(f.creator,inquiry)).message,message.trim());
});

await run('draft privacy and permissions from every perspective', async f => {
  const inquiry = await create(f, [f.creator, f.partner]);
  await get(f.creator, inquiry); await get(f.partner, inquiry); await get(f.admin, inquiry);
  for (const actor of [f.outsider, f.supervisor, f.otherSupervisor]) await get(actor, inquiry, 404);
  for (const path of ['inquiries', `inquiries/students/${f.creator.id}`, `inquiries/supervisors/${f.supervisor.id}`, `inquiries/projects/${f.project}`])
    assert.equal((await call(f.supervisor, 'GET', path)).length, 0);
  assert.equal((await call(f.supervisor, 'GET', `projects/${f.project}`)).inquiries.length, 0);
  await action(f.supervisor, inquiry, 'offer', undefined, 404);
  await action(f.supervisor, inquiry, 'close', undefined, 404);
  await call(f.partner, 'PUT', `inquiries/${inquiry.id}`, { projectId: f.project, message: 'Changed' }, 403);
  const edited = await call(f.creator, 'PUT', `inquiries/${inquiry.id}`, { projectId: f.project, message: 'Edited', partnerEmails: [email(f.third)] });
  assert.equal(edited.message, 'Edited');
  assert.ok(edited.members.some(m => m.studentId === f.third.id));
  await get(f.partner, inquiry, 404);
  await call(f.creator, 'PUT', `inquiries/${inquiry.id}`, { projectId: f.otherProject, partnerEmails: [] }, 400);
});

await run('membership editing, leaving and sending restrictions', async f => {
  const inquiry = await create(f, [f.creator, f.partner]);
  await action(f.partner, inquiry, 'members', { email: email(f.third) }, 403);
  await action(f.creator, inquiry, 'members', { email: email(f.third) });
  await call(f.creator, 'DELETE', `inquiries/${inquiry.id}/members/${f.third.id}`, undefined, 204);
  await action(f.creator, inquiry, 'members', { email: email(f.third) });
  await action(f.creator, inquiry, 'members', { email: email(f.outsider) }, 400);
  await call(f.creator, 'DELETE', `inquiries/${inquiry.id}/members/${f.creator.id}`, undefined, 400);
  await call(f.third, 'DELETE', `inquiries/${inquiry.id}/members/${f.third.id}`, undefined, 204);
  await action(f.creator, inquiry, 'send');
  await call(f.creator, 'PUT', `inquiries/${inquiry.id}`, { projectId: f.project, message: 'Changed' }, 403);
  await action(f.creator, inquiry, 'members', { email: email(f.third) }, 400);
  await call(f.creator, 'DELETE', `inquiries/${inquiry.id}/members/${f.partner.id}`, undefined, 403);
  await call(f.partner, 'DELETE', `inquiries/${inquiry.id}/members/${f.partner.id}`, undefined, 204);
  await get(f.partner, inquiry, 404);
});

await run('sending audit and creation retries', async f => {
  const key = randomUUID();
  const payload = { requestKey: key, projectId: f.project, message: 'Original', partnerEmails: [email(f.partner)] };
  const [first, second] = await Promise.all([call(f.creator,'POST','inquiries',payload,201),call(f.creator,'POST','inquiries',payload,201)]);
  assert.equal(first.id, second.id);
  const replay = await call(f.creator,'POST','inquiries',{...payload,message:'Changed'},201);
  assert.equal(replay.message,'Original');
  await action(f.supervisor,first,'send',undefined,404);
  const [a,b] = await Promise.all([action(f.creator,first,'send'),action(f.partner,first,'send')]);
  assert.equal(a.sentAt,b.sentAt); assert.equal(a.sentByStudentId,b.sentByStudentId);
  await action(f.supervisor,first,'offer');
  assert.equal((await action(f.partner,first,'send')).status,'offered');
  await action(f.supervisor,first,'close');
  const late = await action(f.creator,first,'send');
  assert.equal(late.status,'closed'); assert.equal(late.sentAt,a.sentAt);
});

await run('supervisor and outsider action boundaries', async f => {
  const inquiry = await create(f,[f.creator,f.partner]);
  await action(f.creator,inquiry,'send');
  for (const member of [f.creator,f.partner]) {
    await action(member,inquiry,'offer',undefined,403); await action(member,inquiry,'close',undefined,403);
    await action(member,inquiry,'respond',{accept:true},400);
  }
  for (const name of ['offer','close','send']) await action(f.otherSupervisor,inquiry,name,undefined,404);
  await action(f.supervisor,inquiry,'offer');
  await action(f.supervisor,inquiry,'respond',{accept:true},403);
  await action(f.outsider,inquiry,'respond',{accept:true},404);
  await action(f.supervisor,inquiry,'offer',undefined,400);
  await action(f.partner,inquiry,'respond',{accept:true});
  await action(f.partner,inquiry,'respond',{accept:false},400);
  await action(f.creator,inquiry,'respond',{accept:false});
  await action(f.supervisor,inquiry,'close');
  await action(f.partner,inquiry,'respond',{accept:true},400);
});

await run('permanent commitment, competing and later group offers', async f => {
  const members=[f.creator,f.partner];
  const chosen=await offered(f,members), other=await offered(f,members);
  const later=await create(f,members), alone=await create(f);
  await action(f.creator,later,'send'); await action(f.creator,alone,'send');
  await action(f.creator,chosen,'respond',{accept:true});
  const current=await get(f.partner,other);
  assert.equal(current.members.find(m=>m.studentId===f.creator.id).response,'ineligible');
  await action(f.creator,other,'respond',{accept:true},400);
  await action(f.supervisor,chosen,'close');
  await call(f.creator,'POST','inquiries',{requestKey:randomUUID(),projectId:f.project,partnerEmails:[email(f.partner)]},400);
  const late=await action(f.supervisor,later,'offer');
  assert.equal(late.members.find(m=>m.studentId===f.creator.id).response,'ineligible');
  await action(f.supervisor,alone,'offer',undefined,409);
  await action(f.partner,later,'respond',{accept:true});
  assert.equal((await get(f.supervisor,later)).status,'matched');
});

await run('profile file visibility, replacement and revocation', async f => {
  const members=[f.creator,f.partner,f.third];
  const files=[];
  async function register(member, sizeBytes) {
    const storagePath=`${member.id}/profile/resume-${randomUUID().replaceAll('-','')}.pdf`;
    await sql(`insert into storage.objects(bucket_id,name,metadata) values ('inquiry-attachments','${storagePath}','{"mimetype":"application/pdf","size":${sizeBytes}}');`);
    return call(member,'POST','students/me/files',{kind:'resume',mimeType:'application/pdf',sizeBytes,storagePath});
  }
  for(const member of members) files.push(await register(member,100));
  const inquiry=await create(f,members);
  const path=`inquiries/${inquiry.id}/files`;
  for(const member of members) {
    const visible=await call(member,'GET',path); assert.equal(visible.length,1); assert.equal(visible[0].studentId,member.id);
  }
  for(const actor of [f.supervisor,f.otherSupervisor,f.outsider,f.admin]) await call(actor,'GET',path,undefined,404);
  await call(f.partner,'GET',`${path}/${files[0].id}/url`,undefined,404);
  await action(f.creator,inquiry,'send');
  assert.equal((await call(f.supervisor,'GET',path)).length,3);
  const replacement=await register(f.creator,200);
  assert.equal(replacement.id,files[0].id);
  assert.equal((await call(f.supervisor,'GET',path)).find(file=>file.studentId===f.creator.id).sizeBytes,200);
  await action(f.supervisor,inquiry,'offer');
  await action(f.partner,inquiry,'respond',{accept:false});
  assert.equal((await call(f.supervisor,'GET',path)).length,2);
  await action(f.supervisor,inquiry,'close');
  assert.equal((await call(f.supervisor,'GET',path)).length,0);
  await call(f.supervisor,'GET',`${path}/${files[0].id}/url`,undefined,404);
  assert.equal((await call(f.creator,'GET','students/me/files')).length,1);
});

await run('concurrent exclusive acceptance through API', async f => {
  const one=await offered(f,[f.creator,f.partner]),two=await offered(f,[f.creator,f.partner]);
  const outcomes=await Promise.allSettled([one,two].map(i=>action(f.creator,i,'respond',{accept:true})));
  assert.equal(outcomes.filter(o=>o.status==='fulfilled').length,1);
  const failure=outcomes.find(o=>o.status==='rejected').reason.message;
  assert.ok(/got (400|409)/.test(failure),failure);
  assert.equal(await sql(`select count(*) from public.student_commitments where student_id='${f.creator.id}';`),'1');
});

for (const phase of ['sent','offered','matched']) {
  await run(`supervisor closure from ${phase}`, async f => {
    const inquiry=await create(f);
    await action(f.creator,inquiry,'send');
    if(phase!=='sent')await action(f.supervisor,inquiry,'offer');
    if(phase==='matched')await action(f.creator,inquiry,'respond',{accept:true});
    assert.equal((await action(f.supervisor,inquiry,'close')).status,'closed');
    await action(f.creator,inquiry,'respond',{accept:true},400);
    if(phase==='matched')assert.equal(await sql(`select count(*) from public.student_commitments where student_id='${f.creator.id}';`),'1');
  });
}

await run('database blocks leaving an offer without responding', async f => {
  const inquiry=await offered(f,[f.creator,f.partner]);
  await action(f.creator,inquiry,'respond',{accept:true});
  let denied=false;
  try {
    await sql(`begin; set local role authenticated; set local request.jwt.claims='{"sub":"${f.partner.id}","role":"authenticated"}';
      delete from public.inquiry_members where inquiry_id='${inquiry.id}' and student_id='${f.partner.id}'; commit;`);
  } catch { denied=true; }
  const state=await get(f.supervisor,inquiry);
  assert.ok(denied,`Direct database deletion succeeded: status=${state.status}, remaining=${state.members.map(m=>m.response).join(',')}. API correctly rejects this action, but database rules do not.`);
});

const summary={scenarios:results.length,passed:results.filter(r=>r.passed).length,failed:results.filter(r=>!r.passed).length,httpAssertions:assertions,results};
writeFileSync(process.argv[4]??'/tmp/inquiry-workflow-results.json',JSON.stringify(summary,null,2));
console.log(JSON.stringify({scenarios:summary.scenarios,passed:summary.passed,failed:summary.failed,httpAssertions:assertions}));
if(summary.failed)process.exitCode=1;
