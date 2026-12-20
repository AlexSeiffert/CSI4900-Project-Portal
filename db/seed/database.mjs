import { readdirSync } from 'node:fs';
import { fileURLToPath } from 'node:url';
import { connectPsql, fail } from './lib.mjs';

const CHECKS = {
  '0001_users_and_role.sql': "select to_regclass('public.users') is not null",
  '0002_handle_new_user.sql': "select exists (select 1 from pg_trigger where tgname = 'on_auth_user_created')",
  '0003_rls_users.sql': "select exists (select 1 from pg_trigger where tgname = 'users_prevent_role_change')",
  '0004_custom_access_token_hook.sql': "select to_regprocedure('public.custom_access_token_hook(jsonb)') is not null",
  '0005_profiles.sql': "select exists (select 1 from pg_trigger where tgname = 'users_create_profile')",
  '0006_topics.sql': "select to_regprocedure('public.get_or_create_topic(text)') is not null",
  '0007_projects.sql': "select to_regclass('public.projects') is not null",
  '0008_project_topic_tags.sql': "select to_regclass('public.project_topic_tags') is not null",
  '0009_inquiries.sql': "select to_regclass('public.inquiry_members') is not null",
  '0010_inquiry_attachments.sql': "select exists (select 1 from information_schema.columns where table_schema = 'public' and table_name = 'inquiry_attachments' and column_name = 'kind')",
  '0011_saved_projects.sql': "select to_regclass('public.student_saved_projects') is not null",
  '0012_topic_tags.sql': "select exists (select 1 from public.topics where name = 'Games & Graphics')",
  '0013_app_settings.sql': "select to_regclass('public.app_settings') is not null",
  '0013_request_profile_files.sql': "select to_regclass('public.student_files') is not null",
  '0014_ineligible_response.sql': "select exists (select 1 from pg_enum e join pg_type t on t.oid = e.enumtypid where t.typname = 'inquiry_response' and e.enumlabel = 'ineligible')",
  '0015_inquiry_workflow.sql': "select to_regprocedure('public.respond_to_inquiry(uuid,boolean)') is not null",
  '0016_decline_response.sql': "select to_regprocedure('public.respond_to_inquiry_with_status(uuid,boolean)') is not null",
  '0017_membership_deletion_guard.sql': "select position('Answer the offer before leaving the request' in pg_get_functiondef('public.check_inquiry_membership()'::regprocedure)) > 0",
};

const run = connectPsql();
const psql = (...args) => run(args);

const dir = fileURLToPath(new URL('../migrations/', import.meta.url));
const files = readdirSync(dir).filter((f) => f.endsWith('.sql')).sort();

try {
  for (const file of files) {
    const check = CHECKS[file];
    if (!check) fail(`No check for ${file}: add one to CHECKS in db/seed/database.mjs.`);
    if (psql('-c', check) === 't') {
      console.log(`present  ${file}`);
      continue;
    }
    psql('-1', '-f', dir + file);
    if (psql('-c', check) !== 't') fail(`Applied ${file}, but its check still says it is missing.`);
    console.log(`applied  ${file}`);
  }
} catch (error) {
  fail(String(error.stderr || error.message).trim());
}
