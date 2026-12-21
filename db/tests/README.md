# db/tests

> **These tests run in CI, not against a live database.** On every PR that touches `db/**`, the GitHub Actions workflow `.github/workflows/database.yml` starts a throwaway Supabase stack in Docker containers, runs the tests against it, and deletes it afterwards. The live project is never touched.


| File | Covers |
| --- | --- |
| `01_signup_and_insert.sql` | signup creates the right row; bad roles, duplicates, nulls and bad ids are rejected |
| `02_update_and_delete.sql` | who can update or delete what, and what cascades |
| `03_read_access.sql` | what each kind of caller can see |
| `04_token_hook.sql` | what the login hook puts on the token, and who may call it |
| `05_structure.sql` | tables, columns, keys, triggers, policies and grants |
| `06_profiles.sql` | profiles are created automatically; who can read and edit them |
| `07_topics.sql` | topics are reused ignoring case; nobody writes to the table directly |
| `08_projects.sql` | who can create, edit, change the status of and delete projects |
| `09_topic_links.sql` | project tags, supervisor interests and student interests |
| `10_inquiries.sql` | group requests: adding friends by email, the 3-member limit, who can see them, every status change (only a student's confirmation produces `matched`), and what survives a deletion |
| `11_attachments.sql` | legacy attachment privacy, disabled request-level uploads, and revocation when a member leaves |
| `12_saved_projects.sql` | a student's saved projects |
| `13_structure_domain.sql` | domain tables, keys, triggers, policies and grants |
| `14_app_settings.sql` | the admin-editable group size: who can read and change it, and that the member limit follows it |
| `14_student_files.sql` | profile PDF ownership, partner/admin exclusion, sent-only supervisor access, replacement, and revocation |
| `15_inquiry_workflow.sql` | draft privacy, immutable confirmations, permanent acceptance, late group offers, and document access after closure |
| `16_decline_response.sql` | decline outcomes after access revocation, pending-member deletion guards, final-member closure, and wrapper permissions |
| `18_register_student_file.sql` | verified object metadata, failed replacement preservation, stable IDs, and registration permissions |
| `inquiry-concurrency.mjs` | concurrent confirmation, competing acceptance by one student, and overlapping groups |

## Run them locally

With Docker running, start a throwaway stack in any empty folder outside the repo, apply the migrations, and run the tests there:

```sh
supabase init && supabase start
for f in <repo>/db/migrations/*.sql; do docker exec -i supabase_db_<folder> psql -U postgres -v ON_ERROR_STOP=1 -1 -q < "$f"; done
mkdir -p supabase/tests && cp <repo>/db/tests/*.sql supabase/tests/ && supabase test db
node <repo>/db/tests/inquiry-concurrency.mjs supabase_db_<folder>
```

## How they run

On every PR that touches `db/**`, GitHub Actions (`.github/workflows/database.yml`) starts a throwaway Supabase database, applies `db/migrations/*.sql` in order, and runs `supabase test db` plus the Node concurrency checks. The Node script accepts only a local Supabase container name and creates and cleans up its own fixtures. A failing test fails the check. They never touch the live project.

## Not covered here

The real sign-in flow (a token actually issued with `user_role`) needs Supabase Auth running against the live project, so it isn't part of these tests.
