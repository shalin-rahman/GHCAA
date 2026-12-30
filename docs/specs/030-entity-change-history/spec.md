# 030 Entity change history

Status: draft, awaiting owner approval. Reviewed for security and architecture on 2026-12-28 and
revised. Nothing is built.

## Why

Officials need to answer who changed a record, when, and from what to what, for disputes and audits.
The app cannot do this today. `ActivityLog` holds hand-written events, and `AuditLogMiddleware` adds
one line per write request holding the request path, with no old or new values.

## Goals

- One Angular component that any detail screen can add with an entity type and an id.
- Old and new values per field, with the actor and time.
- Settings, editable by SuperAdmin without a redeploy, that turn tracking on per entity type and name
  the roles that can view it.
- Adding a new entity type needs one registry entry and one component tag.

## Not in scope

- Mobile. The API is client-neutral so Flutter can follow.
- Members viewing history, including their own.
- Error logs and email logs in the panel.
- Restoring or undoing a change.
- Changes made before the feature is turned on. They were never captured.
- Election tables. Elections keep their own audit log (`ElectionAuditEntry`).
- Changes made by migrations, database cascades or anyone working in the database directly. Tampering
  at database level is not detected.

## Approaches considered

| Approach | Gets | Costs |
|---|---|---|
| EF save interceptor (chosen) | Field values for all enabled entities from one place | New table. Writes that skip the change tracker need their own handling |
| Logging in each service | Readable business events | Every write path edited, new ones get forgotten |
| Show existing `ActivityLog` rows | No new capture | No field values, weak match to a record |

The owner picked the interceptor on 2026-12-27.

## Design

### Registry (code)

A list of the entity types that may be tracked. Each entry has:

- a stable key used in the API and settings, for example `member`
- the CLR type
- a display name
- the captured fields, as an allow-list, and the excluded fields. For organisation config the lists
  name the settings inside the JSON string
- the widest set of roles that may be picked as viewers, matching the record's own screen
- for a child type, the parent key and the foreign key

Only listed types can be enabled. Ballot, vote, one-time code, token, authenticator, saved payment
method, key and chat tables are not listed. Password hashes, security stamps, provider secrets,
gateway keys and `FcmToken` fields are excluded. `LastUpdateDate`, `UpdatedAt` and `RowVersion` are
excluded so a save that only touches them writes nothing. A test fails when a property on a
registered type is in neither list, or when a secrecy or credential type is registered.

The NID is masked at capture. Only its last 4 characters are stored (owner, 2026-12-28). The full
values are compared before masking, so a change that keeps the last 4 is still recorded.

First entries (proposal):

| Entry | Parent | Widest viewers |
|---|---|---|
| member | none | Admin and other non-member roles |
| academic, professional, membership history | member | as member |
| membership due, payment history | member (guest payments have none) | Admin and other non-member roles |
| EC member | member | Admin and other non-member roles |
| EC period, alumni event, news post | none | Admin and other non-member roles |
| financial record | none | SuperAdmin only |
| organisation config (`OrganizationConfig`) | none | SuperAdmin only |
| payment configuration, keys excluded | none | SuperAdmin only |

A child row appears in a parent's timeline only when the child type is enabled and the caller may
view it.

### Settings (database)

One row per registry key: enabled (default off) and the list of viewer roles. SuperAdmin always has
view access and is the only one who can edit settings. The roles offered are those the entry allows.
Member cannot be picked. A SuperAdmin page lists the registry with a switch and role checkboxes per
row. Saving settings needs step-up (`RequireStepUp`) and writes its own history row under the
reserved key `history-settings` in the same save.

Turning a type off stops capture and hides its history from other roles. SuperAdmin can still read
the existing rows. Timelines show where tracking was turned off and on.

### Access changes

Who holds a role decides who can read history, so role assign and remove, account enable and
disable, admin password reset, authenticator reset and account unlock by an admin write a row naming the target and the role, under the reserved key
`access-changes`. These are always recorded and shown to SuperAdmin on the settings page.

### Capture

A `SaveChangesInterceptor`, registered on both providers.

- For each added, modified or deleted entry of an enabled type, write one `EntityChange` row: entity
  key, record id, parent key and id, action, changed fields as JSON (name, old, new), actor id and
  username, source, UTC time.
- The actor is `User.Id` from the NameIdentifier claim, never the member id. "System" is used only
  for background work. An anonymous request is recorded as "Anonymous".
- Unchanged values are dropped. A save that changes no kept field writes nothing.
- Organisation config history shows the changed settings inside the JSON, not the two whole blobs.
- Imports are captured with the importing admin as actor. Seeders are not captured.
- Index on entity key and record id, and on parent key and id.

The change and its history row commit together or not at all. To keep that safe:

- The interceptor is a singleton that reads the actor through `IHttpContextAccessor`, because the
  context is pooled.
- Old values are collected before the save. New records get their row after the database assigns the
  id.
- It opens its own transaction only when none exists and the save touches a tracked type, and keeps
  the checked connection open that `TransactionAwareRetryStrategy` provides.
- History rows are detached if the save fails.
- Registration order against `SecurityStampCacheInterceptor` is fixed so cache eviction runs after
  the commit.
- The behaviour is tested on PostgreSQL as well as SQLite.

The app never edits or deletes history rows, except for redaction below. A test enforces this, and
`EntityChange` cannot itself be registered. There is no automatic purge in this version.

### Writes that skip the change tracker

Capture does not see `ExecuteUpdate`, `ExecuteDelete` or raw SQL.

- Payment verify, reject and due settlement (`FinancialService`) keep their current guarded updates
  and write their history rows explicitly in the same transaction. Reject gains a transaction (owner,
  2026-12-28). These rows follow the same settings, field lists and masking as the interceptor, and
  each of the three paths has its own test.
- Other such writes on registered types become normal saves. Known ones: single and bulk member
  archive including news unpublish and EC term end (`MemberService_Approval`), and alumni sync
  (`MemberService_Sync`). Converted writes use `IgnoreQueryFilters` where archived rows must still be
  reached, with a test that a bulk archive ends the EC term (bug tracked as item 101.2).
- A test scans the source for `ExecuteUpdate`, `ExecuteDelete` and `ExecuteSql*` and fails on any use
  that is not on an allow-list giving the reason.

### Child rows are updated in place

Member saves today remove and re-add academic, professional and EC rows
(`MemberService_Profile`, `MemberService_Search`), so every save would log deletes and adds and each
record id would change. Those paths change to match rows by id and update them. A row with no id is
added, a stored row that is not sent is removed, and an id that belongs to another member is refused.
The web admin, web profile and mobile profile screens already send the ids back.

### API

- `GET /api/admin/history/{entityKey}/{recordId}`, paged, newest first. 404 for an unknown key, or a
  disabled one unless the caller is SuperAdmin. 403 when the caller's role is not in the viewer list.
- `GET /api/admin/history/{entityKey}/access`, returns only whether the caller can view the type.
- `GET` and `PUT /api/admin/history/settings`, SuperAdmin only.
- `GET /api/admin/history/access-changes` and `GET /api/admin/history/settings/changes`, paged,
  SuperAdmin only.
- `POST /api/admin/history/members/{memberId}/redact`, SuperAdmin only, step-up.
- The history routes require a signed-in caller who holds a non-member role, and check the caller's
  roles against the setting on every request.
- For `member`, the response also merges that member's kept business events from `ActivityLog`,
  returning only time, type, description and actor name. No IP address, user agent or metadata. An
  actor name is shown only where the stored id's meaning is known.
- All routes go into `docs/API_CONTRACT_REGISTRY.md`.

### Component

`<app-entity-history entityType="member" [entityId]="id">` in `GHCAA.Web/src/app/common/`. It asks the
access route on load and renders nothing when the answer is no, so hosts need no checks of their own.
Rows load only when opened. It sends `X-Skip-Error-Notify` so a refusal raises no toast. Each row
shows time (`dd-MM-yyyy` plus time), actor, action and a field table of old and new values. Values are
shown as plain text, never as HTML. It uses the shared loading panel, pagination and theme tokens.

First version places it on the admin member detail screen. Other screens follow by adding the tag.
Owner, 2026-12-28: that screen is open to Admin and SuperAdmin only, so no separate history screen is
built. Other viewer roles take effect once a screen they can open carries the component.

### Activity event retention

Owner, 2026-12-28. `DataRetentionService` keeps business events that have a member id: approval,
rejection, approval reversal, archive, restore, reactivation, payment verified or rejected, and
credential revoke or reissue, added to the existing kept types in `Constants.Retention`. Login, password and API request rows are still purged after 365
days. IP address and user agent are cleared from kept rows after 365 days. The alumni sync event
stops being logged against member 1 and carries no member id.

### Redaction

Owner, 2026-12-28. For an erasure request, SuperAdmin can redact one member: old and new values in
that member's history rows, including child rows, and the description, metadata, IP address and user
agent of their activity rows, are blanked. Field names, actor and time remain. The redaction is itself
recorded. It does not change the member record, email or application logs, or database backups.

## Constraints

- Migration ships with its designer file and goes into the plan's migration ledger.
- Controllers do not touch the DbContext.
- DataAnnotations, not FluentValidation.
- `docs/SRS.md` has no retention wording today. A requirement covering history, retention and
  redaction is added.
- Reads of history write an application log line only, so who viewed a record cannot be answered
  later. This is a known limit.

## Left to the builder

The JSON shape, paging size, and the look of the settings page within the existing admin styles.
