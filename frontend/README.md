# Frontend (uoProjects)

A .NET 10 Blazor WebAssembly app in `frontend/uoProjects/`, using MudBlazor for components and Tailwind for styling. It calls the backend API directly through typed services in `Services/`. Shared HTTP handling supplies timeouts, JSON serialization, and problem-details notifications.

Routable views live in feature folders under `Pages/`. Admin components are grouped by feature under `Admin/`, and reusable components are grouped under `Components/`. Pages and components with substantial C# logic keep it in an adjacent `.razor.cs` file. Scoped `.razor.css` files live beside their markup. Tailwind input and the MudBlazor preparation script are in `Styles/`, and the MudBlazor theme is in `Theming/`. Brand colours, typography and status meanings are in [BRAND.md](BRAND.md).

## Pages

| Route | Page | Access |
| --- | --- | --- |
| `/`, `/login` | Sign in | Anyone |
| `/student-home` | The student's requests | Student only |
| `/student-home/requests/new?projectId=…` or `?supervisorId=…` | Compose a request to the project or supervisor being viewed, select partners, and continue to Outlook | Student only |
| `/student-home/requests/{id}` | Resume an unsent request, confirm sending, view your own files, or answer an offer | Student only |
| `/supervisor-home` | Inquiries sent to the supervisor | Supervisor only |
| `/supervisor-home/inquiries/{id}` | One inquiry: message, students, every student's files, offer a match or close | Supervisor only |
| `/admin-home` (and `/admin-home/{Tab}/{ItemId}`) | Admin dashboard | Admin only |
| `/projects`, `/projects/{id}`, `/supervisors`, `/supervisors/{id}` | Searchable read-only lists and details | Students and supervisors |
| `/user` | Profile résumé and transcript uploads, replacement, removal, and viewing for students | Students and supervisors |
| `/admin-preview` | Read-only sample dashboard | Development only |

`RoleGate` (in `Auth/`) redirects signed-out users to `/login?returnUrl=…`, which brings them back after signing in, and users with the wrong role to their own home.

## Requests and inquiries

The project search places text search, a multi-select topic dropdown, and status selection together in a responsive toolbar. Selecting topics matches projects with any selected topic; clearing them restores all topics. Status selection supports available, unavailable, archived, or all projects. The table links each project to its supervisor, and search includes supervisor names. Supervisor views use browsing descriptions instead of student-facing project and supervision prompts.

The pages in `Inquiries/` cover group requests (see "Inquiries" in the [backend guide](../backend/README.md) for the statuses). The supervisor inquiry list shows the attached students by name so requests for the same project can be distinguished.

- Requests start from a project or supervisor detail view. The target stays fixed, and the same form contains an unrestricted message, registered partners up to the configured group size (3 students by default), inline profile PDF uploads, and **Continue to Outlook**. Saving validates the entire group atomically. The internal `draft` status means sending has not been confirmed; reopening it restores the same form and request ID. Leaving unsaved text or partner changes asks before discarding them. Uploads preserve the form and block continuing until complete. Creation retries reuse a session-scoped request key.
- Outlook and PDF tabs show a labelled loading page while their destination is prepared. PDF tabs request their private link in the foreground, with retry and permission-error guidance; credentials stay out of URLs. Reopening an unchanged draft skips saving it again. Returning from Outlook scrolls to the bottom of the page and focuses **Did you send it?** without confirming automatically. Outlook opens in a new tab using an explicit mailbox compose route (`Inquiries/OutlookLink.cs`). To is the supervisor, CC contains the partners, and the body includes one authenticated review link. The student confirms **Yes, I sent it** before the portal marks the request sent and makes it visible to the supervisor. Repeated confirmation preserves the original sender and timestamp. If Outlook fails to compose, the form exposes copyable email fields. Encoded URLs exceeding 8,000 characters use a short review-link email; the full message remains in the portal and can be copied.
- Each student manages one current PDF résumé and transcript on **My Profile** or in the inquiry form (2 MB per file). Separate document cards show upload status and offer upload, open, replace, and confirmed removal actions. Uploads save automatically and replacements update existing requests. Uploads go directly to private Supabase Storage using signed URLs. Requests display the latest profile files and permit missing files. Profile and legacy files share one empty state. File lists refresh when the request changes or files are edited. Partners cannot see each other's file metadata or PDFs; only the owner and receiving supervisor have access, and supervisor access begins after confirmation of sending and ends when the request is closed, unless another sent, offered, or matched request still qualifies. Administrators cannot view PDFs.
- Legacy inquiry attachments remain readable under the same privacy restrictions. Request-level uploads are unavailable.
- On an offer, eligible members accept or decline independently. Acceptance asks for confirmation and is permanent, even after closure. Other open offers retain that student as ineligible; later group offers exclude committed students while allowing the other members to respond. Other drafts and sent requests remain. Acceptance, decline, and closure confirmations use the shared branded dialog buttons.

The admin Settings tab sets the most students allowed in one inquiry group (1 to 10, default 3). It also has Archive all and Unarchive all buttons for projects. Lowering it never removes anyone from an existing group. The admin Projects tab has the same Archive all and Unarchive all buttons; each asks for confirmation first. Unarchived projects become available.

The project catalogue loads 10 rows at a time and performs search, topic selection, status filtering and sorting on the server. The admin Projects, Students and Supervisors lists load 25 rows at a time. Search, filters, and sorting apply across all projects. Exports fetch the full selected result set in pages when requested. The export menu shows an "Include email addresses" checkbox on tables that have emails to add (supervisor emails). It is off by default.

## Local development

Open the repository root in VS Code, select **uoProjects (Full Stack)** in Run and Debug, and press **F5**. It starts the API, the frontend at `http://localhost:5270`, and the Tailwind watcher. **uoProjects Frontend** and **uoProjects CSS** run those parts alone, and **uoProjects API (Debugger)** runs the API under the debugger and opens Swagger.

From a terminal:

```sh
mise exec -- dotnet watch --project frontend/uoProjects --launch-profile http-watch
npm run css:watch --prefix frontend/uoProjects
```

Tailwind only compiles during a build, so keep `css:watch` running to see style edits without a rebuild. The build installs npm packages when `node_modules` is missing, so Node is required. Set `SkipTailwind=true` to skip the Tailwind step.

Sign-in needs the Supabase values in the root `.env` (see the [backend guide](../backend/README.md)).


Only public settings belong in `wwwroot`. Set `Api:BaseUrl`, `Supabase:AuthUrl` (including `/auth/v1`), and `Supabase:PublishableKey` in the static host configuration. For local development, `mise exec` loads `Auth__Authority` and `SUPABASE_PUBLISHABLE_KEY` from the root `.env` and the build writes those two public settings to the development browser configuration. Configure the API to allow the frontend origin and the static host to serve `index.html` for application routes.

Run the frontend and API test projects with `dotnet test uoProjects.slnx` from the repository root.

Test PDF handoffs, error handling, and return-to-app scrolling with `node --test frontend/tests/external-links.test.cjs` from the repository root.


## Data loading and component state

Production dashboard views load totals and the selected insight area's aggregates through `PortalReadService`. Student and supervisor list filters, sorting, counts, and exports apply to the complete result set on the API. Detail views load only the selected record and page related inquiries, projects and saves separately. Supervisor selectors search the server and retain the selected supervisor without downloading the full directory. Preview mode uses local sample data and does not call production read endpoints.

`PagedTable` supplies cancellation, search debounce, server sorting, pagination and on-demand paged exports to the admin views. Chart colours and formatting remain frontend presentation concerns. The server supplies metric values using a UTC time reference.

Inquiry views are keyed by inquiry identity. Parameter-driven loads cancel older requests and discard stale results; record actions use the displayed inquiry ID. Confirmation dialogs cannot apply to a different inquiry after navigation. The composer initializes for each user/request/target identity and preserves its existing unsaved-change prompts and Outlook flow.
