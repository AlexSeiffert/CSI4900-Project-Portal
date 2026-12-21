#  API

ASP.NET Core Web API (.NET 10). This guide gets you from a fresh machine to calling every endpoint in Swagger.

## 1. Setup (once)

Tools are pinned in [.tool-versions](../.tool-versions) and installed with [mise](https://mise.jdx.dev).
These commands are for **macOS** (Homebrew, zsh). On Linux or WSL, install mise with `curl https://mise.run | sh`
and use `~/.bashrc` with `mise activate bash`; see the [mise install docs](https://mise.jdx.dev/installing-mise.html) for other systems.

```sh
brew install mise
echo 'eval "$(mise activate zsh)"' >> ~/.zshrc && source ~/.zshrc
mise install            # run in the repo root
dotnet --version        # 10.0.405
```

Then create `.env` in the repo root (gitignored; ask a teammate for the values). mise loads it whenever you're in the repo.

| Variable | What it is |
| --- | --- |
| `ConnectionStrings__DefaultConnection` | `Host=<pooler host>;Port=5432;Database=postgres;Username=postgres.<ref>;Password=<db password>;SSL Mode=Require` (port **5432**, not 6543) |
| `Auth__Authority` | `https://<ref>.supabase.co/auth/v1` |
| `SUPABASE_PUBLISHABLE_KEY` | `sb_publishable_...`, for getting login tokens and for signing attachment upload and view links |
| `TF_VAR_supabase_access_token`, `TF_VAR_db_password` | used by Terraform and the [db/seed](../db/seed) scripts |

## 2. Run

From the repo root. The API is at **https://localhost:7049/swagger**.

```sh
dotnet run --project backend/API --launch-profile https-supabase   # real Supabase database
```

## 3. Log in to Swagger

Click **Authorize** and fill in the details of the role you're testing, in one of two ways:

- **Development**: paste the user's id. The API treats you as that user, no password needed.
- **Bearer**: paste a real login token, which is what the frontend will send. Get one with the command below
  (it expires after an hour). If both boxes are filled in, the token is used and the Development id is ignored,
  so click **Logout** on Bearer before switching to a Development id:

```sh
curl -s "$Auth__Authority/token?grant_type=password" -H "apikey: $SUPABASE_PUBLISHABLE_KEY" \
  -H "Content-Type: application/json" -d '{"email":"<email>","password":"<password>"}' | jq -r .access_token
```

Test accounts on the real database (passwords from a teammate, or set one with
`mise x -- node db/seed/users.mjs modify --email <email> --password '<new>'`):

You need one test account per role (a second student and a second supervisor help for the walkthrough):

| Role | Email |
| --- | --- |
| student (student 1) | `<student 1 email>` |
| student (student 2) | `<student 2 email>` |
| supervisor (supervisor 1) | `<supervisor 1 email>` |
| supervisor (supervisor 2) | `<supervisor 2 email>` |
| admin | `<admin email>` |

To find a user's id, check Supabase: **Authentication → Users** in the dashboard, then copy the **UID** next to their email.

## 4. Try the endpoints

To call an endpoint, click it, click **Try it out**, fill in the fields and click **Execute**.

- Swagger pre-fills ids like `3fa85f64-5717-4562-b3fc-2c963f66afa6`. These are placeholders, so replace them with real ids (see section 3).
- The same request can return different results for different users. For example, a student only sees their own inquiries.

### Walkthrough

| Log in as | Try | Expect |
| --- | --- | --- |
| anyone | `GET /topics`, `GET /supervisors`, `GET /projects` | lists |
| anyone | `GET /projects/statuses/available`, `GET /projects/supervisors/<supervisor 2's id>` | filtered lists |
| Supervisor 1 | `POST /projects` (body below) | **201**, you own it |
| Supervisor 1 | `PUT` then `DELETE /projects/<your new project's id>` | **200**, then **204** |
| Supervisor 1 | `PUT /supervisors/<supervisor 1's id>` with your profile fields | **200** |
| Student 1 | `GET /students`, `GET /students/<student 1's id>` | just yourself |
| Student 1 | `GET /inquiries`, `GET /inquiries/<one of student 1's inquiry ids>` | your inquiries only |
| Student 1 | `POST /inquiries` (body below) | **201**, status `draft`, student 1 is the first member |
| Student 1 | `POST /inquiries/<id>/members` with `{ "email": "<student 2 email>" }` | **200**, student 2 is a member |
| Student 1 | `POST /inquiries/<id>/send` | **200**, status `sent` |
| Supervisor 2 | `POST /inquiries/<id>/offer` | **200**, status `offered` |
| Student 1, then student 2 | `POST /inquiries/<id>/respond` with `{ "accept": true }` | **200**, `matched` once both have answered |
| Student 1 | `PUT /students/<student 1's id>/saved-projects/<any project id>` | **204**, then it shows in `GET .../saved-projects` |
| Admin | `GET /students`, `GET /inquiries` | everything |

### Request bodies

For `POST /projects` (paste it over Swagger's example):

```json
{ "title": "Test project", "description": "Testing", "externalUrl": null, "status": "available", "topicIds": [] }
```

For `POST /inquiries`, supply exactly one of `projectId` or `supervisorId` (the interface only sends `projectId`). A project's supervisor is derived by the server. Supply a stable UUID `requestKey` when creating an inquiry; retrying the same key returns the original request without overwriting it. Messages have no application character limit; `partnerEmails` may contain at most one fewer address than the configured maximum group size. Creation is student-only, so Development-header requests also require `X-Dev-User-Role: student`:

```json
{ "requestKey": "<a new UUID>", "projectId": "<one of supervisor 2's project ids>", "message": "Hi!", "partnerEmails": ["<student 2 email>"] }
```

### Permission checks

As supervisor 1, editing supervisor 2's project or profile gives **403**. As student 1, `GET /students/<student 2's id>` gives
**404**, and saving into student 2's list gives **403**. As the admin, administrative record editing works; student PDFs remain private to their owner and receiving supervisor.

### Status codes

| Code | Meaning |
| --- | --- |
| 200 / 201 / 204 | worked (201 created, 204 nothing to return) |
| 400 | bad input, or a supervisor, project or student id that doesn't exist |
| 401 | not logged in |
| 403 | not allowed by the permission rules |
| 404 | doesn't exist, or you can't see it |
| 409 | a topic id that doesn't exist, or a duplicate |
| 500 | server error; find the `traceId` in the API's terminal |
| 503 | attachment storage isn't available (see "Inquiries" below) |

### Responses and updates

- **Lists only have the basic fields.** `GET /projects` gives each project's title, status and so on.
  `GET /projects/<id>` also includes its supervisor, topics and inquiries.
- **Related records are kept short.** The supervisor inside a project doesn't list all their other projects.
  Call `GET /supervisors/<id>` for that.
- **`topicIds` replaces, it doesn't add.** If a project has topics A and B and you send `"topicIds": ["<C>"]`,
  it ends up with only C.

### All endpoints

Every path starts with `/api/v1`.

| Method | Path | What it does | Success |
| --- | --- | --- | --- |
| **Topics** | | | |
| GET | `/topics` | List all topics | 200 |
| **Settings** | | | |
| GET | `/settings` | The site settings: `{ "maxGroupSize": n }` | 200 |
| PUT | `/settings` | Change `maxGroupSize`, 1 to 10 (admin) | 200 |
| **Projects** | | | |
| GET | `/projects` | List projects, newest first | 200 |
| GET | `/projects/<id>` | One project with its supervisor, topics and inquiries | 200 |
| GET | `/projects/supervisors/<supervisor id>` | A supervisor's projects | 200 |
| GET | `/projects/topics/<topic id>` | Projects with a topic | 200 |
| GET | `/projects/statuses/<status>` | Projects that are `available`, `unavailable` or `archived` | 200 |
| POST | `/projects` | Create a project (supervisors; you become the owner) | 201 |
| PUT | `/projects/<id>` | Edit a project (owner or admin) | 200 |
| POST | `/projects/archive-all` | Archive every project that isn't archived (admin); returns `{ "count": n }` | 200 |
| POST | `/projects/unarchive-all` | Make every archived project `available` again (admin); returns `{ "count": n }` | 200 |
| DELETE | `/projects/<id>` | Delete a project and its inquiries, including any accepted students (owner or admin) | 204 |
| **Inquiries** | | | |
| GET | `/inquiries` | List the inquiries you're part of (admins: all), each with its members | 200 |
| GET | `/inquiries/<id>` | One inquiry with its creator, supervisor, project, members (with emails) and attachments | 200 |
| GET | `/inquiries/students/<student id>` | The inquiries a student is a member of | 200 |
| GET | `/inquiries/supervisors/<supervisor id>` | Inquiries sent to a supervisor, including attached student names | 200 |
| GET | `/inquiries/projects/<project id>` | Inquiries about a project | 200 |
| POST | `/inquiries` | Save a request to an available project or accepting supervisor with its complete group (students only) | 201 |
| PUT | `/inquiries/<id>` | Replace the message and partner emails on an unsent request; target stays fixed (creator only) | 200 |
| POST | `/inquiries/<id>/members` | Add a friend by email (creator, draft only, up to the configured group size) | 200 |
| DELETE | `/inquiries/<id>/members/<student id>` | Leave a request, or (creator) remove a friend from a draft | 204 |
| POST | `/inquiries/<id>/send` | Mark a draft as sent, after emailing it (a member) | 200 |
| POST | `/inquiries/<id>/offer` | Offer a match on a sent request (its supervisor) | 200 |
| POST | `/inquiries/<id>/close` | Close a sent, offered, or matched request (its supervisor), or withdraw a sent or offered one with no accepted student (the student who made it) | 200 |
| POST | `/inquiries/<id>/respond` | Accept or decline an offer (a member); body `{ "accept": true }` | 200 |
| GET | `/inquiries/<id>/attachments/<attachment id>/url` | A view link for a file, valid for 5 minutes | 200 |
| GET | `/inquiries/<id>/files` | Current profile files: own files for students, group files for the receiving supervisor after sending; admins denied | 200 |
| GET | `/inquiries/<id>/files/<file id>/url` | A private profile PDF view link valid for 5 minutes | 200 |
| **Student profile files** | | | |
| GET | `/students/me/files` | Your current résumé and transcript metadata (student only) | 200 |
| POST | `/students/me/files/upload-url` | Signed upload URL; body `{ "kind": "resume" }` or `transcript` | 200 |
| POST | `/students/me/files` | Register or replace your current PDF: `storagePath`, `kind`, `mimeType`, `sizeBytes` | 200 |
| DELETE | `/students/me/files/<kind>` | Remove your profile file metadata and revoke future download access | 204 |
| GET | `/students/me/files/<file id>/url` | View your own PDF using a link valid for 5 minutes | 200 |
| **Students** | | | |
| GET | `/students` | List student profiles you can see (students: only yourself) | 200 |
| GET | `/students/<id>` | One profile with topics, inquiries and saved projects | 200 |
| PUT | `/students/<id>` | Edit a profile (that student or admin) | 200 |
| **Saved projects** | | | |
| GET | `/students/<student id>/saved-projects` | A student's saved projects | 200 |
| PUT | `/students/<student id>/saved-projects/<project id>` | Save a project (saving twice is fine) | 204 |
| DELETE | `/students/<student id>/saved-projects/<project id>` | Unsave a project | 204 |
| **Supervisors** | | | |
| GET | `/supervisors` | List all supervisors | 200 |
| GET | `/supervisors/<id>` | One profile with topics, projects and inquiries | 200 |
| PUT | `/supervisors/<id>` | Edit a profile (that supervisor or admin) | 200 |

### Inquiries

Request creation loads only the target project and supervisor needed for eligibility checks. Inquiry details load their related records in one database query.

Supervisors cannot list, read, offer, or close drafts. Students in the group and administrators retain draft access.
Confirmation is idempotent: the first transition records `sentAt` and `sentByStudentId`; retries return the current
request without changing those values or reopening a later state. Historical confirmation fields remain null.

An inquiry is a request from students up to the configured group size (3 by default) to the supervisor of a
project, or directly to a supervisor. Project targets must be available and supervisors must accept inquiries. It moves through these statuses:

| Status | How it gets there |
| --- | --- |
| `draft` | Saved when continuing to Outlook. Message and partners are edited together; unregistered, duplicate, self, or excess partners are rejected |
| `sent` | A member confirms they emailed it (the app opens Outlook; the API only records the answer) |
| `offered` | The supervisor offers a match |
| `matched` | Every eligible member has answered and at least one accepted (shown as "Accepted" in the interface) |
| `closed` | The supervisor closed it, the student who made it withdrew it, or no pending or accepted eligible members remain |

A member who declines is removed from the inquiry. Acceptance is permanent for the student account, including after closure. A unique student commitment records the
chosen inquiry independently of its status. Students cannot accept another project or join a new request once committed.
Other drafts and sent requests remain; existing draft memberships can be retained when editing. Inquiry lists and details report a committed student's pending membership on a draft or sent inquiry as `ineligible`. Other open offers keep
the student as `ineligible`, excluded from pending responses. Later group offers go only to eligible members; offering
a group with no eligible members returns **409**. Acceptance and sending confirmation run in short serialized database
transactions to keep overlapping group actions consistent. Supervisors can close an inquiry without releasing commitments. Projects report `taken` while any student has accepted them, and new requests to a taken project are rejected.

Students upload PDF résumés and transcripts on their profile (one current file per kind, 2 MB max): ask for a
profile upload URL, `PUT` the file with `Content-Type: application/pdf`, then register it. Replacing a file updates
all existing requests to use its latest version. Missing files do not prevent a request. Only the file owner and
supervisors receiving a sent, offered, or matched request containing that student can read file metadata or request download
URLs. Partners and administrators have no access. Leaving an inquiry revokes that supervisor's access unless
another qualifying inquiry exists. Closing a request revokes its document access; a separate qualifying request can retain access. Legacy inquiry attachments follow the same restrictions and cannot be uploaded.
The private `inquiry-attachments` bucket stores both legacy and profile PDFs. Removed or replaced objects remain
in storage without read access; physical orphan cleanup is a separate maintenance task. Existing signed download
URLs expire after five minutes. The email contains an authenticated portal review link, never a PDF URL.

Upload and view links come from Supabase Storage. The API calls Storage with the caller's own bearer token, so
it needs a real Supabase login (not the Development id) plus `Supabase:Url` (or `Auth:Authority`, from which it
is derived) and `Supabase:PublishableKey` (or `SUPABASE_PUBLISHABLE_KEY`). Without them those endpoints return
**503**. The in-memory sample data has inquiries in every status, with login emails like
`<student>@example.test` so friends can be added by email.

Decline responses return their status from the same database transaction that removes membership. They do not
require the departing student to read the inquiry after their access has been revoked.

### Workflow migrations

Apply the files in `db/migrations` in filename order, each in its own transaction, before deploying the API and frontend. `0015` holds the whole inquiry workflow: permanent acceptances ("commitments"), request keys, send confirmation, offer and response rules, and the `taken_project_ids()` lookup that marks a project `taken`. The `ineligible` response value comes from `0009`. Existing accepted memberships become commitments with an unknown acceptance time, and conflicting historical acceptances stop the migration so you can fix them by hand.

`0018` verifies stored PDF metadata and atomically registers profile documents before replacement.

## 5. Tests

```sh
dotnet test uoProjects.slnx
```

They use the fake database, need no `.env`, and run on every pull request. Database permission rules are tested in [db/tests](../db/tests).

`backend/tests/inquiry-workflow.mjs` exercises the real API against a disposable Supabase database. It covers all
accept/decline outcomes and response orders for groups of one to three students, role permissions, draft editing,
retries, closure, permanent commitments, file metadata access, and concurrent acceptance. It also checks direct
membership writes against the API's rules. Start a separate Development API on port 5057 using that disposable
database and disable development seeding, then run:

```sh
node backend/tests/inquiry-workflow.mjs http://127.0.0.1:5057/api/v1/ supabase_db_<folder> /tmp/inquiry-results.json
```

The script creates and deletes its own fixtures. It only accepts a local API URL and a local Supabase container
name. `WORKFLOW_SCENARIO` optionally filters scenario names by regular expression. Run it separately from pgTAP
and other fixture-generating checks. Email delivery, real Supabase sign-in, and PDF binary transfers are outside
this Development-header integration suite.

Direct membership deletion cannot bypass answering an open offer. The database rejects removing a pending
member from an offered, matched, or closed inquiry; the response function can remove a member after a decline.

## 6. Troubleshooting

| Problem | Fix |
| --- | --- |
| `dotnet: command not found` | mise isn't activated (step 1). `mise activate` alone only prints a script |
| `permission denied: ~/.zshrc` | `sudo chown $USER ~/.zshrc`, then redo step 1 |
| Every request is 401 | Log in with **Authorize** |
| Switched user, same results | Logout of the Bearer box |
| 400 with ids you didn't change | Replace Swagger's example ids with real ones |
| "Legacy API keys are disabled" | Use the publishable key, not the old `anon` key |
| Old behaviour after a code change | Restart the API |
| `$Auth__Authority` is empty | `cd` into the repo again so mise loads `.env` |

## 7. Code layout

- Writes go `Controller → Service → Repository` ([Controllers](API/Controllers), [Services](API/Services),
  [Repositories](API/Repositories)); response shapes are in [DTOs](API/DTOs). Purpose-built catalogue and admin reads use direct EF projections in `PortalReadService`.
- Errors become the codes above in [ApiExceptionHandler](API/Middleware/ApiExceptionHandler.cs).
- Logins are Supabase tokens; in Development the `X-Dev-User-Id` header also works ([Auth](API/Auth)). The caller's
  id is passed to Postgres, whose row level security rules in [db/migrations](../db/migrations) decide what each user
  can see and change. Roles live in `public.users.role`.
- The schema is owned by the SQL in [db/migrations](../db/migrations), not Entity Framework migrations.

## Browser client

The Blazor WebAssembly app sends Supabase bearer tokens to the API. Set `Cors__AllowedOrigins__0` (and subsequent indexed entries if needed) to the exact deployed frontend origins. The development configuration allows port 5270 on localhost and 127.0.0.1.

The admin project UI can assign or change a project’s supervisor through the existing project write endpoints. Dashboard reads use the admin-authorized `/api/v1/admin` endpoints; record detail pages load their related tables separately.

The admin Projects table uses `GET /api/v1/projects/page`. It accepts `page`, `pageSize` (1–100), `search`, `topicId`, `status`, `sort`, and `descending`. It returns project rows with topic tags, supervisor names, inquiry and save counts, a filtered total, and overall status counts.


### Paged reads and dashboard aggregates

`GET /api/v1/projects/catalogue` is available to authenticated users. It accepts `page` (default 1), `pageSize` (default 10, maximum 100), `search`, repeated `topicIds`, `status`, `taken`, `supervisorId`, `sort` (`Project`, `Supervisor`, `Status`), and `descending`. Search covers titles, descriptions, supervisor names, and topic names. Topic selection matches any selected topic. The derived `taken` filter selects projects with accepted memberships, independently of their listing status. Student bookmarks are ordered before unsaved projects across pages and sort orders. The response contains `items` (project DTO, supervisor name, and caller bookmark flag), `total`, and catalogue topic options.

All `/api/v1/admin` routes require the Admin policy:

| Route | Response |
| --- | --- |
| `/summary` | Dashboard totals and a UTC generation timestamp |
| `/insights/inquiries`, `/insights/projects`, `/insights/supervisors`, `/insights/topics` | Aggregated chart data; no full entity datasets |
| `/students`, `/supervisors` | Paged display rows, filtered total, and overall filter counts |
| `/inquiries`, `/projects`, `/saved-projects` | Paged related rows, scoped with `studentId`, `supervisorId`, or `projectId` |
| `/students/{id}`, `/supervisors/{id}`, `/projects/{id}` | Selected record, topics, and summary statistics |

Admin lists accept `page`, `pageSize` (default 25, maximum 100), `sort`, and `descending`. Student and supervisor lists also accept `search` and `filter`. Sort keys match the table column labels; equal values use the record ID as a stable tie-breaker. Exports request pages of 100 rows. PostgreSQL bulk archive operations use a set-based update and retain database triggers and row-level security.

Profile registration calls `register_student_file` in migration `0018`. It checks the authenticated student's path, the private storage object's existence, MIME type and actual size before replacing metadata. Invalid or missing objects leave the previous document intact. Concurrent registrations are serialized by the unique student/kind upsert; the last successful registration is current and the file ID is preserved. Download policies do not grant access to unregistered or replaced objects.

`Database:Provider=InMemory` is supported only in Development and Testing. PostgreSQL is required in other environments. InMemory supports deterministic application tests and sample data; storage verification, SQL constraints, RLS and concurrency semantics remain PostgreSQL responsibilities. Database exceptions from repositories and direct EF operations use the same safe problem-details classification.

The .NET SDK is pinned in `.tool-versions`. CI restores with transitive NuGet auditing and rejects high and critical vulnerability warnings. Deployed .NET runtimes must also receive the corresponding security updates.
