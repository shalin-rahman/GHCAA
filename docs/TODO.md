# GHCAA PLATFORM TASK TRACKER

## STANDING RULES — apply to everything, not to a phase

These are not tasks and never close. They bind every change from the date given onwards, and they are
deliberately **outside the work breakdown and outside the requirement set**: they are not WBS
activities, they carry no component, they are not FR or NFR entries, and `wbs.py` does not count them.
A rule that applies to all work cannot also be a piece of work without double-counting it.

**SR-1 — Nothing may read as machine-written.** Set 2026-09-03 by the user, applying from now on and
retroactively to any file a change touches. It covers everything the project produces: code comments
and doc-comments in C#, TypeScript, Dart and SQL; markdown docs; the dissertation in `docs/book/`;
commit messages; TODO entries; and user-facing strings in the applications. Plain, short sentences.
No filler openers, no restating what the code already says, no praise of the work, no em-dash-and-tricolon
cadence, no heading-banner comments. A comment earns its place by explaining a gotcha, a reason, or an
assumption a caller has to know. Where a file already has a comment style, match it rather than
imposing this one on lines nobody touched.

Restated and widened 2026-09-03: write everything in plain, simple words. This is not only about
avoiding the words a model reaches for. It rules out the elegant sentence as well: the clever
construction, the abstract noun where a verb would do, the phrase that sounds considered but takes
two readings. If a shorter, more ordinary sentence says the same thing, it is the correct sentence.
A reader should never have to work out what a line means before they can act on it.

This holds for the dissertation too, where a plain sentence is not a lesser academic register but a
clearer one. It holds for the instruments in `docs/book/instruments/`, which somebody has to follow
while running a session, and for anything else the project produces.

The rule is enforced where it can be and by attention where it cannot. `docs/book/build/lint.py`
carries the banned-vocabulary list and fails `build.py --strict` for the dissertation; the root
`CLAUDE.md` states the same rule for code and docs, and it is checked by review. If a check ever has
to be silenced to get a green run, the text is what changes, not the check.

Two carve-outs, because the rule would make them worse rather than better. Requirement statements
keep their "The system shall …" form, which is ISO/IEC/IEEE 29148 and is meant to be uniform and dull.
Generated tables — the WBS, the activity list, the traceability matrix — keep whatever shape the
script produces, since their value is that a machine wrote them from evidence.

**SR-3 — This file is the only task list.** Set 2026-09-03. Every actionable item lives here, in a
numbered area, with a status, a priority and its dependencies. Nowhere else: not a parallel list in
memory, not a checklist inside a design document, not a "next steps" section at the end of a report,
not a TODO comment in code standing in for a tracked item. A second list is worse than no list,
because the two disagree and nobody knows which is current.

Two consequences follow. Anything an item quotes from elsewhere is a pointer, not a copy. And an item
records what is true, including where the work was wrong: an entry that reads better than what
happened is a defect in the record, and the record is the only project-management evidence this
project has.

**SR-4 — Entries are written by an analyst for a developer.** Set 2026-09-03. Every item, open or
closed, reads as an analyst, architect or QA engineer specifying work for a developer to carry out.
It never reads as somebody's private note to self, and it never narrates whoever wrote it. No first
person, no reasoning aloud, no self-assessment.

An open item states the work required and carries an **Acceptance:** line saying how completion will
be judged, which is what makes it an assignment rather than an intention. A closed item records what
was delivered and what verified it, being a clean strict build, a test, or a command that can be
re-run. Findings are raised rather than confessed: a defect is raised against a section, its impact is
stated, and work ruled out is recorded as out of scope with the reason.

The unit of work is a **work package**, not an "area". The word was changed on 2026-09-03 because a
work package is the standard breakdown unit, which is what `docs/book/build/wbs.py` computes from
these headings and what Chapter 11 calls them. Both heading forms parse while the rename runs.
Work Package 78 is the pattern to follow.

**SR-5 — A cross-reference carries its subject, not only its number.** Set 2026-09-03. Applies to the
dissertation, the outline and every document in `docs/`. Write "§12.8, where the research questions
are answered", not "§12.8". The number stays, so the reader can still turn to it; the phrase is there
so that they do not have to. One clause is enough, and it names what is at the destination rather than
repeating what the sentence already said.

The reason is that a reference the reader has to resolve is a reference most readers skip, and a
dissertation that only makes sense to somebody willing to page back and forth does not survive an
examiner reading it once, straight through. The same rule covers a reference to a figure, a table, a
requirement identifier or a domain constraint.

**SR-2 — Every area carries its schedule facts inline.** Set 2026-09-03. Each area heading is
followed by a metadata line so that the activity list, the durations and the dependency network can be
generated instead of reconstructed:

```
<!-- wbs: component=C17 start=2026-09-02 end=2026-09-03 after=64,65 -->
```

`component` is the code component from the `CODE` table in `docs/book/build/wbs.py`; `start` and `end`
are ISO dates; `after` is a comma-separated list of area numbers this one depended on. Omit `start`
and `end` where commits carry the dates already — `wbs.py` reads git for those and only needs the
stated dates for work that left no commit, which is the fourth evidence class of Chapter 11. Omit
`after` where nothing blocked the area. `wbs.py --check` fails on an area with no component, from
either this line or the `CODE` table, so the mapping cannot silently rot. Adding the marker by
hand is optional: `python docs/book/build/wbs.py --sync` writes one for every area that has none,
taking the dates from the area's own `[DONE]` stamps and the component from the source paths it
names, and `--sync --dry-run` shows what it would write first.

**SR-6 — A test change may not reduce coverage, and a new test is checked against existing coverage
before it is written.** Set 2026-09-04 by the user, applying to every test suite this project has:
`GHCAA.Tests` (NUnit), `GHCAA.Web`'s spec files (vitest), and `GHCAA.Mobile/test` (Flutter). Before
adding a test, check whether an existing test already exercises the same setup and assertion shape.
Where one does, extend or parameterize it (`[TestCase]` in NUnit, `it.each` in vitest, a table-driven
loop or shared `group()`/fixture in Dart) rather than pasting a near-copy beside it. Where the existing
suite already has a shared helper for the setup in question, use it; where several tests independently
reimplement the same setup and none of them is the natural shared helper yet, that duplication is
itself a defect worth fixing in the same change, not a pattern to add a fourth copy of. Write a new,
separate test only when no existing test covers the case.

The other half of the rule is the one that bounds the first: consolidating tests must never cost a
real assertion. Two tests that look alike but exercise a different branch, status value, or failure
path are not duplicates and stay separate. A change that merges tests runs the full suite before and
after and reports both counts; a drop in count with no corresponding branch actually removed is a
defect in the change, not a cleanup. A pair that looks redundant but the change's author is not certain
about is flagged in place, left untouched, and named to the user — never silently deleted. The
2026-09-04 audits of all three suites (`GHCAA.Tests` 532→532, `GHCAA.Web` 381→383, `GHCAA.Mobile`
93→93, all held at zero net coverage loss with several genuine duplicates removed) are the worked
example of what this rule asks for.

**SR-7 — A new item is checked against the existing tracker before it is opened.** Set 2026-09-04 by
the user, generalising the reconciliation process Work Package 82 ran once against `docs/materials/
REVIEW.md` into a standing rule for every future addition to this file, not only a review's findings.
Before adding a new numbered item, search this file for one that already covers the same problem —
compared by root cause, affected component and intended outcome, not by title wording, since
"centralise X" and "remove duplicate X handling" can be the same underlying work said two ways. Where
a match exists: reuse it as-is if it fully covers the finding, expand it if the finding adds a genuinely
new sub-scope, or mark it superseded with a reason if the finding shows it is no longer the right
approach. Open a new item only when no existing one covers the ground, and say in the new item what was
checked and why it did not already exist there — the "Reconciliation done before writing these items"
paragraph at the top of Work Package 82 is the pattern to follow. This does not relax SR-3: there is
still exactly one list, and this rule is about not padding it with near-duplicate entries.

**SR-8 — A refactoring carries its justification, not just its description.** Set 2026-09-04 by the
user, applying to every refactoring this project has already done and every one it has yet to do.
A tracker entry, commit message or report row that says only *what* was moved, split, merged or
renamed is incomplete. It must also say **why**: the concrete duplication, coupling, defect or cost
that made the change worth doing, and what is different afterwards. "Split `MemberService`" is a
description; "split `MemberService` because one 1,577-line file holds the registry, the approval
workflow, profile updates and search, so any change to one of them re-reads and re-tests all four"
is a justification.

The reason is that a refactoring with no recorded cause cannot be reviewed, cannot be argued against,
and cannot be undone safely by anyone who was not in the room — it reads as taste. It also guards
against the failure REVIEW.md §4 and §25 both warn about: a change made because a pattern is
textbook-correct rather than because a real problem demanded it. If the justification cannot be
written down, that is evidence the refactoring should not be done.

This is retroactive in the same limited sense SR-1 is: when a past refactoring is touched or cited,
its justification gets written down then, rather than triggering a sweep of the whole history. It
applies equally to the refactorings named in `docs/archive/ARCHITECTURE_AUDIT_2026-09.md`, which is why every
row in that report's refactoring backlog carries a problem statement and an evidence line rather than
a recommendation on its own.

**SR-9 — `[ONHOLD]` marks an item blocked on something outside this session, not just unstarted work.**
Set 2026-09-06 by the user. `[TODO]` means the next available session can pick the item up and finish
it; `[ONHOLD]` means it cannot move without an action only the user (or the Association) can take —
rotating a live credential, deciding a data-protection policy, granting dashboard access — so leaving
it `[TODO]` would misrepresent it as ready work sitting in a queue. An `[ONHOLD]` item still carries its
priority and depends-on tags and still counts as open, but `wbs.py`'s remaining-effort estimate excludes
it (a P0 blocked on the user rotating a key is not 4 hours of anyone's engineering time), and
`tracker.html` renders it like any other open state. Move an item back to `[TODO]` the moment the
blocker clears; do not leave it `[ONHOLD]` out of habit once it is actionable again.

---

## PRIORITY INDEX (triaged 2026-08-30 — re-triage when this drifts, don't trust it blind per `gotcha_todo_status_drift`)

Every open `[TODO]` item as of this date, grouped by severity/urgency. This index is a pointer, not a
duplicate — the full item text with context stays at its Area location; update both when an item's
status changes.

### DONE 2026-09-15 — Chapter 11 duration assumptions (64.7), kept for the arithmetic record

Five activities left no commit, so `docs/book/build/wbs.py` now carries a **calculated assumption** for
each, with the arithmetic printed beside it. Run `python docs/book/build/wbs.py` and either confirm
each rate or give a better one. Nothing else in Chapter 11 can be finished until these are settled,
because the project's total effort figure (97 days, about 4.4 person-months) rests on them.

| ID | Activity | Assumed | Rate to confirm |
|---|---|---|---|
| U1 | Elicitation interviews | 2 days | 35 min contact per participant; write-up at 1× contact time |
| U2 | Governing-document analysis | 5 days | 1,500 words/hour for clause-by-clause classification of 43,000 words |
| U3 | Formal technical review | 2 days | 2h preparation + 2h session + 1h logging, per session |
| U4 | Stakeholder discussion | 2 days | 30 min of discussion per feedback area, 18 areas |
| U5 | Incident response | 1 day, **not added** | 2h diagnosis per incident, before the first fix commit |

**Confirmed 2026-09-15, by the author:**
- **U1** — no extra prep or write-up time beyond the interview contact time itself; the 1x write-up
  ratio stands as assumed.
- **U3** — one formal review session happened, 3 July 2026; there was no second formal session. The
  three files in `docs/materials/IMPLEMENTATION_REVIEW_1.md`–`_3.md` are additional evidence of the
  same relevance cycle at finer grain (see §4.2), not a second formal review — U3 stays at one session.
- **U4** — the 18 stakeholder exchanges were a genuine mix, roughly half held as meetings/calls and
  half as written messages; the 30-min-per-area rate is kept as a blended average across both forms.

U2's reading rate is still open to challenge. U5 is deliberately not added to the total: those four
incident dates carry 9, 7, 10 and 2 commits, so the fix work is already inside the measured days and
counting it twice would inflate the figure.

64.8 closed on 2026-12-31: Table 4.2 in §4.7 gives probability, impact and RE = P × C on the 1 to 5 scale.

### P0 — CRITICAL (blocked on the user; cannot be closed from a coding session)
- **34.D17** — [DONE 2026-10-31] Preprod missing columns from the old `EnsureCreated` build. The
  owner opened the member list and a member's profile on preprod on 2026-10-31 with no error, so
  the `42703` member-summary queries now return data. 34.D19 was confirmed on preprod on
  2026-11-05, so F2 no longer waits on this group.

### Closed or held by user decision (moved out of the P0 list on 2026-10-09 and 2026-10-31)
- **82.31 / 62.31** — 82.31 on hold and 62.31 dropped (WONTDO) since 2026-10-31, by owner decision. 631 real alumni records, including all 631
  password hashes, are literal `InsertData` values in eight committed migrations, so a clean clone of
  this repo builds a database full of real personal data. Editing `Seed/members.json` does not reach
  it, and no environment variable turns it off. Needs a decision on the history purge and a forced
  password reset before any code moves. `docs/SEED_CLASSIFICATION.md` has the per-file breakdown.
  Both items sit in `docs/TODO_ARCHIVE.md`.
- **48.2** [WONTDO 2026-09-18, user decision] (merged 2026-09-15 with 47.10's credentials half and
  48.13) — Live production secrets committed to git (JWT signing key, DB passwords, Gmail app
  password, Render deploy-hook URL) in `docs/deploy_connection.txt`/`docs/deploy_conn_Info.txt`,
  `.env.remote`, `build_output/appsettings*.json`, `docs/RENDER_DEPLOYMENT.md`. Separately, the live
  SuperAdmin password sat in git history (`docs/archive/BUSINESS_REVIEW_PLAN.md`) since before it was even
  set live — doc text is redacted, but the password itself was never independently rotated. Would
  have needed the user to rotate every credential via the relevant dashboards, then `git rm --cached`
  + `.gitignore` (done) + a history purge (`git filter-repo`). User decided against the rotation/purge;
  closed without remediation. No coding-session action can reopen this without a fresh user decision.

### P1 — HIGH (security surface / explicitly time-sensitive / blocking other work)
- **37.1i–37.1l, 37.1n** — Election ballot secrecy (review 2026-09-27). All done as of 2026-10-09. Spec 023.
- **84.86**: [DONE 2026-11-07] Anonymous callers can open unpublished news posts by Id.
- **37.1m**: [PARTIAL] The vote receipt and the tracking-code list are built. Automated web, mobile
  and API checks pass. The server receipt PDF has also been inspected in headless Chromium at
  desktop size and a 390x844 viewport using a Bengali test election. Printed in Chrome 156 and Edge
  157 on 2026-11-12, dark and light theme, against a mocked API. That run found the print view came
  out blank: the show rule for `.vote-receipt` lost to the `body:has()` hide rule on specificity.
  Fixed in `styles.scss` (same fix for `.invitation-card`), with `print-styles-guard.spec.ts` to
  catch it again. A 40-seat receipt was cut off after one page; it now prints in normal flow and runs
  onto page two. Still needs a live look on a phone, held under 84.50. The receipt itself comes
  from the server (37.14o).
- **37.14o**: [PARTIAL 2026-10-29] Depends on 37.1m. The server-made receipt uses QuestPDF and the
  bundled Noto Sans Bengali font, shows cast time in Bangladesh time (`dd-MM-yyyy HH:mm`), and the
  cast reply includes its PDF without ballot choices. Web
  and mobile keep the PDF on the device and offer it for download/share. If local storage fails,
  both clients tell the voter to download it before leaving. The API passes request cancellation
  through receipt generation and still returns the tracking code when PDF generation fails.
  Focused API, web and mobile tests pass. Headless Chromium confirms the Bengali title, code, cast
  time and no-choice text fit on the page at desktop and 390x844 sizes. Remaining: inspect it on a
  physical phone.
- **34.D19** — [DONE 2026-11-05] Member cards show "Batch: N/A" because the rename migration for the
  org academic record never ran. Confirmed on the local database on 2026-11-04 (586 of 586 org
  records) and on the preprod directory on 2026-11-05 (every card shows a batch). F2 is no longer
  blocked by it.
- **7.22**: [DONE 2026-11-01] Render, `appsettings.Preprod.json`, the root `.env.preprod` and
  `GHCAA.Mobile/.env.preprod` all use `https://ghcaa-ryl6.onrender.com`.
- **37.13e**: [DONE 2026-10-23] Ballot key procedure and protocol, with a test vector sealed outside .NET.
- **37.12w**: [DONE 2026-10-21] Open-polling readiness gate on the API, web and mobile. Polling
  opens only when the roll, candidate list, ballot key, appointments, polling window and the four
  Chief Commissioner attestations are met.
- **37.1s, 37.1v, 37.1t, 37.1u** — [DONE] Ballots are sealed under the returning officer's key
  (37.1s, 2026-09-27), a key replacement needs a second person (37.1v, 2026-10-01), an election
  must name an empty future EC period, and winners take office when that period is made active
  (37.1t, 37.1u, 2026-10-09).
- **37.1w** (P0) — Done 2026-09-29. Step-up is open to any signed-in user, so members can vote
  on web and mobile.
- **37.1y** (P0) - Done 2026-10-05. A failed code email now says so on web and mobile. Preprod
  email itself is still down; 7.26 tracks the fix.
- **7.26** - Code done 2026-10-14: a Brevo sender, since Render blocks SMTP. Since 2026-10-15 an
  admin picks the sender in Settings; `EmailSettings:Provider` is the fallback. Owner step: Brevo
  account, verified sender, API key on Render, then pick Brevo. Update 2026-10-31: the Brevo keys
  are on Render, Brevo is picked in Settings, and preprod `/health` reports email Healthy. Still to
  check: a sign-in code email reaches an inbox.
- **7.28** - Code done 2026-10-19: uploads can live in an S3-compatible bucket, and the local
  preprod uploads are copied into `ghcaa-storage`. Owner step: storage variables on Render, and
  copy any upload made on the live site since its last deploy before redeploying. Update
  2026-10-31: the storage variables are on Render and `/health` reports file storage Healthy.
  Still to check: an upload made on preprod still loads after a redeploy.
- **37.12a–37.12b** — [DONE 2026-09-29] Election settings section in OrgConfig, and a configurable
  `ElectionPersona` table with its own admin screen.
- **37.12c**: [DONE 2026-09-30] ElectionOfficial role, and role lists on web and mobile.
- **37.12d**: [DONE 2026-09-30] Appointments with accept and a signed declaration, on the backend,
  web and mobile, with the migration that copies the old officer rows.
- **37.12e**: [DONE 2026-10-01] Per-election permission check on every election write, and the
  admin handover.
- **37.12f**: [DONE 2026-10-01] Two-person rule for publish, polling, key replacement, close,
  declare and archive, with the key fingerprint on the vote screen.
- **37.12g**: [DONE 2026-10-10] Declare sets the end date on every appointment, login and refresh
  refuse a non-member official after it, and archive revokes every appointment.
- **88.1–88.5** — The May 2026 alumni batch's delivery mechanism (a dedicated EF migration) no longer
  exists in the tree after the WP62 seed refactor; `InstitutionDataSeeder`'s empty-table-only model
  can't deliver it to a live DB either. Extending the existing bulk-import feature into an idempotent,
  atomic, PaymentHistory-covering path instead, plus a preview grid so bad rows get caught before
  commit, per `docs/specs/008-idempotent-member-batch-import/`.
  Not started; 88.4 needs a reachable dev/preprod database that isn't available from a coding session.
- **47.13.3–47.13.7** — Mutation-coverage remediation, remaining after 47.13.1/47.13.2 closed
  2026-09-04 (`AuthController` non-Login actions incl. the step-up endpoints, 20 tests; `LookupsController`
  full CRUD, 12 tests; backend suite 532→564, zero regressions).
- **48.18a**: 48.18/48.19 (dependency/CI supply-chain hardening) done 2026-09-04: packages bumped
  to latest `9.0.x`, CI Actions pinned to commit SHA, Docker base images pinned by digest, NuGet
  lockfiles added with `--locked-mode` restore in CI. What remains: a live-Postgres migration-apply
  check the bump couldn't get in this session (no reachable Docker daemon).
- **49.1(a) done 2026-09-05 / 49.2** — Custom-role UI no longer implies real access: relabeled, hinted,
  and the "Create System Administrator" role select restricted to Admin/SuperAdmin only. 49.1(b) (a
  real permission system) stays a fully-specified plan, not started — needs a confirmed concrete need
  first. 49.2 (system-admin disable/enable) has its own "DECISION NEEDED" gate, untouched. **49.3 done
  2026-09-04**: admin-initiated reset shipped for both members (a real token-revocation gap closed) and
  system admins (new), including the auth-flow fix the original plan missed (system admins have no
  email to look the reset up by).
- **46.5**: Org-wide Financial Ledger has zero rows post-import; aggregate income/expense view doesn't
  reflect the ~৳47,000 in per-member fees that ARE recorded correctly.
- **82.16 done 2026-09-04** — Financial ledger and payment rows now record who changed them and when,
  and are soft-deleted rather than removed. The rule for which entity classes need audit fields is
  `docs/ARCHITECTURE.md` §4, which splits entities into Class A (evidence) and Class B (recreatable
  content). Left two named gaps open as 82.29 (`ECMember` has two removal semantics) and 82.30
  (`Member`/`User` use `IsArchived` where the rule says `IsDeleted`), both below P1.
- **82.32 done 2026-09-05** — Full bug sweep of the financial/payment/event stack plus a client-side
  pass: 22 confirmed defects fixed (guest-payment crash, a casing bug letting event fees auto-induct
  members, five silently-emptied admin event screens, CSV formula injection, a poll double-vote race,
  a UTC-shift bug corrupting every admin event-date edit, silently-discarded participant limits, two
  broken receipt downloads, wrong dues on mobile, dead news links, wrong admin page titles). One item
  deliberately deferred as 82.33 (mobile receipt download needs a package decision, not a quick fix).
  All three test suites green throughout.
- **82.14**: The same audit did not cover the Angular or Flutter clients (two research streams
  returned nothing). 82.14 closed 2026-09-06 (TODO_ARCHIVE), so `docs/archive/ARCHITECTURE_AUDIT_2026-09.md`
  now covers the clients too.
  82.32's client bug sweep is not a substitute — see its note there.
- **84.1–84.3** — Done for seven domains. State-transition tables, a validation matrix, and
  endpoint contract tables in `docs/specs/002-workflow-contracts-and-validation/`. Moved to
  docs/TODO_ARCHIVE.md on 2026-10-14.
- **84.42**: [ONHOLD] Mobile step-up is built (37.1w); only a real-device check of the admin step-up routes is left. Found by 84.5.
  (84.41, the same-area `Forbid(string)` 500, is done.)
- **100.1**: [DONE 2026-12-14] Public news and jobs links lead to the sign-in page; the public header has no Join button.
- **100.2**: [DONE 2026-12-14] `index.html` fixes the preprod host in the canonical link and JSON-LD. The author tag stays (owner, 2026-11-17).
- **100.3**: [DONE 2026-12-15] Members choose which mail they get; batch, type and custom sends skip opted-out members and the admin batch screen shows the count.
- **100.4**: [DONE 2026-12-15] Batch email shows its counts in a confirm dialog, then queues to a background worker with a progress bar; no member is mailed twice.

### P2 — MEDIUM (real, no urgency signal)
- **84.87**: [DONE 2026-11-07] Theme color audit, branded contrast fixes and the Light/Dark browser check.
- **84.89**: [DONE 2026-11-07] Mobile offline accent fallback gave button text only 3.23:1 contrast.
- **84.98**: [TODO 2026-11-07] Theme gaps left after 84.87: light surface check, 8-digit hex order, fixed white text on the primary, mouse focus rings.
- **37.1p**: [PARTIAL 2026-12-17] Election rules still open. Built (S26): the two-person recount decision, the consent gate on acceptance and the per-seat reopen of nominations, then (S29) unopposed seats, the uncontested declare and approved paper ballot counts. Open: the client screens (S32, S33).
  Spec 023 Phase 3. The officer conflict check moved to 37.16e on 2026-10-31. The reopen-nominations rule (37.12z) was merged in on
  2026-10-21. Multi-place seats and the tie rule (37.1o), filled ER
  forms (37.1q) and device details on the turnout record (37.1r) are done and archived.
- **37.16e**: [PARTIAL 2026-12-17] Officer conflict check. Backend built (S25): `CheckConflictAsync` in `ElectionAccessService`,
  the refusals on nominate, add candidate, scrutinise, appoint and accept, and `POST`/`GET api/elections/{id}/conflicts`. Each refusal is a 409 with a code from
  `Constants.Elections.ConflictErrors`. Open: the client screens for the refusal reply and the declaration (S32, S33). Appointments made before this change stay;
  the S32 dashboard query lists any official who is also a proposer or seconder.
- **37.16f**: [DONE 2026-12-15] One voting-member rule (`Constants.Membership.VotingTypes`) for the roll and amendments.
- **37.16g**: [DONE 2026-12-15] Declare seats winners through the manual committee checks; a refusal is a 409 and nothing is declared.
- **37.16h**: [DONE 2026-12-16] Moderated candidate photo. Backend (S22), web, mobile and walkthrough step (S23) built. The upload sits on the nominee's own row, not the proposer's form, because only the nominee may upload. Open gap: the public nominations list hides `PhotoPath` and `PhotoStatus` until a photo is approved, so after a reload a nominee sees "No photo" while it is Pending or Rejected. A nominee-visible route or field would fix it; that is a contract change. Smaller follow-ups from the review: the officials dashboard gives no message on a 409 and keeps old reason text after a decision, a slow nominations response can overwrite a newer election's list, the photo `img` lacks `appImgFallback`, mobile reads file size with a blocking call and does not catch picker errors, and the walkthrough photo block carries on when the upload input is missing. Light and dark browser check not done.
- **84.55**: The gallery create route binds the EF entity. Found by the 2026-11-03 spec review.
- **84.65, 84.67**: Owner answers of 2026-11-03: a web admin page for scholarships and password
  change in the mobile app. The third answer, credential revoke and reissue in the web admin (84.68),
  closed on 2026-11-07.
- **37.14t**: [DONE 2026-11-26] Built 2026-11-12: each filled print writes a record with a random id and a SHA-256 of the printed content, the QR code holds only that id, and the verify page shows the stored details. The live-stack walkthrough passed on 2026-11-25. The owner scanned a printed QR code with a phone on 2026-11-26 and the verify page showed the record (plan S06).
- **37.16i**: [DONE 2026-11-25] Officials with Count and ManageSetup list an election's print records on the web and revoke one with a reason; mobile lists them read only (plan S05).
- **37.16j**: [DONE 2026-11-21] Two revokes at once on local PostgreSQL leave one `RevokedAt` and one audit entry; a failed audit write rolls the claim back.
- **37.16k**: [DONE 2026-11-25] Print verification gets its own rate limit; repeat downloads reuse the row (plan S04).
- **37.16m**: [DONE 2026-11-26] The election walkthrough now revokes a print on the officials Print records table instead of through the API.
- **37.16n**: [DONE 2026-11-26] The member ballot uses compact seat cards and choice rows, the public "Who runs this election" block spaces its groups apart, and the ballot fingerprint wraps on a phone.
- **84.100**: [DONE 2026-11-21] The 36-file load failure no longer occurs (130 of 130 files, twice); ci-local now fails the web step on any failed spec file.
- **92.1–92.5** — No approval flow can be switched off or given to another role; all are
  hardcoded AdminOnly. Spec 022 first.
- **67.5**: [DONE 2026-12-31] The book is 75 Word pages from Chapter 1 to the References.
- **42.1–42.5** — Done 2026-10-21 by merging into 37.14s (form wording from settings, print any form
  blank or filled).
- **51.4–51.5** — Remaining file-storage hardening: broader regression coverage and admin-configurable
  settings.
  tests, compression settings not admin-configurable yet.
- **47.10**: Missing profile photos for most of the 631 bulk-imported alumni (data gap, not a bug).
- **27.8**: No enforced ≥80%/file coverage threshold (would fail today if enforced).
- **28.32 / 8.8** — i18n (English+Bengali): dependencies present, extraction not started. 28.33 closed WONTDO 2026-11-13 (8.8 covers it).
- **44.16**: Three unrelated Flutter classes all named `FamilyService` (deferred rename risk).
- **7.16, 8.5, 8.7** — Mobile hardening and local storage (SSL pinning, local database, state hydration). 8.3, 8.4 and 8.6 are done. Other performance work is under Work Package 98.
- **12.1–12.6** — [DONE] Process items (API-change checklist, contract registry, mobile log
  capture), moved to docs/TODO_ARCHIVE.md on 2026-10-14.
- **52.5**: Mobile's separate "quick create gallery" dialog — left as-is, a future cleanup decision.
- **82.3 / 82.4 / 82.5 / 82.7 / 82.8 / 82.10a** — Cross-cutting engineering gaps measured 2026-09-04: no
  API versioning against an independently shipped mobile client; three error-response shapes; 55 copies
  of claim parsing in the controllers; seven Angular components bypassing the service layer; paging
  applied to only a fraction of the list endpoints; and no published API contract to diff, the OpenAPI
  document being served in Development only.
- **100.5–100.13** — Gaps from the public and admin site reviews of 2026-11-17, each with its member
  portal and mobile part: link previews, page titles and a built sitemap (100.5); privacy, terms and
  FAQ pages (100.6); skip links and menu state (100.7); fees on the home page (100.8); a web
  notifications page and bell (100.9); event pass QR, web check-in and attendance list (100.10); admin
  dashboard trends and a real status badge (100.11); one shared data table (100.12); a warning before
  leaving a changed form (100.13).
- **100.19**: [TODO 2026-11-17] Refund ledger with a second person's approval and no gateway call (owner, 2026-11-17).

### P3 — LOW / PLAN-ONLY (large unbuilt features, no current pressure)
- **Work Package 37** (37.4, 37.5, 37.7, 37.9, 37.10) — cohorts and reunions, the In Memoriam register,
  bilingual UI, geographic chapters and the annual impact report. 37.2, 37.3, 37.6 and 37.8 are done and archived.
- **6.2**: Alumni referral system for jobs/internships.
- **62.56a–62.56g** — Export and import of the organisation profile, settings and configurations as a zip pack, with a section map,
  a dry-run preview, and "add only" or "override" per section. Zip only (owner, 2026-10-15).
- **61.3**: Drop the `Summary:`-style comment banner in `GHCAA.Tools/db_diag.cs` next time that file is touched.
- **37.16l**: [DONE 2026-11-13] ER-17 gated at Scrutiny; owner kept it there. Handbook Annex B states each form's phase.
- **84.99**: [DONE 2026-11-21] Six migrations wrap `setval` in a DO block; the idempotent script applied twice on an empty database and `Migrate()` built a second one.
- **84.101**: [DONE 2026-11-21] ci-local restores tools, lists the manifests it finds and names a stray one; contract layer 4 of 4.
- **84.102**: [DONE 2026-11-14] Duplicates answer 409 with the reason; backend 105/105, web 21/21, Flutter 3/3, and both the membership and event walkthroughs passed on Windows.
- **84.103**: [DONE 2026-11-27] Academic record rules answer 400 with the reason on profile, registration and admin saves; a refused profile save stores nothing; member 794 check passed.
- **84.104**: [DONE 2026-11-27] The error log write no longer saves a failed request's changes; a refused admin member edit stores nothing; mobile admin edit shows the server's reason.
- **84.105**: [DONE 2026-11-28] The pending payments list names an archived member and tags the row Archived; archiving leaves the payments for the admin.
- **84.106**: [DONE 2026-11-28] Mobile shows GET RECEIPT only on Completed and Refunded payments.
- **84.107**: [DONE 2026-12-14] Pkcs pin raised to 10.0.16, which lifts Microsoft.Bcl.Cryptography past GHSA-jhxf-6qff-p2jg.
- **84.108**: [DONE 2026-12-14] All C# is LF; `.editorconfig` and `.gitattributes` pin it, so a Windows format run matches CI.
- **84.109**: [DONE 2026-12-31] The rules and quality targets the dissertation review found unmet: append-only ledger, amount check, status history, amendment voting, quorum, voter roll, sign-in limit, backup drill.
- **84.4**: Web/Mobile client parity table; depends on 84.3 existing first. (84.5, the
  authorization and error catalogs, is done.)
- **84.6 / 84.7** — Election ballot workflow scope and white-label second-institution deployability —
  product decisions for the project owner, not documentation tasks.
- **84.57–84.64** — Smaller gaps from the 2026-11-03 spec review: one upload-size policy, webp in
  SecureFiles, typed DTOs for four services, the credential expiry date, FCM push, a per-user
  assistant limit, six missing controller test files, and mobile mark-all-read.
- **84.66, 84.69** — Owner answers of 2026-11-03: a per-member cap on archive submissions, and site
  content pages on mobile.
- **100.14**: [TODO 2026-11-17] Admin header search finds menu entries only, not members, payments or events.
- **100.15**: [DONE 2026-11-17] Owner answered the five decisions; build items 100.16 to 100.20 opened, none for the installable web app.
- **100.16**: [TODO 2026-11-17] Per-article public switch, members only by default, on web, portal, admin and mobile.
- **100.17**: [TODO 2026-11-17] Alumni spotlights as a news category with a home page section.
- **100.18**: [TODO 2026-11-17] Newsletter sign-up for non-members with double opt-in, unsubscribe and an admin send.
- **100.20**: [TODO 2026-11-17] Android app links on the preprod host; repeat for the production domain.
- **100.22**: [DONE 2026-12-21] Web directory gains Membership No., affiliation, category and a public-only contact column, plus an Organisations view (`GET /api/networking/organizations`, members only) grouping current employers with the members who work there. Mobile has neither yet.
- **100.23**: [DONE 2026-12-21] Public employer list behind `Features.EnablePublicOrganizations`, off by default: landing page (six rows) and public directory show employer, sector, location and member count from `GET /api/networking/organizations/public`, never names. The count links to the portal Organisations view, so names stay behind sign-in. Mobile parses the flag but shows nothing. Turning it on is the admin's call, since a small employer's count can still point to one person.
- **100.24**: [DONE 2026-12-22] Axe run on 15 public pages found four defects, all fixed: low-contrast "Hiring" pill on the landing page (2.25:1, now `--text-on-accent`), unnamed `<select>` on `/contact` and `/directory` (label `for`/`id`), and an elections index link marked by colour only (underlined). Rerun found none. Scope is public pages at 1280 px in the light theme; signed-in pages, dark theme, narrow screens, keyboard and screen reader are not checked.
- **8.9**: [TODO 2026-11-17] Swap `material.dart` for `material_ui` so CI can leave its Flutter 3.41.5 pin.

<!-- Closed Work Packages (1, 2, 3, 4, 5, 9, 10, 11, 13, 14, 15, 16, 17, 18, 19, 20, 21, 22, 23, 24, 25, 26, 29, 30, 31, 32, 33, 35, 36, 38, 39, 41, 44, 45, 46, 50, 51, 53, 54, 55, 56, 57, 58, 59, 61, 66, 68, 69, 70, 71, 80, 43, 48, 83, 85, 87, 89) moved to docs/TODO_ARCHIVE.md on 2026-09-15 (43, 48, 83, 85, 87 and 89 on 2026-10-11) to keep this file lean. wbs.py reads both files for tracker counts. -->

## WORK PACKAGE 6: CAREER & OPPORTUNITIES

6.2 [TODO] **Priority: P3.** Alumni referral system for jobs and internships

## WORK PACKAGE 7: SECURITY, INFRASTRUCTURE & HARDENING

7.16 [IN PROGRESS] **Priority: P3.** Hardening: SSL Pinning and Binary Obfuscation. Obfuscation is done: `mobile_deployment.yml`'s Android and iOS release build steps now pass `--obfuscate --split-debug-info=build/debug-info`, and that directory is uploaded as a separate `android-debug-info`/`ios-debug-info` artifact (90-day retention) so a crash report from a given release build can still be symbolicated later. SSL pinning is scaffolded, not enforced: `GHCAA.Mobile/lib/core/api/ssl_pinning.dart` gates pinning on `AppConfig.environment == 'production'` (dev/preprod are never affected) and only enforces it once `kProductionCertificateSha1Pins` holds a real value — `ssl_pinning_io.dart` wires the check into Dio via a `SecurityContext(withTrustedRoots: false)` + `badCertificateCallback`, `ssl_pinning_stub.dart` is the web no-op, `api_client.dart`'s `dioProvider` calls it. `kProductionCertificateSha1Pins` is still empty: there is no `.env.production` in this repo (only `.env` for dev and `.env.preprod`) and no way from this environment to fetch or confirm the real production certificate, so pinning stays a documented no-op rather than risk pinning a guessed value and locking out every user until an app update. Remaining step for someone with access to the live production host: run the `openssl s_client`/`openssl x509 -fingerprint` command documented at the top of `ssl_pinning.dart`, add the fingerprint to `kProductionCertificateSha1Pins`, and update `ssl_pinning_test.dart`'s placeholder-state test to assert `isPinningEnforceable('production')` is true. VERIFIED 2026-09-17: `flutter test test/ssl_pinning_test.dart test/mobile_deployment_obfuscation_test.dart` (9 tests: environment gating, enforceability-while-placeholder, fingerprint hex encoding, and a grep-assertion that both CI release build lines carry `--obfuscate`/`--split-debug-info`) and `flutter analyze` on all touched files, both clean.
7.21 [ONHOLD 2026-11-02, until the domain is bought and pointed at Render] **Priority: P2 | Depends on: 7.20, owner DNS.** Check the `www` redirect on the live site. haragangian.com, www.haragangian.com and preprod.haragangian.com did not resolve on 2026-10-05. Once DNS is live the owner adds the Render custom-domain redirect, then `curl -I https://www.haragangian.com/x?y=1` must answer 301 with `Location: https://haragangian.com/x?y=1`. Owner step. Raised 2026-10-05.
7.26 [PARTIAL 2026-10-14] **Priority: P1 | Depends on: 37.1y.** Preprod sends no email, so sign-in codes, step-up codes and every notice fail. Render's free tier blocks outbound SMTP and `GmailEmailService` connects to `smtp.gmail.com:587`. 37.1y made the failure show; this item makes sending work. Code done 2026-10-14: a second sender, `BrevoEmailService`, posts to Brevo's HTTPS API, and `EmailSettings:Provider` picks `Gmail` (the default, so local and dev setups do not change) or `Brevo` as the server default; any other value stops startup in `DependencyInjection.AddEmailService`. Changed 2026-10-15 at the owner's request: an admin picks the sender under Settings, Workflow tab, Email Sender, saved as `Workflow.EmailProvider` in OrganizationConfig. `EmailServiceRouter` reads it on each send, so a switch needs no restart, and a blank or unknown value falls back to `EmailSettings:Provider`. Keys stay in env. `GET healthz` checks the settings of the provider in use (spec 020 FR-016). Docs: `docs/DEPLOYMENT_CHECKLIST.md` §1, `docs/ENV_REVIEW.md`, `docs/CONFIG_DRIVEN_FRAMEWORK.md`, `GHCAA.API/.env.example`. Tests: `BrevoEmailServiceTests` (missing settings, the request sent, no sender name, a refused send, a network failure) `HealthControllerTests` (checks follow the admin pick, then the server default), `EmailServiceRouterTests` (admin pick, server default, a failed config read), `OrgConfigServiceTests` (the provider name is saved normalized) and the org-config web spec. Owner steps left: create a free Brevo account, add and verify the sending address under Senders, create an API key, then set `BrevoSettings__ApiKey`, `BrevoSettings__SenderEmail` and optionally `BrevoSettings__SenderName` on Render, redeploy, and pick Brevo under Settings (or set `EmailSettings__Provider=Brevo`). Close when a step-up code reaches an inbox from preprod and the `EmailLogs` row reads Sent. Local env files (`.env`, `.env.dev`, `.env.preprod`, and `GHCAA.API/.env`, `.env.dev`, `.env.preprod`, `.env.prod`) still need the commented Brevo block from `.env.example`; they hold real values, so the owner pastes it.
  - **Update 2026-10-31.** The Brevo keys are on Render and the admin picked Brevo in Settings. Preprod `/health` reports `EmailService` Healthy. Still to check: a sign-in code email reaches an inbox, and `EmailLogs` shows it sent.
  - **Check 2026-11-02.** The owner confirmed the keys are on Render. `GET /health` on preprod answered 200 with all four checks Healthy. A Gmail setup with its settings filled would pass too, so the inbox check above is still the closing step.
  - **Owner answer, 2026-11-07.** The inbox check has not been done yet. Stays PARTIAL.
7.28 [PARTIAL 2026-10-19] **Priority: P1 | Depends on: none.** Uploads on preprod are lost on every redeploy, because Render wipes the container disk. Raised by the owner on 2026-10-19, who added an S3-compatible bucket (`ghcaa-storage`) to `GHCAA.API/.env.preprod` and asked for all preprod images to move there and be served from there. Code done 2026-10-19: `FileStorage:Provider` picks `Local` (the default) or `S3`; `S3FileStorageService` saves, reads and deletes in the bucket, sharing path rules and image compression with the disk store through `FileStorageServiceBase`; `/api/uploads` streams from the bucket when the provider is `S3`, with the same thumbnail fallback and placeholder; `SecureFilesController`, `IDCardService` and `healthz` read through `IFileStorageService`. Tests: `S3FileStorageServiceTests`, `UploadProxyTests`, `FileStorageRegistrationTests` and new `LocalFileStorageServiceTests` cases; full backend suite 1497 passed. Data: the local `GHCAA.API/wwwroot/uploads` tree (631 files, 62,335,395 bytes) was copied to `s3://ghcaa-storage/uploads` with `aws s3 sync`, and a second dry run found nothing left to copy. Docs: `DEPLOYMENT_CHECKLIST.md` Render variables, `RECOVERY_RUNBOOK.md` Scenario 3 (uploads lost), `ENV_REVIEW.md` registry, spec 020 FR-015.
  - **Open, owner steps.** Set `FileStorage__Provider=S3`, `FileStorage__S3__BucketName=ghcaa-storage` and the four `AWS_*` variables on Render before the next deploy. Files uploaded on the live site since its last deploy exist only on that container's disk and are not in the local copy; they need copying into the bucket before the redeploy, or they are lost with it. Listing them needs the upload paths from the Neon database.
  - **Review findings, 2026-10-20.** The owner asked for the findings left open on 2026-10-19 to follow standard behaviour. `OpenReadAsync` now returns a `StoredFile` with the stream, last-modified time and ETag. `/api/uploads` on S3 and `SecureFilesController` pass these on with range processing on, so a repeat request with `If-None-Match` gets 304, HEAD sends headers only, and `Range` gets 206. The S3 read stream can seek: a read at a new position asks the bucket for that byte range of the same version (`EtagToMatch`). A failed write after image compression now throws after one attempt, without a second upload. A thumbnail delete that fails is logged and does not fail the photo delete, and deleting a thumbnail key deletes only that key, on both stores. `IDCardService` reads the photo from the store first and falls back to the web root for seeded `assets/` photos, refusing a path that leaves the web root. Proxy tests confirm `..` and encoded `%2e%2e` reach the store as `..`, which the store refuses. Left as is, with reasons: S3 `ThumbnailExists` still answers true and the proxy falls back to the full photo, which saves one HEAD request per gallery tile; the S3 health probe is not cached, matching the database probe, and the rate limit on `healthz` bounds it. A code review of these fixes found three more, fixed the same day: the S3 health probe now gives up after `Constants.Deploy.StorageProbeTimeoutSeconds` (5 s) and reports a timeout as Unhealthy instead of an error; a disk file deleted between the exists check and the open now reads as missing instead of a 500; and a test pins that the stores read only under `uploads/members` and `secure_uploads/members`, where every upload is saved (the seeded `uploads/receipts/*.png` payment rows point at files that were never on disk). Tests tagged NFR-P4, NFR-R4 and NFR-S7 in `UploadProxyTests`, `SecureFilesControllerTests`, `S3FileStorageServiceTests`, `LocalFileStorageServiceTests` and the new `IDCardServicePhotoTests`; full backend suite 1519 passed. Docs: spec 020 FR-015 (upload store health check), `DEPLOYMENT_CHECKLIST.md` (the bucket credential needs list rights).
  - **Update 2026-10-31.** `FileStorage__Provider=S3`, `FileStorage__S3__BucketName=ghcaa-storage` and the four `AWS_*` variables are on Render, and `/health` reports `FileStorage` Healthy. That check also passed with local storage, so it does not prove S3 is in use. Still to check: upload a photo on preprod, redeploy, and confirm it still loads.
  - **Check 2026-11-02.** `/health` Healthy again, and three member photos came back byte for byte from `/api/uploads`. That does not prove S3 either: the 631 files under `GHCAA.API/wwwroot/uploads` are tracked in git, so they ship inside the image. The upload-then-redeploy check above is still the closing step.
  - **Owner answer, 2026-11-07.** The upload-then-redeploy check has not been done yet. Stays PARTIAL.

## WORK PACKAGE 8: MOBILE ENGINEERING (TIER-1 STANDARDS)

8.5 [TODO] **Priority: P4.** Persistence: Switch to High-Performance Local DB (Isar/Drift)
8.7 [TODO] **Priority: P3.** State: Riverpod State Hydration (Local local persistence)
8.8 [PARTIAL 2026-10-09] **Priority: P2.** i18n: Unified Localization (English + Bengali). Audit 2026-10-09: `GHCAA.Mobile/lib/core/services/app_localizations.dart` holds a small hand-written `en`/`bn` map. There is no ARB or `l10n.yaml` pipeline and most screen strings are not extracted yet.
8.9 [TODO 2026-11-17] **Priority: P3.** Move the mobile app from `package:flutter/material.dart` to the `material_ui` package. Flutter 3.47 deprecates the old import, and `flutter analyze` treats the 144 resulting infos as a failure, so the mobile analyze job broke on preprod CI. The three workflows in `.github/workflows/` (ghcaa-ci-preprod, ghcaa-ci-standard, mobile_deployment) now pin Flutter 3.41.5, the local version, to keep CI green. To close: add `material_ui` (and `cupertino_ui` for `GlobalCupertinoLocalizations` in `lib/main.dart`), swap the import in about 140 lib, test and integration_test files, re-check golden images, run `flutter analyze` and `flutter test` on the new Flutter, then raise the pin in all three workflows together.
## WORK PACKAGE 12: PROCESS & ENGINEERING STANDARDS

12.8 [DONE 2026-11-07] **Priority: P3 | Depends on: user approval.** `docs/` holds dated reviews, old plans, duplicate proposal versions and two files that carry secrets, next to the live docs. An audit on 2026-10-06 listed what to archive, merge, fix or untrack. Nothing gets moved or deleted until the user approves the list, and any move updates the book build refs and README links in the same change. Requested 2026-10-06.
  - **Owner decision, 2026-11-02.** Untrack `docs/appsettings.txt` and `docs/dgepay_info.txt` with `git rm --cached` (the files stay on disk) and add them to `.gitignore`, as was done for `.env.dev` in 99.5. Then show the archive and merge list for approval before anything moves.
  - **Review, 2026-10-14.** A third file with secrets sits in `docs/`: `docs/deploy_conn_Info.txt`, untracked. The tracked two are `docs/appsettings.txt` and `docs/dgepay_info.txt`. The approval list should name all three.
  - **Owner answer, 2026-10-14.** Leave the three secret files as they are for now. Asked again when the docs clean-up runs.
  - **Owner answer, 2026-11-07.** Show the list first. Next: a table of each file in the 2026-10-06 audit, whether it still exists, the proposed action (archive, merge, fix) and every book build ref or README link that points at it. Nothing moves until the owner ticks the table.
  - **Owner answer and done, 2026-11-07.** The owner approved the clear list plus the two review files; `FORUM_PLAN_2026-05.md` stays. Moved to `docs/archive/` (plain moves, not staged): `ARCHITECTURE_AUDIT_2026-09.md` (its client gap 82.14 closed 2026-09-06), `BACKEND_REVIEW_2026-07-03.md`, `BUSINESS_REVIEW_PLAN.md`, `COVERAGE_SNAPSHOT_2026-05-26.md`, `TODO_ACTIVITY_TITLES.md`, `TODO_IMPLEMENTED_MISSING.md`, `UI_FIX_PLAN.md`, `presentation/GHCAA-Mid_v1.pptx`, and from `proposal-docs/` the v1 and v2 slide PDFs and the nine page images (nothing embedded them). `docs/archive/README.md` says what each file is. Refs fixed in book chapters 3, 7, 8 and 9, the outline, ADR 0004, `BUSINESS_FINDINGS.md`, the master plan, spec 001's inventory, `presentation/README.md` and `coverlet.runsettings`. `wbs.py` lists both the old and the archive path, since `git log` without `--follow` would drop each file's earlier commits. `TODO_ARCHIVE.md` keeps the old paths as history. The three secret files are untracked and all three are git-ignored, so nothing is left to do on them. Checks: prose checker 0 broken references; `wbs.py --check` and the plan check pass; the strict book build still ends with 3 issues that predate this change (quoted commit count 384 against 396 in chapters 4, 7 and 11; five Chapter 3 table captions with nothing under them; 93 open placeholders). Not moved, for the owner: two stray tracked files, `GHCAA.Web/diff_dbcontext.txt` and `GHCAA.Web/diff_scope.txt`.

12.9 [DONE 2026-11-13] **Priority: P3 | Depends on: none.** Review of all 24 folders in `docs/specs` against the code and this tracker, requested 2026-10-20 together with a check of the open election items. Fixed the same day, as plain factual corrections:
  - Spec 001 (platform baseline) and spec 002's task list: 48 controllers, not 45 or 35. Spec 001's domain table now names ElectionAppointments, ElectionPersonas and ElectionRulesUnlock under spec 018.
  - Spec 003 (alumni programmes): status says 37.2, 37.8 and the 37.0 prerequisite are done and 37.5, 37.9 and 37.10 are open. Spec 009 (campaigns, scholarships, archive): 37.3a, 37.2 and 37.6 marked as shipped.
  - Spec 014 (events and content): the gallery upload route is `upload-photo`. Spec 016 (networking): the edge case that called every directory action public now matches FR-002, where `member/{id}` needs sign-in.
  - Spec 017 (communication) no longer calls spec 019 untracked. Spec 019 (assistant): the rate limit is the `GlobalLimiter` in `RateLimitingExtensions.cs`, not the removed `RequireRateLimiting` call in `Program.cs`.
  - Spec 018 (governance and elections): add and remove candidate, count, declare, tie and multi-seat text, FR-023, FR-024, FR-031, SC-002 and the test-coverage note now describe the code as built since spec 023's fixes. The scrutiny-bypass clarification is dropped because `AddCandidateAsync` now adds a Submitted nomination.
  - Spec 020 (platform operations): the health trace rows for FR-014 to FR-016 cite `HealthControllerTests`, and FR-016 is tagged code and test.
  - Status lines: spec 023 (ballot secrecy) remains in progress; see its entries in `docs/TODO.md` for current open work. Spec 024 (performance) has only 98.7 open; 98.34 closed on 2026-12-30; spec 025 (config pack) has FR-18 built and FR-1 to FR-17 not started.
  - Still open, larger than a fact fix: spec 004 (backlog roadmap) lists closed items as active (37.2, 37.6, 47.13, 60.2, 60.5, 65.5, 73.7, 78.12, 81.1 to 81.3, 84.5, 84.6), repeats the 81.1 to 81.3 heading, and quotes 37.8, 37.9 and 37.10 against the wrong subjects. Spec 027-election-engine-fixes (numbered 010 before 84.31) describes a ballot model (`SerialNumber`, `IssuedAt`, `CastAt`) and a "not met" secrecy rule that spec 023 replaced. Spec 011 (election module redesign) has no status line, reads as new work although 37.1h is done, and keeps positions as a fixed enum, which the 2026-10-14 decision under 37.1h-1 reverses. Spec 012 (membership and auth) has no requirement for the configurable access-token lifetime and OTP attempt limit, and its ENH-004 still says the web fee is hardcoded. Spec 013 (profile) FR-022 still says `SecureFilesController` reads `FileStorage:BasePhysicalPath`; it goes through `IFileStorageService` once the S3 work under 7.28 lands. Spec 014 cites drifted line numbers for FR-004, FR-005 and the gallery upload. Spec 017 does not mention the Brevo sender or `Workflow.EmailProvider` from 7.26. Spec 019 says mobile posts `question` while the API binds `Query`, and no tracker item covers that bug. Item 90.1 (ad-hoc reporting) names the column `CreatedBy`; spec 010-ad-hoc-reporting says `CreatedByUserId`.
  - Election check, 2026-10-20: none of the 21 open Work Package 37 items has been built since its text was written. 37.12x (the web election test that fails in a full run) is still at `admin-elections.spec.ts:256` and not skipped; one clean full web run would close it.
  - Update 2026-10-21: 37.12x closed after a full web run passed 792 of 792. 37.1h-1 and six overlapping items (37.12n, 37.12o, 37.12r, 37.12s, 37.12t, 37.12z) were merged into the items that cover them. 16 Work Package 37 items are open now, counted by grepping the item tags.
  - Closed 2026-11-13. The larger fixes are in: spec 004 notes that its 37.9 and 37.10 headings do not match the tracker (its closed items were marked on 2026-11-03 and the 81.1 to 81.3 heading appears once); specs 027 and 011 open with a status line; spec 012 has FR-035 for the token lifetime and OTP attempt limit (its ENH-004 was marked built on 2026-11-03); spec 013 FR-022 reads through `IFileStorageService`; spec 014 cites methods, not line numbers, for FR-004, FR-005 and the gallery upload; spec 017 has FR-032 for the email sender; spec 019 already says `query`, which is what mobile posts, so there was no bug; and 90.1 now names `CreatedByUserId` as spec 010 does. Checked by grep on each file; no code changed.

## WORK PACKAGE 27: TEST COVERAGE IMPROVEMENT

27.1  [IN PROGRESS] Generate low‑coverage report (parse coverage.cobertura.xml). Reporting began 2026-09-16: Coverlet baseline is 59.99% lines and 39.61% branches (7,272/12,122 lines; 1,768/4,463 branches); latest Vitest V8 report is 42.25% lines and 28.44% branches across `src/app` (2,453/5,805 lines; 866/3,045 branches); Flutter LCOV baseline is 14.23% lines (1,392/9,781). All reports are retained by CI. `docs/TEST_COVERAGE_PLAN.md` defines the shared collection, test-selection and threshold method before any threshold is enforced.
27.8 [TODO] **Priority: P2.** Run coverage and enforce ≥ 80 % per file (Still genuinely open, confirmed 2026-08-22: `coverlet.collector 6.0.2` is referenced so coverage *can* be collected locally, but no threshold is enforced anywhere and README explicitly declines to claim a figure. Enforcing >=80%/file would fail today.)

> Reference doc: docs/CONFIG_DRIVEN_FRAMEWORK.md
> DRY/SOLID review completed by Claude Opus on 2026-05-30.
>
> **STATUS AUDIT 2026-08-22.** This area's checkboxes had drifted badly: 21 of its 34 items were
> still marked `[TODO]` while the code had in fact shipped, which made Work Package 28 look like the
> project's largest open block when it is very nearly closed. Every item was re-verified against
> the tree (file existence + symbol grep + `dotnet test`), not against this file. Phases 1, 2, 3, 4
> and the test phase are **done**; 28.29/28.30 are **not applicable** (the `Constants.Branding` /
> `Constants.EmailSubjects` classes they target do not exist). **28.21 is closed as of
> 2026-08-22 by 35.5** — the Flutter registration tier list was deleted, not completed with
> `Guest`, because tiers are admin-assigned only. Only 4 items remain genuinely open:
> **28.25** (a snapshot re-run, unverifiable as
> written; closed 2026-11-26 by the config regression run), **28.32** (ngx-translate), **28.33** (no `.arb` files yet), and the deploy half of
> **28.0**, which is tracked once in **34.D10**.
>
> Where the shipped code deviates from a plan line, the plan line now records the **real** symbol
> name — `isFeatureEnabled` not `isEnabled`, `localePack(locale)` not `t(path)`,
> `API_ENDPOINTS.CONFIG` not `ORG_CONFIG`, Riverpod `orgConfigProvider` not
> `OrgConfigService.instance.load()`. Trust the noted names, not the original wording.

### PRIORITY 0 - BLOCKING (must run before anything else in this area)

28.0  [VERIFIED-STALE 2026-08-22] DB: Apply pending Area-24 migrations, then generate & apply AddOrganizationConfig **STALE ENTRY — code side is done.** Verified 2026-08-22: `20260530092800_AddOrganizationConfig.cs` and `20260703123040_AddOrganizationConfigRowVersion.cs` both exist in `Data/Migrations/PgSql/`, and the Area-24 prerequisites (`PhaseB_S5S8...`, `AddRefreshTokens`) are in the same tree, so Steps 1-3 were carried out. This item is therefore NOT blocking Phase 2/3 (both of which shipped). What remains is purely the *deployment* half — nothing runs the migration tree at startup, so a non-empty preprod DB never receives it. That residual risk is tracked once, in 34.D10; do not re-open it here.
              Step 1: dotnet ef database update --project GHCAA.Infrastructure --startup-project GHCAA.API
              Step 2: dotnet ef migrations add AddOrganizationConfig --project GHCAA.Infrastructure --startup-project GHCAA.API --output-dir Data/Migrations/PgSql
              Step 3: dotnet ef database update --project GHCAA.Infrastructure --startup-project GHCAA.API
              DEPENDS ON: PhaseB_S5S8 + AddRefreshTokens migrations from Work Package 24 applied first

### PRIORITY 1 - PHASE 1 BACKEND (DONE - verify before merge)

(28.1 to 28.9, the OrgConfig backend, done; moved 2026-10-14 to docs/TODO_ARCHIVE.md under Work Package 27)

### PRIORITY 2 - PHASE 2: ANGULAR CONSUMER

> DEPENDS ON: 28.0 (migration applied, GET /api/config returning 200)

### PRIORITY 3 - PHASE 3: FLUTTER CONSUMER

> DEPENDS ON: 28.11-28.16 (Angular consumer pattern validated first)

### PRIORITY 4 - TESTS

> DEPENDS ON: 28.0 (migration), 28.4 (service implemented)
> 28.25 [DONE] Tests: Re-run visual regression snapshots after Phase 2 Angular consumer is done. **Done 2026-11-26 (S08), closed as covered by 28.26's `config-regression.spec.ts`.** Run in `GHCAA.Web` against the local stack, no snapshot update: `npx playwright test tests/e2e/config-regression.spec.ts`, 6 of 6 passed (ghc and default profiles: config loads from the API, date format survives a reload, admin config route). **UNVERIFIABLE AS WRITTEN 2026-08-22.** Its dependency 28.15 is now confirmed done, so the trigger condition has passed — but this is a *run this command* item, not an artifact, so nothing on disk can prove it happened. Either run `npx playwright test --update-snapshots` and record the result here, or close it as superseded by 28.26's `config-regression.spec.ts`.
> Command: npx playwright test --update-snapshots
> WHY: APP_CONFIG references replaced by config-driven values may shift text in layout
> DEPENDS ON: 28.15

### PRIORITY 5 - ADMIN UI (PHASE 4, OPTIONAL)

> DEPENDS ON: 28.12 (Angular OrgConfigService)

### PRIORITY 6 - TECH DEBT CLEANUP (after all phases pass regression)

> DEPENDS ON: All of 28.1-28.28 green; do NOT delete Constants.cs fields before this
> 28.29 [VERIFIED-STALE 2026-08-22] Cleanup: Add DEPRECATED comment to Constants.Branding.* and Constants.EmailSubjects.* **OBSOLETE — nothing to deprecate.** Verified 2026-08-22: `GHCAA.Domain/Constants.cs` contains only `Roles`, `ConfigKeys`, `TemplateCodes`, `Defaults`. There is no `Constants.Branding` and no `Constants.EmailSubjects` class, so there is no field to mark DEPRECATED. Closing as not-applicable rather than done.
> Mark: // DEPRECATED: use IOrgConfigService; pending deletion after 28.30 complete
> 28.30 [VERIFIED-STALE 2026-08-22] Cleanup: Migrate call sites - CommunicationService email subjects + any service using Constants.Branding.* **OBSOLETE — no call sites exist.** Verified 2026-08-22: `grep -rn "Constants.Branding|Constants.EmailSubjects|Constants.Defaults.SupportEmail" --include=*.cs` (excluding bin/obj) returns **zero** hits, so there is nothing left to migrate. Closing as not-applicable.
> Grep: Constants.Branding | Constants.EmailSubjects | Constants.Defaults.SupportEmail
> DEPENDS ON: 28.29
> 28.33 [WONTDO 2026-11-13] Mobile: Add Flutter intl + .arb files for UI-layer strings **PARTIAL, confirmed 2026-08-22:** `intl: ^0.20.2` and `flutter_localizations` are already in `pubspec.yaml`, but there is **no `lib/l10n/` directory and no `.arb` files** — the dependency is in place and the extraction work is not started. **CONFLICT noted 2026-09-27:** `app_localizations.dart` already ships a working flat `en`/`bn` dict + Riverpod toggle (the mechanism 8.8 actually wants) with only ~25 keys covered. Whoever picks this up decides once: extend that dict (cheaper, mirrors 37.7's Angular approach) or migrate to `.arb`/`intl_utils` — do not do both. Recommendation: extend the existing dict and close 28.33 as superseded by that decision, consistent with 28.32's resolution. **Closed 2026-11-13:** superseded by 8.8, which extends the flat dictionary in `app_localizations.dart`, the choice made with 37.7. No ARB pipeline is added.
> RELATES TO: 8.8 [TODO] i18n: Unified Localization (English + Bengali)

## WORK PACKAGE 34: ADMIN-MANAGED SITE CONTENT + MERGED NEWS & NOTICE BOARD (raised by user 2026-08-02)

> User instruction set: (1) update About Us with college + association information, (2) add an On Campus Address to Contact Us, (3) make both manageable from admin, (4) merge News and Notice management, notices may carry PDF documents. Standing constraints: **notices are admin-post-only**; About content is sourced from the GHCAA Constitution text and facts already in the repo **only** (no web research, no invented college facts); web + mobile parity; OrgConfig additions must be industry-standard and configurable; nothing may break.

### 34.A — SiteContent CMS (About Us / Contact intro)


### 34.B — Contact Us on-campus address (OrgConfig)


### 34.C — News + Notice unified


### 34.D — Cross-cutting (raised mid-implementation by user)

34.D7 [DONE] Regenerate the stale mobile goldens (`flutter test --update-goldens`) as a standalone housekeeping task, so a genuinely new mobile regression is not masked by the existing baseline drift. Deliberately kept out of this area — it is unrelated binary churn from a prior session's theme fix. **Count corrected 2026-09-06:** the original "21" is stale — 80.18 found 58 golden/pixel-diff failures against the current tree (confirmed pre-existing, not a regression, via a clean-tree rerun), out of 80 golden PNGs total. Per the note already in `test/flutter_test_config.dart`, these fail locally on any non-Linux font stack and are deliberately skipped in CI (`skipGoldenAssertion`), so this item is about refreshing the baselines for local dev convenience, not fixing a CI-blocking problem. Closed 2026-11-07: `flutter test --tags golden` passes 65 of 65 on Windows. The last four failures were the dashboard goldens, which 84.77 regenerated after its membership label change.
34.D8 [TODO] Live-browser verification of this area: public `/about` (seeded CMS blocks + hardcoded fallback), `/contact` (campus address, phones, map guard), `/news?type=Notice`; admin CMS block edit round-trip; admin notice creation with a PDF and a working public download link; and a **member account confirming it cannot create a Notice** (34.C3). **Blocked by the same local seed/role mismatch as 33.13** — `shalin` and `superadmin` resolve to ordinary alumni members in the local DB, so `adminGuard` bounces `/admin/*`; the local role assignment must be fixed before the admin-side steps can run.
  - **Owner decision, 2026-11-02.** Verify on the local stack. Fix the local admin role through the seeder or the appsettings SuperAdmin path, not hand-written SQL, then do the browser walk.

34.D19 [DONE 2026-11-05] [P1] Every member directory card shows "Batch: N/A (N/A )" (raised by user 2026-10-13: "there was a logic for displaying like, batch of HSC 2001"). The card code is fine: it reads `PassingYear` and `Degree` from the academic record with `IsOrgProfile` set. The data is not. On the local database all 586 `AcademicRecords` rows have the old `IsGHC = true` and an empty `IsOrgProfile = false`, so no member has an org record. Cause: `20260921110115_RenameIsGhcToIsOrgProfile` was committed without its Designer file, so it had no `[Migration]` attribute and EF never ran it. `RepairMissingColumnsAsync` (34.D17, the startup column repair) then saw the model column missing and added it with the zero value. Fix: the migration now carries its attributes and runs guarded SQL. With `IsGHC` alone it renames the column; with both columns it sets `IsOrgProfile` where `IsGHC` is true and drops `IsGHC`. Dry run on a copy of the local database: 586 rows flagged, a second run changes nothing, and the rename-only shape also ends with 586 flagged. Guard test `MigrationBootstrapperSelfHealTests.EveryMigrationClass_IsDiscoveredByEf` fails for any migration class EF cannot find. Open: the fix applies at the next API start; confirm locally and on the next preprod deploy that directory cards show a year and degree. Preprod has not been queried, but it ran the same code, so it is very likely affected.
  - **Owner decision, 2026-11-02.** Confirm on the local database first: start the API and count `AcademicRecords` rows with `IsOrgProfile` set (586 expected), then check a directory card.
  - **Local check, 2026-11-04 (owner asked again that day).** Read-only queries on the local PostgreSQL database `GHCAADB_v2`: `RenameIsGhcToIsOrgProfile` is in `__EFMigrationsHistory`, the `IsGHC` column is gone, and all 586 `AcademicRecords` rows have `IsOrgProfile` set, one per member, each with a passing year and a degree. Browser check the same day, local stack, public `/directory` without a login: 40 cards loaded ("Showing 40 of 588 members") and the 12 read all show a batch line such as "Batch: HSC (Science) 1995" or "Batch: Bachelor (Pass) (Humanities) 1985". The directory counts 588 members against 586 org records, so two listed members have no org record and are worth a look before preprod. Left: deploy to preprod and confirm cards there with 34.D17 and 34.D18; that unblocks F2 and 95.2.
  - **Preprod check, 2026-11-05 (owner said it was probably done).** The fix is in commit `f02bd170` on `origin/preprod`. Browser check of the public preprod `/directory` without a login: "Showing 20 of 631 members", and all 20 cards show a batch line such as "Batch: HSC (Science) 1995", none "N/A". 34.D17 and 34.D18 closed on 2026-10-31, so the F2 gate is clear. Not checked: the database row count on preprod, and whether any of the 631 members has no org record (the local copy had two).
  - **Plan review, 2026-10-14.** F2 waits for this to be confirmed on preprod, with 34.D17 and 34.D18, because F2 adds a migration on the same chain. Plan: `docs/specs/023-election-ballot-secrecy-and-standards/delivery-plan.md`, Fast track.

## WORK PACKAGE 37: ALUMNI-ASSOCIATION DEPTH — ELECTION ENGINE, SCHOLARSHIPS, PHILANTHROPY, MEMORY (raised by "what outstanding/extra ordinary matters can be incorporated on this project", 2026-08-23)

> Origin: a deliberate look at what a mature college alumni association does that this codebase
> does not yet model. Work Package 36 published the *documents* of governance and the *categories* of
> money; Work Package 37 builds the *machinery* behind them. Every item below is scoped against what the
> repository actually contains today, and — per `feedback_keep_lightweight` — **none of the ten
> requires a new npm or NuGet dependency.**
>
> **Evidence, money.** `GHCAA.Domain/Enums.cs` declares
> `FinancialCategory { MembershipFee, RegistrationFee, Donation, Event, Maintenance, Salary,
> Utilities, ReunionFee, Sponsorship, Grant, Refund, Other }`. Four of those values —
> `Donation`, `ReunionFee`, `Sponsorship`, `Grant` — **exist only as ledger labels an admin can
> pick when hand-entering a `FinancialRecord`.** There is no scholarship, no reunion and no grant
> application anywhere in the 45 files under `GHCAA.Domain/Models/`. The ledger can *record*
> philanthropy; the product cannot *conduct* most of it — the one exception is `Campaign`/
> `CampaignPledge` (37.3), which already exists and is a rollout gap, not a modelling gap.
>
> **Evidence, elections.** Work Package 36 shipped seven election documents as read-only markdown and 18
> blank ER-forms split out of the handbook. The only election-adjacent tables are `ECPeriod`
> (`Title`/`StartDate`/`EndDate`/`IsActive`) and `ECMember` (`MemberId`/`ECPeriodId`/`Position`/
> `StartDate`/`EndDate`/`ChangeReason`) — i.e. **the result of an election, recorded by hand after
> the fact.** There is no `Nomination`, `Candidate`, `Ballot`, `VoterRoll` or `ScrutinyDecision`
> model. `Poll`/`PollOption`/`PollVote` are a general opinion-poll feature with no eligibility
> roll, no secrecy separation, no nomination phase and no returning-officer role; they are not a
> ballot and must not be overloaded into one.
>
> **Evidence, people.** `Member` has no batch/session/graduation field at all — cohort identity
> lives on `AcademicRecord` (`AdmissionYear`, `PassingYear`, `IsOrgProfile`, `Degree`, `Subject`), which
> is where every batch query in this Area must read from. There is no obituary, chapter, or
> oral-history model, and no i18n: `GHCAA.Web/package.json` carries neither `@angular/localize`
> nor `ngx-translate`, and every string in the app is hardcoded English in a template.
>
> **Capabilities already paid for (use these; do not add libraries).**
> `GHCAA.Infrastructure` already references **QuestPDF 2026.2.3** and **QRCoder 1.8.0**, both used
> by `IDCardService` (`QuestPDF.Settings.License = LicenseType.Community` is set in its ctor, and
> `GetQrDataUri` is the working QR pattern). Server-side PDF generation and QR encoding are
> therefore free for 37.1 and 37.8. `ClosedXML` is present for spreadsheet export.
> `GHCAA.Web` already has `jspdf` + `jspdf-autotable` for client-side documents and `xlsx` for
> sheets. `INotificationService.CreateNotificationAsync` / `BroadcastNotificationAsync` is the
> in-app messaging channel; `ICommunicationService` is the email channel.
>
> **DI:** `GHCAA.Infrastructure/DependencyInjection.cs` reflects over every class whose namespace
> contains `"Services"` and registers it scoped against each `GHCAA.Application.Interfaces`
> interface it implements. **A new `GHCAA.Infrastructure/Services/XService.cs` implementing
> `IXService` needs no registration line.** Do not add one.
>
> **Conventions every item must follow.** Domain models: `int Id`, `= null!` on required strings,
> nullable navigation properties (`public Member? Member { get; set; }`),
> `ICollection<T> X { get; set; } = new List<T>();`, `DateTime CreatedAt { get; set; } = DateTime.UtcNow;`.
> Enums go **inside** `public class Enums` in `namespace GHCAA.Domain` (consumers write
> `using static GHCAA.Domain.Enums;`). Service methods end `CancellationToken cancellationToken = default`,
> return `Task<bool>` for mutations and `Task<XDto?>` / `Task<IEnumerable<XDto>>` for reads.
> Controllers are `[ApiController]` + `[Route("api/<area>")]` + `[Authorize]` at class level with
> `[AllowAnonymous]` applied **per action**. Angular routes are lazy
> (`loadComponent: () => import('./public/x/x').then(m => m.XPage)`) and feature-gated with
> `canActivate: [featureGuard('<flag>')]`; each new flag is declared in
> `core/models/org-config.model.ts` (`FeatureToggles`), defaulted in `core/services/org-config.service.ts`,
> and referenced by any nav entry in `core/services/nav.service.ts` (`feature: '<flag>'`).
> Endpoints go in the matching block of `core/constants/app.constants.ts` (`API_ENDPOINTS`),
> function-valued when they take a route parameter. Styling: tokens only, every control inside
> `.form-group`, no inline `style=""` — see the `ghcaa-design` skill.
>
> **Seed/deploy constraint — applies to all ten.** Runtime uses `Database.EnsureCreated()`, which
> is a **no-op on a non-empty database**, and migrations are not run at startup
> (`gotcha_ensurecreated_no_op_existing_db`). A new table therefore does **not** appear on preprod
> just because the model compiles, and `HasData` seed edits never reach it. Work Package 36 solved this
> once with `GHCAA.Infrastructure/Data/ConstitutionSeeder.SyncAsync(context, logger, ct)` — an
> idempotent boot-time syncer called from `Program.cs` behind a `CanConnectAsync()`/`LogWarning`
> guard. **Copying that pattern per feature is the fallback, not the plan.** 37.0 makes the real
> migration path a prerequisite, because four more bespoke syncers is a smell.
>
> **Recommended sequence: 37.0 → 37.3 → 37.2 → 37.1**, with 37.5 taken opportunistically (it is
> the smallest item in the Area and needs no new UI shell). 37.7–37.10 are independent and may be
> scheduled at any point after 37.0.

  - **37.1m Printable receipt and published tracking codes [PARTIAL 2026-10-09] Priority: P1 | Depends on: 37.1i, 37.1l, decision D1.** No receipt exists. Web print stylesheet with `window.print()`, mobile PDF on the device, both built on the client only. Tracking-code list published after close with no choices. Spec 023 FR-015, FR-016 and its receipt and print standard. Built 2026-10-09: the receipt is made from the choices held in memory on the confirmation screen and printed once (web print rule on `.vote-receipt` in `styles.scss`, mobile PDF through `Printing.sharePdf`, nothing written to disk). `GET /api/elections/{id}/tracking-codes` is anonymous and waits for the count, not only for polling to close, because receipt rows are in cast order until the count rewrites them. Test: `GetTrackingCodesAsync_StaysHiddenUntilTheCountHasRun`. Left: look at the printed receipt in a browser and on a phone. The first plan also bundled a Unicode font for the mobile PDF, since the default Helvetica cannot draw Bengali names; 37.14o replaced that with a server-made receipt. Decided 2026-10-14: Noto Sans Bengali, bundled in the mobile assets. Session F1. Update 2026-10-20: a font alone does not fix the receipt. The Dart `pdf` package (3.12.0) shapes only Arabic text, so with Noto Sans Bengali bundled the vowel signs that sit before a consonant (ি, ে, ৈ) would still print after it and joined letters would break apart. Waiting on the owner to choose how Bengali names reach the PDF. Plan: `docs/specs/023-election-ballot-secrecy-and-standards/delivery-plan.md`, Fast track. Decided 2026-10-20: the receipt is made on the server with QuestPDF and a bundled Noto Sans Bengali font, which shapes Bengali text correctly. It prints the receipt code, the election and the time, and no choices, so nothing about the vote is sent to or kept on the server. Built under 37.14o.
  - **37.1p Recount, candidate consent, spoiled and unopposed seats [PARTIAL 2026-12-17] Priority: P2 | Depends on: 37.1k.** Plan session S26 built the recount decision, the consent gate and the reopen; S29 built the unopposed and spoiled parts. S26: `DecideRecount` is a two-person `ElectionApprovalAction` that is always on (not in `TwoPersonActions`); `RunOrRequestRecountAsync` stores the request under the recount id. `RecordRecountAsync` refuses a second undecided request for a seat (`recount-pending`). `DecideNominationAsync` refuses an acceptance without `ConsentAt` (`consent-missing`). `ReopenNominationsAsync` opens one seat for `NominationReopenDays` (default 3). The roll has no freeze date field, so the limit is `PollingOpensOn` (`reopen-too-late`); a freeze date would need a new column. The election walkthrough already saves consent before scrutiny, so its accept step still fits. It has no step yet for the consent refusal, the reopen or the two-person recount decision, and it was not run for S26; S32 adds those with the client screens. Clients: no change yet (S32, S33). S29 built (2026-12-30): a seat with one accepted nomination is left off the ballot and counted as elected with no votes, results carry `isUnopposed` (worked out, not stored), `DeclareUncontested` is an always-two-person approval that declares from CandidateList when no seat is contested, and paper ballot counts are entered with `Count`, approved by a different person with `Declare`, block the count until approved and print on the closing form. The election walkthrough has the unopposed seat and the paper count steps but was not run; it has no uncontested declare, which needs a second election. The web approval list has no label for `DeclareUncontested` (or `DecideRecount`) until S32. Original text: unopposed and spoiled rules not built. Spec 023 FR-020, FR-021, FR-023 and FR-024. The officer conflict rule (FR-022) was split out to 37.16e on 2026-10-31. The unopposed rule and the recount window need the constitution checked first. Decided 2026-10-11 and 2026-10-14, no constitution read needed: recount request per seat, approved by the Chief Commissioner as a two-person step; officials cannot be nominees in the same election and declared conflicts (self-declared at acceptance, the Chief Commissioner can add) keep them out of that candidate's decisions; unopposed seats are left off the ballot and declared at declare, and an election with every seat uncontested goes from CandidateList to Declared as a two-person step with step-up; paper counts entered by a polling officer and approved before the count. Sessions F2 and F3. Merged 2026-10-21 from 37.12z: when a seat has no valid candidate, the Chief Commissioner reopens nominations for that seat only, for a period set per election (default 3 days) that ends before the roll freeze; a seat still empty at polling stays vacant until a 95.5 by-election. Update 2026-10-20: not built. The F2 migration waits until 34.D17 to 34.D19 (the preprod start-up and migration repairs) are confirmed on preprod, as the delivery plan says. Plan: `docs/specs/023-election-ballot-secrecy-and-standards/delivery-plan.md`, Fast track. The gate cleared on 2026-11-05. **Scope (session 4, recount and consent):** the F2 schema for recount requests per seat and candidate consent, the recount request and two-person approval in the service, consent required before a nomination reaches the candidate list, and the per-seat reopen of nominations with its period (default 3 days, ending before the roll freeze). **Scope (session 5b, unopposed and spoiled):** unopposed seats left off the ballot and declared at declare; an all-uncontested election going from CandidateList to Declared as a two-person step with step-up; paper spoiled counts entered by a polling officer and approved before the count. Screens for both parts land in session 6. **Acceptance:** a recount request on a declared seat needs a second approver and is audited; a nomination without consent cannot reach the list; a seat with no valid candidate can be reopened alone and a seat still empty at polling stays vacant; an unopposed seat is absent from the ballot and declared with its single candidate; an all-uncontested election declares without polling only through the two-person step; spoiled counts appear in the count only after approval. Each rule has a service test, and existing count and declare tests still pass. **Plan check 2026-11-13.** The recount and consent schema already exists from 37.14m (`ElectionRecountRequest` with its decision fields, `Nomination.ConsentAt`, `Election.RecountWindowEndsOn`). Session 4 adds the two-person decision, the consent rule and `ElectionSeat.NominationsReopenedUntil`. One row per filing stays, with at most one undecided request per seat (plan S24, S26). Plan cards S26 and S29 (checked against the code on 2026-11-15): the approval enum is `ElectionApprovalAction` (there is no `ElectionApprovalKind`); S26 adds `DecideRecount`, the consent gate and nomination reopening, S29 adds `DeclareUncontested` and the approved paper count. The card wins where this entry differs. Fixed 2026-12-30: an election with every seat vacant can be declared uncontested, and a paper count changed on another server now refuses the stale approval (EnteredAt and ApprovedAt are concurrency tokens, no migration).
  - **37.16e Officer conflict check [PARTIAL 2026-12-17] Priority: P2 | Depends on: 37.1k.** Split from 37.1p on 2026-10-31 so it is tracked on its own. No code stops an official from being a candidate, proposer or seconder in the same election, or from ruling on a nomination they are tied to. `SubmitNominationAsync`, `AddCandidateAsync` and `DecideNominationAsync` in `ElectionService`, and `AppointAsync` and `AcceptAsync` in `ElectionAppointmentService`, have no such check. Decided 2026-10-14: a member with a live appointment in an election cannot be nominee, proposer or seconder in it, and a nominee, proposer or seconder cannot be appointed in it. The official declares conflicts with a candidate (spouse, parent, child, sibling) when accepting, and the official or the Chief Commissioner can add one later. Each declaration is audited. An official with a declared conflict, or who proposed or seconded a candidate, takes no part in that candidate's scrutiny, recount or appeal. Schema in F2 (`ElectionConflictDeclaration`); the check goes in `ElectionAccessService` so every path uses one rule. F2 waits for 34.D17 to 34.D19 on preprod. Tests: each path refused with a named reply, a decision by an untied official still allowed, and a declaration added after acceptance taking effect at once. Web and mobile: the refusal reply shown on nominate, add candidate, appoint and accept; the declaration step at acceptance on both clients. When done, drop the "not built yet" wording in `docs/Elections/00-Election-Master-Overview.md` (section 2 item 6, step 13, section 6, the VVSG table). Plan: `docs/specs/023-election-ballot-secrecy-and-standards/delivery-plan.md`, session F2. The F2 gate cleared on 2026-11-05. **Scope (session 4):** the `ElectionConflictDeclaration` schema in the F2 migration, the check in `ElectionAccessService` called from all five paths, and the declaration on accept. The client screens land in session 6. **Acceptance:** the tests listed above pass; each refusal returns a named reason the clients can show; every declaration writes an audit row; the overview doc no longer says "not built yet". Plan card S25 (checked against the code on 2026-11-15): `CheckConflictAsync` is not in the code yet; the card adds it with `Constants.Elections.ConflictErrors` and the routes `POST` and `GET api/elections/{id}/conflicts`. The card wins where this entry differs.
  - **37.16f One voting-member rule for elections and amendments [DONE 2026-12-15] Priority: P2 | Depends on: none.** Found by the 2026-11-03 spec review (spec 018 ENH-007). The rule that a voting member is Founding, Executive or General is written twice: `ElectionService.FreezeVoterRollAsync` (`ElectionService.cs:326`) and `GovernanceService.cs:412-414`. A change to one leaves the other behind, so a member could vote on an amendment but not in an election, or the reverse. Move it to one shared place both services call. **Acceptance:** one definition, used by both services; a test per service shows each membership type gives the same answer in both; existing roll-freeze and amendment tests still pass. **Scope (session 3):** backend only; one place for the rule, both services call it. Goes before 37.1p so session 4 writes its rules once. Plan card S20 (checked against the code on 2026-11-15): `MembershipRules` is not in the code yet; the card adds `GHCAA.Domain/MembershipRules.cs` and `Constants.Membership.VotingTypes`. The card wins where this entry differs. **Closed 2026-12-15 (S20).** `Constants.Membership.VotingTypes` lists Founding, Executive and General, and `MembershipRules.IsVotingMember` reads it. `GovernanceService.VoteOnConstitutionAsync` calls the method; `FreezeVoterRollAsync` filters on the same list in the SQL query. Tests: `MembershipRulesTests` (every type), `FreezeVoterRoll_TakesOnlyVotingTypes`, `VoteOnConstitution_RefusesNonVotingType`. The local election walkthrough borrows members 200-228, all Active General, so it is unchanged.
  - **37.16g Declare an elected member through governance [DONE 2026-12-15] Priority: P2 | Depends on: none.** Found by the 2026-11-03 spec review (spec 018 ENH-004). Declaring a result adds `ECMember` rows directly (`ElectionService.cs:592`), so the governance rules on assigning a post (handover checks, term dates, audit) are skipped. **Acceptance:** declare goes through the governance assignment path; a test shows a declared winner gets the same record and audit row as a manual assignment; the declare tests in `ElectionServiceTests` still pass. **Scope (session 3):** backend only; declare calls the governance assignment path instead of adding `ECMember` rows itself. No client change. Plan card S21 (checked against the code on 2026-11-15): the shared step is a new `GHCAA.Infrastructure/Services/EcMemberAssigner.cs`; it opens no transaction and sends no notification. The card wins where this entry differs. **Closed 2026-12-15 (S21).** `EcMemberAssigner.AssignAsync` holds the checks `AssignMemberToRoleAsync` used (member Active, position active, not already holding it, multi-seat position not full, single seat not held), and both manual assignment and `DeclareAsync` call it. Declare passes `canReplaceHolder: false`, so a held seat is refused, never replaced. There is no separate audit row: the record is the `ECMember` row with `ChangeReason` "Elected: <title>", the same shape a manual assignment writes, plus the election's own Declared audit entry. The assigner takes no actor id. A refusal throws `CommitteeRefusalException`; declare rolls back its own transaction, or leaves the approval service's transaction to roll back, and returns 409 `COMMITTEE_REFUSED` with the reason ("Nothing was declared. <name> could not join the committee: ... Fix that, then declare again."). The election stays in Counting and a two-person approval stays open. Owner decisions 2026-12-15: a winner who is no longer Active is refused the same way; there is no SuperAdmin override, the cause is fixed with the governance tools (end a term, reactivate the member, restore the position) and declare is run again. Clients: web already shows the problem detail on declare and approve; the mobile management screen snackbar now shows the server reason (it said "Action failed: <exception>"), and the mobile approvals screen already did. Contract: `docs/API_CONTRACT_REGISTRY.md` 2026-12-15 entry. Tests: `Declare_WinnerGetsSameRowAsManualAssignment`, `Declare_SeatAlreadyFull_RollsBackAndSaysWhy`, `Declare_WinnerNoLongerActive_RollsBackAndSaysWhy`, `ApprovedDeclare_RefusedWinner_KeepsTheRequestOpen_AndCanBeApprovedAfterTheFix`, `Declare_CommitteeRefused_Returns409WithCode`, `Approve_CommitteeRefused_Returns409WithCode`, and the mobile 'a refused declare shows only the server reason'. Left open: declare runs at ReadCommitted while manual assignment is Serializable, so a manual assignment racing a declare into the same period could still add a second holder; this predates S21.
  - **37.16h Moderated candidate photo [DONE 2026-12-16] Priority: P2 | Depends on: none.** Found by the 2026-11-03 spec review (spec 018 ENH-005). `SubmitNominationAsync` copies `PhotoPath` from the request as given (`ElectionService.cs:368`), so a nominee can point the ballot photo at any path. The photo should come through the upload pipeline and be checked by an official before the ballot shows it. **Acceptance:** the photo is uploaded through the existing file validation, an unknown path is refused, the ballot shows a photo only after an official approves it, with tests on the service and on both clients. **Scope (session 3):** backend, web and mobile. Photo approval state on the nomination (status, who approved, when) needs a column, so session 3 carries one small migration that lands before session 4's F2 migration. Plan cards S22 and S23 (checked against the code on 2026-11-15): the status is a new enum `NominationPhotoStatus`, the migration is `AddNominationPhotoApproval`, and an unapproved photo falls back to the profile photo. The card wins where this entry differs.
    - **2026-12-16, S22 (backend) built.** `POST /api/elections/{id}/nominations/{nominationId}/photo` takes the nominee's image through `IFileValidationService` (5 MB) and stores it as Pending; the request's `photoPath` is ignored. `.../photo/approve` and `.../photo/reject` need ElectionStaff, step-up and DecideNominations, and write one audit entry each. Ballot and public list show the approved photo, else the profile photo, and hide a pending or rejected status. Migration `20261216130000_AddNominationPhotoApproval` (ledger row 5) dry-run on a fresh DB and a GHCAADB_v2 copy: apply, rerun after deleting the history row, roll back to `20261216120000`, apply again; photos on Declared or Archived elections became Approved, the rest Pending, blank paths None. Election filter 605 passed, 1 skipped (record DTO guard included).
    - **Review changes beyond the card.** Approve and reject take `{ photoPath, reason? }` naming the photo the official saw, and answer 409 when it changed; `PhotoPath` and `PhotoStatus` are concurrency tokens, so a decision racing an upload or a second decision also gets 409. The reason is capped at 500 characters.
    - **Follow-ups, not built.** A pending photo is reachable by anyone who has its GUID URL, because nomination photos use the public `Photo` upload type. A replaced photo file stays on disk; old paths may point at shared files, so nothing is deleted. Elections that are open at deploy have their photos set to Pending, so officials must approve them again (release note for G-REL). Missing file storage answers 500, not 503. The nominee cannot read the reject reason yet; S23 or a later item should show it.
  - **37.12y Extend polling [PARTIAL] Priority: P2 | Depends on: 37.12w.** Decided 2026-10-11: up to 24 hours at a time, at most twice, while Polling is open. Chief Commissioner, two-person, step-up, reason required, logged. Decided 2026-10-14: voters are told through the existing notification service and the board shows the new closing time. A third request is refused and points to the L3 void-and-rerun procedure. Session F3. Plan: `docs/specs/023-election-ballot-secrecy-and-standards/delivery-plan.md`, Fast track. Decided 2026-11-12 (owner): set per election. `OrgConfig` election settings hold the defaults (24 hours, 2 extensions); the Chief Commissioner may set lower limits when creating the election, never higher. The per-election fields go in the F2 migration (session 4). **Scope (session 5a):** the extension request, second approval with step-up and reason, the new closing time on the election and the board, the voter notification, and the audit row. Screens land in session 6. **Acceptance:** an extension within the election's limits moves the closing time only after a second official approves; a request over the hour limit, a third request (or one over the election's lower count), a request outside Polling and a request without a reason are each refused with a named reason; voters get one notice per approved extension; every request and approval is audited; per-election limits above the `OrgConfig` defaults are rejected at creation. Each case has a service test. Plan card S28 (checked against the code on 2026-11-15): the card adds the approval action `ExtendPolling` and the route `POST api/admin/elections/{id}/polling-extension`. The card wins where this entry differs.
    - **2026-12-23, S28 (backend) built.** `POST api/admin/elections/{id}/polling-extension` raises an `ExtendPolling` approval that always needs a second person; `SuperAdminActsAlone` does not bypass it. The approve step rechecks, moves `PollingClosesOn`, counts the extension, audits and sends one notice per eligible voter (a failed notice does not undo the extension). The officials handbook has a "Void and rerun an election" section for the used-up case. Not built: the request form and the board closing time (S31).
  - **37.13f Incident response, threat model and compliance table [PARTIAL 2026-10-10] Priority: P3 | Depends on: none.** Two short documents and a table mapping each standards requirement to the code or TODO item that meets it. Standards §17 and §19. Plan: `docs/specs/023-election-ballot-secrecy-and-standards/plan-officials.md`. Raised by the online-voting review, `docs/Elections/00-Election-Online-Voting-Review.md`, 2026-10-04. The threat model names the design a trusted-server secret ballot and says what that does and does not protect: who can link a voter to a ballot (the server operator during polling, someone holding a polling-day backup and the key file), what the client is trusted with, and where the Render platform boundary sits. The incident procedure covers a lost or leaked key, a suspected link between voter and ballot, and a stopped poll. A logging and retention note lists what the vote and count routes log and for how long. Draft written 2026-10-09 in `docs/Elections/09-Election-Security-and-Compliance.md`, left open for the committee. It holds nine *[to confirm]* points (Neon backup and point-in-time settings, Render log retention, retention of vote dates and the activity log, severity levels). Gaps it found: `docs/DEPLOYMENT_CHECKLIST.md` asks for a Neon branch before a migration with no warning that a branch taken during polling is a copy of the sealed rows; a failed count writes no log line of its own; no backup schedule, RTO or RPO is written down. Update 2026-10-10: `docs/Elections/09-Election-Security-and-Compliance.md` now has a row for each area of the standards section 21 matrix. Software integrity and availability are marked as gaps to confirm. The nine *[to confirm]* points above are still open. Code check 2026-10-14: 11 *[to confirm]* points left. Session F7. Plan: `docs/specs/023-election-ballot-secrecy-and-standards/delivery-plan.md`, Fast track. Decided 2026-11-12 (owner): hosting is the free Neon plan and the free Render plan. **Scope (session 9):** close the 11 *[to confirm]* points in doc 09 against the free-tier limits (Neon history window and backups, Render log retention, sleep on idle), mark availability as a known limit with no SLA, write the backup schedule with RTO and RPO, add the polling-time branch warning to `docs/DEPLOYMENT_CHECKLIST.md`, and add a log line for a failed count. The owner confirms the dashboard values. **Acceptance:** doc 09 has no *[to confirm]* left, or each one left names the owner as the source still owed; every standards matrix row points at code or a tracker item; the checklist carries the branch warning; a test shows a failed count writes its log line.
    - **Card S51, 2026-11-20.** The plan card closes the *[to confirm]* marks in doc 09 from the free Neon and free Render hosting decision, adds a warning to `DEPLOYMENT_CHECKLIST.md` that a push to `preprod` deploys, and makes a failed count log a warning without the key. The regulation point stays with the owner (gate F7).
  - **37.13g Manual accessibility check of the vote screens [TODO] Priority: P3 | Depends on: none.** WCAG 2.2 AA checklist run once with keyboard only and a screen reader. Standards §13. Plan: `docs/specs/023-election-ballot-secrecy-and-standards/plan-officials.md`. Checklist drafted 2026-10-09 in `docs/Elections/10-Election-Accessibility-Checklist.md`, one table per screen (vote, receipt, tracking-code check, results). Rows for the abstain label and help line, untouched seats, and the ineligible notice added the same day for 37.1z. Not yet run; it needs a person with a keyboard and NVDA or TalkBack. Run when F5 and F6 close. Plan: `docs/specs/023-election-ballot-secrecy-and-standards/delivery-plan.md`, Fast track. **Scope (session 9, after the session 6 screens):** run every table in doc 10 on web with keyboard and NVDA, and on mobile with TalkBack; fix what fails or file it as its own item. **Acceptance:** each row in doc 10 has a pass or a linked item, with the date, browser or device and screen reader recorded.

  - **37.14a Key copy count and holder confirmation not held [PARTIAL] Priority: P3 | Depends on: 37.13e.** Decided 2026-10-11: the Association sets the number of sealed key copies (default 2, at least 1) and the Chief Commissioner names the holders, each a different appointed official who is not a candidate and who confirms receipt. No setting, table or check holds any of this. Doc 11 and handbook section 5 give it as procedure and say so. Owner decision 2026-10-27: polling opening waits until the configured copy count matches recorded copies and every configured holder confirms receipt (see 37.12w). For implementation, use the existing election settings in `OrgConfig` unless review finds a concrete constraint; store holders and confirmations and expose unmet custody readiness. Session F3. Plan: `docs/specs/023-election-ballot-secrecy-and-standards/delivery-plan.md`, Fast track. **Scope (session 5a):** the copy-count setting in `OrgConfig` (default 2, at least 1), holder rows with confirmation time, the holder rules, and the readiness check that blocks opening polling. Screens land in session 6. **Acceptance:** polling cannot open until recorded copies match the setting and every holder has confirmed; a candidate, an unappointed official or the same official twice is refused as a holder; a holder can confirm only their own copy; each step is audited; readiness lists what is missing. Each rule has a service test. Plan card S27 (checked against the code on 2026-11-15): the key methods are `SetBallotKeyAsync` and `RecordKeyDestroyedAsync` (there is no `SetKey` or `DestroyKey`); the card adds `ConfirmKeyCopyAsync` and the readiness item `KeyCopies`. The card wins where this entry differs. Update 2026-12-23 (S27): holders, confirmation and the `key-copies` readiness item are built. `SetBallotKeyAsync` takes the holder appointment ids, `ConfirmKeyCopyAsync` and `GetKeyCopiesAsync` are new, replacing the key clears the old copies, and recording destruction marks every copy. Routes: `POST api/elections/{id}/key-copy/confirm`, `GET api/elections/{id}/key-copies`. The holder picker and confirm screens are left for S31 and S33, so this stays PARTIAL.
  - **37.14d Audit chain cascades from Elections and a cut tail is not detected [DONE 2026-12-17] Priority: P2 | Depends on: 37.13a.** The audit table has a foreign key that cascades from `Elections`, so deleting an election removes its chain. Entries cut off the end of the chain cannot be detected without a chain head held outside the database. Half done: ER-29 and the public board print the chain head, and the move to Restrict is left. Decided 2026-10-14: foreign key to Restrict, and the chain head hash printed on ER-29 and the public board. Session F2. Update 2026-10-20: ER-29 now prints the chain head hash in its declaration table, the same value as the public board, and "Not declared" before that. Test `ER29_PrintsTheAuditChainHead`. The foreign key change to Restrict is in the F2 migration, which waits for 34.D17 to 34.D19 on preprod. Plan: `docs/specs/023-election-ballot-secrecy-and-standards/delivery-plan.md`, Fast track. The gate cleared on 2026-11-05. **Scope (session 4):** the audit table's foreign key to `Elections` set to Restrict in the F2 migration, on both PostgreSQL and SQLite. **Acceptance:** deleting an election that has audit entries fails and leaves the chain whole (test on each provider); `ER29_PrintsTheAuditChainHead` still passes; a test shows a chain with its last entry removed no longer matches the printed head. Plan card S24 (checked against the code on 2026-11-15): migration `ElectionF2` sets the audit foreign key to Restrict and adds the F2 tables and columns. The card wins where this entry differs. Closed 2026-12-17 in S24: the audit foreign key is Restrict on PostgreSQL (migration `20261217100000_ElectionF2`; a delete of an election with audit entries is refused) and on SQLite (`DeleteElection_WithAuditEntries_Fails`). `Chain_LastEntryRemoved_NoLongerMatchesPrintedHead` shows a cut tail no longer matches the printed head. `ER27C_PrintsTheAuditChainHead` still passes.
  - **37.14f Ten-year purge by request [TODO] Priority: P3 | Depends on: none.** Merged 2026-10-21 from 37.12s: first a test that pins the ten-year rule (Regulation Article 17), showing that no archive, cleanup or restore job removes ballots, audit entries or approvals early. The 2026-10-14 code check found nothing that deletes election rows, so only that test is missing. Decided 2026-10-11: no automatic delete. The dashboard lists elections more than ten years past declare; purge needs a request and a second approver (SuperAdmin when no Commission sits). The summary result and the purge record stay. Session F3. Plan: `docs/specs/023-election-ballot-secrecy-and-standards/delivery-plan.md`, Fast track. **Scope (session 5b):** the pin test first, then the list of elections more than ten years past declare, the purge request and second approval, and the purge itself keeping the summary result and a purge record. Screens land in session 6. **Acceptance:** the pin test shows no job removes election rows early; an election under ten years cannot be purged; a purge needs a second approver (SuperAdmin when no Commission sits) and leaves the summary result and purge record; ballots, audit entries and approvals for that election are gone afterwards. Each case has a service test. Plan card S30 (checked against the code on 2026-11-15): the card adds `PurgeBallotData` and `Constants.Retention.ElectionBallotYears`; the audit chain head test is `ER27C_PrintsTheAuditChainHead` (there is no `ER29_PrintsTheAuditChainHead`). The card wins where this entry differs.
  - **37.14m Stored fields for the election forms [PARTIAL 2026-11-12] Priority: P2 | Depends on: none.** Add the fields the owner approved on 2026-10-20: the schedule dates, campaign and silence period, venue, notice reference and recount window end on `Election` (ER-01, ER-02); the seven scrutiny ticks on each nomination with who set them and when (ER-17, any commissioner may tick); one recount request record per filing holding the request and the decision (ER-28, ER-28A, ER-28B); and the 15 handover ticks (ER-34). Merged 2026-10-21 from 37.12o and 37.12r: `ConsentAt` on `Nomination` for ER-10, with old rows printing "not recorded", and `RecountWindowEndsOn` on `Election`, with the destroy-key step refused until that date has passed. The migration is written and tested on local PostgreSQL only, then goes to preprod after the F2 gate (34.D17 to 34.D19). Run code-reviewer on the migration. See `docs/specs/023-election-ballot-secrecy-and-standards/form-inventory-draft.md`, section Owner decisions. Update 2026-10-21: built on the API, web and mobile. Owner choices: silence records a start time only, the handover ticks sit on the committee term (`ECPeriod`), and recount figures are stored on the request. Mobile adds a Form records sheet on each election card (form details, consent times, scrutiny ticks, recount requests and figures) and a Handover button on the governance registry. Tests pass on all three clients. Code review fixes the same day: the public nominations list no longer carries the consent time (officials read it from `GET /api/admin/elections/{id}/nominations`), the final list date is compared by day, a recount can only be recorded for a position with a declared result, and two officials saving a recount decision or figures at once get a 409 instead of a 500. Owner follow-ups the same day: consent entry stays open until polling (a paper signed earlier can still be entered during the campaign), the form-details audit entry now records the old values beside the new, the 409 path has a test with a mocked audit writer, and mobile reads election phase names from `ElectionPhases` in `app_constants.dart` instead of string literals. Still open: the migration goes to preprod only after the F2 gate (34.D17 to 34.D19, the preprod start-up and migration repairs) is confirmed. The gate cleared on 2026-11-05. **Scope (session 2):** check the form-fields migration still applies cleanly on a fresh local PostgreSQL and on a copy of the current schema, run code-reviewer on it, and hand it to the owner for the preprod release. No new fields. **Acceptance:** the migration applies twice without error on local PostgreSQL (idempotent guards hold) and its rollback is refused or clean as written; the backend, web and mobile form-records tests pass; the owner confirms the preprod release, and the item closes on that word. Update 2026-11-12: `dotnet ef database update` on local PostgreSQL 18 applied `20261021120000_AddElectionFormFields` on a fresh database and on a copy of `GHCAADB_v2`. With its history row removed it ran a second time without error. A rollback to `20261021110000_RetireEcPositionLookups` dropped its tables and columns cleanly, and the re-apply matched the fresh schema for every touched table. Code-reviewer reviewed it with the 37.14t migration. The `--idempotent` SQL script fails on four older migrations, not this one (84.99). Left: the owner's preprod release.
  - **37.14n Election forms renumbered to the Regulations [DONE 2026-11-26] Priority: P2 | Depends on: none.** Merged 2026-10-21 from 37.12t, which recorded the numbering conflict and the owner's 2026-10-20 decision: Regulations numbers ER-01 to ER-35 as they stand, template-only forms lettered after the form they follow, and today's 16 platform codes kept as old codes. Change `ElectionDocumentService.SupportedForms` to the Regulations numbers and the lettered codes for template-only forms. The plan to keep the old codes working was dropped on 2026-10-22 (see the update below). Update web and mobile form lists and tests on all three clients. The `# FORM` headings in `docs/Elections/05`, `06` and `07` were renumbered on 2026-10-21 and the interim crosswalk tables dropped. `08` and the Officials Handbook Annex B (the list of all 50 forms) now cite the new numbers only, the web forms register sorts and groups by them (`formNumber` and `formStage` in `election-docs.ts`), and the 05 nomination checklist now asks for ER-12, ER-13 and ER-11 in place of the wrong ER-04 and ER-10. See `docs/specs/023-election-ballot-secrecy-and-standards/form-inventory-draft.md`, section Owner decisions. Update 2026-10-22: owner decisions the same day were new codes only, with no old-code aliases, and a public verify page built here. `SupportedForms` now holds the 16 Regulations codes (ER-01, ER-02, ER-08, ER-10, ER-11, ER-17, ER-18, ER-19, ER-25, ER-27, ER-27C, ER-28, ER-28B, ER-29, ER-30, ER-34), and an old code answers 404 on `GET api/elections/{id}/documents/{formCode}`. The owner accepted that a QR code on a form printed before the change no longer resolves; the API contract registry records it as a breaking change. The QR code on each form points at `/verify/election/{id}/{formCode}`, built by `ElectionDocumentService.VerificationPath`. That page calls the new anonymous `GET api/elections/{id}/documents/{formCode}/verification` (rate limit `CredentialVerification`), which returns the election reference, title and phase and the form code and title, or 404 for an unknown election or code and for a test election (FR-047). It shows that the election and form exist, not that a paper copy is unaltered (see 37.14t, signed QR codes). Mobile has no form list and calls neither route, so it has no change. Tests: `Verify_KnownForm_NamesTheElectionAndForm`, `Verify_UnknownElection_ReturnsNull`, `Verify_TestElection_ReturnsNull` and `VerificationPath_MatchesTheWebRoute` in `ElectionDocumentServiceTests`; two `VerifyDocument` cases in `ElectionsControllerTests`; `election-document-verify.spec.ts` and the verify case in `elections.service.spec.ts`. The authorization catalog (`authz_catalog.py --write`) and the reflection test list carry the new route. Left: a look at the verify page in a browser and a scan of a printed QR code. **Scope (session 2):** the browser check of `/verify/election/{id}/{formCode}` in Chrome and Edge, light and dark, for a known form, an unknown code and a test election; then print one form to PDF and decode its QR code. Run after 37.14t, since 37.14t changes what the QR code holds. **Acceptance:** the page names the election and form for a valid code and shows the not-found message for the other two cases; the QR code decoded from the printed PDF opens that page; results recorded here with browser versions and date. Update 2026-11-12, run after 37.14t: the QR code now holds `/verify/form/{printId}`, so the page checked is `/verify/form/:id`. Browser check with Playwright on `ng serve`, the API answered by route mocks: Chrome 157.0.8103.51 and Edge 157.0.4341.42, light and dark, five cases each (a known print, a revoked print, an unknown id, a print from a test election, which the API answers 404, and a malformed id). All 20 showed the expected heading or message, with the hash in full. The revoked and not-found messages had no style on the verify pages and read as body text; `verify.scss` now gives `.error-msg` the danger color on an 8% tint (4.97:1 light, 6.31:1 dark, measured in both browsers). A filled ER-10 PDF from the service, decoded with zxing-cpp, gave the same print id on both pages as the stored row, and the footer text carried the same id and SHA-256. The decoded URL was relative because `PortalBaseUrl` is empty in the test setup; the ID card QR code builds its URL the same way. Left: one run on the local stack with the real API, a print made by a signed-in official, and a phone scan of the absolute URL. Update 2026-11-13: the walkthrough's Print records section covers the real-API run (37.14t). For the phone scan, the local API's `.env` sets `GeneralSettings__PortalBaseUrl` to the PC's LAN address on port 4200, and the web server has to listen on the LAN (`ng serve --host 0.0.0.0`) with port 4200 open in the firewall. Update 2026-11-13 (owner: keep the walkthrough in step with what is built): the run gained checks for roll unfreeze and refreeze (37.12q), filled ER-17 and ER-29 refused before their phase and ER-17 filled at Scrutiny, the receipt PDF on API ballots (37.14o), a handover tick (37.14m) and an unknown form code. Its README has a "What the run covers" table and lists what is not covered yet. The file type-checks; the run has not been made since (plan S06). Update 2026-11-25 (S06): the local walkthrough ran green against the real API: 17 of 17 sections, 156 steps, no findings, 3.7 minutes in demo mode. Print records passed 9 of 9: 51 records for 50 filled downloads, the ER-17 print read as issued on `/verify/form/{id}`, a revoke with no reason refused, the Chief Commissioner's revoke, a second revoke refused, an unknown id not found, and the API and page then read as revoked. Migration `20261112120000_AddElectionFormPrints` was already applied on `GHCAADB_v2`. `run-election-walkthrough.bat` cannot run with its input redirected: its wait loop uses `timeout`, which exits at once, so it gives up when a server is slow to answer the first probe. The run here was the bat's clean step followed by `npm run test:e2e:walkthrough` with the full demo settings. Update 2026-11-26 (S06 step 4): the owner scanned the QR code on a filled ER-01 print from the 2026-11-26 walkthrough with a phone on the same Wi-Fi. The verify page opened at `http://192.168.68.51:4200/verify/form/{id}` and showed the print record. Phone model and browser were not given. Setup: `ng serve --host 0.0.0.0` on port 4200 and an inbound firewall rule for that port, since `npm run start` listens on localhost only.
  - **37.14t A form's QR code does not prove the paper is genuine [DONE 2026-11-26] Priority: P2 | Depends on: none.** Found by the security review of 37.14n on 2026-10-22. The verify URL holds only the election id and form code, so anyone can print a matching QR code on an altered or invented form and the page will confirm it. It also answers for a form the election's phase could not have produced yet, such as ER-29 before the count. Owner decision 2026-10-27: verification must prove the paper is genuine and unchanged and refuse forms that could not yet exist in the current election phase. Bind the proof to the canonical printed content; settle the cryptographic construction during implementation design. The page wording already says it confirms the record exists, not the paper. Decided 2026-11-12 (owner): a server print record. Each printed form gets a row holding a random id, the election, the form code, the SHA-256 hash of the canonical printed content, the print time, who printed it and the election phase at print. The QR code holds only the random id; the verify page shows the stored details so a reader can compare them with the paper. No signing key. **Scope (session 2):** the print-record table and its migration (lands before the F2 migration of session 4), recording on every form print in `ElectionDocumentService`, a phase check that refuses to print a form the current phase cannot produce, a new anonymous verify route by record id (rate limit `CredentialVerification`), revocation by the Chief Commissioner with audit, the web verify page, and the registry entry in `docs/API_CONTRACT_REGISTRY.md`. Mobile has no form print, so no mobile change. **Acceptance:** a printed form's QR opens a page showing election, form, print time, printer role and content hash; an unknown or revoked id shows not found or revoked; printing ER-29 before the count is refused; two prints of the same form give two records with the same hash when the content is the same; tests cover each case on the service, the controller and the web page; migration reviewed by code-reviewer and applied twice on local PostgreSQL. Update 2026-11-12: built on the API and web. A filled print (`ElectionPrintMode.Filled`) writes an `ElectionFormPrints` row (migration `20261112120000_AddElectionFormPrints`) with a random id, the content hash, the print time, the printer's role from the live appointment, and the phase. A blank print writes nothing. The PDF footer prints the verify URL `/verify/form/{id}`, the hash and the QR code. `EarliestPhase` refuses a filled print too early with 409: ER-27 and ER-28 need Counting, and ER-27C, ER-29 and ER-30 need Declared, since they carry the declared result. The anonymous route is `GET api/elections/print-records/{printId}/verification` (rate limit `CredentialVerification`). Revoke is `POST api/elections/{id}/print-records/{printId}/revoke`, for officials holding both `Count` and `ManageSetup` (owner choice 2026-11-12, in practice the Chief Commissioner) with step-up, a reason of at least 3 visible characters, and an audit entry `FormPrintRevoked`. The web page `/verify/form/:id` shows found, revoked, not found and a malformed id. The public elections page names the phase when a filled print is refused. Tests: the print-record, phase, verify and revoke cases in `ElectionDocumentServiceTests`, the print-record and revoke cases in `ElectionsControllerTests`, the reflection list, `form-print-verify.spec.ts`, and the `verifyPrint` case in `elections.service.spec.ts`. Backend filtered run 186/186 and web specs pass. Code-reviewer reviewed the migration. On local PostgreSQL 18 on 2026-11-12, the migration applied on a fresh database and on a copy of `GHCAADB_v2`, both Up bodies ran a second time after their history rows were removed, a rollback to `20261021110000_RetireEcPositionLookups` was clean, and the re-apply gave the same columns as the fresh run. Left: (1) the live-stack run under 37.14n (mocked-API browser check and QR decode done 2026-11-12); (2) no web or mobile revoke screen, so revoke is API only (37.16i); (3) two revokes at the same moment can both write an audit entry, since the read and the write are not locked, and a conditional update would commit apart from the audit writer, which cannot retry inside a PostgreSQL transaction (37.16j); (4) the verify route shares the `CredentialVerification` limit (30 per 15 minutes per IP) with the credential and election-form checks; (5) every filled download adds a row, with no cap or cleanup (both 37.16k); (6) ER-17 (scrutiny) is gated at Nomination, not Scrutiny; confirm with the owner (37.16l). Update 2026-11-13, code review fixes: a filled print with no readable user id now gets 401 instead of a row with no printer (`Document_NoUserId_Returns401`); item (3) is handled under 37.16j; item (6) moved ER-17 to Scrutiny pending the owner (37.16l); the verify page now says it cannot show whether the paper was changed after printing. The local walkthrough (`scripts/run-election-walkthrough.bat`, section Print records) now checks that each filled download left a record, opens `/verify/form/{id}`, revokes as the Chief Commissioner (blank reason 400, revoke 204, second revoke 409, unknown id 404), and checks the page and API then read as revoked. It reads the print id with `local-election.py prints`, since the id is only in the QR code. Not yet run on the live stack. Update 2026-11-25: superseded in part by 37.16k. A second filled download of the same form by the same official with the same content hash now returns the first record (not revoked) instead of adding a row, so the print log holds one row per distinct printed content, with the first print time and role. Two downloads at the same moment can still add two rows, since no unique index backs the check. Update 2026-11-25 (S06): the local walkthrough ran green against the real API: 17 of 17 sections, 156 steps, no findings, 3.7 minutes in demo mode. Print records passed 9 of 9: 51 records for 50 filled downloads, the ER-17 print read as issued on `/verify/form/{id}`, a revoke with no reason refused, the Chief Commissioner's revoke, a second revoke refused, an unknown id not found, and the API and page then read as revoked. Migration `20261112120000_AddElectionFormPrints` was already applied on `GHCAADB_v2`. Update 2026-11-26 (S06 step 4): the owner scanned the QR code on a filled ER-01 print from the 2026-11-26 walkthrough with a phone on the same Wi-Fi. The verify page opened at `http://192.168.68.51:4200/verify/form/{id}` and showed the print record. Phone model and browser were not given. Setup: `ng serve --host 0.0.0.0` on port 4200 and an inbound firewall rule for that port, since `npm run start` listens on localhost only.
  - **37.16i Revoke a print record from the officials area [DONE 2026-11-25] Priority: P2 | Depends on: 37.14t, 37.16j.** Found when 37.14t was built: `POST api/elections/{id}/print-records/{printId}/revoke` has no screen on web or mobile, so a misprint can only be revoked by calling the API. **Scope (session 2b):** on the web officials area, list the print records of an election (form code, printed at, role, phase, revoked or not) with a revoke action that asks for a reason of at least 3 visible characters, under the same Count plus ManageSetup gate the API uses. Mobile shows the list read only unless the owner asks for revoke there. Needs a list route; record it in `docs/API_CONTRACT_REGISTRY.md`. **Acceptance:** an official with both permissions revokes a print from the web and the verify page then shows "Print revoked" with the date; an official without them sees no action and gets 403 from the API; specs cover the dialog validation and the hidden action; browser check in light and dark. **Renumbered 2026-11-13:** 37.14u to 37.14x were already used by closed items in `TODO_ARCHIVE.md`, so these four are now 37.16i (revoke screen), 37.16j (revoke race), 37.16k (print limit and reuse) and 37.16l (ER-17 gate). Plan card S05 (checked against the code on 2026-11-15): the web lists and revokes; mobile lists read only in a new `election_print_records_sheet.dart`; the list route is built in the same card. Update 2026-11-25 (S05): built. `GET api/elections/{id}/print-records` (`ElectionsController.ListPrints`, `ElectionDocumentService.ListPrintsAsync`) returns the election's prints newest first, revoked ones included, under `Policies.ElectionStaff` plus `RequireElectionPermission(Count | ManageSetup)`, with no step-up; 404 for an unknown election. The web component `admin/elections/election-print-records/` opens from a Print records button on the election and shows form, printed at, role, phase, revoked and reason in a `.table-wrap` table. Revoke is hidden without both permissions and on a revoked row. Two changes from the card: the reason field sits on the page below the table, not inside the confirm dialog, since `ConfirmDialogService` takes no input; and it sits outside the table because a `td[colspan]` row makes the global `.data-table` rule hide the column headers. The confirm dialog and the interceptor's step-up follow. A failed load shows an error, not the empty message, and a double click opens one dialog. Mobile adds a read-only sheet from `election_management_screen.dart`. Tests: `ListPrints_ReturnsNewestFirst_WithRevokeFields`, `ListPrints_OnlyThisElection_EmptyWhenNonePrinted`, `ListPrints_WithPermissions_Returns200`, `ListPrints_WithoutPermissions_Returns403`, the reflection row, `election-print-records.spec.ts` (9 cases) and `election_print_records_sheet_test.dart` (3 cases). The tests were written after the code, not before. Filtered backend run 169 passed, 1 skipped (PostgreSQL only); web specs 57 of 57 with `admin-elections.spec.ts`; browser check with a mocked API in light and dark. Not yet seen end to end: a web revoke followed by `/verify/form/:id` reading "Print revoked" on the live stack; S06 runs that. The registry entry and `docs/api/swagger.json` are updated.
  - **37.16j Two revokes at the same moment write two audit entries [DONE 2026-11-21] Priority: P2 | Depends on: 37.14t.** Found by the 37.14t review. `RevokePrintAsync` reads the row, checks `RevokedAt`, then writes, so two requests can both pass the check and both append an audit entry. A conditional update alone commits apart from the audit write, and the audit writer cannot retry inside a PostgreSQL transaction. **Scope (session 2b):** claim the revoke with one conditional update (`RevokedAt` is null) and append the audit entry only when that update changed one row; the second caller gets the same answer as for an already revoked print. Decide and record what happens if the audit write fails after the claim. **Acceptance:** a test runs two revokes against one row on SQLite and on local PostgreSQL and finds one audit entry and one `RevokedAt`; the existing revoke tests still pass. Update 2026-11-13, from the code review: `RevokedAt` is now a concurrency token (configuration, model snapshot and the 37.14t migration Designer; no schema change). The revoke's update carries `WHERE "RevokedAt" IS NULL`, so the row change and its audit entry save together or not at all. On `DbUpdateConcurrencyException` the service clears the tracker and answers as for an already revoked print (409). `RevokePrint_RevokedBetweenReadAndSave_ReturnsAlreadyRecorded` revokes from a second context between the read and the save, and finds the first reason, one `RevokedAt` and one `FormPrintRevoked` entry. Backend filtered run 186/186 on SQLite. Update 2026-11-21 (S03): `RevokePrint_TwoContextsOnPostgres_OneRevokeOneAuditEntry` (NFR-R5) makes its own database on the server named in `GHCAA_TEST_PG`, adds one election and one print, and runs two revokes from two contexts that both read the print before either saves. On local PostgreSQL 18 one call returned done and the other already recorded, with one `RevokedAt`, one `FormPrintRevoked` entry and a valid audit chain; the database was dropped after. Without the variable the test is skipped, so CI does not need PostgreSQL. `ElectionDocumentServiceTests`: 89 passed and 1 skipped without the variable, 90 of 90 with it. Decision: the claim and the audit entry go in one `SaveChanges`, so if the audit write fails the claim rolls back with it, the print stays unrevoked and the caller can try again. No service change.
  - **37.16k Print records: own rate limit and no growth without bound [DONE 2026-11-25] Priority: P2 | Depends on: 37.14t.** Found by the 37.14t review. (1) `GET api/elections/print-records/{printId}/verification` shares the `CredentialVerification` limit (30 per 15 minutes per IP) with the ID card and election-form checks, so a burst of scans at a polling station can lock out card checks from the same network. (2) Every filled download adds a row, with no cap or cleanup. **Scope (session 2b):** give print verification its own named policy, with the limit read from the existing OrgConfig settings rather than a new appsettings key; when the same official downloads the same form with the same content hash, reuse the earlier row instead of adding one. Check that the blanket API policy does not override the named one. **Acceptance:** tests show the print route has its own policy and a second identical download returns the same print id; card verification is not affected by print checks; registry and authorization catalog updated. Update 2026-11-25 (S04): `GET api/elections/print-records/{printId}/verification` uses its own `PrintVerification` policy. Its limit and window come from OrgConfig `Elections.PrintVerifyLimit` (default 60, 1 to 1000) and `PrintVerifyWindowMinutes` (default 15, 1 to 1440), read on each request from the config cache (owner choice 2026-11-25), so a saved change applies on the next request here and within 10 minutes on another instance. The numbers are in the partition key, so a change starts a fresh window. If the config read fails the limiter uses the defaults instead of failing the check, and stored values are clamped to the DTO range. The blanket limit is a GlobalLimiter, which runs beside a named policy and does not replace it. A filled download by the same official (non-null user id) of the same form with the same content hash returns the earlier record if it is not revoked; a printer with no user id always gets a new row. Tests: `GeneratePdf_SameOfficialSameContent_ReusesPrintId`, `GeneratePdf_RevokedPrint_IsNotReused`, `GeneratePdf_OtherOfficialOrChangedContent_GetsItsOwnRecord` and `GeneratePdf_PrinterWithNoUserId_IsNeverReused` (service); `PrintVerification_UsesItsOwnRateLimitPolicy`, `PrintVerifySettings_AreClampedToTheDtoRange` and `PrintVerifySettings_ConfigReadFails_UsesTheDefaults` (controller tests); `ElectionsPrintVerificationRateLimitTests.CardVerification_StillAnswers_AfterPrintLimitIsHit` runs the real pipeline with a limit of 2, gets 429 on the third print check, and the card check still answers. Golden OrgConfig, web `ElectionSettings`, the registry, `CONFIG_DRIVEN_FRAMEWORK.md` and the authorization catalog updated. Targeted backend run 209 passed, 1 skipped (the PostgreSQL test); backend layer 7 of 7, contract layer 4 of 4. Left as is: two downloads at the same moment can still add two rows, since no unique index backs the check.
  - **37.16l Scrutiny form ER-17 can be printed at Nomination [DONE 2026-11-13] Priority: P3 | Depends on: owner answer.** Found when the 37.14t phase rules were written. ER-17 (scrutiny of nominations) is allowed from the Nomination phase, while its ticks are set during scrutiny. **Owner question:** should ER-17 print only from Scrutiny on, or stay at Nomination so commissioners can print a working copy? **Scope (session 2b, after the answer):** move the gate in the phase table if the owner says so, and update the form list in the officials handbook. **Acceptance:** a test pins the answer for ER-17 at Nomination and at Scrutiny. Update 2026-11-13, from the code review, before the owner answered: `EarliestPhase` now gates by the form's own step, ER-17 at Scrutiny, ER-18 (withdrawal) at Withdrawal and ER-19 (final candidate list) at CandidateList. Tests pin ER-11 at Nomination, ER-17 and ER-17A at Scrutiny, ER-18 at Withdrawal and ER-19 at CandidateList. If the owner wants a working copy of ER-17 at Nomination, the ER-17 band moves back. Left: the owner's answer and the handbook form list. **Owner answer 2026-11-13:** keep ER-17 at Scrutiny, as built. Closed 2026-11-13: the handbook's Annex B now states the phase each filled form prints from, matching `EarliestPhase`. The tests that pin ER-11 at Nomination, ER-17 and ER-17A at Scrutiny, ER-18 at Withdrawal and ER-19 at CandidateList passed in the backend filtered run of 2026-11-13 (186 of 186); not rerun for this doc edit.
  - **37.16m The election walkthrough skips the Print records screen [DONE 2026-11-26] Priority: P2 | Depends on: 37.16i.** Found on 2026-11-26 after S06. The walkthrough's Print records section checked records through `local-election.py prints` and revoked one by API calls, so the officials-page table, its Revoke form and the list route built in 37.16i never ran on the live stack. **Done:** `election.walkthrough.ts` reads the list route and compares it with the database, opens Print records on the officials page, checks the table shows every print, checks Revoke stays disabled with a blank reason, then revokes the newest print through the confirm dialog and checks the row shows the reason. The second revoke (409) and unknown id (404) stay as API probes because the page cannot send them. The README coverage row is updated, and the "Not covered" line no longer lists 37.16i, or 37.16k as waiting on its build (its rate limit and row reuse have backend tests). **Evidence:** local walkthrough in demo mode, 1 passed in 4.3 minutes: 17 of 17 sections, 161 steps, no findings; Print records 14 of 14 (list 51 of 51 rows, table 51 rows, blank reason refused, revoke shown in the row, 409 and 404 as expected, verify page reads revoked).
  - **37.16n Member ballot and public officials block restyle [DONE 2026-11-26] Priority: P3 | Depends on: 37.16i.** Owner review on 2026-11-26: the ballot cards were too large and the public "Who runs this election" list was cramped. **Done:** the member ballot has its own `election.scss` with compact seat cards, bordered choice rows that mark the picked candidate, a dashed abstain row, and a fingerprint that wraps on a phone. The public page wraps each officials group in a section with a small heading, a hairline between groups and wider gaps between names. Theme tokens only. **Evidence:** `npm run type-check` exit 0; elections and election specs 61 of 61; mock-API browser check of both pages in dark and light themes at desktop and phone width.
  - **37.14o Server-made vote receipt with Bengali text [PARTIAL 2026-10-21] Priority: P1 | Depends on: 37.1m.** QuestPDF receipt with a bundled Noto Sans Bengali font, carrying the receipt code, election and time and no choices. Web and mobile download it instead of drawing their own. Raised by the owner 2026-10-20. Decided 2026-10-21: the cast reply carries the PDF beside the receipt code, so no later request holds the voter beside the code. It prints the code, election title, and the server's cast time to the minute in the Association's time zone. The web keeps its print view with choices as a second option; mobile drops its own PDF and sends the server one to the share sheet. Each client keeps the PDF on the device until the election closes and offers a Download receipt button on the election page. Noto Sans Bengali is registered as a QuestPDF fallback font for all election PDFs, so the ER forms print Bengali names too. Started before the F2 gate with the owner's agreement, since it needs no migration. Built 2026-10-21. Server: `ElectionDocumentService.GenerateBallotReceiptPdfAsync` makes the receipt; `POST api/elections/{id}/vote` returns it as `receiptPdfBase64` in `CastBallotResultDto`, and if the PDF fails the vote still stands and the reply carries the code alone (logged as an error). If the Bengali font cannot be registered, a warning is logged, the PDF prints with Lato alone, and the next PDF tries again. `AssociationTime` holds the Association's offset (UTC+6, Dhaka) and `ThemeService` now uses it too. `ElectionPdfFonts` registers the two Noto Sans Bengali weights, embedded from `GHCAA.Infrastructure/Fonts/` with their OFL licence, as the fallback for every election PDF. Web: the election page stores the PDF in `localStorage` under the member and election (`ghcaa_ballot_receipt_<memberId>_<electionId>`), shows Download receipt after the cast and on later visits, drops receipts for other elections, and drops this one once the election is Archived. Logout drops every stored receipt, and a damaged stored copy is dropped with an error message. The print view with choices stays. Mobile: the Dart receipt builder is removed, the PDF goes to `Printing.sharePdf`, and it is kept in shared preferences under `ballot_receipt_<electionId>` with the same archive rule; sign-out clears it. "Until the election closes" is read as until it is Archived, so a voter can still check the code against the published list after the count. Tests: `BallotReceipt_BengaliTitle_RendersWithTheNotoFallback`, `BallotReceipt_UnknownElection_ReturnsNull`, `GeneratePdf_BengaliName_PrintsWithTheNotoFallback` and `AssociationTime_IsSixHoursAheadOfUtc` in `ElectionDocumentServiceTests`; `Vote_ReceiptPdfFails_StillReturnsTheCode` in `ElectionsControllerTests`; receipt specs in `election.spec.ts`, including "drops a damaged stored PDF instead of throwing"; "drops stored ballot receipts on logout and keeps other settings" in `auth.service.spec.ts`; three receipt cases in `election_screen_test.dart` and the cast case in `election_service_test.dart`. Left: look at the receipt on a phone and in a browser. No OrgConfig setting holds the time zone yet, so `AssociationTime` is fixed at UTC+6; a white-label install in another zone needs one (area 62, genericization).

37.4 [TODO] **Priority: P3.** **Batch cohorts and reunions as first-class objects.** Today a batch exists only as `AcademicRecord.PassingYear` — there is no cohort page, no cohort representative and no reunion.
  - **Models.** `BatchCohort` (`Id`, `PassingYear`, `Title`, `Story?`, `CoverImagePath?`, `RepresentativeMemberId?`, `IsActive`); `Reunion` (`Id`, `BatchCohortId?` — null means an all-alumni reunion, `AlumniEventId`, `Theme`, `SouvenirUrl?`) built **on top of** the existing `AlumniEvent` + `EventRegistration` + `EventBudget` stack rather than beside it — a reunion is an event with cohort identity, and duplicating registration logic would be the mistake here.
  - **Membership is derived, not stored.** Cohort membership = `AcademicRecord` rows with `IsOrgProfile == true` and the matching `PassingYear`. Do not add a `BatchYear` column to `Member`; it would immediately disagree with `AcademicRecord` for anyone holding two GHC records.
  - **Ledger tie-in.** Reunion fees collected through `EventRegistration` post as `FinancialCategory.ReunionFee`, finally giving that enum value a producer.
  - **Service/API/UI.** `IBatchService` + `BatchService`; `BatchesController` at `api/batches` with `GET api/batches/public` and `GET api/batches/{year}` `[AllowAnonymous]`. Flag `enableReunions`. Public `/batches` (year grid) + `/batches/:year`, member `portal/my-batch`, admin `admin/batches`. New `API_ENDPOINTS.BATCHES` block.
  - **Tests.** NUnit: a member with two GHC `AcademicRecord` rows appears in both cohorts; non-GHC records excluded. Vitest: year-grid grouping, empty-cohort `EmptyStateWidget` path.
  - **Plan, 2026-10-14.** Session N5; mobile gets my batch and the cohort page. Plan: `docs/specs/023-election-ballot-secrecy-and-standards/delivery-plan.md`, Fast track.

37.5 [TODO] **Priority: P3.** Specified in
`docs/specs/003-alumni-programs-and-verification/spec.md` Story 3.
**In Memoriam register.** A new `MembershipType` value is **not** the mechanism — membership tier is admin-assigned and orthogonal (`feedback_membership_type_admin_only`). Instead: `MemorialEntry` (`Id`, `MemberId?` — nullable so a pre-digital alumnus can be honoured, `FullName`, `PassingYear?`, `DateOfBirth?`, `DateOfDeath`, `PhotoPath?`, `Tribute`, `IsPublished`, `SubmittedByMemberId?`, `SubmissionStatus Status`, `CreatedAt`) reusing the existing `SubmissionStatus { Draft, Pending, Approved, Rejected }` enum, and `Condolence` (`Id`, `MemorialEntryId`, `MemberId`, `Message`, `PostedAt`, `IsApproved`).
  - **Moderation is mandatory.** Nothing publishes without admin approval, and every condolence goes through the existing `HtmlSanitizer` path before storage. This is the single highest-sensitivity surface in the Area; an unmoderated tribute wall on a memorial page is a reputational incident.
  - **Setting `MemorialEntry.MemberId` must deactivate the linked `Member`** — and suppress them from the public directory and from any 37.1 voter roll — in the same transaction. A deceased member appearing on an election roll is the failure mode this clause exists to prevent.
  - **Service/API/UI.** Extend `IMemberService` **only if** the memorial logic stays under ~5 methods; otherwise `IMemorialService` + `MemorialService`. `MemorialController` at `api/memorial`, `GET api/memorial/public` `[AllowAnonymous]`. Flag `enableMemorial`. Public `/in-memoriam`, member submission form under `portal/`, admin moderation queue. New `API_ENDPOINTS.MEMORIAL` block.
  - **Tests.** NUnit: an unapproved entry is absent from the public projection; linking a `Member` deactivates them and removes them from directory results; condolence HTML is sanitised. Vitest: moderation-queue actions, published/unpublished rendering.
  - **Plan, 2026-10-14.** Session N4; mobile gets the list, entry page and condolence form. Decided 2026-10-14: a deceased member on a frozen roll raises a dashboard warning and the Chief Commissioner removes the entry through unfreeze and refreeze; nothing changes a frozen roll by itself. Plan: `docs/specs/023-election-ballot-secrecy-and-standards/delivery-plan.md`, Fast track.

37.7 [TODO] **Priority: P2.** **Bengali/English bilingual UI.** The association's constituency is Bengali-speaking and every string in the app is currently a hardcoded English literal in a template. **Do not install `@angular/localize` or `ngx-translate`** — `feedback_keep_lightweight` applies, and the requirement here is a single flat key → string lookup with a live runtime toggle, which `@angular/localize` (build-time, one bundle per locale) does not even satisfy.
  - **Mechanism.** `core/services/i18n.service.ts` holding a `signal<'en' | 'bn'>` persisted to `localStorage`; two dictionaries under `core/i18n/en.ts` and `core/i18n/bn.ts` typed as `Record<string, string>` with `en` as the key source of truth; and a pure `TranslatePipe` (`{{ 'nav.constitution' | t }}`) falling back to the English string, then to the key itself, when a Bengali value is missing. Update `<html lang>` on toggle. Ship the toggle next to the existing `<app-theme-toggle>` so it inherits placement and styling.
  - **Scope explicitly, and state it in the item when it lands:** public site + member portal nav, buttons, labels and validation messages. **Admin stays English-only** — it is staff-facing, and translating it doubles the surface for no constituency benefit. Server-stored content (constitution text, election documents, news) is not translated by this mechanism; it is authored content and belongs to whichever language it was written in.
  - **Font.** Bengali glyphs need a webfont with Bengali coverage. Production `ng build` inlines Google Fonts over the network and this environment cannot reach it — self-host the face under `public/assets/fonts/` and reference it from `styles.scss`, so the build stays offline-safe.
  - **Tests.** Vitest: the pipe returns the Bengali value, falls back to English on a missing key, and falls back to the key when both are missing; the toggle persists across a service re-instantiation; **every key present in `en.ts` resolves through the pipe** (guards against key drift).
  - **Plan, 2026-10-14.** Sessions N2 (web) and N3 (mobile, same keys in `app_localizations.dart`). Decided 2026-10-14: Bengali strings are drafted and listed here as unreviewed; the item stays PARTIAL until a Bengali speaker signs them off. Admin stays English on both clients. Plan: `docs/specs/023-election-ballot-secrecy-and-standards/delivery-plan.md`, Fast track.

37.9 [TODO] **Priority: P4.** Specified in
`docs/specs/003-alumni-programs-and-verification/spec.md` Story 5.
**Geographic chapters.** `Chapter` (`Id`, `Name`, `Region`, `Country`, `City`, `Description`, `CoordinatorMemberId?`, `ContactEmail?`, `IsActive`, `CreatedAt`) and `ChapterMembership` (`Id`, `ChapterId`, `MemberId`, `JoinedAt`, `IsCoordinator`) with a unique index on `(ChapterId, MemberId)`.
  - **Reuse, do not rebuild.** A chapter event is an `AlumniEvent` with a `ChapterId` — add the nullable column to `AlumniEvent` rather than creating a `ChapterEvent` table. Chapter announcements reuse `INotificationService.CreateNotificationAsync` fanned over the chapter's members; there is no new messaging surface in this item.
  - **Service/API/UI.** `IChapterService` + `ChapterService`; `ChaptersController` at `api/chapters`, `GET api/chapters/public` `[AllowAnonymous]`. Flag `enableChapters`. Public `/chapters` (list + detail with coordinator contact), member `portal/chapters` (join/leave, my chapter feed), admin `admin/chapters`. New `API_ENDPOINTS.CHAPTERS` block.
  - **Tests.** NUnit: joining twice does not duplicate; a chapter event appears only in that chapter's feed; coordinator contact is hidden from the anonymous projection unless `ContactEmail` is set. Vitest: join/leave state, empty-chapter state.
  - **Plan, 2026-10-14.** Session N7; mobile gets the list, join and leave, and the chapter feed. Plan: `docs/specs/023-election-ballot-secrecy-and-standards/delivery-plan.md`, Fast track.

37.10 [TODO] **Priority: P3.** Specified in
`docs/specs/003-alumni-programs-and-verification/spec.md` Story 2.
**Annual impact report generated from the ledger** — the accountability artifact that closes the loop on 37.2, 37.3 and 37.4, and the reason those three back-link `FinancialRecordId`.
  - **Nothing in this item is hand-typed.** For a given year it aggregates: total income and expense by `FinancialCategory` from `FinancialRecord`; scholarships awarded and disbursed from `ScholarshipAward`; campaign totals and donor counts from `CampaignPledge`; events and attendance from `AlumniEvent` + `EventRegistration`; new members from `Member.CreatedAt` / `MembershipHistory`; reunions from 37.4. The only authored fields are a president's foreword and a cover image, stored in the existing `SiteContent` CMS from Work Package 34 — **do not add a table for two strings.**
  - **Output.** Server-side PDF via **QuestPDF**, following the `IDCardService.GenerateIDCardPdfAsync` pattern, plus an on-site HTML view reusing the Work Package 36 `.doc-hero` / `.doc-prose` shell. Extend `IFinancialLedgerService` with `Task<ImpactReportDto?> GetImpactReportAsync(int year, CancellationToken cancellationToken = default)`, and put the PDF method on the existing document-generation surface rather than inventing a third document service.
  - **Guard.** The report must degrade rather than throw when a source feature is not yet built or its flag is off — a year with no campaigns renders without that section. This item is therefore safe to build *before* 37.2/37.3/37.4 land, and must read every source through a null-tolerant projection.
  - **API/UI.** `GET api/financials/impact/{year}` and `GET api/financials/impact/{year}/pdf`, both `[AllowAnonymous]` (publishing it is the point). Flag `enableImpactReport`. Public `/impact/:year` with a year selector; admin action to set the foreword and publish. Additions to the existing `API_ENDPOINTS.FINANCIALS` block.
  - **Tests.** NUnit: a year with zero records returns a report with zeroed sections rather than null; category totals match a hand-summed fixture; the disbursed-scholarship total equals the sum of the linked `Grant` `FinancialRecord` rows. Vitest: year selector, empty-section rendering.
  - **Plan, 2026-10-14.** Session N6, after 37.4; mobile gets the report view and the PDF link. Plan: `docs/specs/023-election-ballot-secrecy-and-standards/delivery-plan.md`, Fast track.

37.11 [TODO] **Priority: P2.** Per 12.6, nothing in Work Package 37 is `[DONE]` until `dotnet test`, `npx vitest run`, `npm run type-check` and `npx ng build` all pass. Baselines to beat at the start of this Area: **351 NUnit tests** and **64 vitest files / 306 tests**. Additionally, every item that adds a table must be verified against the 37.0 migration path on a **non-empty** database — a passing suite against a fresh SQLite file proves nothing about preprod (`gotcha_ensurecreated_no_op_existing_db`). Update `docs/FEATURES.md`, `docs/PROJECT_MAP.md`, `docs/SRS.md` and `docs/ARCHITECTURE.md` as each item lands, per `feedback_docs_update_scope`. Reviewed 2026-09-17: stays open. This is a standing gate on the rest of the Area, not a one-time task — it can't be marked done while 37.2-37.10 are still unbuilt.
  - **Plan, 2026-10-14.** Session N8 closes it; baselines are refreshed from a run on the day. Plan: `docs/specs/023-election-ballot-secrecy-and-standards/delivery-plan.md`, Fast track.

---

# Work Package 40 — Member albums with admin approval, job-posting approval, events without registration (raised by user 2026-08-26)

Plan: `C:\Users\HabiburRahmanShalin\.claude\plans\piped-sniffing-lollipop.md`. `EventGallery`/`EventPhoto`
extended in place for member ownership (no new `Album` table); admin = `Admin`/`SuperAdmin` role;
legacy dead `POST api/gallery` "submit a memory" endpoint fixed separately from the new album flow.

> **STATUS: Work Package 40 is COMPLETE (backend + web + mobile).** 40.1-40.10 below are the original
> plan items; each was superseded by the 40.11-40.14 delivery entries at the end of this Area and
> re-marked accordingly on 2026-08-28. They were left as stale `[TODO]` for two days, which made
> shipped work read as outstanding — verify against the tree before trusting a marker
> (`gotcha_todo_status_drift`).


---

# Work Package 49 — Admin user/role management review (raised by user 2026-08-29: "from admin- how new role

49.3.C [TODO] **Priority: P2 | Depends on: none.** Owner decision 2026-11-02: option (b), an optional `ContactEmail` on `User`. Option (a) is dropped. Raised while building 49.3: user instruction
2026-09-04, "verify random two/three information ... or bypass to admin as request for reset link to
new shared email address" — for system admin accounts specifically, which is the class with no email
at all today (`User` has no `Email` field). Two directions were named and neither is decided:
(a) a challenge of 2-3 known facts before honoring a reset request, or (b) an optional contact email
on the `User` row that the reset link is emailed to when present, falling back to the current
copy/share flow when absent. (b) is the smaller change — one nullable column, one migration, one
`SendEmailAsync` call reusing the member template pattern already in `MemberService` — and is the
more likely fit given the rest of this item's pattern already leans on email delivery. Needs a
decision on which (or both) before starting; not started here because it requires a schema migration,
which is a different class of change than the rest of 49.3.
**Acceptance:** decision recorded with its reason; if (b), a nullable `ContactEmail` column with a
migration, and the reset flow sends there when populated.
  - **Card note, 2026-11-20.** Card S62 builds option (b) with migration 10, `AddUserContactEmail`.

# Work Package 51 — Universal photo-upload compression hard-cap (raised by user 2026-08-30: "photo_name should

51.4 [IN PROGRESS 2026-09-11] **Priority: P2.** Tests: extend `LocalFileStorageService` coverage (`LocalFileStorageServiceTests.cs` exists
today but only ever exercises `FileUploadType.Photo` with compression disabled) for: compression
actually firing on `GalleryPhoto`/`NewsImage`, confirming it still does NOT fire on
`PaymentProof`/`Certificate`/`Signature`/`NoticeDocument`, the hard-cap resize loop (51.2) actually
converging under 512KB on a large fixture image, graceful fallback on a non-image input tagged with a
compressible type, and the new filename prefix per type (51.3). **Progress:** focused coverage now
passes for compression, dimension limits, hard-cap convergence, and type-prefixed paths; the excluded
type and fallback matrix remains.

51.5 [IN PROGRESS 2026-09-11] **Priority: P3.** Admin-configurable file storage settings — today `ImageCompressionEnabled` /
`ImageCompressionQuality` / `ImageCompressionFallbackQuality` / `ImageCompressionTargetSizeKB` /
`MaxFileSizeBytes` only live in `appsettings.json` (`Constants.ConfigKeys`), so tuning them needs a
redeploy. Move them into the existing admin-editable `OrganizationConfig` row (single-row
`ConfigJson` blob already used for org-wide feature flags, loaded client-side via `OrgConfigService`
+ `APP_INITIALIZER` — same mechanism as `enableGallery` etc.) under a `fileStorage` section: enable
toggle, target/hard-cap sizes in KB, and quality/fallback-quality knobs, editable from an admin
settings screen the same way other org config sections are. `LocalFileStorageService` should read
current values from `IOrganizationConfigService`/equivalent (falling back to the existing
`Constants.Defaults` if the org row has no `fileStorage` section yet, e.g. right after this ships)
instead of `IConfiguration` directly, so a change takes effect immediately without a restart.
  - **Card note, 2026-11-20.** Storage settings are bound through `FileStorageOptions`; the `Constants.ConfigKeys` FileStorage keys are not read. Card S93 adds an OrgConfig section that falls back to the bound options.

# Work Package 60 — Mobile parity plan for this session's portal changes (raised by user 2026-08-31: "plan
for mobile tasks that have in portal but missed and needed")

A codebase-wide comparison (member portal `GHCAA.Web/src/app/member/`+`common/` vs. `GHCAA.Mobile/lib/`)
found mobile already has an equivalent screen for essentially every member-facing web feature —
Dashboard, Profile, Payments/Financials, Directory, Jobs, Mentorship Hub, Events, News, Gallery,
Polls, Chats/Forum, Notifications, Governance, Digital ID. This is a **plan only** — nothing below
has been implemented; each item needs its own scoping/estimate before work starts.

**Explicitly rejected, not a real gap:** the initial pass flagged "port the new Table/Card view
toggle to mobile Directory/Jobs/Gallery/News" as a gap. That is **not applicable to mobile** — a
wide multi-column data table is a desktop/web affordance; phone-width screens already use a
card/list layout for exactly the reason a table wouldn't fit, and that's the *correct* mobile
pattern, not a missing feature. Do not port table views to mobile.

60.3 [TODO] **Priority: P4 | Depends on: none.** Messages vs. Chat+Forum naming mismatch: web has a
single "Messages" page (`member/messages`); mobile splits the same networking space into a separate
Chats screen and a Forum feature (`chats_screen.dart`/`chat_room_screen.dart` +
`forum_categories_screen.dart`/`forum_topics_screen.dart`/`forum_topic_detail_screen.dart`). Not
confirmed whether these map to the same backend feature/data model or web's Messages covers ground
mobile's split model doesn't (e.g. direct 1:1 alumni messaging vs. threaded forum discussion) —
needs a closer read of both the web and mobile networking/messaging services before concluding
anything is actually missing; flagged as needs-verification, not a confirmed gap.

## WORK PACKAGE 62: INSTITUTION-AGNOSTIC / WHITE-LABEL PLATFORM (raised by "make this application generic rather than GHC ... will work with GHC or any other institution with minimal configuration changes", 2026-09-01)

> Reference doc: docs/WHITE_LABEL_PLAN.md (architecture decisions, full hardcode audit,
> non-breaking guarantees, verification strategy). Read it before picking up any item here.
>
> Scope in one line: one institution profile pack (`profiles/<name>/` JSON + assets) plus a few env
> vars stands up the platform for any alumni association. No source edits per institution.
>
> Key decisions already made (see plan ADR-1..ADR-5): deployment-per-institution, NOT row-level
> multi-tenancy; profile pack is the single source of truth; runtime plane (OrganizationConfig, admin
> editable) stays separate from boot plane (favicon, bundle id, SEO); MembershipType stays an enum
> and gains a config-driven label/policy layer; a `brand-lint` CI check prevents re-branding drift.
>
> Work Package 28 already shipped the runtime plumbing (OrganizationConfig entity, /api/config, Angular
> APP_INITIALIZER, Flutter Riverpod, feature guards, SiteContent CMS). Work Package 62 is NOT a rebuild of
> that. It replaces the three hardcoded GHC default blocks feeding it, and closes the long tail of
> literals that never went through the config path.
>
> HARD CONSTRAINT on every item below: the existing GHC deployment must behave identically after the
> change. See plan section 8 for the seven specific traps (data-protection app name, issued
> membership numbers, mobile bundle id, enum int values, live URLs, localization self-heal, seed path
> vs migration bootstrapper).
>
> **WORK PACKAGE 61 IS FOLDED INTO THIS AREA, NOT RUN BESIDE IT.** Work Package 62 touches most of the files Work Package 61
> still has open work on, so doing them separately means reading the same files twice. Three standing
> rules apply to every 62.x item, and they are not optional extras:
>
> 1. **Tone rule is retroactive (root CLAUDE.md).** Any file a 62.x item edits gets its AI-sounding
>    comments/docs cleaned up in the same commit, not just the lines being changed. That includes the
>    new code: profile loaders, brand-lint, and the onboarding docs must read like a person wrote
>    them. No filler openers, no em dashes, no banner comments, no restating the obvious. TODOs name
>    the real gap.
> 2. **Dead-code detection is free here (61.1).** Genericization deletes three large hardcoded default
>    blocks and re-points seeders, which strands helpers, constants, and imports. Run
>    `graphify query`/`explain` on each module as it is touched and record what falls out, instead of
>    the separate blind full-repo sweep 61.1 was going to need.
> 3. **Refactor in passing, do not open a parallel refactor (61.2).** Remove what 61.1 surfaces in
>    the same phase that stranded it. Do not start a general refactor that is unrelated to
>    genericization; that is still out of scope and still bounded by the "no new abstraction without a
>    concrete duplication problem" rule.
>
> Net effect: 61.1 and 61.2 stop being standalone blind sweeps and become per-phase obligations,
> tracked in 62.46-62.49 below. 61.3 is absorbed by rule 1 the next time that file is touched.

### PHASE A: PROFILE PACK FOUNDATION (blocking, no user-visible change)

62.2 [DONE 2026-12-27] **Priority: P2 | Depends on: none.** `org-config.json` and `seo.json` and `site-content.json` (hyphen-named)
now exist for both `profiles/default/` and `profiles/ghc/` — `seo.json` drives
`scripts/apply-brand.mjs`'s SEO meta tags, `site-content.json` drives
`scripts/generate-site-content.mjs` → `site-content.generated.ts`. `documents.json`'s governing-
document registry is now covered too, folded into `org-config.json` as `Documents` rather than a
separate file (62.22). Remaining unbuilt: `email_templates.json`, `site_content.json` (the
underscore-named backend seed pair — `ApplicationDbContext.ProfilePackFiles` already gates for
them, but no per-profile files exist), `themes.json`, and `membership-tiers.json`/
`governance.json`. `lookups.json` stays out of scope by design — dropdown categories are shared
taxonomy across every institution, not a per-profile override. `assets/`/`demo-data/` folders:
still deferred to the phase that needs each one. Building schema for a consumer that doesn't
exist yet is the premature-abstraction risk the project's own rule warns against.
  - **Plan, 2026-10-14 (round 2).** Session N9 writes the remaining profile files. Plan: `docs/specs/023-election-ballot-secrecy-and-standards/delivery-plan.md`, Fast track.
  - **Review, 2026-10-14.** Priority added (P2), session N9. `constitution.json` exists in `profiles/default/` only; N9 writes the GHC copy.
  - **Card note, 2026-11-20.** Membership tiers and governance files are dropped from this item: nothing reads them. Card S79 writes the rest.
  - **Card S79, 2026-12-27.** Both packs now have `email_templates.json`, `themes.json`, `site_content.json` and
    `constitution.json`. The default `site_content.json` holds neutral text (owner's answer), because the shared
    seed text names Haraganga College. The GHC files are copies of the shared seed. `membership-tiers.json` and
    `governance.json` are dropped: nothing reads them.
  - Not changed: the GHC About text is still in the `InitialBaseline` migration, so a fresh default install on
    PostgreSQL gets it until an admin edits it. Scaffold future migrations with `ORG_PROFILE=ghc`, or they pick
    up the neutral text.

**Evidence:** in the .NET 9 SDK container, 2026-12-27: `--filter "FullyQualifiedName~ProfilePack|FullyQualifiedName~InstitutionProfileProvider"` 28 of 28; full `GHCAA.Tests` 2400 passed, 0 failed, 1 skipped. No separate code-reviewer pass.

### PHASE B: API DE-BRANDING

### PHASE C: WEB DE-BRANDING

(62.22 done 2026-09-16 — see docs/TODO_ARCHIVE.md)

### PHASE D: MOBILE DE-BRANDING

### PHASE E: DATA, TIERS, GOVERNANCE

62.56 [TODO] **Priority: P3 | Depends on: 62.2.** Export and import of the organisation profile data, in the same shape as the seed files. Raised by the owner on 2026-10-15. Today the profile lives in `profiles/<name>/` (`org-config.json`, `seo.json`, `site-content.json`, `constitution.json`, `assets/`, `demo-data/`) and in `GHCAA.Infrastructure/Data/Seed/*.json`, and the only way to move it between installs is to copy files and reseed. Seed JSON does not touch an existing database, so a running site cannot take a new pack at all. This item adds a SuperAdmin page that exports the live data as a pack and imports a pack back. The requirements, section map, plan and task list are in spec 025 (`docs/specs/025-org-config-pack-export-import/`, the profile and settings export and import spec), tasks T001 to T036. Sub-items:
- **62.56a** Section map. One list in the backend that names each section, the pack file it reads and writes, the table behind it, and the natural key used to match rows (lookups by group and value, site content by key, and so on). Export and import both work from this list, so a new section is one entry. The owner added on 2026-10-15 that the pack must carry the organisational settings and the other configurations, not only the profile content. So the list covers every admin-editable settings store: Org Config (branding, workflow, feature flags, email provider choice), SEO, site content, constitution, email templates, themes, lookups, fee policy and fee configs, payment settings, social sign-in, election personas, gamification points, and branding assets. A read of the code on 2026-10-15 found these stores and their keys, listed in the spec's section map. SEO has no table: `seo.json` is read only at web build time, so it is export-only. Constitution versions come in inactive and never overwrite an existing version. The payment gateway secret and the social sign-in client secret go out blanked, and on import a blank secret keeps the value already stored. The importer never writes an `Id`, so the PostgreSQL identity sequences stay ahead of the data. Saved payment methods, users, roles and member records stay out. They hold personal data, and the never-edit rule for secrets and connection strings applies to the importer too, so nothing from `appsettings*.json` or environment variables is exported or imported.
- **62.56b** Export. The admin ticks the sections to include and downloads one `.zip` holding the JSON files plus a `manifest.json` (pack version, app version, export date, the sections and their row counts). Assets go in `assets/` inside the zip.
- **62.56c** Import upload. Accepts a single `.json` file for one section, a folder of JSON files picked in the browser, or a `.zip` laid out like `profiles/<name>/`. A pack without a manifest is matched by file name, so an existing profile folder or the seed folder imports as it is. The server rejects entries with `..` or absolute paths, caps the unpacked size and file count, and checks each JSON file against its section before anything is written.
- **62.56d** Mapping and preview. After upload the admin sees each file matched to a section, can untick a section, or point a file at a section by hand when its name does not match. Each section then shows a dry-run count: new rows, rows that match an existing key, and rows that fail validation, with the failures listed. A key found twice in the pack is reported as a failure. In the live table each key is unique once 62.56g lands, so it needs 62.56g first.
- **62.56e** Mode per section. "Add only" inserts new keys and leaves matching rows alone. "Override" also updates matching rows from the pack. Neither mode deletes rows that are missing from the pack. The whole import runs in one transaction, writes an audit log entry naming the sections and counts, and clears the OrgConfig cache so the new values show without a restart. The org config is merged onto the live one, so an older pack does not reset newer settings, and it passes the same checks as the org config editor, frozen election rules included. Election persona override is refused while an election is running.
- **62.56f** Tests and docs. Service tests for each mode, the zip path and size checks, the key matching, the rollback on a bad file and an export-then-import round trip that changes nothing. A web spec for the mapping step. FEATURES.md, PROJECT_MAP.md, a new `profiles/README.md` with the pack format, and a line in `docs/INSTITUTION_ONBOARDING.md`. Mobile needs no change: it has no admin settings screens and the org config shape stays the same.

RAR settled on 2026-10-15: zip only. The owner first asked for `.rar` on both sides, but no library can write RAR without the licensed WinRAR tool, and reading it needs a new package (SharpCompress). The owner chose zip on both sides, and the import page says so. Three smaller choices are proposed in spec 025's Decisions table and can be confirmed before the phase that needs them: upload the file twice (preview, then commit) with a hash check instead of storing it on Render's wiped disk, keep `seo.json` export-only, and default every section to "add only" except the org config.
  - **Card note, 2026-11-20.** Spec 025 tasks T033 to T036 (part g) are already checked, so card S104 covers part a only.

### PHASE F: ONBOARDING, OPS, PROOF

**Acceptance:** `ORG_PROFILE` is confirmed set on every running deployment (preprod and any other);
`BuildGhcaaDefaults()` and the guard are gone; `ProfileDrivenConfigTests` is updated so the cases that
currently assert the unset-profile fallback instead assert that an unset profile now fails loudly;
`OrgConfigGoldenSnapshotTests` still passes unchanged, which is what proves the deletion changed
nothing.
Audit 2026-10-09: moved back from `docs/TODO_ARCHIVE.md`, where it was the only open copy.
**Done 2026-11-02.** `BuildGhcaaDefaults()`, the optional `profiles` parameter and
`ProfileExplicitlySelected` are gone. `InstitutionProfileProvider` throws when `ORG_PROFILE` is unset
or blank, so Program.cs stops the boot. The Data Protection name and the Swagger title come from the
pack. Every boot path without a `.env` now sets it: Dockerfile, the CI swagger step and the three
integration test factories. Tests read the real pack through
`GHCAA.Tests/OrgConfig/TestProfiles.cs`. Evidence: `dotnet test GHCAA.Tests` 1873 of 1873, with
`OrgConfigGoldenSnapshotTests` unchanged and passing.

62.41 [PARTIAL 2026-09-06] **Priority: P1 | Depends on: 62.6, 62.15, 62.27 (all done, so this was
unblocked).** Owner decision 2026-11-02: run it against a throwaway local PostgreSQL database, dropped afterwards. Acceptance test written: `GHCAA.Web/tests/e2e/generic-profile-acceptance.spec.ts` +
its own `playwright.generic.config.ts` (kept separate from the normal suite on purpose — it needs a
server booted with `ORG_PROFILE=default` against a database that has never run a migration, which
the everyday dev server doesn't provide, and it self-skips unless
`PLAYWRIGHT_GENERIC_BASE_URL` is set so it can never fail the normal CI run by accident). Walks
landing page, `/api/config`, register, login as the `default` profile's demo member, portal, digital
ID card, and the admin shell, asserting none of them render "GHCAA", "Govt. Haraganga College",
"Haraganga", or the Bengali name.
**Not run against a real empty database — that would mean provisioning one, which wasn't asked for.**
Written and confirmed to compile and load (`npx playwright test --list`); not executed end to end.
**Two reasons it would fail today, one already tracked and one new:**
1. The known one (62.31/82.31): 8 committed migrations still bake 631 real GHC alumni via
   `InsertData` regardless of `ORG_PROFILE`, so "an empty database" isn't actually empty.
2. ~~New, found while writing this test: no bootstrap created an initial SuperAdmin account on a
   fresh database.~~ **Resolved 2026-09-16 as 62.50**: `ProtectedSuperAdminSeeder.BootstrapFirstSuperAdminAsync`
   now creates the first protected username with a generated password on a database that holds no
   SuperAdmin yet, wired into `DatabaseBootstrapperExtensions.cs`, covered by
   `ProtectedSuperAdminSeederTests.cs`.
**Still blocked on reason 1 alone.** The 62.31 hold was lifted on 2026-10-14 with no git-history
rewrite. The eight committed migrations stay as they are; session N11 adds a startup step that
removes the rows they bake in, only when the profile is not `ghc` and the database holds nothing
else. This item goes green when that step lets the test pass on an empty database.
This is the item that proves the area is done, so it stays open until it's actually green, not just
written.
  - **Plan, 2026-10-14 (round 2).** Session N9. Committed migrations are not edited; a startup step removes the rows they bake in, only when the profile is not `ghc` and the database holds nothing else. Plan: `docs/specs/023-election-ballot-secrecy-and-standards/delivery-plan.md`, Fast track.
  - **Plan review, 2026-10-14.** Moved from N9 to session N11, which depends on N9. Plan: `docs/specs/023-election-ballot-secrecy-and-standards/delivery-plan.md`, Fast track.

62.42 [TODO] **Priority: P2 | Depends on: 62.41.** Flip `brand-lint` from warn-only to blocking in
CI. It waits for 62.41 to go green. brand-lint runs in no CI workflow today (not in
`.github/workflows/` and not in `scripts/ci-local.py`), and `scripts/brand-lint.mjs` always exits 0,
so N11 adds the step to CI and then changes the exit code.
  - **Plan, 2026-10-14 (round 2).** Decided 2026-10-14: the code name `GHCAA` stays, and `brand-lint.config.json` stops counting it in namespaces and project names. Session N9 makes the check blocking after 62.41 is green. Plan: `docs/specs/023-election-ballot-secrecy-and-standards/delivery-plan.md`, Fast track.
  - **Plan review, 2026-10-14.** Moved from N9 to session N11, after 62.41. Plan: `docs/specs/023-election-ballot-secrecy-and-standards/delivery-plan.md`, Fast track.

### PHASE G: WORK PACKAGE 61 CARRY-OVER (runs inside phases A-F, not after them)

> These four items are the mechanism that folds Work Package 61 into Work Package 62. They are not a separate pass at
> the end. Each one is checked off per phase, and the phase is not done until its slice is done.

63.8 [TODO] **Priority: P3 | Depends on: nothing.** Re-take the repository figures listed in
`docs/book/README.md` under "Keeping the numbers true" immediately before any submission, and correct
the sentences that carry them. They were re-taken on 2026-10-14 (`docs/book/README.md`) and go stale with every feature.
  - **Review, 2026-10-14.** Stays open for the re-take just before submission.

63.34 [DONE 2026-12-31] **Priority: P4 | Depends on: none.** Chapter page budgets in the outline were set before Chapters 7 to 13 were written. The strict build of 2026-10-14 printed 93 of 99 pages, with five chapters over budget: Chapter 1 by 1 page, Chapter 3 by 3, Chapter 6 by 3, Chapter 8 by 1 and Chapter 11 by 1. The author decided on 2026-10-14 to keep the book at its current length for now and review the budgets later. Found 2026-10-14. Closed 2026-12-31 by the owner: the book was cut to 75 Word pages from Chapter 1 to the References, the outline has new budgets, and `pages.py` shows no chapter over its budget.
**Acceptance:** each chapter's page count from `build.py --pdf` sits inside its stated budget, or the budget is changed with a reason.

63.18 [DONE 2026-12-31] **Priority: P3 | Depends on: 63.14.** Front matter is numbered in Arabic with the body,
not lower-case Roman as `DOCUMENTATION_BOOK_OUTLINE.md` specifies, and the title page carries a folio.
Chrome's footer template is one template for every page, so neither can be varied. Closing this needs
two prints (front matter and body, each with its own template) merged into one file, which needs a PDF
library beyond the standard library. Worth doing only if a supervisor asks for it.
  - **Done, 2026-12-31.** `folio_stamp.py` stamps the page numbers with PyMuPDF and the Word file uses three numbered sections: none on the cover and title page, Roman in the front matter, Arabic from Chapter 1.

64.8 [DONE 2026-12-31] **Priority: P2 | Depends on: 64.7.** Revise §4.7 to carry risk exposure **RE = P × C** and
impact on the 1–5 scale, which is the convention the course material uses. The probabilities are
already there; the impact costs are author-stated and blocked on 64.7.
Audit 2026-10-09: RE = P × C is now used in §11.9, the project risk register. §4.7 and Table 4.2 still lack the
1–5 impact scale.
  - **Done, 2026-12-31.** Table 4.2 in §4.7 carries P, C and RE for each risk.

64.9 [TODO] **Priority: P2.** Chapter 11 figure set is seventeen per-component activity diagrams plus
six chapter-level charts, not one module network. A seventeen-node network with nine edges converging
on the web client prints at about 4pt, well under the enforced 7pt floor. Per-component diagrams also
sit beside the prose for their own component, which is where a reader wants them.

# Work Package 67 — The remaining chapters: nothing of Work Packages 63 to 66 reaches a reader yet

Raised by user 2026-09-02, on being told Work Package 64 was complete: "doesn't those going in book? where?"
A fair question, and the answer is that it does not, yet.

67.2 [DONE 2026-12-31] **Priority: P1.** Chapter 11 is done: every section is written, every
number in it traces to a command run against the tree or `docs/book/build/wbs.py` (`git rev-list
--count HEAD`, `grep -rhoE '\[(HttpGet|HttpPost|HttpPut|HttpDelete|HttpPatch)' GHCAA.Api/Controllers
--include=*.cs`, `grep -c "public DbSet<" GHCAA.Infrastructure/Data/ApplicationDbContext.cs`, `wc -l
docs/TODO.md`, all run 16 September 2026), and `build.py --pdf --strict` ends `status : clean, ready
to deliver`. Two places a number could not be sourced honestly are left as `*[` placeholders rather
than guessed: the hours-per-function-point rate needed to turn §11.4's 1,902 adjusted function points
into an effort or cost figure, and the per-component completed-task-count breakdown §11.4.1 first
set out to compare against commit-days. Chapter 8 is done too, as of 16 September 2026: all 15
sections written, all 6 figures and 5 tables from the outline drawn, and `build.py --pdf --strict`
ends `status : clean, ready to deliver`. The remaining four chapters are not: as of 16 September
2026, `build.py --strict` reported 105 open placeholders across them (`07-implementation.md` 17,
`09-verification.md` 44, `10-deployment.md` 16, `12-results.md` 16, `13-conclusion.md` 12).
Recounted 2026-10-09 by counting `*[` in each chapter file: `07-implementation.md` 6,
`09-verification.md` 43, `10-deployment.md` 16, `11-project-management.md` 1, `12-results.md` 16,
`13-conclusion.md` 11, 93 in all. Recounted the same way on 2026-10-30: still 93, the same per
chapter, as the book has been frozen since. Chapter
11 went first because `wbs.py` prints its activity table, critical path and arrival profile from git
and this file, so writing it was prose around generated numbers rather than gathering anything;
Chapter 8 went next as the WP82.6 refactor left it well scoped; the remaining four still need that
gathering done chapter by chapter.
  - **Done, 2026-12-31.** No `*[` placeholder is open in any chapter.
  - **Review, 2026-10-14.** Chapter 11 still holds one placeholder: the hours-per-function-point figure at `docs/book/11-project-management.md:269`. Counts on 2026-10-14: chapter 7 has 6, 9 has 43, 10 has 16, 11 has 1, 12 has 16, 13 has 11, 93 in all.

67.3 [TODO] **Priority: P2 | Depends on: 67.2.** Seventeen per-component activity diagrams (64.9)
plus the six chapter-level charts, for chapters 7 to 13. Author decided on 2026-09-27 to keep all
seventeen, drawn left-to-right with single-line box labels so each one costs as little height as
possible (see 67.5). Confirmed still at zero: none of the seven
new chapter files contains a single ```mermaid``` block (all 63 existing diagrams belong to chapters 1
to 6 and 8, recounted 2026-10-14). They cannot be drawn before the surrounding prose exists to hold them, and under Work Package 66
every one of them has to survive the overprint and clipping checks, which the two quadrant charts and
the DFD did not on first attempt.
  - **Review, 2026-10-14.** Mermaid count on 2026-10-14: chapter 1 has 4, 2 has 4, 3 has 12, 4 has 5, 5 has 19, 6 has 13, 8 has 6; chapters 7 and 9 to 13 have none.

67.4 [DONE 2026-12-31] **Priority: P2.** The reference list still carries seventeen entries no written chapter
cites (confirmed unchanged 2026-09-05: `build.py --strict` reports the same seventeen numbers). They
are not stale: each was collected for a chapter in Part III or IV. The build reports them as expected
while those parts are unwritten, and `--final` is the gate that stops accepting that excuse. Do not
delete a reference to quieten the report; write the chapter that uses it, or remove it deliberately
with the reason recorded here.
  - **Done, 2026-12-31.** Every reference in the list is cited.
  - **Review, 2026-10-14.** Confirmed 2026-10-14: the book lint still lists seventeen uncited references, numbers 19, 20, 22, 31, 32, 38, 39, 40, 42, 43, 44, 59, 60, 61, 62, 63 and 68.

67.5 [DONE 2026-12-31] **Priority: P1 | Depends on: none; 67.2 and 67.3 must be written to it.** The book
has to print in under 100 pages from Chapter 1 to the References (decided 2026-09-27, replacing the
150 to 200 page volume). Per-chapter budget is in the outline's "Page budget" block. Measured 102
counted pages on 2026-09-27, with four chapters still stubs. Done so far: Part divider pages dropped,
diagram enlargement capped at natural size, table rows compacted, tables over six rows allowed to
split with the header repeated (`build.py`, `ieee-print.css`). Still open: about 14 pages of prose
tightening, section merges under one heading naming both, and any cuts, each cut agreed by name with
the author first. The whole pass also has to read as human-written and clear `lint.py` and `prose.py`.
Decisions taken with the author on 2026-09-27: all 24 merges approved (M1 to M24, listed in 67.7).
Cuts approved: 9.16 folds into 12.11, Threats to Validity; 13.3 becomes a one-line pointer to
§12.8, where the research questions are answered. Kept: the chapter Summary sections and 1.11,
Structure of the Dissertation. No figure is cut. Instead, tall figures are redrawn to run
left-to-right with each box label on one line. The first four named are Fig. 1.2 (stakeholder
onion), Fig. 1.4 (research question, objective and chapter map), Fig. 2.1 (study selection flow)
and Fig. 2.2 (concept map of the reviewed literature). Every other diagram of the same tall shape
gets the same treatment. Figs. 3.11, 3.12, 5.1 and 5.19 get the single-line redraw first, and the
author sees the result before deciding whether any of them goes. Each redraw still has to fit one A4
page with labels at 7pt or larger and no overlaps, and the build's diagram audit is the check.
  - **Done, 2026-12-31.** The owner set the length at 70 to 75 pages, 11pt, counted in Word. The Word file runs 75 pages from Chapter 1 to the References. Requirement tables, the matrix and the data dictionary moved to the appendices.
  - **Review, 2026-10-14.** The archived 67.5 of 2026-09-02 was renumbered to 67.8 the same day, so this item is the only 67.5.

67.7 [DONE 2026-12-31] **Priority: P1 | Depends on: none; merge list confirmed 2026-09-27.** The 24 confirmed
merges: 3.4+3.5, 3.6+3.7, 3.8+3.9, 3.11+3.12, 4.5+4.6, 5.3+5.4, 5.7+5.8, 6.4+6.6, 6.8+6.9,
6.11+6.12, 6.13+6.14, 7.7+7.8+7.9, 8.5+8.6, 8.7+8.8, 8.13+8.14, 9.4+9.5, 9.7+9.8, 9.14+9.15,
10.1+10.2+10.3, 10.5+10.6, 10.8+10.9, 10.10+10.11, 12.4+12.5+12.6, 13.1+13.2. Numbers are as of that
date; apply them from the end of each chapter backwards so earlier numbers stay valid. Each one changes the heading, renumbers the later sections in the chapter and the
outline, and rewrites every "§n.m" reference across the book. Add
`docs/book/build/merge_sections.py`: dry run by default, `--apply` to write, one merge per call
("3.11+3.12 'Feasibility Analysis and Requirements Validation'"). It moves no body text; joining the
prose stays a manual edit. **Acceptance:** tests for a merge in the middle and at the end of a
chapter, and for a cross-reference in another chapter; `build.py --strict` clean after a real merge.
**Progress 2026-09-27:** the script is in, with 9 tests (the ninth checks that a CRLF file stays
CRLF and an LF file stays LF). All 24 merges are applied to the chapters, the outline and wbs.py.
6.4+6.6 was done by swapping 6.5 and 6.6 first, so Interface Design now sits above Data Design and
the merged section is 6.4, Component and Interface Design. renumber.py rebuilt the contents, and
`build.py --strict` reports no outline drift and no lint finding. Still open: the prose join at each
dropped heading, which belongs to the 67.5 pass, and a `--pdf` build to refill the contents folios.
**Done 2026-12-31:** the prose was joined in the 67.5 pass and the contents were refilled.

67.10 [DONE 2026-12-31] **Priority: P1 | Depends on: none.** Raised by the owner 2026-11-16: write
the remaining chapters in plain, human-sounding words, with no figures for now and no calculated
numbers; the numbers and the content that depends on them come later. Done: chapters 9, 10, 12 and 13
have prose under every heading, about 6,800 words in all. Each measured value, count, cost and result
is a `*[` placeholder that names what is needed and where it comes from (38 placeholders across the
four files). No figure or table was added, so the outline's artefact counts for these chapters are
still owed. Chapter 10 states that the repository documents no database backup or restore, and
chapters 12 and 13 carry that as a limitation and as the first debt to pay. Still open: fill the
placeholders once the measurements are run; draw the figures and tables; the whole-book cut to 80 to
90 pages, which is the 67.5 pass and was put off to a later sitting by the owner's choice. The
`--strict` build stops on one thing these chapters did not cause: chapters 4, 7 and 11 quote 384
commits as of 3 November 2026 and the tree now gives 404. That count is left for the numbers pass.
**Done 2026-12-31:** no placeholder is open, the counts are current, and the length cut is recorded on 67.5.

72.4 [ONHOLD 2026-11-02, until Dependabot opens its first pull requests] **Priority: P3.** Watch the first Dependabot run. Five ecosystems opening at once
produces a burst even with the caps, and the grouping rules are a guess until they have been seen
against a real week's updates. Adjust the caps or the groups if the burst is unmanageable rather than
turning Dependabot off.

# Work Package 73 — Traceability and constitutional alignment: what is true, and what was claimed

<!-- wbs: component=C17 start=2026-09-03 end=2026-09-03 after=71 -->

Raised by user 2026-09-03 with six statements about requirements traceability, domain constraints,
verification of constraints, dependency mapping, an audit trail and non-functional constraints, and
an instruction to sync the docs. Each was checked against the tree before anything was written.
Three are already true and documented; three describe a system stronger than the one that exists, and
writing them up as fact would have put an unverifiable claim into a document whose whole argument is
that its claims are checkable.

73.5 [PARTIAL 2026-10-09] **Priority: P2 | Depends on: 73.4.** Generate the traceability matrix as a repository
artefact from those tags, the way `wbs.py` generates the Chapter 11 tables. Then §3.9's original
claim becomes true and can be restored, and §12.2 can close the matrix from evidence rather than by
reading.
Audit 2026-10-09: `traceability.py` exists but regenerates only the Test column. The rest of the matrix is still
written by hand.
  - **Card note, 2026-11-20.** The script lives under `docs/book/build/`, so card S82 runs only if the owner allows it outside track H; otherwise it moves to track H.
  - **Card note, 2026-11-21.** §3.9 is now the Spec Kit section; the matrix and the claim are in §3.6, prioritisation and traceability. Restoring the claim is a line on the H00 list.

73.6 [TODO] **Priority: P2.** "Constitutional rules fail the build if they drift from the governing
text" is the user's description and is not what happens today. `ConstitutionSeeder` synchronises the
stored constitution with the source document at boot, and the business rules have tests, but nothing
compares the two: the seeded text could diverge from the ratified PDF, or a rule could be changed
away from its clause, and the suite would stay green. A narrow, honest version is cheap — a test that
pins the seeded constitution's version and a hash of its clause text, so that changing the governing
data without changing the test is a failure. That is worth building, and it would let Chapter 8 and
Chapter 9 make a claim no commercial CRM comparison in Chapter 2 can match. Not built unasked,
because it is application code rather than documentation.

74.3 [TODO] **Priority: P3.** Backfill markers for Work Packages 1 to 67. Not done in bulk: a marker asserting
a start date is a claim about when work happened, and for most of those areas the honest source is the
commit record `wbs.py` already reads. Worth doing only where an area's real dates differ from its
commit dates, which is the case for the research and review work of U1 to U5.

# Work Package 76 — Sizing the delivered system, and the reuse that paid for it

<!-- wbs: component=C17 start=2026-09-03 end=2026-09-03 after=75 -->

Raised by user 2026-09-03: the whole implementation should come out at around 350 working days for the
book, made realistic by reusable components, AI and rapid development tooling, and code carried over
from earlier projects.

78.9 [TODO] **Priority: P1. Depends on 78.4, 7.26, 7.28.** Owner decision 2026-11-02: the owner runs the sessions once preprod mail and uploads are confirmed. The runbook ("How to run a session") and `response-log-template.md` already existed; a "Before the first session" check list was added to `docs/book/instruments/README.md` on 2026-11-02. Administer the evaluation sessions: ordinary members
plus the three office holders, at least half of the member sessions on a handset, against the
pre-production deployment, one response log per participant.
**Acceptance:** a completed response log per participant in `docs/book/instruments/responses/`, no
participant name anywhere in the folder, and no session written up into §12.6 or §12.7 until every
session is complete. Partial write-up produces a chapter that argues for whoever was interviewed
first.
  - **Owner answer, 2026-11-07.** Sessions still wait on 7.26 and 7.28. Prepare the session pack now:
    check the runbook and the "Before the first session" list against the current app (screens,
    routes, sign-in flow) and fix what is out of date. No session runs and no response is written.
  - **Pack checked, 2026-11-07.** README pre-session list gains the mobile `BASE_API_URL` step, a check
    that every task has a screen and a no-live-gateway check; office-holder sessions and the signed-out
    member task move to the web. Treasurer Tasks 1-2 were blocked on 84.92 (done 2026-11-28, so they can run) and Secretary Task 5 on
    84.93. Gaps found: 84.92 to 84.97. Sessions still wait on 7.26 and 7.28.

78.10 [TODO] **Priority: P1.** Produce the evidence that requires no participant: summarise the
coverage data already in `GHCAA.Tests/TestResults/`, run static analysis for complexity, coupling and
maintainability index, take the latency measurements defined in §4.5.3, and complete the ASVS 4.0.3
walkthrough control by control for §8.13.
**Acceptance:** each figure traceable to a command that can be re-run against the tree, with the date
of the run recorded, per the repository-numbers rule in `CLAUDE.md`.
  - **Card note, 2026-11-21.** Card H01. The ASVS walkthrough belongs in §8.11, OWASP ASVS conformance, not §8.13. The TestResults folder is gitignored, so coverage is re-run, not read from old files. All four sets go in one record, `docs/book/measurements.md`, with a new `scripts/measure_latency.py` for the p95 figures.

---

(82.115 done 2026-09-18 — see docs/TODO_ARCHIVE.md)

82.118 [DONE 2026-11-16] **Priority: P3 | Depends on: none.** Raised by the owner 2026-11-16: rebuild
`docs/book/build/tracker.html` and make the tracker screen in the application show fresh data on
every reload. The screen already re-read `docs/TODO.md` on each request, so no caching change was
needed. It did miss three item shapes the tracker page counts: lines quoted with `> `, lettered ids
such as 34.D8, and three-part ids such as 49.3.C. `DevTrackerService` now reads all three, with one
new test in `DevTrackerServiceTests` (10 pass).

---

# Work Package 82 — Platform architecture and engineering audit, and the refactoring it names

82.31 [ONHOLD 2026-09-06, per SR-9] **Priority: P0 | Depends on: 62.31 (decides the target state; WONTDO since 2026-10-31).** DATA PROTECTION, and the
half of it 62.31 does not reach. Every seed is loaded with `HasData`, which is part of the EF model
rather than a runtime import, so each seeded row was written into a migration as a literal `InsertData`
value and committed. Eight migrations carry roughly 4.3 MB of seed data, and across that chain there
are **612 distinct email addresses, 638 mobile numbers and 631 bcrypt password hashes** — 631 being the
whole `Users` table, so every real member's password hash is in git. The seeded `Members` insert also
carries `NID`, `DateOfBirth`, `FatherName`, `MotherName`, both addresses and emergency contact details.
**Why this is separate from 62.31 rather than part of it:** 62.31 proposes anonymising or externalising
`Seed/members.json`. Editing that file changes what a *future* migration would contain and changes
nothing about the eight already committed; a fresh database built from this repo still comes up holding
631 real alumni. `ApplicationDbContext.IsSeedDisabled` and `ASP_SEED_PROFILE` do not help either —
both are evaluated in `OnModelCreating`, so they gate migration *generation*, not migration *apply*.
**Also a rotation problem, not only a disclosure one:** 631 password hashes that have been in a
repository cannot be treated as secret again by deleting them, so whatever is done here has to be
paired with a forced reset, and that ordering needs deciding before any of it starts.
**Update 2026-09-16:** the committed-migration half of this is done. `ApplicationDbContext` no longer
declares Tier 3 entities via `HasData`; the migration that would have scaffolded `DeleteData` for
them (`RemoveInstitutionSeedData`) is a hand-edited no-op so it doesn't touch GHC's live rows, and
`InstitutionDataSeeder` now owns seeding those tables at runtime instead. A clean clone still needs
the *already-committed* eight migrations rewritten out of git history to actually stop carrying the
631 hashes — that rewrite is the separately-confirmed, force-push step in the governing plan and has
not been run.

# Work Package 84 — Workflow contracts, validation, and endpoint detail from the specification review

<!-- wbs: component=C17 start=2026-09-21 end=2026-09-21 after=73 -->

Raised by an external review of `docs/specs/001-platform-baseline`'s evidence files. The review's
specific claims trace to gaps the baseline already records: no centralized state-transition table for
events, news/article approval, jobs, mentorship, payments, or polls; no single validation matrix
across write DTOs; and no exhaustive endpoint contract table for the API surface. The scope is drafted
in `docs/specs/002-workflow-contracts-and-validation/`, per baseline task T018, which keeps new
specification work in its own numbered directory rather than editing 001.

84.4 [TODO] **Priority: P2 | Depends on: 84.3.** Build the Web/Mobile client parity table by
cross-referencing each endpoint from 84.3 against actual client call sites, per spec.md Story 4.
**Acceptance:** every endpoint row states whether Web calls it, whether Mobile calls it, and any
observed difference in how each client reads the response.
  - **Card note, 2026-11-20.** The endpoint tables this item reads are in the spec 002 evidence, not spec 004. Card S52 scripts the parity table.

84.7 [TODO 2026-11-07, owner took the seeding plan off hold: write the plan, no build] **Priority: P3 | Depends on: none — product decision, not a documentation task.** Owner decision 2026-11-02: yes, a second institution must be able to deploy. The GHC seed data in committed migrations moves to profile-scoped seeding. The work is migration-heavy, so a plan comes first and the owner approves it before any build. Decide
whether removing the committed-migration-data blocker for white-label second-institution deployment is
in scope, or whether white-label stays a single-institution profile-pack mechanism
(`implementation-inventory.md` lines 135–136). No item in this Work Package should assume an answer
until the project owner decides.
  - **Owner answer, 2026-11-07.** Write the seeding plan now, with no code. It names which seed rows in committed migrations are GHC-specific, how a profile picks its seed, rollback by content rather than by ID range, identity sequence handling after explicit-Id inserts, and whether the six `GHCAA.Tools/TestData/` JSON files are needed. The owner approves it before any build.
  - **Plan written, 2026-11-07.** `docs/SEED_PROFILE_PLAN.md`. The blocker is `InitialBaseline`, which still inserts GHC's Tier 3 rows (613 emails, 631 password hashes) before `InstitutionDataSeeder` runs, so a new institution gets GHC's members. The plan recommends removing that data from the applied baseline, since live databases never re-run it, and moving Tier 2 content to the profile packs. Rollback goes by natural key, as `SeedJobCategoryLookups` does, and every explicit-Id insert gets a `setval` reset on PostgreSQL only. Two faults turned up: the seeder's `setval` has no provider check and stops Tier 3 seeding on SQLite, and the baseline never resets its sequences. `GHCAA.Tools/TestData/` is not needed. Waiting on owner gates G1 to G4 in section 8 of the plan, where the decisions are listed.

84.9 [DONE] **Priority: P2 | Depends on: 84.8.** Turn `docs/specs/001-platform-baseline/spec.md` into
the index for the domain specs. Keep its cross-layer requirements, key entities and outcomes. Replace
its ten stories with a table naming the domain spec that now owns each story, list specs 002 to 011,
and add a roll-up of every domain spec's Enhancements items. **Acceptance:** each of the ten old
stories links to one domain spec, and the roll-up count matches the Enhancements items across 012
to 020. Done 2026-11-06: spec 001 is now the index. Each of the ten stories names its owning domain
spec, the feature-spec table lists 002 to 011 and 021 to 028, and the roll-up counts 55 Enhancements
items (6 P1, 25 P2, 24 P3) across 012 to 020, counted by grep of the ENH bullets. The index also
notes that `ElectionContentController` (`api/election-content`) belongs to no domain spec; the owner
decides which spec takes it. **Acceptance:** met.

84.18 [DONE] **Priority: P2 | Depends on: 84.8.** Review each entity feature against what a
standard association platform offers, using the domain specs 012 to 020 as the baseline. Each
missing feature is listed with its domain, the users it serves and whether it fits an alumni
association. **Acceptance:** a gap table in the 001 index, with each accepted gap raised as its own
item. Done 2026-11-06: the 001 index has the gap table. Nine features are already tracked (37.4,
37.5, 37.7 with 8.8, 37.9, 37.10, 84.19, 84.20, 84.71, Work Package 90), ten are already in the code,
and six are not proposed, with reasons. Eight new gaps, G1 to G8, were found. G1, G2, G3, G5 and G6
are raised as 84.80 to 84.84. G4 (calendar export), G7 (volunteer sign-up for event tasks) and G8
(refunds that reverse the ledger) stay in the 001 table until the owner asks for them.
**Acceptance:** met; priorities of the new items are proposals.

84.19 [IN PROGRESS 2026-11-06] **Priority: P2 | Depends on: 84.8, 84.18.** Meetings module, built as its own entity
module. It covers a meeting, its invitees with RSVP, an ordered agenda, minutes, and action items.
It is justified because EC governance runs on meetings and `governance.html` line 135 already tells
members that minutes are archived, but no meeting or minutes entity exists in any layer. Admin and
EC roles manage meetings from web and mobile. It reuses the invite and RSVP pattern from events
where spec 014 (events, news, gallery and content) shows one. **Acceptance:** an approved spec under
docs/specs before any code.
  - **Scope set, 2026-11-04.** The owner widened the scope: series that meet many times, dynamic
    type and category, an optional event link (AGM, general meeting, event planning), in person,
    online or hybrid, venue, agenda, decisions, outcomes, minutes, attached polls and member
    comments. Spec 026 (meetings, discussions and action items) is rewritten with spec, plan and
    tasks. The owner answered D1 to D4 the same day: admins only, on web and mobile; minutes for
    members only; invitee-only meetings hidden. It waits on spec approval and runs after 84.71
    (comments on polls and meetings). Categories are one `DiscussionCategory` list shared with
    polls: the first five kept (Governance, Finance, Events, Alumni affairs, Other) plus Election,
    Membership, Fundraising, Mentorship and careers, Scholarship and welfare, and Communication.
    Meeting lists filter by category, type, series and status (spec 026 FR-2 and FR-2a).
Plan cards S34 to S41 (checked against the code on 2026-11-15): one PgSql migration `AddMeetings` (SQLite builds from the model); audit rows go through `IActivityService.LogActivityAsync`; the comment thread is a `ContextMeeting` branch in `DiscussionService.ResolveContextAsync`; notices to EC members and invitees loop over `CreateNotificationAsync`; the web gets a lookup panel on the admin meetings page because no lookup page exists; the mobile admin screens get a role guard. The `MeetingType` rows for a new SQLite database need the owner to add them to `Seed/lookups.json`. The card wins where this entry differs.

84.20 [TODO] **Priority: P3 | Depends on: 84.19.** Tasks and notes. A task with an owner, due date
and status is justified only as a meeting action item or an EC work item, so it lands inside or
next to the meetings module rather than as a general task manager. Standalone notes add little
beside meeting minutes. They stay out unless the 84.18 review finds a real user for them.
**Acceptance:** the decision on a separate module or part of 84.19 is recorded in the 84.19 spec.
  - **Decided in spec 026, 2026-11-04.** Action items live inside the meeting module (FR-18 to
    FR-20). Standalone tasks and notes are not built. Build tasks T010 and T011 of that spec.
  - **To-do lists, 2026-11-04.** On owner request a meeting holds one or more named to-do lists.
    Items have optional owner and due date, priority, order and status, filter by status, owner,
    due, priority and category, show in "My to-dos" and carry to the next meeting (FR-18 to
    FR-19b, tasks T010 and T010a).
Plan card S37 (checked against the code on 2026-11-15): to-do lists and action items live in `MeetingService_Todos.cs` with tests in `MeetingTodoTests.cs`; "My to-dos" is `GET api/meetings/my-todos`. The item closes in S41 with 84.19.

84.23 [TODO] **Priority: P3 | Depends on: none.** Two client gaps from spec 013. Mobile has no
signature upload, although `POST api/profile/signature` exists. The backend PDF routes
`id-card/pdf` and `certificate/pdf` have no caller in either client, since mobile builds its PDF
itself in `digital_id_screen.dart`. **Acceptance:** mobile gets signature upload or the gap is
accepted, and the PDF routes are either used or removed.
  - **Card note, 2026-11-20.** Mobile's admin credential download in `member_details_screen.dart` opens the PDF route without the auth header. Card S87 downloads through the authenticated client and asks the owner first.

84.25 [DONE] **Priority: P3 | Depends on: none.** Networking and careers test and validation gaps.
`MentorshipController` has no controller tests, so its 401, 400 and 409 branches and the AdminOnly
list are untested. `CreateJobDto` has no FluentValidation validator. **Acceptance:** both exist.
  - **Check 2026-11-13.** Both parts look covered already: `MentorshipControllerTests.cs` exists, and `CreateJobDto` carries DataAnnotations rules (`JobDtoValidationTests`). A FluentValidation validator would never run in this API, so the acceptance reads "validation rules exist". Close with a test run that shows the 401, 400, 409 and AdminOnly cases (plan S08).
  - **Done 2026-11-26 (S08).** 401, 409 and the self-request 400 were already tested. Added `SendRequest_WithoutMemberClaim_Returns401`, `AdminClose_NoteOverLimit_FailsModelValidation` (the note's 400-character rule that `[ApiController]` turns into a 400) and `GetAllForAdmin_AsMember_IsDenied`, which runs the action's own policy through the app's `AddAppAuthorization` setup: a member is refused, an admin is let in. `JobDtoValidationTests` already covers the job form's invalid-body cases; 401, 409 and 403 do not apply to a DTO. `dotnet test --filter "FullyQualifiedName~MentorshipControllerTests|FullyQualifiedName~JobDtoValidationTests"`: 30 of 30. `ci-local.py --only backend`: 7 of 7 steps.

84.27 [TODO] **Priority: P2 | Depends on: none.** `ArchiveController` has no controller tests
(`ArchiveServiceTests` covers the service) and no web admin screen, so archive moderation is reachable only from the API and mobile. **Acceptance:**
controller tests exist and web admins can moderate archive items, or spec 014 records that mobile
owns it.

84.35 [DONE 2026-12-31] **Priority: P2 | Depends on: none.** The strict book build fails on 7 repository
counts (run 2026-09-25). Chapters 4, 7 and 11 quote 299 commits and 88 work packages, and the tree
gives 304 and 90, after Work Packages 89 and 90 were added. On 2026-09-26 Work Package 91
moved the tree to 306 commits and 91 work packages, and `wbs.py` now reports 61 of 91 work packages
and 733 of 963 tasks as reactive. On 2026-09-27 the tree gave 308 commits, and Work Package 92
makes it 92 work packages. **Acceptance:** every figure `wbs.py`
quotes is re-sourced with its date, not only the two that failed, and
`build.py --pdf --strict` reports no count drift.
  - **Done, 2026-12-31.** `build.py --strict` reports no repository count drift.

84.39 [TODO] **Priority: P2 | Depends on: 84.37, 84.38.** The proposal
(`docs/proposal-docs/FINAL_PROPOSAL_AND_PRESENTATION.md`) needs the new title and a requirements
engineering and SDD paragraph. The text is drafted and waiting for the author to review it. The file
is left unedited until they approve. **Acceptance:** the approved text is in the proposal's title,
its Development approach section and Slide 7.

84.42 [ONHOLD 2026-11-06, owner put the device checks on hold] **Priority: P1 | Depends on: none.** Found by 84.5: the mobile admin screens call
routes marked `[RequireStepUp]`: `POST /roles/users` and `POST /roles/assign`
(`features/admin/roles_service.dart:27` and `:62`) and `POST /admin/elections`
(`features/elections/election_service.dart:185`). The web client handles the 403 in
`global-http.interceptor.ts:70`. **Acceptance:** a device check that these three actions succeed through
the mobile prompt. A test covers the interceptor.
Built since: 37.1w added the mobile prompt, so the first version of this item (no mobile step-up flow) no
longer holds.
Audit 2026-10-09: the first version of this item predates 37.1w. `GHCAA.Mobile/lib/core/api/step_up_interceptor.dart` now reads
`STEP_UP_REQUIRED` and is wired in `api_client.dart`, so the actions should no longer always fail.
What is left is a device check that `POST /roles/users`, `POST /roles/assign` and
`POST /admin/elections` succeed through the prompt.
  - **Plan, 2026-10-14 (round 2).** Decided 2026-10-14: mobile keeps create election. Session F6 routes it through the step-up prompt with a 403 test; the device check stays with a person. Plan: `docs/specs/023-election-ballot-secrecy-and-standards/delivery-plan.md`, Fast track.
  - **Plan review, 2026-10-14.** Moved from F6 to session F1: the election call needs nothing from F2 to F4. Plan: `docs/specs/023-election-ballot-secrecy-and-standards/delivery-plan.md`, Fast track.

84.48 [ONHOLD 2026-11-06, waiting on the owner's inbox and redeploy checks] **Priority: P1 | Depends on: owner keys.** Preprod env check against `docs/ENV_REVIEW.md` and `docs/DEPLOYMENT_CHECKLIST.md`. Render has the environment, JWT key, database URL, allowed origin, client URLs and org profile. It lacks `EmailSettings__Provider=Brevo` with `BrevoSettings__ApiKey` and `BrevoSettings__SenderEmail`, so mail fails because Render blocks SMTP. It lacks `FileStorage__Provider=S3`, the bucket name and the four `AWS_*` values, so uploads are lost on each redeploy. Optional: `SmsSettings__Token`, the live bKash password and `OtpSettings__HashKey`. Render sets `ASPNETCORE_ENVIRONMENT=Preprod` on what the owner calls production. The gitignored `GHCAA.API/.env.preprod` now carries every `appsettings.Preprod.json` key; Gmail comes from the last real account in `appsettings.json` history (commit 962f9000). `ConnectionStrings__PgSqlConnection` and the localhost-only second origin are commented out, since `DATABASE_URL` wins. Brevo, bucket, `AWS_*` and SMS stay `REPLACE_ME`, because no copy exists in the repo or its history. No appsettings file was changed. Later on 2026-10-23 the owner filled Brevo and the four `AWS_*` values locally; the endpoint is Neon's S3-compatible storage. Owner decisions (2026-10-23): the owner creates a bucket in Neon and supplies the name; SMS stays off for now, since email and the authenticator app cover OTP; the owner pastes the values into Render from a key-name checklist, then the live site is checked (OTP email arrives, an upload survives a redeploy); `ASPNETCORE_ENVIRONMENT` stays `Preprod` until a separate production service exists.

84.49 [PARTIAL 2026-11-26] **Priority: P2 | Depends on: none.** Left by the 84.36 review (DataAnnotations rules on the member DTOs). The NID and age rules also run on update requests, so an imported member with the placeholder NID `IMPORT-<row>-<ticks>` (`MemberImportService.cs`) cannot save a profile edit until the NID is fixed. The PassingYear upper bound is the current year, which blocks current students. Dates use UTC, so near midnight in Bangladesh the age check is a day off. On mobile, the ballot key progress dialog can stay open if the screen closes while the key is made, and key making has no timeout. Fixed in the same review: a member who turns 13 today is accepted, an empty academic list gives its own message, mobile strips spaces from the NID, the phone picker's cached key file is deleted, and the unused FluentValidation package versions are gone. **Scope (session 6, mobile, B4-B5):** the ballot key progress dialog closes when its screen is disposed, and key making stops after 60 seconds with a message and a retry. The NID, PassingYear and date rules above stay open in this item. **Acceptance (B4-B5):** a widget test closes the screen mid-key and finds no dialog left; a test with a slow key generator sees the timeout message after 60 seconds and can retry.
  - **Owner decisions (2026-10-23; NID and lookup choices confirmed 2026-10-27).**
    - NID: members may edit their NID at any time. Validate the 10, 13, or 17 digit format and uniqueness on every submission, including first entry. An imported placeholder is not a separate permission rule.
    - PassingYear: use database rows when available and a fallback list in both Web and Mobile. Allow up to the current year + 6.
    - Dates: the age and year rules use the Dhaka date. Move `AssociationTime` from Infrastructure to Domain so the DTO rules can use it.
    - Mobile key spinner: close it through its own dialog context so it closes even after the screen is gone.
    - Key timeout: about 60 s on the server save call only, not on making the key on the device. A retry after a timeout must not leave two keys.
  - Plan (2026-10-27): `docs/AUTH_AND_DEVICE_FIX_PLAN.md`, Part B. Its B1-B3 work is in the non-election sequence; ballot-key B4-B5 stays with election work. The plan names the files, tests and checks for each fix.
  - **B1-B3 code done 2026-10-31.** `AssociationTime` now lives in `GHCAA.Domain`, and `BaseMemberDto` and `AcademicRecordDto` use the Dhaka date. PassingYear runs from `Constants.AcademicYears.EarliestPassingYear` (1950, now allowed) to the Dhaka year + 6. The web and mobile fallback lists match. `MemberService.UpdateProfileAsync` checks the NID format and uniqueness on every save and strips spaces; the web profile and mobile profile edit screens make NID editable with a format hint. Tests pass: backend `MemberServiceTests`, `MemberDtoValidationTests` and `ElectionDocumentServiceTests`, web `profile.spec.ts` and `lookup.service.spec.ts`, mobile `lookup_service_test.dart` and `profile_edit_screen_test.dart`.
  - **Review gaps closed 2026-10-31.** `ProfileController.UpdateProfile` now catches the `ValidationException` and returns 400 with the reason (`ProfileControllerTests.UpdateProfile_BadNid_Returns400WithTheReason`). The NID pattern and message live in `Constants.Nid`, used by `BaseMemberDto` and `MemberService`; mobile has `MemberRules` in `registration_constants.dart`. The NID tests in `MemberServiceTests` carry `[Category("FR-01")]`, and the duplicate test also `NFR-S4`. The web profile no longer adds a "network" toast on top of the interceptor's server message (`profile.spec.ts`, "leaves a rejected NID to the interceptor toast"). Mobile `AuthService.updateProfile` lets the `DioException` reach the screen, which shows the server's reason (`auth_service_test.dart`, group `updateProfile`). The web and mobile year fallbacks use `PASSING_YEAR_FALLBACK` and `associationUtcOffset` instead of literals. `MemberService_LinkedIn_Tests` fixtures now use 10-digit NIDs, since every profile save checks the stored NID. Contract change recorded in `docs/API_CONTRACT_REGISTRY.md` (PUT /api/profile). Full backend suite 1861/1861, web and mobile specs green.
  - **Running-app check 2026-10-31.**
    - Web, `/portal/profile` in `ng serve` with the API mocked in Playwright: a member with no NID typed a 17-digit NID, the form was valid, and the PUT body carried it. With the PassingYear lookup empty, the admission and passing year selects both start at 2032 (the Dhaka year + 6). This proves the page, not the server save; the server side is covered by the `MemberServiceTests` NID tests.
    - Mobile gap found and fixed: `DropdownService.getOptions('PassingYear')`, used by the register and profile edit screens, still built its list from the current year with no +6. It now uses `passingYearFallback()` in `lookup_service.dart`, which `batchListProvider` uses too. Tests in `lookup_service_test.dart`: the dropdown list equals the shared fallback, and the Dhaka new year moves the top year at 18:00 UTC. Not run on a device.
    - Both clients show the built-in list only when the PassingYear lookup is empty. No rows are seeded, but if an admin has added PassingYear rows on a live database, the dropdown shows those rows instead and the +6 rule does not apply.
    - `registration_constants.dart` was checked in with LF and had turned CRLF, so the diff showed every line. It is back to LF, and the diff now shows only the real additions.
  - **Running-API check 2026-11-26 (S09).** Local API on PostgreSQL. One member imported from a sheet with no NID column.
    - `POST api/admin/members/import` -> 200, one row imported. The member got a placeholder NID of the form `IMPORT-<row>-<ticks>`, a login, and `MustChangePassword` set.
    - `POST api/auth/login` as that member -> 200. `GET api/profile` -> 200.
    - `PUT api/profile` with the profile as loaded and a new 10-digit NID -> 400. The import leaves the mobile number, emergency phone and academic history empty, and the save rejects those before it reaches the NID. With all but the academic history filled -> 400, "At least one academic record is required."
    - With one academic record for another college -> 500, "The first academic record must be for Govt. Haraganga College." `EnforceInstitutionalAcademicRecord` throws `InvalidOperationException`, and `ProfileController.UpdateProfile` maps only `ValidationException` to 400. The new NID was stored even though the call failed. The cause was not traced, since this session changes no code.
    - With the college as the first academic record: `PUT api/profile` with NID `12345` -> 400, `{"NID": ["NID must be 10, 13 or 17 digits."]}`. Then with a valid 10-digit NID -> 200, and the database holds the new NID.
    - The API check passed: an imported member can replace the placeholder NID, but only by filling the required profile fields in the same save.
  - **Still open.** B4-B5 (S33, safe ballot key retries on mobile) and the mobile screens on a device (gate G-DEV, the phone and desktop checks). The 500 and the NID kept after a failed save, found above, need their own fix outside B4-B5.

84.50 [ONHOLD 2026-11-06, owner put the device checks on hold] **Priority: P1 | Depends on: a phone or the Windows desktop device.** Owner decision 2026-11-02: run the checks now on the Windows desktop build, without waiting for the election sequence. Device checks the owner asked to have fixed, not just listed, in the next session. 95.6: scan the authenticator QR, pass a step-up with the app code, then switch to an emailed code. 84.42: the mobile admin step-up routes. 37.1m and 37.14o: the vote receipt and tracking-code list on a phone. 84.44: make the ballot key pair on mobile, save the private key, and run the first count with it. Where no phone is at hand, the Windows desktop build drives the same screens (see the 43.x live-check method). **Acceptance:** each check passes on a device, or its defect is fixed with a test that would fail if it came back.
  - Plan (2026-10-25): `docs/AUTH_AND_DEVICE_FIX_PLAN.md`, Part A, with the screens and `local-election.py` run order. The tracking-code list test gap was closed on 2026-10-26 by `FR-016: lists every published tracking code` in `election_results_screen_test.dart`; device checks remain open.

84.51 [DONE 2026-11-26] **Priority: P1 | Depends on: nothing.** Review of commit 3b436f6f (the 2026-10-23 work) found no critical defect but these gaps.
  - **Password setup route has no lockout.** `POST api/auth/authenticator/setup-with-password` checks only the password, under the shared Auth rate limit. Someone holding a no-email account's session can keep guessing the password, and a hit lets them enrol their own app. Wrong passwords count against the same custom account lockout as login, a success writes an activity row, and admins can unlock any account, including members and system administrators. Login and authenticator-app locks clear together.
  - **App-code lockout can be raced.** `AuthenticatorService` reads `LockedUntil` and writes the failure count in two steps, so parallel requests each get a guess before the lock lands. Make the check and the count one `ExecuteUpdate`. Owner decision (2026-10-23): fix now. The test needs a relational provider, since EF InMemory has no `ExecuteUpdate`.
  - **Smaller fixes.** `RequestStepUp` takes an `IAuthenticatorService` it never uses. A JSON `null` first entry in `AcademicHistory` gives a 500 in `MemberRegistrationDto.Validate`. `NewsController.UploadImage` charges the daily quota before the save, so a failed save still uses one. `BeginSetupAsync` turns every `DbUpdateException` into 409 "already set up". `ResetByAdminAsync` deletes the app and rotates the stamp in two saves, not one transaction. `PaymentConfigController` now catches every `ArgumentException`, not only the gateway-build one.
  - **Missing tests.** `RolesController.ResetAuthenticator`; `SetupAuthenticatorWithPassword` with a wrong password, an account that has an email, and success; the `FamilyLinkController.GetPublicFamily` admin branch; the 429 from `NewsController.UploadImage`; step-up verify rejecting a recovery-code shape with method email; the proposer-is-candidate rule, which now lives only in `ElectionService`.
  - **Acceptance:** each gap is fixed with a test tagged FR, or the owner decides to leave it and the reason is written here.
  - Owner decision (2026-10-27): `ResetByAdminAsync` must delete the authenticator and rotate the security stamp in one transaction.
  - Plan (2026-10-27): `docs/AUTH_AND_DEVICE_FIX_PLAN.md`, Part C for general account security and Part D for admin unlock. Implement this non-election work before Part A and election-specific Part B4-B5. Login lockout is custom code on `User`, not ASP.NET Identity; the test base is SQLite, which supports `ExecuteUpdate`, so the InMemory note above is out of date. Four of the "missing tests" already exist and the plan names them.
  - **C1-C2 done 2026-10-31.** `Constants.Login` holds the limit (5) and lock time (15 minutes). `IUserService.RecordFailedPasswordAsync` and `ResetFailedPasswordsAsync` count and clear failures in one `ExecuteUpdate`, and both `AuthService.LoginAsync` and `setup-with-password` use them. The setup route refuses a locked account with 423 `ACCOUNT_LOCKED` before checking the password, and a success writes an `AuthenticatorSetupWithPassword` activity row. Tests pass: `UserServiceTests.RecordFailedPasswordAsync_LocksOnFifthFailureAndCanReset`, `AuthControllerMutationTests.SetupWithPassword_RefusesLockedUserWithoutCheckingPassword` and the updated wrong-password and success cases, and `AuthServiceTests`.
  - **C3-C6 done 2026-10-31.**
    - C3: `AuthenticatorService` reserves each attempt in one `ExecuteUpdate` guarded on "not locked". The review found that a count already at the limit with no lock time could lock the app for good; the reserve now sets `LockedUntil` at the limit. Tests (FR-39): `Verify_ConcurrentWrongCodesCannotExceedTheAttemptLimit`, `Verify_CountAtLimitWithoutLock_LocksForAWhileInsteadOfForever`.
    - C4: `RequestStepUp` lost the unused parameter. A `null` first academic entry is a validation error (`MemberDtoValidationTests.Registration_NullAcademicRecord_IsRejectedWithoutThrowing`). A failed news image save gives the quota slot back (`NewsControllerTests.UploadImage_StorageFailure_ReleasesQuotaSlot`, `NewsServiceTests.ReleaseImageUploadAsync_GivesBackASlot_AndNeverGoesBelowZero`). `BeginSetupAsync` treats only a unique violation as "already set up" (`BeginSetup_RethrowsNonUniqueDatabaseFailure`). `PaymentConfigController` catches `GatewayNotBuiltException` only (`CreateConfig_RethrowsUnrelatedArgumentException`); the two `PaymentConfigServiceTests` Nagad tests now expect that type.
    - C5: `RolesControllerTests.ResetAuthenticator_*` (204, 404, 401) and `FamilyLinkControllerTests.GetPublicFamily_*` (admin, no member id, member). The recovery-code shape with method email is left to `StepUpVerifyDtoTests`, which runs the same DTO validation the model binder does.
    - C6: `ResetByAdminAsync` runs inside one transaction through the execution strategy (`ResetByAdmin_FailedSignOut_KeepsTheAppAndTheOldStamp`).
    - The lock message and log line use `Constants.Login.LockoutMinutes`. Contract change recorded in `docs/API_CONTRACT_REGISTRY.md` (setup-with-password, 423 `ACCOUNT_LOCKED`).
  - **Left without a new test.** Five wrong setup passwords locking login is covered in two halves: `UserServiceTests.RecordFailedPasswordAsync_LocksOnFifthFailureAndCanReset` for the shared counter, and the `AuthControllerMutationTests.SetupWithPassword_*` tests for the route calling it. An end-to-end test would repeat both.
  - **400 narrowing done 2026-10-31 (owner said yes).** New `GHCAA.Domain.InvalidRequestException`, a subclass of `ArgumentException`. `GovernanceService`, `CampaignService` and `ScholarshipService` throw it for caller input, and `AdminGovernanceController`, `CampaignsController` and `ScholarshipsController` map only that type to 400. Any other `ArgumentException` is now a 500. Tests: `AdminGovernanceControllerTests.SetHandoverCheck_PlainArgumentException_IsRethrown`, `CampaignServiceTests.CreatePledgeAsync_GuestWithoutName_IsRejectedAsBadRequest`, `ScholarshipServiceTests.CreateCallAsync_ClosingBeforeOpening_IsRejectedAsBadRequest`, and the existing `GovernanceServiceTests` handover case, which now expects the new type.
  - **Part D done 2026-10-31.**
    - D1 API: `POST api/roles/users/{id}/unlock` (admin only) calls `UserService.UnlockUserAsync`. It clears the login lock and the authenticator lock and writes an activity row. Tests: `UserServiceTests.UnlockUserAsync_ClearsLoginAndAuthenticatorLocksAndLogsIt`, `UnlockUserAsync_UnknownUser_ReturnsFalseAndLogsNothing`, and `RolesControllerTests.UnlockUser_*` (204, 404, 401).
    - D2 web: the roles page shows Unlock only while a user's `lockedUntil` is in the future, asks for a confirm, then reloads the list. Tests in `admin-roles.spec.ts`, tagged FR-39.
    - D3 mobile: `RolesService.unlockUser` and an Unlock action on the permissions matrix screen. Tests in `permissions_matrix_unlock_test.dart`, tagged FR-39.
    - `lockedUntil` in the user list reflects the login lock only. A user locked only out of the authenticator app shows no Unlock button. A login lock clears both.
    - Contract change recorded in `docs/API_CONTRACT_REGISTRY.md`, and `docs/api/swagger.json` regenerated.
  - **Running-API check 2026-11-26 (S09).** Local API on PostgreSQL. The test account was a new admin with no email, made through `POST api/roles/users` (200), because `setup-with-password` refuses an account with an email before it checks the password.
    - `POST api/auth/login` -> 200.
    - `POST api/auth/authenticator/setup-with-password` with a wrong password, five times -> 400 each, "That password is wrong."
    - Sixth try -> 423, "Too many wrong passwords. Try again in 15 minutes or ask an admin to unlock the account."
    - `POST api/auth/login` with the right password while locked -> 401, "Invalid username or password". The S09 card expected 423. `AuthService.LoginAsync` returns null for a locked account, so login gives the same 401 as a wrong password and does not say the account is locked.
    - `POST api/roles/users/{id}/unlock` as SuperAdmin -> 204. `POST api/auth/login` -> 200.
    - The test account was disabled afterwards (`POST api/roles/users/{id}/disable` -> 200).
  - **Owner decision 2026-11-26: login keeps 401 for a locked account.** A distinct status would tell an outsider that the account exists and is locked. Only `setup-with-password`, which needs a signed-in session, answers 423. **Acceptance:** met. Every gap above is fixed with a test, and the lockout and unlock work against the running API.

The items 84.54 to 84.64 come from the spec review of 2026-11-03. Each gap was checked in the code on that date; the file and line are given. Priorities are proposed from the gap's severity and are the owner's to change.

84.54 [DONE] **Priority: P1 | Depends on: none.** The mobile event payment sheet lists SSLCommerz and DGePay by name (`GHCAA.Mobile/lib/screens/member/events_screen.dart:109`). It does not ask `payment-config/active`, so a gateway the admin has turned off still shows, and one turned on does not. The dues screen already reads the active list through `financial_service.dart:89`, used in `financial_portal_screen.dart:125`. Spec 015 ENH-006 and ENH-007. **Acceptance:** the event sheet shows only the active gateways, using the same service call as the dues screen; widget tests for one, two and no active gateways. Done 2026-11-05: `EventGatewaySheet` in `events_screen.dart` reads `activePaymentConfigsProvider`, now in `financial_service.dart` so the dues and event sheets share it, and the shared `gatewayFromName` in `gateway_service.dart`. It lists only online gateways; manual channels such as bKash send-money stay on the dues screen because they record a membership fee. With none active it shows an empty state. **Acceptance:** met. `event_gateway_sheet_test.dart` (one, two, none, manual left out, name parsing) passes; `flutter analyze` is clean.

84.55 [TODO] **Priority: P2 | Depends on: none.** `GalleryController.CreateGallery` binds the EF entity `EventGallery` as its request body (`GalleryController.cs:106`), so a caller can set fields the server should own. Spec 014 ENH-003. **Acceptance:** a `CreateGalleryDto` with only the fields a caller may set, mapped in the service; a test shows extra fields in the body are ignored; contract change recorded in `docs/API_CONTRACT_REGISTRY.md`; web and mobile callers checked.

84.56 [DONE] **Priority: P2 | Depends on: none.** `CreateJobDto` has no validation attributes (`GHCAA.Application/DTOs/JobDto.cs:25`), so the server accepts an empty title or an unbounded description. Use DataAnnotations, since FluentValidation never runs in this project. Spec 016. **Acceptance:** required and length rules on the DTO; DTO validation tests for each rule; web and mobile forms show the 400 reply. **Server part done 2026-11-06:** Title and CompanyName required; length caps of 200 (title, company, location), 4000 (description, requirements), 256 (email) and 500 (link). Only those two fields are required because the mobile form sends no Requirements. No `[EmailAddress]`, because the web form sends an empty string when there is no email. `JobDtoValidationTests` covers each rule; with `JobHub` tests, 67 pass in the filtered run. **Left:** neither client shows the 400 message. Web `jobs.ts` shows a fixed "Failed to post opportunity." and mobile `jobs_screen.dart` shows nothing, because `JobService.postJob` returns false. Neither client has a helper that reads the `errors` map of a validation reply. Mobile also sends the link as `externalUrl`, which the DTO ignores, so the link is dropped. **Client part done 2026-11-07:** both clients read a failed reply in the same order: `detail`, then the first `errors` entry, then `title`, `message`, `error`. Web uses `serverErrorMessage` in `http.util.ts`, and the interceptor shows it, so `jobs.ts` no longer adds its own fixed toast. Mobile uses `ApiException.serverMessage`; `JobService.postJob` returns the message or null, and `jobs_screen.dart` shows it in a SnackBar. Mobile now sends the link as `applicationLink`. After review, mobile also reads `errors` sent as a plain list, as web does, and `postJob` catches every error, not only Dio ones. Tests: `http.util.spec.ts`, `api_exception_test.dart` and `job_service_post_test.dart`.

84.57 [TODO] **Priority: P3 | Depends on: none.** Upload size limits are written as `N * 1024 * 1024` in each controller: `ProfileController.cs:151, 170`, `FinancialsController.cs:69`, `AdminController.cs:214, 224, 237, 251`, `GalleryController.cs:31, 168, 215`, `NewsController.cs:166, 207`, `RegistrationController.cs:33, 38, 43`, `MemberImportController.cs:28, 33` and `EventsController.cs:96, 197`. A limit changed in one place leaves the others. Specs 013 ENH-004, 014 ENH-005, 015 ENH-009, 020 ENH-005. **Acceptance:** each limit is a named value in `Constants` (or the existing upload settings), every call site uses it, and the existing upload tests still pass.
  - **Card note, 2026-11-20.** `Constants.Uploads` does not exist yet, and the controller line numbers above have moved. Card S84 names the 19 `* 1024 * 1024` sites by controller and adds the constants.

84.58 [DONE] **Priority: P3 | Depends on: none.** `SecureFilesController.GetSecureFile` picks the content type from its own list of `.pdf`, `.jpg`, `.jpeg` and `.png` (`SecureFilesController.cs:75-78`). A stored `.webp` goes out as `application/octet-stream`. Spec 013 ENH-005. **Acceptance:** the type comes from one map shared with `FileValidationService`, covering every type that service accepts; a test per type. **Done 2026-11-06:** `FileTypes` in `IFileValidationService.cs` holds the upload extension lists and the extension-to-type map. `FileValidationService` and `SecureFilesController` both read it. `SecureFilesControllerTests` checks each type, plus the octet-stream fallback, and checks that every upload extension has a map entry. 67 tests pass in the filtered run.

84.59 [TODO] **Priority: P3 | Depends on: 84.71, 84.19.** Owner, 2026-11-04: run it after the poll comments and meetings work. Four services return `IEnumerable<object>` instead of a DTO: `IMentorshipService.cs:8, 9, 12`, `INetworkingService.cs:11`, `IContactService.cs:8` and `IChatService.cs:11`. The reply shape is not in Swagger and a renamed property breaks the clients without a compile error. Specs 016 and 020. **Acceptance:** typed DTOs for each method, Swagger regenerated, web and mobile models checked against it, contract entries in `docs/API_CONTRACT_REGISTRY.md`.
  - **Status 2026-11-13.** Back to TODO: no code has changed yet, and the four interfaces still return `IEnumerable<object>`. It runs after 84.19 (plan S42).
Plan card S42 (checked against the code on 2026-11-15): six methods in four interfaces. `IContactService.GetMessagesAsync` returns `ContactMessage` entities, not an anonymous shape, and `GetRecentChatsAsync` sorts through a `dynamic` cast. The card pins today's JSON property names in `TypedReplyShapeTests.cs` before any change. The card wins where this entry differs.

84.60 [DONE 2026-11-07] **Priority: P3 | Depends on: none.** `IDCardService.VerifyCredentialAsync` treats a credential as expired once `ExpiresOn` passes (`IDCardService.cs:282`), but no code sets `ExpiresOn`. Either set it when a credential is issued, from a setting, or drop the check and the column. Spec 013. **Acceptance:** the chosen path is built with a test, and spec 013 says which. **Done 2026-11-06, closed 2026-11-07:** the issue path sets `ExpiresOn` to `IssuedOn` plus `Workflow.CredentialValidityMonths` (OrgConfig, default 12, editable on the Workflow tab of the web Settings page); 0 means no expiry. Spec 013 FR-010 and its 2026-11-06 history row record the choice. `IDCardServiceCredentialTests` covers the set expiry, zero months, the upper bound and an expired code. Rerun 2026-11-07: filtered `dotnet test` on IDCard, CredentialVerification, AuthorizationPolicyReflection and OrgConfig 72 of 72; the org-config web spec passed. **Acceptance:** met.

84.61 [ONHOLD 2026-11-06, until the owner supplies the Firebase service key] **Priority: P3 | Depends on: none.** Push notifications are not sent. `DeviceTokenService` stores the FCM token (`DeviceTokenService.cs:24`) and nothing sends to it; there is no Firebase package in the API. It needs a Firebase project and its service-account key from the owner, kept out of the repo. Spec 017. **Acceptance:** a sender behind an interface, off when no key is set; a test with the sender faked shows a notification goes to each stored token for that user and a dead token is removed; mobile receives it on a device, as an owner check.

84.62 [TODO] **Priority: P3 | Depends on: none.** The assistant route has only `[Authorize]` (`AssistantController.cs:9`), so it shares the general limit of 100 requests a minute. One member can use the whole budget of a paid model. Spec 019. **Acceptance:** a per-user limit on the assistant routes, with a 429 test; or the owner records the risk as accepted here.
  - **Card note, 2026-11-20.** Every limiter policy is keyed by IP and fixes its options when a partition is created, so card S84 adds a per-user policy with a `Constants.Defaults` limit of 20 an hour, not an OrgConfig key. `Constants.RateLimitPolicies.Api` is not used anywhere.

84.63 [DONE] **Priority: P3 | Depends on: none.** Six controllers have service tests but no controller tests: Mentorship, Assistant, Campaigns, Scholarships, ErrorLog and DevTracker. `AuthController.GetProviders` is covered only by the authorization reflection test. **Acceptance:** one controller test file for each, covering the success reply, the not-found or bad-request reply and the role check, tagged with their FR. **Done 2026-11-06:** six new files under `GHCAA.Tests/Controllers` (`MentorshipControllerTests`, `AssistantControllerTests`, `CampaignsControllerTests`, `ScholarshipsControllerTests`, `AdminErrorLogsControllerTests`, `AdminDevTrackerControllerTests`) and `GetProviders_ReturnsOnlyProviderAndClientId` in `AuthControllerTests`, which also checks the client secret is not returned. Policies are checked by reading the `[Authorize]` attribute. FR tags follow spec 019 (assistant), spec 016 (mentorship) and spec 015 (campaigns); scholarships has no FR list yet, so those tests are untagged. 59 tests pass in the filtered run.

84.64 [TODO] **Priority: P3 | Depends on: none.** Mobile has no "mark all read" for notifications; the web calls it at `alert.service.ts:57`. Spec 017. **Acceptance:** a mobile action calling the same route, with a widget test.

84.70 [DONE] **Priority: P2 | Depends on: none.** The batch line showed one year only, and a member with several college records got the latest one. Owner, 2026-11-04: show every college record as "HSC (Science) 2001 / BSc (Physics) 2004", earliest year first, wherever a batch is shown. Done 2026-11-04: `AcademicRecord.BatchLabel` builds the line on the server and skips blank and placeholder values; `MemberSummaryDto` and `MemberProfileDto` carry it as `batchLabel`. Web uses the shared `batch` pipe and mobile uses `AppUtils.batchText`, both falling back to the year and then "N/A". Spec 005. **Acceptance:** met. `BatchLabelTests`, `NetworkingServiceTests`, `batch.pipe.spec.ts` and `batch_text_test.dart` pass; the change is in `API_CONTRACT_REGISTRY.md`.

84.71 [DONE] **Priority: P2 | Depends on: none.** Members can vote on polls but cannot discuss
them. The forum has no link to a poll, and no meeting entity exists yet. Spec 028 (comments on
polls and meetings) adds a comment thread to each poll, stored as forum posts under a context topic,
with one level of replies, removal by the author or an admin, an admin lock, and a per-poll switch.
Meetings reuse the same thread through 84.19. On request (2026-11-04), creating a poll can also
publish a news or notice post linked to it (FR-13 to FR-15); meetings get the same option in spec
026 FR-25 to FR-27. The admin picks public or members only per post, which adds a members-only flag
to news (FR-16). Polls also get a category from the shared `DiscussionCategory` list and a
category filter on both clients (FR-17, FR-18). Spec, plan and tasks are written; the owner
answered D1 to D3 and approved the spec on 2026-11-04. **Acceptance:** tasks T001 to T013 done
with backend, Vitest and Flutter tests green and the routes recorded in
`docs/API_CONTRACT_REGISTRY.md`. Code review fixes of 2026-11-06: a news update that leaves out
`membersOnly` now keeps the stored value instead of making the post public; the two news GET routes
are no longer output-cached, since the cache runs before sign-in is read; a poll category is matched
to the lookup ignoring case; the `Other` filter also returns polls with no category. Tests in
`NewsServiceTests` and `PollServiceTests` cover each one, and the contract check passes. Closed
2026-11-07: the eleven `DiscussionCategory` rows (Ids 5101-5111) from `AddPollDiscussion` are now in
`lookups.json` too, so a new database gets them, and `JobCategorySeedSyncTests` checks both copies
match. `NewsServiceTests.CreateNewsAsync_KeepsRelativePollLink` checks that the poll announcement
keeps its link to the poll page. T013 done: `PROJECT_MAP.md` lists `IDiscussionService` and the
current `IPollService` signatures, the swagger snapshot matches, ci-local passes on all four layers
and graphify is updated. **Acceptance:** met.

84.72 [TODO] **Priority: P2 | Depends on: 84.71.** The admin panel has no forum section. Checked
2026-11-04: the forum is only the member page `/portal/forum` behind `enableForum`; there is no
route to create a forum category and the baseline migration seeds none, so a new database has an
empty forum nobody can fill; a post can only be deleted by its author or a SuperAdmin; there is no
pin or lock. Owner, 2026-11-04: build a full admin forum section. It reuses the moderation rules
of spec 028 (removal reason to the audit log, admin lock), which is why it runs after 84.71. Spec
017. **Acceptance:** admin routes and a web admin page to create, edit, order and retire forum
categories; a few default categories seeded by a migration data step; admins can pin, lock and
remove topics and posts with a reason written to the audit log; the same tools on mobile behind a
role guard; backend, Vitest and Flutter tests; routes recorded in `docs/API_CONTRACT_REGISTRY.md`
and spec 017 updated.

84.73 [DONE] **Priority: P2 | Depends on: none.** The admin sidebar had four sections, and
"Content" held fifteen unrelated links, so pages were hard to find. Raised by the owner 2026-11-04.
The sidebar now has eight sections (Overview, Membership, Content & Media, Reviews & Inquiries,
Communications, Elections, Finance & Fundraising, System & Settings), and a search box at the top
filters links by label or section name. Section names live in `ADMIN_NAV_SECTIONS` in
`nav.service.ts`, typed so a misspelt section fails the build instead of hiding the link. The search
box is the shared `app-search-bar` with a compact size in `styles.scss`. The shared bar also hides
the browser's own cancel button on `type="search"`, which had shown a second cross on every page
that uses it. Spec 025's nav entry moved
from "Finance & Tools" to "System & Settings". Three gaps found during this work are tracked as
84.74 (admin nav ignores feature flags), 84.75 (no requirement for admin navigation, so the tests are
untagged) and 84.76 (fixed corner sizes in `admin-layout.scss`). **Acceptance:**
`nav.service.spec.ts` and `admin-layout.spec.ts` pass; a browser check of the sidebar on desktop and
at phone width. Done 2026-11-06: the two specs pass 33 of 33. A browser check at 1366x900 and 390x844,
with the API mocked as a SuperAdmin, showed all eight sections, no page errors, and the search for
"ledger" leaving only Finance & Fundraising / Financial Ledger. **Acceptance:** met.

84.74 [DONE] **Priority: P1 | Depends on: none.** The admin sidebar ignores an item's `feature`
flag. `NavService.adminNavItems` (`nav.service.ts:142`) filters by role only, while
`portalNavItems` also checks `orgConfig.isFeatureEnabled`. So Fundraising Campaigns
(`/admin/campaigns`, `feature: 'enableFundraising'`) shows when fundraising is off. This predates the
84.73 regrouping. Raised by the owner 2026-11-05. **Acceptance:** `adminNavItems` applies the same
feature check as the portal list; `nav.service.spec.ts` shows a flagged admin item hidden when its
flag is off and shown when it is on; the search box finds no hidden item. Owner, 2026-11-05: a SuperAdmin keeps every admin link with its feature off, so a feature can be set up before it is turned on; only a plain Admin loses the link. Done 2026-11-05: portal and admin lists share `NavService.isVisible`, and `adminNavItems` skips the feature check for a SuperAdmin. Role names and the `labelFor` scope now come from `app.constants.ts` (`ADMIN_ROLES`, `SUPER_ADMIN_ROLE`, `NAV_SCOPE`). **Acceptance:** met. `nav.service.spec.ts` covers Admin with the flag off and on, SuperAdmin with it off, and the empty Finance section dropped; the search reads the same filtered list.

84.75 [DONE] **Priority: P1 | Depends on: none.** No FR or NFR in `docs/book/03-requirements.md`
covers admin navigation, so the 84.73 tests in `nav.service.spec.ts` and `admin-layout.spec.ts` carry
no tag. Raised by the owner 2026-11-05. **Acceptance:** the owner agrees a requirement (or an existing
one is widened) for grouped admin navigation with search and feature-flag hiding; it is added to
chapter 3 with the book build clean under `--strict`; the 84.73 and 84.74 tests are tagged with it. Owner, 2026-11-05: widen FR-41 rather than add a new FR. Done 2026-11-05: FR-41 now also requires named sections with a search, and hides a function whose feature is off from every administrator except the super-administrator. The admin-menu tests in `nav.service.spec.ts` and the search tests in `admin-layout.spec.ts` carry `FR-41:`. **Acceptance:** met; the book builds clean under `--strict`.

84.76 [DONE] **Priority: P1 | Depends on: none.** `admin-layout.scss` still hardcodes corner sizes
the theme already defines: `border-radius: 8px` at lines 142 and 286, which match `--radius-sm` in
`styles.scss:119`. Line 227 uses `4px`, which has no token; line 219 (`50%`, a circle) is fine as it
is. These lines predate 84.73. Raised by the owner 2026-11-05. **Acceptance:** the 8px values use
`var(--radius-sm)`; the 4px value either gets a new `--radius-xs` token in `styles.scss` or moves to
the nearest existing token, with the choice noted here; the sidebar looks the same in a browser check
in light and dark themes. Done 2026-11-05: `.nav-item` and `.header-btn` use `var(--radius-sm)`; `.role-badge` uses a new `--radius-xs: 4px` token in `styles.scss`, since no existing token is 4px. The computed sizes are unchanged, so the sidebar renders the same. Sixteen other `border-radius: 4px` values in eight other files are left as they are; they are outside this item. **Acceptance:** met.

84.77 [DONE] **Priority: P2 | Depends on: none.** Option lists on both clients repeat values the server already holds. Raised by the owner 2026-11-05 for `MEMBERSHIP_TYPES`, `MEMBER_CATEGORIES`, `JOB_CATEGORIES`, `ACADEMIC_SUBJECTS` and `PROFESSIONAL_SECTORS` in `app.constants.ts`; checked in the code the same day. Degree, AcademicSubject, ProfessionalSector and TShirtSize are seeded lookup groups served by `GET /api/lookups/{group}` and editable by an admin, yet web (`app.constants.ts:154`, `:509`, `:522`, `:535`) and mobile (`registration_constants.dart:7-25`) hardcode them. OrgConfig carries `membershipTypeLabels` and `memberCategoryLabels`, but `getMembershipTypeLabel` and `getCategoryLabel` ignore them. JobCategory has no lookup rows, so it is compiled in on every side. The `lookup.service.ts:34` fallback says "Active Member" where OrgConfig says "Active". Mobile `directory_screen.dart:199` filters by six of the eleven categories. Mobile `dropdown_service.dart` also hardcodes sectors, subjects and degrees as fallbacks, and `directory_screen.dart:183` asks for a `Subject` group the server does not have (it serves `AcademicSubject`), so that filter always shows the local list; the mobile part of 84.77 fixes both. Blood group, gender, status and vacancy-reason lists mirror fixed server enums and can stay as constants. **Acceptance:** both clients read the lookup groups and the OrgConfig label maps, keeping one fallback copy each; JobCategory gets lookup rows through a migration, since a seed edit reaches only a new database; the mobile directory filter lists every category; tests on web and mobile cover a served list and the fallback. Owner, 2026-11-05: do every part in one change; JobCategory gets its nine current keys and labels as lookup rows through an idempotent migration that rolls back by content, so existing jobs keep their keys (the owner adds the same rows to `lookups.json` for new databases, since seed JSON is not edited by the agent); `getMembershipTypeLabel` and `getCategoryLabel` keep their synchronous signatures and read the loaded OrgConfig, falling back to the constant for a missing key. Owner, later the same day: the "Active" category reads "Active", as OrgConfig already says, so the `lookup.service.ts` fallback changes instead of the OrgConfig default; the lists come only from the server, with no client copy beyond the build-time profile pack. Web and backend done 2026-11-05: the forms read the Degree, AcademicSubject, ProfessionalSector and JobCategory lookup groups as signals; the label maps merge OrgConfig over the profile pack key by key, so a pack missing one key keeps that label; ordinals out of range, negative or sent as digit strings fall back to the General or None label. Migration `20261105120000_SeedJobCategoryLookups` (PostgreSQL) adds the nine JobCategory rows, Ids 5001-5009, with `ON CONFLICT ("LookupGroup", "Value") DO NOTHING`, advances the Id sequence and rolls back by content. Web type-check clean and 986 of 986 unit tests pass; backend migration and seed tests 27 of 28. The failing one, `JobCategorySeedSyncTests`, waits for the owner to add the same nine rows to `lookups.json`. Left: those `lookups.json` rows (owner). Mobile brief, 2026-11-05. Impact: `dropdown_service.dart` drops its sector, subject and degree copies and the `Subject`, `HSCSubject` and `GeneralSubject` cases; `register_screen.dart:292` asks for those two groups, which the server never had, so HSC keeps a client list of the three HSC streams (as web does, because the server's AcademicGroup says "Humanities") and every other degree reads `AcademicSubject`; `directory_screen.dart:183-199` reads `AcademicSubject` and builds the TYPE and CATEGORY filters from the label maps as value and label pairs; the raw enum keys shown on `dashboard_screen.dart:310`, `member_details_screen.dart:155`, `gatekeeper_screen.dart:297`, the profile read-only rows and `fee_config_screen.dart:153` show the OrgConfig label instead; group-name literals move to `LookupGroups`. The unused subject and certificate lists in `AcademicConstants` go, since this change replaces them. Decisions taken from the owner's answers above and the web change: no client copy of sectors, subjects or degrees, so a failed request shows an empty list (HSC streams excepted); MembershipType and MemberCategory fall back to the OrgConfig labels merged key by key over the build-time pack; a missing, negative, out-of-range or unknown value shows the General or None label. Break cases: the pack arrives after the first build; a server pack missing a key; an ordinal sent as int or digit string; an empty or failed lookup group; a filter value that must stay the enum key while the label changes. Tests: a label helper test for the merge, ordinals and bad values; a dropdown test for a served group, an empty group with and without a fallback, and labels from a partial pack; a directory test that asks for `AcademicSubject` and lists eleven categories; the fake DropdownServices in the visual tests keep compiling. Rules: constants over literals, no seed JSON edit, theme tokens untouched, FR tags on the new tests. Mobile done 2026-11-06: new `member_labels.dart` (`MemberLabels`, `memberLabelsProvider`) merges the served pack over the build-time pack key by key and maps an int, digit string or name to the enum key; the dashboard, member details, gatekeeper, fee config, profile and directory screens show its labels; `dropdown_service.dart` lost its sector, subject and degree copies and gained `getSubjectOptions(degree)`, which returns the HSC streams for `AcademicConstants.hscDegree` and asks for `AcademicSubject` otherwise; the register wizard default degree uses that constant. `member_labels_test.dart` 13 of 13 (FR-07, FR-01) and `directory_filters_test.dart` 3 of 3 (FR-05) pass. Not yet run: `flutter analyze` after the review fixes, the full mobile suite and the goldens, because drive C: is full. Four golden fixtures (`dashboard_visual_test.dart:35`, `comprehensive_visual_freeze_test.dart:202`, `full_app_visual_freeze_test.dart:88`, `visual_freeze_test.dart:33`) set `membershipType: 'Life Member'`, which is not a MembershipType key, so the dashboard now shows the General label where it printed the raw string; those goldens need a real key or a regenerate. Later on 2026-11-06, after disk space was freed: `flutter analyze` reports no issues and `flutter test --exclude-tags golden` passes 397 of 397. Closed 2026-11-07: the nine JobCategory rows are in `lookups.json` (owner allowed the agent to add them) and `JobCategorySeedSyncTests` passes. The four golden fixtures now use `Founding`, a real key. The only pixel change was the wider membership badge, so the four dashboard goldens (`member_dashboard`, `member_dashboard_standard`, `dashboard_overview`, `dashboard_overview_tablet`) were regenerated; all 65 golden-tagged tests pass. **Acceptance:** met.

84.78 [WONTDO 2026-11-06, owner decided not to add the note] **Priority: P3 | Depends on: 84.77.** The portal and the member panel show a member's membership type with no word on where the types come from. Owner, 2026-11-05: add a short note there saying the membership types are defined by the association's constitution. It runs after 84.77, which moves the type labels to OrgConfig. **Acceptance:** the web portal and member panel show the note wherever the membership type is shown or chosen; the wording lives in one shared place, not repeated per screen; mobile shows the same note on its membership screens; a spec on each client checks that the note renders.

84.79 [DONE] **Priority: P2 | Depends on: none.** Date inputs and a few date displays ignore the date format an admin sets in OrgConfig (`localization.dateFormat`). Raised by the owner 2026-11-05; checked in the code the same day. `DATE_FORMATS` in `app.constants.ts:59` is the list of formats the admin can choose from and stays a constant. The chosen value is read correctly by `OrgConfigService.dateFormat()`, the `appDate` pipe and, on mobile, `orgDateFormatProvider`. The gaps are on the web. 21 text inputs in 10 forms hardcode `placeholder="dd-mm-yyyy"` and a dd-MM-yyyy `pattern`: register, profile, admin-members, admin-themes, admin-fee-config, ledger, jobs, admin-event-operations, admin-governance and admin-gallery. `profile.ts:108-159` and `admin-members.ts:362-671` fill those inputs with `datePipe.transform(..., 'dd-MM-yyyy')`. `verify.html:18`, `scholarships.html:43`, `admin-error-logs.html:51` and `health.ts:13` use `date:'dd-MM-yyyy'` where `appDate` should be used. `org-config.ts:127` repeats the literal instead of using `DEFAULT_DATE_FORMAT`. `DATE_FORMAT_PLACEHOLDERS` exists for this job but nothing uses it, and the aliases `DATE_FORMAT` and `DATE_REGEX` have no callers. On mobile, `admin_modules.dart:475` labels a field "Event Date (DD-MM-YYYY)". `toWireDate` already accepts either format, so saving is safe. With MM/dd/yyyy set, the forms show and validate dd-MM-yyyy while every list shows MM/dd/yyyy. **Acceptance:** every web date input takes its placeholder, pattern and prefilled value from the configured format; the four template pipes use `appDate`; the mobile label follows `orgDateFormatProvider`; the unused aliases are removed; specs cover an input under each format. **Done 2026-11-06:** the web forms use the shared `app-date-input` (`common/date-input`), which takes its placeholder, pattern and prefill from `OrgConfigService.dateFormat()` and has a calendar button. The event form's date-and-time fields used a native `datetime-local` input that kept an empty value until a time was also set, so a picked day looked lost; the component now keeps the day and time apart and fills 00:00. `date-input.component.spec.ts` runs each case under dd-MM-yyyy and MM/dd/yyyy; with `admin-events.spec.ts`, 31 tests pass. Browser check on `/admin/events` with a mocked API: the calendar opens from the button, and a picked 25 December fills `25-12-2026` with time 00:00, no page errors.

The items 84.80 to 84.84 are gaps G1, G2, G3, G5 and G6 from the 84.18 review in the spec 001 index. Priorities are proposals.

84.80 [DONE] **Priority: P1 | Depends on: none.** A member cannot cancel an event registration, and a freed seat never goes to the waitlist. `EventsController` has no cancel route, and `EventService` sets Waitlisted only at registration. **Acceptance:** a member can cancel; the first waitlisted registration is promoted and notified; web and mobile show the cancel action; tests cover a full event, an empty waitlist and a paid registration.
  - **Walkthrough, 2026-11-13.** Done also needs the step in the event walkthrough: a member cancels from My Participations and the first waitlisted registration moves up; drop the waitlist gap check and the 84.80 line from its "Not covered yet" list (plan rule 4).
Plan cards S12 and S13 (checked against the code on 2026-11-15): `EventRegistration` has no `Notes` field and none is added, so there is no migration.
  - **Backend done, 2026-12-05 (plan session S12); clients wait for S13.** `POST /api/events/registrations/{id}/cancel` lets a member cancel their own registration (204, or 403, 404 and 409). The new status `Cancelled` is the last enum value, so stored ints do not move. A cancelled row no longer counts in `participantCount` and is left out of the public participants list. A Pending or Approved registration held a place, so cancelling one moves the oldest waitlisted registration up: to Pending on a paid event (the member still pays) and to Approved on a free one, with the approval email. The card said only "Pending on a paid event"; a Pending free registration also holds a place, so it promotes too. Promotion recounts first, so an event an admin filled past its limit stays as it is, and an archived member's waitlisted row is skipped. Cancels of two different registrations at the same moment can promote the same row; the event still cannot overfill. A double submit of one cancel is guarded on the status and notifies once. Admin approve or reject of a cancelled registration answers 409, and a gateway payment no longer approves one.
  - **Owner answer, 2026-12-05.** Cancelling an approved paid registration sends a "Refund to be handled" notice to every Admin and SuperAdmin user with a member account and writes an "Event Refund Due" activity row. There is no Treasurer role. The cancelling member of a paid event gets an in-app caution: any refund depends on approval by the authority, and an unapproved refund is not returned. The refund itself stays manual and out of scope.
  - **Found in S12.** A member who cancelled cannot register again: `EventRegistrations` has a unique index on (EventId, MemberId), so the API answers 409 "already registered". Re-registering needs either reuse of the cancelled row or a migration; it is not an acceptance point of this item, so it waits for an owner call. Separately, the public participants list showed Rejected registrations, which predates this item; fixed 2026-12-07, so the list now leaves out Rejected as well as Cancelled (test `PublicParticipants_LeavesOutRejected`).
  - **For S13.** The confirm dialog on web and mobile shows the same refund caution (`Constants.EventCancellation.RefundCaution`) for a paid registration, a "Cancelled" status label, and the 409 message when a cancelled member tries to register again.
  - **Done 2026-12-08 (plan session S13).** Web My Participations and the mobile event details screen show Cancel on Pending, Approved and Waitlisted registrations, behind a confirm. The confirm adds the refund caution on a paid event, and also when the payment flag is missing, so a paid event never loses it. After a cancel the web shows a toast and reloads the list and counts; mobile reloads the registration and shows the server message on an error. Both show a "Cancelled" label. Register-again is left to the API's 409. The event walkthrough has a Cancelling section: the caution, 204, the Cancelled label, the waitlisted member moving up, 403 on another member's registration, 409 on a second cancel and 409 on register-again; the 2026-12-08 run is green with 46 entries. The run also found that the `.ripple-effect::after` overlay in `styles.scss` took the clicks meant for a registration card's Print and Cancel buttons; it now has `pointer-events: none`. Still open: a rejection does not promote the waitlist, which is outside this item.

84.81 [DONE 2026-12-15] **Priority: P1 | Depends on: 100.3 (the mail preference check), 84.80 (registration cancellation).** Dues reminders go out only when an admin sends the FEE_REMINDER template. `MembershipDue` has `DueDate` and `IsPaid`, but no background service sends reminders, and none reminds members of events starting soon. **Acceptance:** a due or event inside the lead window sends one email or push per member, not one per run; the lead days are an OrgConfig setting; tests cover the window edges and a paid due. **Closed 2026-12-15 (S14):** `ReminderSweep` (API hosted service) runs at start and every 24 hours. It sends one reminder per unpaid due and per approved member registration on an active event whose date falls between today and today plus the lead days. The lead days are `workflow.dueReminderLeadDays` (default 14, 0 to 365) and `workflow.eventReminderLeadDays` (default 2, 0 to 60); 0 turns that reminder off, and no settings screen shows them yet. `ReminderSentAt` on `MembershipDue` and `EventRegistration` (migration `20261215130000_AddReminderSentMarks`) is saved after each send that went out, so a second run or a restart sends nothing twice, and a failed send is retried the next day. Dues reuse `FEE_REMINDER` and always send (100.3 counts them as dues-owed notices); events go through `SendMemberCustomEmailAsync` after the `RegistrationUpdate` preference check. Owner chose the generic email over a new event template. Guest registrations get nothing. Archived members drop out through the query filters. Email only; push is not part of this item. Evidence: `ReminderSweepTests` 13 of 13 (window edges, paid due, second run, lead 0, pending and cancelled registrations, opt-out both ways, failed send on both paths, a failed save not blocking later items); migration dry run on a fresh DB and a GHCAADB_v2 copy; Release API start check; `ci-local --only backend` and `--only contract` pass.

84.82 [TODO] **Priority: P2 | Depends on: none.** There is no feedback or survey entity; the only question type is a poll vote. Add post-event feedback, a rating and a comment, with an admin summary. **Acceptance:** an attendee can rate an event once; admin sees averages and comments; tests cover a non-attendee and a repeat submission.

84.83 [TODO] **Priority: P2 | Depends on: none.** Any member can be sent a mentorship request, because `Member` and `ProfessionalRecord` have no mentor flag. Add a mentor opt-in with topics and a mentor filter in the directory. **Acceptance:** only opted-in members receive requests; the directory filters by mentor; the opt-in is a member setting on both clients; tests cover opting out with a request pending.

84.84 [TODO] **Priority: P2 | Depends on: the 84.71 poll migration, because both change the model snapshot.** The directory cannot be searched by location. `MemberSearchFilterDto` has no location field, and `Member` stores no home city or country. **Acceptance:** members find others by city or country on both clients; privacy switches still apply; tests cover members who hide their location.
  - **Plan, 2026-11-06 (owner ordered it).** Add nullable `City` and `Country` to `Member`, with one PgSql migration (SQLite builds from the model). Members set them on the profile page on web and mobile. Add `City` and `Country` to `MemberSearchFilterDto` as case-insensitive matches. A member with `IsAddressPublic` off is not matched by a location search and their city and country are not shown. It no longer waits on 37.9: a chapter is a group a member joins, not where they live, and the chapter work can read these fields later.
Plan cards S43 and S44 (checked against the code on 2026-11-15): `MemberSearchFilterDto` is in `INetworkingService.cs`; the migration is `AddMemberLocation`; the location filters apply to the signed-in search only, because the public directory sends five fields and no address. The card wins where this entry differs.

84.85 [DONE] **Priority: P2 | Depends on: none.** Some screens showed dates outside the dd-MM-yyyy rule. The news page used `date:'fullDate'`, other web pages used Angular `date` formats or `toLocaleDateString` directly, and mobile screens cut ISO strings with `split('T')[0]` and showed yyyy-MM-dd. Raised by the owner 2026-11-07, who asked that it not happen again anywhere. Done 2026-11-07: web pages use the `appDate` pipe or the shared helpers (news, elections pages, governance, ledger, mentorship, giving, officials dashboard and appointments, constitution, admin events, export, and the forum list and topic pages, which had their own `formatDate`); mobile screens use `AppUtils.formatDate` (governance registry, ledger, activity log, articles, jobs, member details, news details, notifications, admin modules). Guards stop it coming back: `date-display-guard.spec.ts` fails on a `date` pipe with a full-date format, on `toLocaleDateString` or on `Intl.DateTimeFormat` (times, years and month names are still allowed), and `date_display_guard_test.dart` fails on `split('T')[0]`, `substring(0, 10)` or a direct `DateFormat(` outside `app_utils.dart`. The web guard scans whole files, so a `date` pipe wrapped onto the next line is caught, and it also fails on a `DatePipe` built or injected in code (`new DatePipe(`, `inject(DatePipe)` or a constructor parameter). **Acceptance:** met; both guards pass in ci-local.

84.86 [DONE] **Priority: P1 | Depends on: none.** An anonymous caller can read a news post that is not published. `GET /api/news/{id}` is `[AllowAnonymous]` and `NewsService.GetNewsByIdAsync` uses `IgnoreQueryFilters()`, so a Draft, Pending, Rejected or inactive post comes back by Id; the controller only checks `MembersOnly`. Found by the code review of 2026-11-06 and checked in the code on 2026-11-07. Not fixed in that session because it changes who can open a news link, and admin and author previews may rely on it. **Acceptance:** anonymous and member callers get 404 for a post that is not approved and active; admins and the post's author or collaborators still open it; tests for each status and each caller; web and mobile news details checked. **Done 2026-11-07:** the owner confirmed previews must keep working. `GetNewsByIdAsync` now takes the viewer's user Id and admin flag and returns null for a post that is not approved and active, unless the viewer is an admin, the author or a collaborator; the controller answers 404. `NewsServiceTests` cover each unpublished state, an outside viewer, the published case and the three preview roles; `NewsControllerTests` checks a signed-out call passes no viewer. Web has no page that calls `getNewsById`; mobile `newsDetailsProvider` already turns a 404 into null. Logged in `docs/API_CONTRACT_REGISTRY.md`.

84.87 [DONE] **Priority: P2 | Depends on: 84.88.** Complete batches 2 to 6 in [`docs/THEME_TOKEN_PLAN.md`](THEME_TOKEN_PLAN.md). Audit actual declarations under `GHCAA.Web/src/app`; leave existing token-based values and intentional photo, artwork and paper colors unchanged. Move only confirmed theme-dependent literals to semantic tokens, preserving their current appearance. In special-day setup, configured colors remain the values shown and saved. Add advisory contrast results for the configured solid or gradient banner and optional color suggestions based on the entered colors; use app Light/Dark mode to verify the setup UI, not to alter the configured banner pair. Do not warn about banner text when an image replaces it, or from `sidebarColor` alone, since no banner text sits on it. Do not change API fields, saved color values or live banner behavior. **Acceptance:** the audit records each actual color declaration as token-based, theme-dependent, intentionally fixed or unresolved; only confirmed theme-dependent values change, and before/after values and both-mode checks show no unrelated visual shift. Verify computed styles on actual components in both modes with default gold and custom primary/accent branding, including foreground, background, hover, focus and shadow values; token declarations alone are not sufficient. Review each remapped white-text utility at its actual use and confirm its foreground on the rendered surface in both modes, including photo or overlay contexts where present. Contrast handling rejects invalid active colors without a misleading ratio, ignores inactive or empty fields according to the live banner fallback, checks the gradient using the same interpolation as the preview and live banner, and offers suggestions only after an explicit admin action; applied suggestions must pass, and impossible suggestions must leave the field unchanged. Tests cover contrast math, invalid and inactive inputs, solid and gradient cases (including an intermediate failing point), image-banner behavior and selecting or declining suggestions. Web type-check, unit tests, production build and `python scripts/guard.py` pass; note that the guard checks `GHCAA.Web/src/app/*.scss`, not `GHCAA.Web/src/styles/themes/`. Any visual check that cannot safely run is recorded as not run. **Progress 2026-11-07:** the special-day contrast part is done. The check now samples every color the gradient can render (one step per unit of the largest RGB channel change), uses `sidebarColor` only when the gradient is on and the field is set, and reports an invalid active color without a ratio. A suggested text color must pass at every sample; when none can, the field is left alone and the admin is told to change the banner colors. `MIN_TEXT_CONTRAST` in `color-math.ts` holds the 4.5 floor. Tests cover the plan's failing point between quarter marks (`#2a0138` on `#e731e9` to `#1ca3f0`), inactive and invalid `sidebarColor`, a suggestion that passes along a gradient and an impossible one. `admin-themes` and color tests: 80 passed; web type-check and `python scripts/guard.py` passed. Still open: the computed-style checks with default and custom branding, the rest of the audit (Batch 5 in the plan) and the Light/Dark visual review, not run because the Playwright browser tool failed to connect. **Review 2026-11-07 (code-reviewer on commit 2b3646ff):** web fixes done. `--text-on-accent` was never set from branding, so a dark accent kept the dark label; it now picks the dark or white label, whichever reads better on the accent (`readableTextOn`). `--accent-text`, `--accent-hover-text`, `--focus-ring-color` and `--shadow-accent-hover` now follow the accent and are written inline on `<body>`, because `body.dark-theme` declares them too and would hide a value on `<html>`. In dark mode accent text is lightened until it reaches 4.5:1 on the dark card (`lightenForContrast`); the default gold is unchanged there, but dark hover and focus now come from the accent instead of the fixed `#f4d36f`. `--primary-rgb` is now set from the branding primary. `hexToRgb` trims spaces. The contrast message rounds the ratio down, so a failing 4.496 shows as 4.49, and the advice is cached until an input it reads changes. Tests: `org-config.service`, `color-math` and `admin-themes` specs, 87 passed; web type-check and `python scripts/guard.py` passed. Left from the review: the hex-only parser in the admin check cannot get other formats today, because the inputs are `type="color"`, so it needs work only if a text input is added; in dark mode the body-level `--primary-color`/`--primary-rgb` still hide the branding primary (already listed above); the removed `outline: none` rules in about 12 SCSS files look intended but need a keyboard focus spot check during the visual review; the mobile findings moved to 84.91. **Done 2026-11-07:** the branding primary now goes inline on `<body>` too, lifted 3 lightness points in dark mode (`DARK_PRIMARY_LIFT`), so the stock `#121212` still renders as the old `#1a1a1a` and a custom primary is no longer hidden. `.on-dark` islands and `.glass-nav` read `--accent-on-dark-text`, the accent lightened until it reaches 4.5:1 on the primary. `readableTextOn` judges a gradient by its worst stop. By owner decision the `--gold-gradient` stops narrow for an accent whose full +8/-12 spread leaves no label at 4.5:1 (`accentGradient`); the default gold keeps the full spread. Browser check on `/login` with the API mocked, default (`#121212`/`#c5a059`) and custom (`#1a237e`/`#2e7d32`) branding in both modes: link on primary 7.62 and 7.08 (default), 4.80 and 4.83 (custom); tabbing through the login form gave each input, button and link one 3px ring in the focus color in both modes; the admin table and modal were not tabbed through. The roles screens looked right in both modes. Batch 5 (F6, F7) results are recorded in `docs/THEME_TOKEN_PLAN.md` under Batch 5. Tests: color-math 57 and org-config specs pass; full web unit 127 files, 1124 tests; type-check, production build and `python scripts/guard.py` pass. Second review 2026-11-07: stale tokens now clear when branding drops a color, a non-hex primary or accent counts as unset, a light primary darkens the on-dark accent instead of pushing it to white, the footer uses the on-dark accent, `--tier-founding` follows the dark-mode accent text and the ratio rounding has a float guard; specs 114 passed and `ci-local --only web` passed. Left for later, moved to 84.98: the disabled `.btn-primary` is close to invisible on a dark card in default dark mode; many component SCSS files paint `--primary-color` with fixed white text, so a light branding primary would break them; about 16 files keep a `:focus` box-shadow that also shows on mouse focus. **Acceptance:** met.

84.88 [DONE] **Priority: P1 | Depends on: none.** The theme refactor declared branding-owned accent variables on `body.light-theme` and `body.dark-theme`, overriding the configured accent written by `OrgConfigService` to `<html>`. Done 2026-11-07: restored accent inheritance in both modes, restored the deleted reason comments, moved shared typography/spacing/radius tokens to one definition and added theme selection tests. The default gold remains unchanged while configured accents flow through the theme. Focused theme tests passed (3 files, 14 tests); the web type-check passed, `python scripts/ci-local.py --only web` passed all 4 steps, the production build passed after the final SCSS audit change, and `python scripts/guard.py` reported no hits. **Acceptance:** met.

84.89 [DONE] **Priority: P2 | Depends on: none.** Mobile buttons use the offline fallback accent `#2f6f4f` with `obsidianBlack` text, a 3.23:1 contrast ratio. Choose a readable foreground for the fallback and ensure configured accents used by the same button theme do not produce low-contrast labels. **Acceptance:** tests cover the offline fallback and configured accent behavior; normal button text meets 4.5:1 contrast in those cases without changing the configured accent value or other mobile theme behavior. **Done 2026-11-07:** `AppTheme.readableTextOn` keeps `obsidianBlack` when it reaches 4.5:1 and otherwise picks the better of white and `obsidianBlack`, so the gold accent looks the same and the fallback gets white labels. The accent stays as configured. `app_theme_contrast_test.dart` covers the offline fallback, a light accent keeping the dark label, six configured accents and a malformed accent. `flutter analyze` is clean. Four goldens changed only in the button label color and were regenerated with the owner's approval: `login_portal`, `digital_id_pass`, `digital_id_card_portrait`, `member_chats_list`; `flutter test --tags golden` 65 of 65. **Acceptance:** met.

84.90 [TODO 2026-11-07] **Priority: P3 | Depends on: 84.68.** Every ID card or certificate view mints a new credential code (spec 013 FR-010), so a member collects many live codes. Revoking one leaves the others valid, and the code Reissue makes is not the one printed on the member's next download. Found by the 84.68 work and noted in spec 013's history; not tracked until now. Decide with the owner whether a view reuses the member's newest live code of that type or keeps minting. **Acceptance:** the chosen rule is built with tests; revoking or reissuing leaves the member with at most one valid code per type; spec 013 FR-010 updated.

84.91 [DONE] **Priority: P3 | Depends on: 84.89.** Mobile findings from the 84.87 code review. In `GHCAA.Mobile/lib/core/theme/app_theme.dart` the dark `ColorScheme` fixes `onPrimary` to `obsidianBlack` and leaves `onSecondary` to the Material default, so a dark branding primary or secondary gets an unreadable label; the web now picks the label with `readableTextOn`, and mobile has `AppTheme.readableTextOn` from 84.89 to do the same. `_parseHex` in `GHCAA.Mobile/lib/features/theme/dynamic_theme_service.dart` handles only 6- and 8-digit hex: a 3-digit value such as `#fff` parses as a near-transparent color and a value with spaces throws, which the web parser accepts. **Acceptance:** `onPrimary` and `onSecondary` follow the branding colors in both modes; `_parseHex` accepts 3-, 6- and 8-digit hex with spaces trimmed and falls back to the default for anything else; widget or unit tests cover a dark and a light accent and each hex form; goldens updated only with owner approval. **Done 2026-11-07:** both `ColorScheme`s set `onPrimary` and `onSecondary` with `AppTheme.readableTextOn`, and `_parseHex` trims spaces, expands 3-digit hex, takes 6 and 8 digits and falls back to the default otherwise. `app_theme_contrast_test.dart` covers a dark and a light accent in both modes and each hex form. `flutter analyze` is clean; focused tests 14 of 14; full `flutter test` 489 of 489. Three goldens changed and were regenerated with the owner's approval: `member_news`, `member_polls`, `news_portal`. **Acceptance:** met.

84.92 [DONE 2026-11-28] **Priority: P1 | Depends on: none.** A member's declared payment stays Pending for good. `RecordPaymentAsync` saves it as `PaymentStatus.Pending`, and only `PATCH api/financials/update-status/{id}` (`FinancialsController`, AdminOnly, takes a status and notes) changes it, but no web or mobile client calls that route. The Treasurer has no screen to open the proof and verify or reject the declaration. Found by the 78.9 session-pack check; blocks Treasurer Tasks 1 and 2. **Acceptance:** an admin web screen lists pending declarations with the member, the due, the reference and the proof; the Treasurer can verify or reject, and a rejection needs a reason the member can see; the member is told of the outcome; web and backend tests cover verify, reject without a reason, and a second action on a settled payment; route use recorded in `docs/API_CONTRACT_REGISTRY.md`.
  - **Backend done 2026-11-27 (S10), clients in S11.** `GET api/financials/pending`, `POST api/financials/{id}/verify` and `POST api/financials/{id}/reject` are AdminOnly. Verify answers 200 `{ dueId }`; the due is the one unpaid, unlinked membership due of the same member and amount, and null when none or several fit. Verify claims the payment and the due in one transaction. Reject needs 3 to 500 visible characters, stores the reason (in `notes` until S11 moved it to `RejectionReason`) and sets `Failed`; both answer 404 and 409, and both notify the member. `PATCH update-status` is deprecated for one release. Tests: `FinancialsControllerTests` (`Reject_BlankReason_Returns400`, `Verify_Settled_Returns409`, `Verify_UnknownId_Returns404`, `Verify_Pending_ReturnsDueIdAndPassesAdminId`, `Reject_Pending_Returns204`, `Pending_AsMember_IsAdminOnly`) and `FinancialServiceTests` (verify marks the due paid, two equal dues left alone, a second payment never relinks a due, event payments leave dues alone, reject stores the reason, short reasons refused, settled and unknown payments, pending list order, member notified, a notification failure still verifies). Run on Windows 2026-11-27: focused fixtures 61 of 61, `ci-local.py --only backend` 7 of 7, `--only contract` 4 of 4. The membership walkthrough checks the queue, verifies through the route and probes a second verify and a reject (409 each); it type-checks but was not run. Registry entry of 2026-11-27.
  - **Clients done 2026-11-28 (S11).** Admin web page `admin/payments-pending` (`PaymentsPending`) lists the declared payments with member, due, reference and proof, and verifies or rejects them; the reject button stays off until the reason has 3 visible characters (`PAYMENT_REJECT_REASON` in `app.constants.ts`, matching `Constants.PaymentReview`). Owner, 2026-11-27: the reason gets its own column. `PaymentHistory.RejectionReason` (500) added by migration `20261127120000_AddPaymentRejectionReason`, which copies the reason of earlier rejections from their audit row and strips the old " | reason" suffix from `notes`; reject no longer touches `notes`. A payment rejected with no audit row keeps the reason in `notes` only. The member payments page (web) and the financial portal (mobile) show "Reason: ..." on a rejected payment and nothing on a gateway failure. Tests: `payments-pending.spec.ts`, `payments.spec.ts`, `financial.service.spec.ts`, `financial_portal_rejection_test.dart`, `FinancialServiceTests` (`MemberHistory_ReturnsRejectionReasonApartFromNotes`). Run on Windows 2026-11-28: `ci-local.py --only backend` 7 of 7, `--only web` 4 of 4, `--only mobile` 2 of 2, `--only contract` 4 of 4; the migration applied on local PostgreSQL; the membership walkthrough passed, verifying on the page and rejecting with a reason, then checking the reason sits in its own field and `notes` is unchanged. Registry entry of 2026-11-27 (my-history). Also fixed: the register form left `loading` on after submit, so the email-code button stayed disabled. Gaps logged as 84.105 and 84.106.
  - **Walkthrough, 2026-11-13.** Done also needs the step in the membership walkthrough: the admin verifies the declared fee on the new screen instead of PATCH update-status, and rejects one with a reason; drop the 84.92 gap from the run and its README (plan rule 4).
Plan cards S10 and S11 (checked against the code on 2026-11-15): a rejection sets `PaymentStatus.Failed` and stores the reason, so no enum value is added; the admin page is `admin/payments-pending`.

84.93 [TODO 2026-11-07] **Priority: P2 | Depends on: none.** There is no way to publish a new constitution version. `GovernanceController` has only GET constitution, GET constitution/history and POST constitution/{id}/vote, and `AdminGovernanceController` has nothing for the constitution. DC-16 needs a new version to supersede the old one by effective date while the old one stays readable. Found by the 78.9 check; blocks Secretary Task 5. **Acceptance:** an admin endpoint and web screen publish a version with its text and effective date; the earlier version is kept and shows in history; the public page shows the version in force by effective date; tests cover a future effective date and two versions on the same date. **Noted 2026-12-31:** 84.109 added the routes that open an amendment and answer its tally and the quorum; the admin screens for them belong here.

84.94 [TODO 2026-11-07] **Priority: P3 | Depends on: none.** There is no arrears or defaulter report. The Treasurer cannot list members behind on their subscription without working it out from the ledger by hand. Found by the 78.9 check against Treasurer Task 3; the session should still run first, since how the Treasurer works the answer out is the finding. Decide with the owner whether to build it before or after the sessions. **Acceptance:** an admin report lists members with unpaid dues and the amount owed, with CSV export like the ledger; tests cover a member with no dues, a part payment and a waived due.
  - **Card note, 2026-11-20.** Dues have no waived state and no part payment. Card S91 asks the owner and, by default, leaves both out.

84.95 [TODO 2026-11-07] **Priority: P3 | Depends on: none.** The member-approval page shows no applied date or waiting time, so the thirty-day limit of DC-08 is not visible to the Secretary. Found by the 78.9 check; Secretary Task 1 was written to catch this gap, so decide with the owner whether to fix it before or after the sessions. **Acceptance:** the approval list on web and mobile shows the applied date in `dd-MM-yyyy` and the days waiting, and marks applications past the limit; tests cover an application on day 30 and day 31.
  - **Walkthrough, 2026-11-13.** Done also needs the step in the membership walkthrough: the approvals queue shot shows the applied date and days waiting, and a check reads them from the list (plan rule 4).
  - **Card note, 2026-11-20.** `MemberSummaryDto.AppliedDate` is already sent; neither client shows it, and the 30-day rule is only in the docs. Card S90 adds `ApprovalReviewDays` to the workflow settings, default 30.

84.96 [DONE 2026-12-31] **Priority: P2 | Depends on: none.** Book drift: chapter 3's DC-15 row and the paragraph after it (`docs/book/03-requirements.md`, the Authority-class discussion) say the platform publishes the election documents, records eligibility "and does nothing else". The code has a full election engine with phases, sealed ballots, counts and declarations, and §8.8, where the election boundary is stated as a security position, already says so. Found by the 78.9 check. The paragraph carries the RQ3 argument, so the owner decides how the claim is restated; do not rewrite it unasked. **Acceptance:** chapter 3 agrees with §8.8 and with §12.6, where RQ3 is answered; `build.py --pdf --strict` clean. **Done 2026-12-31:** the owner approved this wording: the platform runs the ballot mechanics the Commission directs; authority over conduct and result stays with the Commission. Applied in §1.7, §1.10, §2.7, §2.12, §3.3.6, the Won't list, the Authority class and the paragraph after the DC table in §3.7, Figure 5.4, §8.8, §12.6, §12.7 and §12.8. The DC-15 row is unchanged. Strict build clean; 75 Word pages.

84.97 [TODO 2026-11-07] **Priority: P2 | Depends on: none.** Terminating a member is a status change through `PUT api/admin/members/{id}`. The audit middleware writes only a generic "User X performed PUT ..." activity row, so the record shows who and when but not the old and new status or a reason, and the form asks for no reason. A member who disputes a removal cannot be answered from the platform. Found by the 78.9 check against President Task 4. **Acceptance:** a change to Terminated or Resigned requires a reason; an audit row records the admin, the old and new status and the reason; the admin member page shows that history; backend and web tests cover a missing reason and the audit row.
  - **Walkthrough, 2026-11-13.** Done also needs the step in the membership walkthrough: the admin terminates the new member at the end, a missing reason is refused, and the history row is shown (plan rule 4).
  - **Card note, 2026-11-20.** `MembershipHistory` already exists. Card S58 adds a row on each status change and requires a reason, rather than a new table.

84.98 [TODO 2026-11-07] **Priority: P3 | Depends on: 84.87.** Theme gaps left after the 84.87 close, from its second code review and browser check. Web light mode checks accent text against `#ffffff`, but `--surface-color` is `#f8f9fa`, where the same color gives about 4.2:1, so the light check should use the darkest light surface. An 8-digit hex means RRGGBBAA on the web (`parseHexColor`) and AARRGGBB in Dart (`dynamic_theme_service.dart`), and neither side's `readableTextOn` counts alpha, so one stored color can render differently on each client. `--accent-gold-bright` keeps the full +8 spread when `accentGradient` narrows the stops, and `directory.scss` (`.applied`) uses it as a fill under text. The disabled `.btn-primary` is close to invisible on a dark card in default dark mode. Many component SCSS files, the nav and footer among them, paint `--primary-color` with the fixed white `--text-on-dark` instead of `--text-on-primary`, so a light branding primary would make their text unreadable. About 16 files keep a `:focus` box-shadow that also shows on mouse focus; these should move to `:focus-visible`. The admin table and modal were not tabbed through in the browser check. **Acceptance:** each gap fixed or recorded as intended, with a test for the color logic and a browser check in both modes with a light custom primary.

84.99 [DONE 2026-11-21] **Priority: P3 | Depends on: none.** `dotnet ef migrations script --idempotent` makes SQL that PostgreSQL rejects with "query has no destination for result data". Four migrations run a bare `SELECT setval(...)`: `20260927121346_ElectionBallotSecrecy`, `20260930020138_ElectionAppointments`, `20261021100000_AddEcPositions` and `20261105120000_SeedJobCategoryLookups` (`20261105200808_AddPollDiscussion` also has one). The idempotent script wraps each in a `DO` block, where a bare `SELECT` is an error. `Migrate()` at start-up and a plain script are not affected, so preprod is fine today. Found 2026-11-12 during the 37.14m check. Fix: wrap each in `DO $sv$ BEGIN PERFORM setval(...); END $sv$;`. A bare `PERFORM` would fail in the plain `Migrate()` run, since it is PL/pgSQL only (corrected 2026-11-13). **Acceptance:** the full idempotent script applies twice on an empty local PostgreSQL database. **Closed 2026-11-21 (plan S02):** the five migrations above and a sixth, `20261117120000_SeedPolicySiteContent` (its `AdvanceSequenceSql`, also run by `PolicyContentSeeder`), now wrap the call in `DO $sv$ BEGIN PERFORM setval(...); END $sv$;` with the arguments unchanged. The sixth was fixed on the owner's word. The idempotent script held no bare `SELECT setval` and 28 `PERFORM setval`. It applied twice with `psql -v ON_ERROR_STOP=1` on an empty local PostgreSQL 18 database, exit 0 both times, with all 38 migrations in the history table. The API then started against a second empty database and `Migrate()` applied all 38; the `SiteContents` sequence stood at 10 after 8 rows. Both scratch databases were dropped. `InstitutionDataSeeder` keeps a `SELECT setval` through `ExecuteSqlRaw`; it is not a migration and runs as a plain statement, so it was left alone.

84.100 [DONE 2026-11-21] **Priority: P2 | Depends on: none.** The web unit tests skip 36 of 129 spec files without failing a test. Found by the ci-local web layer on 2026-11-12: each of those files stops at its first `describe` with "TypeError: Cannot read properties of undefined (reading 'config')", so vitest reports 36 failed files while 769 of 769 tests pass. The same 36 fail with the session 2 specs left out, and the files pass when run in smaller groups (20 of 20), so the cause is in the shared run (setup file, worker pool or a spec that changes global state), not in one spec. **Scope (session 2b):** find the spec or setting that breaks the shared run, fix the cause, and make ci-local fail on any file-level error, not only on test failures. **Acceptance:** `npm run test:unit` reports 129 of 129 files passed twice in a row; ci-local web passes. **Closed 2026-11-21 (plan S01):** the failure did not come back. Two full `npm run test:unit` runs gave 130 of 130 files and 1149 of 1149 tests, so there was no leaking spec left to fix. It most likely went with spec changes made after 2026-11-12, but that was not proved. `scripts/ci-local.py` gained `vitest_failed_files()`. The `unit-tests` step now fails when the "Test Files" line shows a failed file or is missing, even if vitest exits 0. A temporary spec that threw inside `describe` made `ci-local.py --only web` fail ("1 failed | 130 passed (131)"). After it was deleted, the web layer passed 4 of 4 steps. `python -m unittest scripts/test_ci_local.py`: 6 of 6 OK.

84.101 [DONE 2026-11-21] **Priority: P3 | Depends on: none.** The ci-local contract layer fails on this machine because `dotnet tool restore` picks up a stray manifest at `C:\Users\dotnet-tools.json`, above the repo, which has no swagger tool. Not a code fault, but ci-local gives no hint. **Scope (session 2b):** the owner removes or renames the stray file; ci-local checks which manifest `dotnet tool restore` uses and names it in the error when swagger is missing. **Acceptance:** ci-local contract passes on this machine; with a stray manifest in place it fails with a message that names the file. **Closed 2026-11-21 (plan S02):** `C:\Users\dotnet-tools.json` was already gone, so no owner step is left. `scripts/ci-local.py` gained a `tool-restore` step (`dotnet tool restore` in `GHCAA.API`, as the CI does), prints every manifest from `find_tool_manifests()` before it, nearest first, and after a failed `swagger-generate` prints `swagger_tool_hint()`: the manifest restore used and, when that one sits outside the repo, a note that it hides the repo's manifest. `python -m unittest scripts/test_ci_local.py`: 14 of 14 OK, including `test_finds_stray_manifest_above_repo`, `test_nearest_first`, `test_none_found_gives_empty_list`, a walk to the drive root and four hint tests. The first contract run then failed at `swagger-diff`: `docs/api/swagger.json` had not been regenerated after the 37.14t print-record routes of 2026-11-12. On the owner's word it was regenerated with the command `swagger-diff` prints; the diff adds the two print-record routes and the schema detail of DTOs changed since (`CreateJobDto` length limits among them). `python scripts/ci-local.py --only contract`: 4 of 4 steps passed, listing only `GHCAA.API/.config/dotnet-tools.json`.

84.102 [DONE 2026-11-14] **Priority: P2 | Depends on: none.** A duplicate application and a second event registration answer 500 instead of a message the clients can show. Found while writing the membership and event walkthroughs. `MemberService.EnsureNoDuplicateMemberAsync` throws `InvalidOperationException` ("Member with same Email, NID, or Mobile already exists.") and `RegistrationController.Register` does not catch it; `EventService.RegisterForEventAsync` throws the same type for "already registered", "members only", "already ended" and "participant limit", and `EventsController.ProcessRegistration` does not catch it either. `ExceptionMiddleware` turns both into a 500 problem with no detail, so the web registration form shows its generic "Registration failed" toast, which may be what 93.3 hit on the local stack. **Scope (plan S08):** map `InvalidOperationException` in those two actions to 409 with the message (or throw `InvalidRequestException` for caller input and map it to 400), check that web and mobile show the server's message through the shared error path, and add the contract change to `docs/API_CONTRACT_REGISTRY.md`. **Acceptance:** controller tests show 409 (or 400) with the message for a duplicate application and for each event refusal; the membership and event walkthrough probes for these cases pass; no other route changes status. **Built 2026-11-13.** New `GHCAA.Domain.RequestConflictException` (a subclass of `InvalidOperationException`, so existing catches still work). `MemberService.EnsureNoDuplicateMemberAsync` and the nine refusals in `EventService.RegisterForEventAsync` throw it; an unknown event throws `KeyNotFoundException`. `RegistrationController.Register` maps it to 409 and `EventsController.ProcessRegistration` maps it to 409 and the unknown event to 404; nothing else is caught, so any other fault is still a 500. Web: the registration page no longer adds a generic toast on top of the interceptor's message; the event form shows the reason inline through `serverErrorMessage`. Mobile: `EventsService.lastRegisterError` holds the server's reason and both event screens show it. Tests added: `RegistrationControllerTests.Register_Duplicate_Returns409WithTheReason` and `Register_OtherInvalidOperation_IsRethrown`; `EventsControllerTests.RegisterForEventJson_ServiceRefuses_Returns409WithTheReason` (five cases), `RegisterForEventJson_UnknownEvent_Returns404`, `RegisterForEventJson_OtherInvalidOperation_IsRethrown`; `MemberServiceTests` and two `EventServiceTests` now pin the new type; `register.spec.ts` "leaves a refused application to the interceptor toast"; `events.spec.ts` "shows the server reason when a registration is refused"; `events_register_error_test.dart` (three cases). Specs 012 FR-036 and 014 FR-041, registry entry of 2026-11-13. Run on Windows 2026-11-14: backend 105/105, `register.spec.ts` + `events.spec.ts` 21/21, `events_register_error_test.dart` 3/3, `run-membership-walkthrough.bat` and `run-event-walkthrough.bat` both passed. The "shows the server reason when a registration is refused" spec had a stray `paymentReference: 'REF'`, three characters short of the form's own `minLength(4)` validator, so the form's own validation error pre-empted the server-reason assertion; fixed to `'REF123'`.

84.103 [DONE 2026-11-27] **Priority: P2 | Depends on: none.** A profile save whose first academic record is for another college answers 500, and the new NID is stored even though the call failed. Found in the S09 running-API check of 2026-11-26 (see 84.49). `MemberService.UpdateProfileAsync` sets `member.NID` and the other fields on the tracked member first, then calls `EnforceInstitutionalAcademicRecord`, which throws `InvalidOperationException` for a wrong first institution, a second institutional record, or an empty list. `ProfileController.UpdateProfile` maps only `ValidationException` to 400, so `ExceptionMiddleware` answers 500 with no detail. The service has no `SaveChanges` before the throw and `OrgConfigService.GetConfigAsync` does not write, so something later in the same request saves the tracked member; it was not traced, since S09 changed no code. Registration calls the same check from `MemberService` and may answer 500 the same way. **Scope (plan S132):** the academic record rules answer 400 with the reason on the profile save; a refused save changes nothing in the database; trace and name the save that kept the NID; check registration for the same 500. "The institution name is not configured" stays a 500, since it is a server fault. **Acceptance:** a controller test gets 400 with the reason for each academic record rule; a service test shows the member's NID and fields unchanged after a refused save; the same request against the local API with member 794 gets 400 and leaves the stored NID as it was. **Built 2026-11-27.** The save that kept the NID is `ErrorLogService.LogAsync`: `ExceptionMiddleware` calls it after the throw, and its `SaveChangesAsync` runs on the same request-scoped `ApplicationDbContext`, so it flushed the member fields the service had already set. `UpdateProfileAsync` now runs the academic record check before it touches the member. `EnforceInstitutionalAcademicRecord` and the empty-list check in `AddAcademicHistoryAsync` throw `ValidationException` with the same messages; "The institution name is not configured" stays an `InvalidOperationException` and a 500. `ProfileController.UpdateProfile` already mapped `ValidationException` to 400. `RegistrationController.Register` answered 500 for the same rule and now maps it to 400; `AdminController.UpdateMemberAdmin` answered 409 through its `InvalidOperationException` catch and now answers 400. The shared-DbContext flush itself and the admin path that sets fields before the check are left to 84.104. Registry entry of 2026-11-27. Tests added: `ProfileControllerTests.UpdateProfile_AcademicRule_Returns400WithTheReason` (three cases), `RegistrationControllerTests.Register_AcademicRule_Returns400WithTheReason`, `AdminControllerTests.UpdateMemberAdmin_AcademicRule_Returns400WithTheReason`, `MemberServiceTests.UpdateProfile_WrongFirstInstitution_LeavesMemberUnchanged` and `UpdateProfile_EmptyAcademicHistory_RejectsWithReason`; four existing `MemberServiceTests` and one `MemberService_LinkedIn_Tests` assertion now pin `ValidationException`. Run on Windows 2026-11-27: the nine new tests passed, and the profile, registration, admin and member service fixtures 90/90, and `ci-local.py --only backend` 7 of 7 steps. Local API check with member 794 against a second API instance on port 5187 built from this change: `PUT /api/profile` with NID 1234567891, a changed address and phone, and "Other College" as the first record answered 400 "The first academic record must be for Govt. Haraganga College."; NID 2415213799, name and address were unchanged afterwards; the test account was restored.

84.104 [DONE 2026-11-27] **Priority: P2 | Depends on: none.** A request that fails after a service has changed tracked entities can still store those changes. Found while tracing 84.103. `ExceptionMiddleware` calls `ErrorLogService.LogAsync`, which adds the error row and calls `SaveChangesAsync` on the request-scoped `ApplicationDbContext`; that save also writes every entity the failed request had modified. 84.103 closed one route by checking before mutating, but any other service that sets fields and then throws keeps the same fault. `MemberService.AdminUpdateMemberAsync` (`MemberService_Search.cs`) still sets member fields before the academic record check, so a refused admin edit answers 400 and may store part of the edit. Mobile `AdminService.updateMember` (`admin_service.dart`) swallows every error and returns false, so an admin on mobile sees no reason. **Scope (plan S133):** write the error log without flushing the request's changes, either by clearing the change tracker before the log write or by giving `ErrorLogService` its own DbContext; move the admin update check before the field writes; show the server's reason on the mobile admin member edit. **Acceptance:** a test shows a modified tracked entity is not saved when the request throws and the error is logged; an admin update refused by the academic rule leaves the member unchanged; the mobile admin edit shows the server's reason for a 400. **Built 2026-11-27.** `ErrorLogService.LogAsync` now calls `ChangeTracker.Clear()` before it adds the error row, so its save stores only that row. This is safe while `ExceptionMiddleware` is its only caller, since the request has already failed; a caller that logs and then keeps working on the same context would lose its pending changes. `AdminUpdateMemberAsync` runs the Lifelong Patron and academic record checks before it changes the member, and calls `RecordMembershipChangeAsync`, whose save also stores the edit, only after the committee seat checks pass. Mobile `AdminService.updateMember` rethrows, and `ProfileEditScreen` shows `ApiException.serverMessage` for a refused admin save; a non-Dio error on either save path now ends the spinner. Tests added: `ErrorLogServiceTests.LogAsync_AfterFailedRequest_DoesNotSaveTrackedChanges`, `MemberServiceTests.AdminUpdateMember_AcademicRule_LeavesMemberUnchanged` and `AdminUpdateMember_EcPositionMissing_DoesNotRecordMembershipChange` (NFR-R5), and Flutter `test/profile_edit_admin_reason_test.dart`. Run on Windows 2026-11-27: the card filter (ErrorLogService, MemberServiceTests, ExceptionMiddleware) 64/64; `flutter analyze` no issues; the new widget test passed; `ci-local.py --only backend` 7 of 7 and `--only mobile` 2 of 2.

84.105 [DONE 2026-11-28] **Priority: P3 | Depends on: none.** A pending payment of an archived member shows as "Unknown member" on `admin/payments-pending`. Archiving a member (`DELETE api/admin/members/{id}`) leaves the member's Pending payments in place, and `GET api/financials/pending` returns them with no name because the member is filtered out. Found in the S11 walkthrough runs, whose clean-up archives earlier applicants. Decide with the owner whether archiving should reject or keep these payments. **Acceptance:** either archiving settles the member's pending payments with a reason, or the pending list names the archived member; a backend test covers the chosen case. Plan card S134. **Built 2026-11-28.** Owner chose to keep the payments and name the member. `GetPendingPaymentsAsync` reads member names with `IgnoreQueryFilters()`, and `PendingPaymentDto` gains `MemberArchived`; the admin page shows an Archived tag next to the name. The admin still verifies or rejects by hand. Verify settles no due for an archived member, because the due query filter hides that member's dues. Tests: `FinancialServiceTests.PendingPayments_NameArchivedMember` (FR-23) and the payments-pending spec `tags an archived member by name`. Run on Windows 2026-11-28: FinancialService filter 43/43, web spec 18/18.

84.106 [DONE 2026-11-28] **Priority: P3 | Depends on: none.** The mobile financial portal shows "GET RECEIPT" on Failed and Pending payments, where no receipt exists. Seen while adding the rejection reason in S11 and left as it was. **Acceptance:** the link shows only on Completed payments; a widget test covers a Failed and a Pending row. Plan card S135. **Built 2026-11-28.** `LedgerEntry.hasReceipt` is true for Completed and Refunded (a refunded payment was paid first, and the receipt route does not check status). Status is read by name in any case or by number; `isFailed` now ignores case too. The ledger map in `financial_service.dart` carries `hasReceipt`, and the portal builds GET RECEIPT only when it is true. Tests: `financial_portal_rejection_test.dart` group `84.106: receipt link`, including a `getLedger` mapping test; backend `PendingPayments_GuestAndActiveRowsBesideArchived` covers a guest payment and an active member next to an archived one. Run on Windows 2026-11-28: `flutter analyze` no issues, the file 8/8; FinancialService filter 44/44.

84.107 [DONE 2026-12-14] **Priority: P1 | Depends on: none.** The vulnerable-packages step of `ci-local.py --only backend` failed: Microsoft.Bcl.Cryptography 10.0.13 has a High advisory (GHSA-jhxf-6qff-p2jg, fixed in 10.0.16). It came in through the `System.Security.Cryptography.Pkcs` pin in GHCAA.Infrastructure and reached API and Tests transitively. **Acceptance:** no vulnerable packages; locked restore passes; ci-local backend 7/7. **Closed 2026-12-14.** The Pkcs pin moved from 10.0.13 to 10.0.16, which also brings Bcl.Cryptography and System.Formats.Asn1 to 10.0.16. The three `packages.lock.json` files were regenerated with `dotnet restore --force-evaluate`; only those three packages changed. `dotnet list package --vulnerable --include-transitive` reports none in all five projects.

84.108 [DONE 2026-12-14] **Priority: P2 | Depends on: none.** Format-verify on Windows reported 13 errors in `DependencyInjection.cs` that asked for CRLF in an LF file. With no `.editorconfig`, `dotnet format` used the OS newline, so Windows and the Linux runner disagreed, and the repo held 328 CRLF, 338 LF and 1 mixed .cs file. ci-local hid the errors with a note. **Acceptance:** one line ending for C# on every machine; format-verify passes on Windows with no excuse; a test fails if the pin is removed. **Closed 2026-12-14** (owner chose both the LF conversion and the ci-local change). 408 .cs files converted from CRLF to LF; `git diff --ignore-cr-at-eol` shows no other change. New `.editorconfig` sets `[*.cs] end_of_line = lf`; `.gitattributes` adds `*.cs text eol=lf`. ci-local no longer excuses Windows line endings. `guard.py` diffs with `--ignore-cr-at-eol`, so a line-ending change does not count as added lines. Tests: `CSharpLineEndingTests` in `scripts/test_ci_local.py` (16 OK) and a guard test for the flag. `ci-local.py --only backend` 7/7, full Release suite passed.

84.109 [DONE 2026-12-31] **Priority: P2 | Depends on: none.** The dissertation review found rules the code did not keep and quality targets with no evidence. Ledger entries could be edited and deleted, verification did not check the amount against a due, a verified payment did not always reach the ledger, status changes left no history, arrears did not stop an amendment vote, and nothing counted a quorum. Sign-in allowed 10 tries a minute against a target of 5 (NFR-S3), no test guarded the layer rule (NFR-M1), ten Must requirements had no tagged test (NFR-F1), the design trace was checked one way only (NFR-F2), and no backup had been restored (NFR-R2). **Acceptance:** each rule is enforced on the server with a tagged test; web and mobile follow the changed routes; a dump restores with equal row counts; the book describes what the code now does. **Closed 2026-12-31.** Route changes are in `API_CONTRACT_REGISTRY.md` under that date, the drill result in `RECOVERY_RUNBOOK.md`. Two limits remain: the daily production backup needs a schedule set by the owner, and office holders have no screen to open an amendment or to read its tally and the quorum (84.93). Members can see and vote on an open amendment on web and mobile. The contract check had stopped running because three files named the build folder `net11` instead of `net11.0` (`ci-local.py`, `diff_swagger.py` and the standard CI workflow); the name is corrected and `docs/api/swagger.json` holds the new routes.

The items 84.65 to 84.69 are the owner's answers of 2026-11-03 to the product questions from the spec review. Priorities are proposals.

84.65 [TODO] **Priority: P2 | Depends on: none.** Scholarships can only be managed through the API; there is no admin screen. Owner, 2026-11-03: add a web admin page. Mobile stays read-only for members. Spec 015. **Acceptance:** a web admin page to list, create, edit and close scholarships and review applications, using the existing routes and the shared admin components; Vitest specs for the page and its service; spec 015 updated.

84.66 [TODO] **Priority: P3 | Depends on: none.** Members can submit archive items with no limit. Owner, 2026-11-03: a per-member cap on pending submissions, set by an admin in Settings. Spec 014. **Acceptance:** an OrgConfig setting with a default, read on each submission; over the cap the API refuses with a clear message and web and mobile show it; tests for under, at and over the cap; the setting added to the golden snapshot and `CONFIG_DRIVEN_FRAMEWORK.md`.
  - **Card note, 2026-11-20.** No web or mobile screen submits archive items yet, so card S92 adds the limit and its 409 refusal in the API only.

84.67 [TODO] **Priority: P2 | Depends on: none.** A signed-in user can change their password on web but not in the mobile app. Owner, 2026-11-03: add it to mobile. Spec 013. **Acceptance:** a Change Password screen in mobile settings calling the same route as web, with the shared step-up dialog and `serverMessage` errors; widget tests for success, wrong current password and step-up cancel.

84.68 [DONE 2026-11-07] **Priority: P2 | Depends on: 84.60.** Checked 2026-11-03: `POST api/verify/{shortCode}/revoke` exists, admin only, with a required reason (`CredentialVerificationController.Revoke`), and verification already shows a revoked credential as Revoked (`IDCardService.VerifyCredentialAsync`). The route has no step-up, `RevokeCredentialAsync` writes no audit entry, there is no reissue, and the web admin has no screen for either. Owner, 2026-11-03: revoke and reissue in the web admin. Spec 013. **Acceptance:** Revoke (with a reason) and Reissue actions on the member's credential in the web admin, behind step-up, each written to the audit log; the existing revoke route gains step-up and the audit entry; backend and Vitest tests; any new route in `API_CONTRACT_REGISTRY.md`. 84.60, the credential expiry date, is settled first so reissue sets it. Code review fix of 2026-11-06: `ReissueCredentialAsync` now runs its checks and save in one serializable transaction, so two admins reissuing at the same moment cannot both pass the "already reissued" check. **Closed 2026-11-07:** the web admin member page lists a member's codes (`member-credentials.component`) with Revoke and Reissue, each asking for a reason. Both routes carry `[RequireStepUp]` and write a `CredentialRevoked` or `CredentialReissued` activity entry with the admin as actor. A reissue that would leave two valid codes answers 409. Routes are in `API_CONTRACT_REGISTRY.md` (2026-11-06) and spec 013 FR-012. Rerun 2026-11-07: filtered `dotnet test` 72 of 72 (`IDCardServiceCredentialTests`, `CredentialVerificationControllerTests`, `AuthorizationPolicyReflectionTests`); Vitest `member-credentials.component.spec.ts`, `credential-verification.service.spec.ts` and the org-config spec 19 of 19. The gap spec 013 lists after this item (every card view mints a new code) is 84.90. **Acceptance:** met.

84.69 [TODO] **Priority: P3 | Depends on: none.** Site content pages show on web but not in the mobile app. Owner, 2026-11-03: show them read-only on mobile from the existing public route. Editing stays in the web admin. Spec 014. **Acceptance:** a mobile list screen and a detail screen, with widget tests and a phone-viewport check.
  - **Card note, 2026-11-20.** Mobile has no site content code and no HTML package. Card S86 renders `BodyHtml` as plain text; a package needs the owner's approval.


---

# Work Package 88 — Idempotent delivery path for the May 2026 alumni batch

Raised by the user 2026-09-22, who suspected Work Package 46.1 "reverted while migration re-factored."
Confirmed: 46.1-46.5 stay correctly `[DONE]` in `docs/TODO_ARCHIVE.md` for the work they describe, but
their delivery mechanism no longer exists in the tree. The dedicated EF migration
(`AddMay2026AlumniRegistrationBatch`) was never committed to tracked history, and the WP62 white-label
work replaced the migration-based seed with `InstitutionDataSeeder`, which seeds a table only when it
is completely empty — so on any real deployment, where `Members` already has rows, the 47-member batch
never reaches the live database even though `profiles/ghc/demo-data/members.json` still holds all 631
rows. Scope and design in `docs/specs/008-idempotent-member-batch-import/`.

The user separately flagged that 88.4's real-DB verification happens only after a commit — an admin
should be able to catch and fix a bad row before anything is written. 88.5 adds that preview step.

88.1 [DONE] **Priority: P1 | Depends on: none.** Extend the existing admin bulk-import feature
(`MemberImportController` / `MemberImportService`) — which already upserts Member rows by NID/email —
to accept `.csv` directly, enforce a unique `MembershipNumber` index, and cascade its idempotency check
to AcademicRecord, ProfessionalRecord, PaymentHistory (not currently touched by the importer), User,
and UserRoles: each related row inserted only when a matching one is not already present for that
member. Per `docs/specs/008-idempotent-member-batch-import/spec.md` FR-1 through FR-3.
**Acceptance:** done 2026-12-16 (plan session S15). Pre-check on local GHCAADB_v2: no blank numbers, two duplicate groups (`GHC2611001` and `GHC2611002` across members 795 to 803). Owner, 2026-12-15: keep the number on the non-archived row, else the highest Id, and set the rest to NULL. Migration `20261216120000_AddMembershipNumberUniqueIndex` does that, then adds a unique index filtered to non-null numbers; rollback drops the index but cannot give back the cleared numbers. Dry run on a fresh DB and a GHCAADB_v2 copy (apply, re-apply after deleting the history row, rollback, apply): 802 and 803 kept their numbers, 795 to 801 were cleared. The import takes `.csv` (UTF-8, BOM, quoted fields); other extensions give 400. A row whose membership number belongs to another member, or repeats one earlier in the file, is skipped and an update row is reloaded first. Owner, 2026-12-15: imported payments are Pending, ManualReceipt, note "Imported", for an admin to verify; new optional targets `PaymentAmount`, `PaymentTransactionId`, `PaymentDate`, `PaymentCategory`; a missing transaction ID becomes `IMPORT-<NID>-<yyyyMMdd>`. Rerun tests show no second academic, professional, payment, user or role row. `MemberImport` tests 32 of 32, full backend suite 2254 passed and 1 skipped.
code-reviewer on the import change: two rows for one existing member shared one tracked entity, so the second row could undo the first; the in-file NID check now runs first and covers updated members too. A rejected update row reloaded the member but kept new academic and professional records in its collections; `DiscardRowChangesAsync` drops them, and the missing-name and number-clash rejects both use it. The final save of roles and payments is now caught and reported. A payment date reads only as `dd-MM-yyyy`, `dd/MM/yyyy` or `yyyy-MM-dd`, so `03/04/2026` is 3 April. A lone CR ends a CSV line, a quote inside a field stays text, a workbook ClosedXML cannot open answers with a row-free error, and an empty upload answers 400 "No file uploaded". Tests: MemberImport 38 of 38, full backend 2260 passed, 1 skipped. Left for later sessions: a row that throws after its member changes is caught per row, but its tracked changes still save at the end of the run (S16, which adds the transaction). The per-row transaction ID lookup is one query per payment row. The web import modal has `accept=".xlsx"` and no payment targets (S16 to S18). CSV must be UTF-8 and comma-separated; a UTF-16 file is refused by the NUL-byte check and a semicolon file reads as one column.

88.2 [DONE] **Priority: P1 | Depends on: 88.1.** Wrap the whole import run in a single database
transaction so a write failure partway through rolls back every change from that run, replacing the
current two-phase save that can leave a Member row committed with its related rows missing. Extend the
import response with per-table insert/update/skip counts so a real run is its own DB-state
verification. Per spec FR-4/FR-5.
**Acceptance:** done 2026-12-16 (plan session S16). One run is one transaction: `BeginTransactionAsync` on the shared context, the EventService pattern. The card named `CreateExecutionStrategy().ExecuteAsync`; it was not used because `TransactionAwareRetryStrategy` already runs work directly while a transaction is open, so there is no retry inside it. `UserService.CreateUserAccountAsync` saves on the same scoped context and joins the transaction; no service opens its own. Each row is saved inside the transaction, so a failed write names its row; the rollback clears the tracker and the response says nothing was saved. The response gains `Tables`, insert, update and skip counts for Members, AcademicRecords, ProfessionalRecords, PaymentHistories, Users and UserRoles (`MemberImportTableCountDto`; the join table name is `Constants.MemberImport.UserRolesTable`, a file outside the card's list). The web import modal stays open and shows the counts and messages; Done closes it (new spec `member-import-modal.component.spec.ts`, 4 tests, also outside the list). Browser check on a mocked API, light and dark: the table and messages render and Done closes the modal.
code-reviewer on the change: a NID that is already another account's username aborted the whole run; such rows are now skipped with an error before the transaction. The error named the wrong row; fixed by the per-row save. Photos were written inside the transaction and left behind on cancel; they are now stored after the commit, and a failure there deletes the stored files and says so. A throwing discard inside the row catch is now guarded and stops the run before any write. A payment refused because its transaction ID belongs to another member now counts as skipped, and a missing Member role stops the run before any write. Tests: MemberImport 43 of 43, full backend 2265 passed, 1 skipped. Left open, outside this item: every rerun counts each user as updated and resets the password to the NID, which works against idempotency; an existing member counts as updated even when nothing changed; a rerun overwrites `AppliedDate` and `ApprovedDate`; row notices added before a rollback stay in `errors`; the modal's subscription has no `takeUntilDestroyed`.

88.3 [DONE] **Priority: P1 | Depends on: 88.1, 88.2.** Add an integration test (`GHCAA.Tests/Services/
MemberImportServiceTests.cs`, existing `TestBase` SQLite fixture) that seeds a member with a full set
of related rows, runs the import twice, and asserts the second run reports zero inserts everywhere with
identical row counts before and after; add a companion test proving a forced mid-batch write failure
leaves nothing committed.
**Acceptance:** done 2026-12-16 (plan session S16). `MemberImportServiceTests.cs`: `ImportTwice_SecondRunInsertsNothing_AndRowCountsMatch` counts all six tables before and after two runs; `Result_ReportsCountsPerTable`; `FailureMidBatch_LeavesNoRows` breaks the unique username index on the second account write and finds every table unchanged and no photo stored. Added after review: `UsernameHeldByAnotherAccount_SkipsThatRowOnly` and `Photo_IsStoredAfterTheCommit`. Tagged FR-4, FR-5 and NFR-R5.

88.4 [TODO] **Priority: P1 | Depends on: 88.1, 88.2, 88.3.** Run the extended import against a real
database (not the seed JSON) seeded from `profiles/ghc/demo-data/`, using the row counts from the
database itself, before and after two consecutive runs, to confirm no duplication. This step needs a
reachable dev or preprod database and cannot be completed from a sandboxed session — record the actual
counts here once run.
**Acceptance:** not started.
Plan card S19 (checked against the code on 2026-11-15): the run uses a local PostgreSQL copy seeded from `profiles/ghc/demo-data/`; no preprod database is used.

88.5 [DONE] **Priority: P1 | Depends on: 88.1.** Add a preview (dry-run) endpoint and an editable
preview grid to the import flow, so an admin sees and fixes bad cells before anything is written
instead of only after a failed commit. The endpoint runs the same mapping/validation/idempotency
checks as a real import but writes nothing, returning per-row, per-cell errors (row index + column
key, not a flat message list). The grid marks each invalid cell at its exact location, lets the admin
edit it in place, and blocks commit while any row is still invalid. No reusable grid/table component
exists in `GHCAA.Web` today, so this also adds one as a generic component (rows, columns, per-cell
errors in; cell-edit and commit events out) for other bulk-data features to reuse later, rather than a
one-off built only for member import. Per spec FR-6.
**Acceptance:** backend done 2026-12-27 (plan session S17), grid in S18. `POST api/admin/members/import/preview` runs the import checks and writes nothing. Errors carry a data row number (0 for the whole file) and a column key. Import now refuses the whole file when any row or payment has an error, which replaces the partial import and payment skip of spec 008. Unreadable dates, years, gender, blood group, membership type and category are now cell errors too (they were dropped silently before); the import modal lists the refused rows. `MemberImport` tests 56 of 56.
  - **Grid done 2026-12-30 (S18).** `DataGridComponent` in `common/data-grid` shows the preview in the import modal, marks bad cells, rechecks after each edit and keeps Import disabled while errors remain. It replaces the list of refused rows. Web unit tests 1250 of 1250. Browser check in light and dark used stubbed API responses.
  - **Column mapping fixed 2026-12-30.** The mapping list in the import modal had been empty since the modal was split from the members page. The modal now holds the field list, including the payment fields.
  - **Re-import of an export fixed 2026-12-30.** The import now reads `HighestCertificatePassingYear`, and certificate headers map to their own fields.
  - **Mapping layout fixed 2026-12-30.** The Step 2 styles had stayed in the member list stylesheet, so the import modal showed them unstyled. They now live with the modal.

---

# Work Package 90 — Ad-hoc reporting for admins (raised by user 2026-09-23: "campaigns, ad-hoc reporting, and mentoring are the three genuine feature gaps")

The one of the three that is a genuine gap: no `IReportService`, no `ReportsController`, no
report-builder entity anywhere in the codebase. Admin-only internal tool — no public, member or
mobile surface, matching every other admin-only backend tool in this repo. Spec:
`docs/specs/010-ad-hoc-reporting/spec.md`.

90.1 [TODO] **Priority: P3 | Depends on: none.** `SavedReport` model
(`Id`, `Name`, `EntityType`, `FiltersJson`, `ColumnsJson`, `CreatedByUserId`, `CreatedAt`) in
`GHCAA.Domain/Models/`, `SavedReportConfiguration`, migration `AddSavedReports`.
**Acceptance:** not started.

90.2 [TODO] **Priority: P3 | Depends on: 90.1.** `IReportService` (`GetEntityFields`, `RunReport`,
`SaveReport`, `GetSavedReports`, `ExportToExcel`) + `ReportService`, composing EF `IQueryable` per
entity — no raw SQL — with a validator that rejects any filter field not on that entity's whitelist.
Export reuses whatever Excel package `MemberImportService.cs`/`FileValidationService.cs` already
reference; no new Excel dependency.
**Acceptance:** not started. Spec 010 NFR-4 adds one: a report stops at a row cap held in `Constants`, and a test shows a larger result is cut at the cap and says so. Checked 2026-11-03: no `ReportService` exists yet.

90.3 [TODO] **Priority: P3 | Depends on: 90.2.** `AdminReportsController` at `api/admin/reports`,
`[Authorize(Roles = "Admin,SuperAdmin")]` matching the `AdminOnly` pattern in
`CampaignsController`/`MentorshipController`.
**Acceptance:** not started.

90.4 [TODO] **Priority: P3 | Depends on: 90.3, 88.5.** Admin-only Angular page `admin/reports` with
an entity picker, a filter form, a result grid and an export button, plus `core/services/report.service.ts`
and an `ADMIN_REPORTS` block in `API_ENDPOINTS`. The result grid is the shared read-only grid that
88.5 builds for the import preview; there is no shared table component yet, so 90.4 waits for it
rather than copying the Directory table markup. It exists as `app-data-grid` since 2026-12-30; use it with `editable` off. Reuse `app-page-header`, `app-search-bar`,
`app-pagination`, `app-export-buttons` and `app-loading-panel` from `common/`.
**Acceptance:** not started.
  - **Text fix 2026-11-01.** The earlier text said to reuse the Directory table and card pattern,
    which conflicts with the non-election plan's rule that the shared grid for 88.5 comes first.

90.5 [TODO] **Priority: P3 | Depends on: 90.2, 90.3.** NUnit tests (`GHCAA.Tests/Services/
ReportServiceTests.cs`): filter whitelist rejection, saved-report round trip, export row count. Vitest
spec for the report builder component. FR-tag both per `feedback_fr_nfr_tag_new_tests`.
**Acceptance:** not started.

# Work Package 91 — Pluggable feature modules (raised by user 2026-09-26: "i wanted features modules to be as reusable package/modules with relevant UI, API, and App ... these may not be developed for now but may be later these will be needed")
<!-- wbs: component=C11 start=2026-09-26 end=2026-09-26 after=62 -->

Deferred on purpose. Each feature today is spread across Domain, Infrastructure, API, Web and
Mobile, so none of it can be installed in another app on its own. Spec
`docs/specs/021-pluggable-feature-modules/spec.md` records the module shape (a .NET library, an
Angular library and a Flutter package per feature), the host contracts a module may call, and the
candidate order. The book's §6.2, where the modular monolith was chosen, still holds: a module is a
package the monolith loads, not a separate service. Nothing past 91.2 starts until a real second app
asks for a module, because building for an imagined consumer is the speculative abstraction §6.11.12
trades away.

91.3 [ONHOLD 2026-09-26, deferred until the school or club portal project starts] **Priority: P3 | Depends on: 91.2, WP62.** Move the host contracts into a small shared
contracts package. Current user is an extension class in `GHCAA.API/Extensions/CurrentUserExtensions.cs`,
not an interface, so it needs one. The others (`IOrgConfigService`, `INotificationService`,
`IPaymentGatewayService`, `IFileStorageService`) already exist in `GHCAA.Application/Interfaces`.
**Acceptance:** not started.

91.4 [ONHOLD 2026-09-26, deferred until a second app needs a module] **Priority: P3 | Depends on: 91.3.** Extract the pilot module (polls, events or gallery,
whichever the portal needs first) into three packages, load it back into GHCAA, and delete the in-repo copy. Migrations must
not drop or recreate the existing tables, and must run on SQLite and PostgreSQL. The pilot's existing tests
move with it so coverage does not drop.
**Acceptance:** not started.

91.5 [ONHOLD 2026-09-26, deferred until a second app needs a module] **Priority: P3 | Depends on: 91.4.** Prove the pilot in an empty host app with stub
contracts (spec 021 SC-001), and add a module on/off flag to OrgConfig Features. A new Features flag
needs the DTO, every `profiles/*/org-config.json` and the golden snapshot changed together.
**Acceptance:** not started.

91.6 [ONHOLD 2026-09-26, deferred until a second app needs a module] **Priority: P3 | Depends on: 91.5.** Extract the remaining candidates one at a time,
only when a consumer asks: gallery, events with RSVP, mentorship, campaigns and scholarships,
elections, and meetings once 84.19 is built.
**Acceptance:** not started.

# Work Package 92 — Configurable approval workflows (raised by user 2026-09-27: "if all available workflow approvals aren't configurable (enable/disable, with approval roles assignment) update relevant plan for that")
<!-- wbs: component=C12 start=2026-09-27 end=2026-09-27 after=84 -->

Audit on 2026-09-27 found no approval flow that can be switched off or given to a different role at
runtime. Every approve and reject endpoint carries `[Authorize(Policy = Constants.Policies.AdminOnly)]`,
which `ServiceExtensions.cs:119` resolves to SuperAdmin or Admin. `RolesController` can create a
custom role, but that role opens no approval endpoint, because no policy reads it. The OrgConfig
`Features` flags (`OrgConfigDto.cs:91-111`) turn a whole module on or off, not its approval step.
One setting already exists: `MemberApprovalMode` (`OrgConfigDto.cs:116`, Auto or ManualReview,
default ManualReview) shows in the web and mobile org-config screens, but no service reads it, so
changing it does nothing.

| Flow | Approve/reject | Today |
|---|---|---|
| Member registration | `AdminController.cs:95`, `:139` | always on, AdminOnly; `MemberApprovalMode` is saved but never read |
| Event registration | `EventsController.cs:226`; auto-approved after a gateway payment (`PaymentCallbackOrchestrator.cs:105`) | always on, AdminOnly |
| Gallery album and photo | `GalleryController.cs:240-264` | always on, AdminOnly |
| Job posting | `JobHubController.cs:102`, `:110` | always on, AdminOnly |
| News article | `NewsController.cs:137`, `:146` | always on, AdminOnly |
| Election nomination | `ElectionsController.cs:90` | always on, AdminOnly |
| Manual payment verification | `FinancialsController.cs` (`POST {id}/verify`, `POST {id}/reject`) | always on, AdminOnly |
| Member import batch | `MemberImportController.cs` | AdminOnly |

Out of scope: family-link requests (the recipient decides, not an approver role) and constitution
amendments (a vote, not an approval). Scholarship applications have no approval step in code yet;
when one is built it joins this mechanism rather than hardcoding
AdminOnly. The pending-approvals queue (`PendingApprovalsController.cs:49`) has to follow the same
settings. Related: WP40 added the gallery and job approvals; 84.1 holds the state-transition tables
these flows must keep matching; 91.5 is the module flag, a different switch.

92.1 [TODO] **Priority: P2 | Depends on: none.** Write spec 022 for configurable approvals. It has to
settle four things with the user before any code: where the settings live (an `Approvals` section in
OrgConfig, or its own table); what "off" means for each flow (create as approved, or skip the queue
but keep an audit row); whether SuperAdmin can always approve regardless of the list (the protected
SuperAdmin rule says yes); and whether member import stays SuperAdmin/Admin only. **Acceptance:** spec
exists with the flow table above and the four answers recorded under "Decisions taken".

92.2 [TODO] **Priority: P2 | Depends on: 92.1.** Backend. One settings record per flow: enabled, and
the roles that may approve, defaulting to today's behaviour (enabled, SuperAdmin and Admin) so
nothing changes on deploy. The member-registration entry takes over `MemberApprovalMode` rather than
adding a second switch: Auto maps to off, ManualReview to on, and the registration path reads it. Flow keys and defaults go in `Constants`, not as literals. Replace
`AdminOnly` on each approve and reject endpoint with a requirement that reads the flow's roles, kept
behind an interface so it can move with the modules in WP91. When a flow is off, the create path
sets the approved state and writes the audit entry. SuperAdmin-only endpoint to read and change the
settings, with each change audited. **Acceptance:** unit tests per flow for on, off, an allowed role, a
refused role and the default settings; the reflection-based authorization policy tests updated;
the PgSql migration applies if spec 022 picks a table, and the SQLite test database builds from the model (this repo has no SQLite migrations). Spec 022 R14 adds one: an unknown flow key is refused,
logged and grants nothing, with a test.
  - **Card note, 2026-11-20.** Line references were stale: `MemberApprovalMode` is at `OrgConfigDto.cs:146`, and the AdminController approve and reject actions are at lines 91 and 135. Card S74.

92.3 [TODO] **Priority: P2 | Depends on: 92.2.** Web admin. A SuperAdmin settings screen listing each
flow with an on/off switch and a role picker fed from the roles `RolesController` returns, built from
the existing admin form and toggle components. Approve and reject buttons, and the pending-approvals
queue, show only flows the current user may approve. **Acceptance:** component tests for the screen
and for the hidden buttons; a live check that a custom role given one flow sees only that flow's queue.

92.4 [TODO] **Priority: P3 | Depends on: 92.2.** Mobile. Check which approval actions the Flutter app
shows and gate them on the same settings, so a user never sees a button the API will refuse.
**Acceptance:** widget tests for a shown and a hidden action.

92.5 [TODO] **Priority: P3 | Depends on: 92.2.** Docs. Add the FR and NFR entries, update the spec 002
state-transition tables, `business_flow` notes, `PROJECT_MAP.md`, and the book's role–permission
matrix (§8.4, Authorisation Model) and Fig. 8.3. **Acceptance:** `build.py --pdf --strict` clean for the
book changes.

# Work Package 93 — Member portal menu on small screens (raised by user 2026-10-03: "review member menu navigation panel items for not showing all, from smaller device browser")

93.3 [TODO] **Priority: P2 | Depends on: none.** `GHCAA.Web/tests/e2e/portal-mobile-nav.spec.ts` covers 93.1. Note 2026-11-14: the duplicate-application 500 that used to show the same generic toast is fixed by 84.102 (now a 409 with the server's reason), so 93.3's own check no longer needs to rule that out first.
could not run locally: `registerNewMemberViaUi` gets "Registration failed" from the local API, and
`gallery.spec.ts` fails the same way, so the cause is in registration or the local DB, not the menu.
**Acceptance:** both specs pass against a fresh local stack.

93.4 [TODO] **Priority: P3 | Depends on: none.** Flutter drawer (`GHCAA.Mobile/lib/core/widgets/app_drawer.dart`) has no entry for
`/communications`, `/legacy` or `/professionals`, and nothing else in the app links to them. It also
shows Events, Job Hub, Discussions, Gallery and the rest without checking the OrgConfig feature flags
the web menu honours. Decide which of these screens should be reachable before adding them.
**Acceptance:** each routed member screen is either in the drawer or deliberately removed.

# Work Package 95 — Step-up for email-less admins and by-elections (raised by user 2026-10-03: "if superadmin logged in and he dont have email, how did he get 6 digit code for election menu" and "if any specefic position(s) got empty, there masy needed another elction")

95.2 [PARTIAL 2026-10-21] **Priority: P2 | Depends on: 34.D17-34.D19.** Built 2026-10-21; only the
preprod release is left. Its F2 gate (34.D17 to 34.D19) cleared on 2026-11-05. Committee positions must be
configurable (user decision 2026-10-03). Before this item only the labels were configurable
(`ecRoleLabels` in org config). The set itself was the `ECPosition` enum (`GHCAA.Domain/Enums.cs:8`), stored as an int on `ECMember.Position`
and `ElectionSeat.Position`, repeated as a fixed list in `lookup.service.ts`, and parsed by
`AdminElectionsController.ParsePosition`. Built: the `EcPosition` table, seeded with the old enum values under the same ids, so existing rows
map 1:1; both columns are foreign keys; admins add, rename, reorder and retire positions; web and
mobile read the list from the API.
**Acceptance:** adding a position makes it selectable for assignment and elections without a code
change; retiring one hides it from new use and leaves past terms and results intact.
**Scope (session 7):** hand the built `AddEcPositions` and `RetireEcPositionLookups` migrations to the owner for preprod, check the invalid-rows report there, then write the N1 migration `AddEndReasonsAndElectionKind` (end-reason table, `Election.Kind`, the live-election index on period and kind). Session 8 builds on N1 and adds no migration.
**Acceptance (session 7):** the owner confirms the preprod release and the invalid-rows report is empty or each row repaired; N1 applies twice on local PostgreSQL, the SQLite test database builds from the model, and no model changes are pending; rolling N1 back refuses while admin-made end reasons exist.
  - **Plan, 2026-10-14 (round 2).** Decided 2026-10-14: positions are rows per organisation with no fixed set; GHC's 15 are seeded only by `profiles/ghc`, the default profile seeds a short generic set. Session N1; its migration is named in the Card S45 note below. 37.1h-1 was merged into this item on 2026-10-21. Plan: `docs/specs/023-election-ballot-secrecy-and-standards/delivery-plan.md`, Fast track.
  - **Decided 2026-10-20 (owner, raised as "EC positions dynamic and configurable to the whole system and forms").** The table is `EcPosition`, with name, Bangla name, order, active flag and three role flags: shown on the board, signs as head and signs as secretary. Forms and ID cards print whichever position holds a flag, with its configured label, instead of the fixed "President" and "General Secretary" in `IDCardService` and the election form signature blocks. Everything that names a position reads the table: `ElectionService.SeatTitle`, `AdminElectionsController.ParsePosition` and its copy of `SeatTitle`, the enum loop in `GovernanceService`, seat order in `ElectionService` and `ElectionDocumentService`, `EC_ROLES` and `getECPositionName` in `app.constants.ts`, the board lists in `governance.ts`, the fallback list in `lookup.service.ts`, `ec-preview`, and the Flutter registry default of 5. Built before the election forms (37.14m onward). Its migration joins the form-fields migration and is tested on local PostgreSQL only until the F2 gate (34.D17 to 34.D19) clears. See `docs/specs/023-election-ballot-secrecy-and-standards/form-inventory-draft.md`, section Owner decisions.
  - **Built 2026-10-21, waiting on the F2 gate.** The `EcPosition` table replaces the enum, with Ids 1 to 15 equal to the old enum values, so `ECMember.Position` and `ElectionSeat.Position` rows keep their meaning and become foreign keys. Migration `20261021100000_AddEcPositions` is guarded for databases built by EnsureCreated. It also keeps any rename an admin made through the old Lookups ECPosition labels, and skips a foreign key with a warning naming the rows when a table still holds the old `None = 0` value. A dry run on a throwaway local PostgreSQL 18 confirmed this, run twice. Admins manage positions from "EC Positions" on the web governance page (add, edit, retire, restore, and delete when never held). The mobile assign panel picks from the API list. Seat count is enforced on both the governance page and the member EC history form. It does not reach preprod until the F2 gate (34.D17 to 34.D19, the preprod migration checks) clears. Still open: rows already holding position 0 need an owner decision before the key can be added by hand; rolling back the migration drops positions an admin added; certificate signatory captions have no PDF test.
  - **Follow-up 2026-10-21 (owner decisions on the three open points).** Rows holding position 0 are reported, not guessed: `GET api/admin/governance/positions/invalid-rows` lists them and `POST api/admin/governance/positions/repair` sets the right position on one row, refusing a position whose seats are all held. Rolling back refuses while admin-made position data exists. The certificate captions moved into `IDCardService.GetSignatureCaptionsAsync` so they can be tested: a renamed signatory prints its new name, and the fixed captions return when no position signs. The Lookups ECPosition group and the `EcRoleLabels` setting are retired as label sources (migration `20261021110000_RetireEcPositionLookups`). The web and mobile admin screens report a failed positions load, mobile keeps Assign off until positions load, and a term on a retired position shows its stored name marked retired. Tests: FR-34 in `GovernanceServiceTests`, `admin-governance.spec.ts`, `admin-members.spec.ts` and `governance_registry_positions_test.dart`. The 15 Lookups rows of group ECPosition (ids 4001 to 4015) were deleted from `GHCAA.Infrastructure/Data/Seed/lookups.json` on 2026-10-21 at the owner's instruction: "Delete lookups - edit seed data". A live database keeps its rows until the retire migration runs.
  - **UI labels from the database [DONE 2026-10-21].** Owner instruction 2026-10-21: "In UI use Positions/roles labels as per configured in DB". Every position label on web and mobile now comes from the `EcPositions` table through the API, with no hardcoded list. The two unused helpers `getCurrentECPosition` and `getECPositionForPeriod` in `app.constants.ts` were deleted on 2026-10-21 at the owner's instruction: "getCurrentECPosition and getECPositionForPeriod in app.constants.ts are unused. DElete them".
  - **Card S45, 2026-11-20.** The plan card for session 7 renames migration 9 to `AddEndReasonsAndElectionKind`: positions already landed in `AddEcPositions`, so N1 carries only the `EcEndReason` table (ids 1 to 5 as today's `VacancyReason` values, `TermEnded` and `Died` as system rows), `ECMember.EndReasonId`, `Election.Kind` and the live index on period and kind. `docs/MASTER_EXECUTION_PLAN.md` S45, the card that builds the migration, holds the steps.

95.4 [TODO] **Priority: P2 | Depends on: 95.3.** Vacant-seat view and filter. A seat is vacant when
no `ECMember` row for it in the active period has `EndDate == null`. Show vacant seats on the admin
governance page with a filter, and use the same query for the by-election form.
**Acceptance:** after a term is ended the seat appears in the vacant filter; once filled it leaves it.
**Scope (session 8, first of 95.4, 95.12, 95.5):** one vacant-seat query in the governance service, the filter on the web governance page and the mobile governance screen. 95.3 (seat counts) is done, so seat count comes from `EcPosition`. No migration.
  - **Plan, 2026-10-14 (round 2).** Session F10. Vacant means fewer current holders than the position's seat count in the active period. Plan: `docs/specs/023-election-ballot-secrecy-and-standards/delivery-plan.md`, Fast track.
  - **Card S46, 2026-11-20.** `GovernanceService.GetCommitteeSeatsAsync` already counts holders against `EcPosition.SeatCount`, so the card adds `GetVacantSeatsAsync(periodId)` on top of that count and a `vacantOnly` filter on `GET periods/{id}/seats`, not a second query.

95.5 [TODO] **Priority: P2 | Depends on: 95.2, 95.4.** By-election type. Add an election kind
(General or ByElection) shown on the ballot and results. For a by-election the form offers only
vacant seats. `ElectionService.DeclareAsync` (ElectionService.cs:308) adds a new `ECMember` for each
seat in the election and touches no other seat, which is right for a by-election, but it must first
end any current holder of that seat with reason TermEnded. `GetCurrentAsync` returns only the latest
open election, so two open elections in one period need handling.
**Acceptance:** a by-election for two vacant seats fills only those seats and leaves every other
committee member untouched; tests cover declare, the vacant-only guard and two open elections.
**Scope (session 8, last, after 95.12):** the kind on create, ballot and results; create and declare refuse a held seat; the vacant list from 95.4 feeds the form; `GetCurrentAsync` handles a by-election beside a general one. Web and mobile. No migration (the kind column comes in N1, session 7).
  - **Plan, 2026-10-14 (round 2).** Decided 2026-10-14: declare never ends a current holder. A by-election offers vacant seats only and refuses a held one at create and at declare, so the TermEnded step above is dropped. `IX_Elections_ECPeriodId_Live` is rebuilt on period and kind in N1 so a by-election can run next to a declared general election. Session F10. Plan: `docs/specs/023-election-ballot-secrecy-and-standards/delivery-plan.md`, Fast track.
  - **Cards S49 and S50, 2026-11-20.** `ElectionService.GetCurrentAsync` keeps its single-result shape so current clients do not break; a new `GetLiveAsync` and `GET api/elections/live` list every open election in the period. Declare for a by-election skips the "period already has members" refusal, checks each seat is still vacant, and starts winners on the declare date. Line refs above are out of date: `DeclareAsync` is now at `ElectionService.cs:554`.

95.12 [TODO] **Priority: P2 | Depends on: 95.2, 95.3.** Term ending by date and configurable end
reasons (user decision 2026-10-14: "any person can be removed anytime due to a valid reason, let make
this configurable"). A daily job, built like `DataRetentionSweep` and `ExpiredRevokeSweep`, ends each
open `ECMember` row whose `ECPeriod.EndDate` has passed, with reason TermEnded and an audit entry. It
runs only when the organisation turns it on (off by default). A default term length fills a new
period's end date. An admin can still end any term early with a reason and a note through
`POST members/{ecMemberId}/end-term`. The `VacancyReason` enum becomes an end-reason table per
organisation, seeded with today's five under the same ids; TermEnded and Died are system rows that
cannot be removed. Session N1 (schema) and F10 (job, screens, tests). Plan: `docs/specs/023-election-ballot-secrecy-and-standards/delivery-plan.md`, Fast track.
**Acceptance:** with the setting on, a term past its period end date is ended by the job with
TermEnded; with it off nothing changes; an admin can add a reason and use it to end a term early;
a system reason cannot be removed.
**Scope (session 8, second, after 95.4):** the daily sweep with its off-by-default setting in `OrgConfig`, the default term length filling a new period's end date, end-reason admin on web and the reason picker on web and mobile end-term. No migration (the reason table comes in N1, session 7).
  - **Cards S47 and S48, 2026-11-20.** The off-by-default switch and the default term length live in a new `Governance` group on `OrgConfigDto` (`TermEndJobEnabled`, `DefaultTermMonths`), not in an `ECPeriod` column. The job is `GHCAA.API/Services/TermEndSweep.cs`, built like `DataRetentionSweep`. The end-term route refuses `TermEnded` from an admin; `Died` stays open to an admin. S47 is the backend with a security review; S48 is the reasons list route and the web and mobile pickers.

95.6 [PARTIAL 2026-10-23] **Priority: P3 | Depends on: 95.1.** Authenticator app (TOTP) as a second way to pass
step-up, for admins who would rather not rely on email. Needs a secret per user, enrolment with a
QR code, recovery codes and a reset path for a lost phone.
**Acceptance:** an enrolled admin passes step-up with a 6-digit app code; email still works.
  - **Built 2026-10-23.** Any signed-in user can add an app, not only admins. The API has `GET`, `POST setup`, `POST confirm`, `POST recovery-codes` and `DELETE` under `api/auth/authenticator`; setup, new codes and removal need a fresh step-up first. Codes follow RFC 6238 (SHA-1, 30 seconds, one step either side), written in `GHCAA.Application/Security/Totp.cs` with no new package; the QR comes from QRCoder. The secret is kept encrypted, and the 10 recovery codes are kept hashed and work once each. Five wrong codes lock the app for 15 minutes. Step-up verify takes `method: app` or `email`. A SuperAdmin removes a lost app through `DELETE api/roles/users/{id}/authenticator` (the web roles page has the button). Web: the settings card on the change-password page, and the step-up dialog asks for the app code. Mobile: Profile, Authenticator App, and the step-up dialog asks for the app code. Migration `20261023120000_AddUserAuthenticators` adds the `UserAuthenticators` table. Tests (FR-39): `AuthenticatorServiceTests`, the web `authenticator-settings.spec.ts` and `admin-roles.spec.ts` cases, and mobile `authenticator_screen_test.dart` and `step_up_interceptor_test.dart`.
  - **Owner answer, 2026-10-23: app or email.** An enrolled user is asked for the app code first and no email goes out, but can ask for an emailed code instead when the phone is not at hand. Step-up verify takes either method for every user. The web dialog has an "Email me a code instead" button and a way back to the app; the mobile dialog has the same button. A user with no email on file is not offered the switch.
  - **Gaps closed, 2026-10-23 (owner: "the standard practise").** A user with no email on file sets up the app by entering the password, through `POST api/auth/authenticator/setup-with-password`; the route refuses anyone who has an email, so they still need a step-up. The status call returns `setupNeedsPassword` so web and mobile show the password box only then. The SuperAdmin reset now writes an activity-log row and changes the SecurityStamp, which signs the user out everywhere. Two recovery-code refreshes at the same moment no longer both succeed: the update only lands on the list it read, so the second gets no codes rather than codes that do not work. Recovery codes are compared in constant time. The 15-minute lockout after five wrong codes stays as it is. Tests (FR-39): new `AuthControllerMutationTests` cases for the password route and the email switch, web `step-up.service.spec.ts` and `authenticator-settings.spec.ts` cases, and mobile `step_up_interceptor_test.dart`, `authenticator_screen_test.dart` and the new `step_up_dialog_test.dart`. The mobile dialog now keeps its text controller in a small stateful widget, because disposing it right after the dialog closed broke the field during the closing animation.
  - **Still open:** verify QR enrollment, app-code step-up and switching to email on a real device under 84.50 A1. Keep the device evidence there; this item tracks the TOTP feature, not a second copy of the same check.

# Work Package 96 — Compact admin and portal layout (raised by user 2026-10-03: "titles, and top common are is taking too much space ... navbar height is increased for too many mentu items ... whatever you do do centrally managed way")

96.3 [TODO] **Priority: P3 | Depends on: 96.1.** Pages that still draw their own header or search
instead of the shared ones: member giving, forum and polls (own h1), messages, admin governance,
election personas and the directory (own search CSS), and the Fundraising donor-tier inputs (raw
inputs). Move them onto `app-page-header`, `app-search-bar` and the form tokens.
**Acceptance:** each listed page uses the shared header and search, with no page-level size overrides.
  - **Review, 2026-10-14.** Rechecked against the code. Giving, forum, polls, admin governance, election personas and the directory header already use `<app-page-header>`. Still open: messages (no page header, raw composer input, `<h3>` panes), the directory's raw search `<input>` (`common/directory/directory.html:14`), and the donor-tier and campaign form inputs (`admin/campaigns/admin-campaigns.html:49-51` and `:59-64`). 96.1 is done (archive).

# Work Package 97 — Email verification from the member profile (raised by user 2026-10-12: "add todo for email verification of member from their profile")

97.1 [TODO] **Priority: P2 | Depends on: none.** A member can verify an email only during registration (`MemberService.cs`, where `EmailVerified` is set after the OTP). The profile page has no way to verify or re-verify it. Imported members arrive with `EmailVerified = true` and no check, and a member who changes the email on the profile keeps the old flag. Add to the profile: a status badge (verified or not), a "Verify email" action that sends an OTP with the `EmailVerify` purpose, added to `OtpPurpose`, and a rule that editing the email clears `EmailVerified` until the new address is confirmed. Reuse the registration OTP service and its 5-attempt lock; do not write a second one. Web and mobile together. Decided 2026-10-12: an unverified email only shows the badge and never blocks sign-in. Social sign-in links by email only when `EmailVerified` is true (`AuthService.cs`), so a cleared flag stops auto-linking until the member verifies.
**Acceptance:** a member sees the verified state on the profile, can verify by OTP, and changing the email clears the flag; tests cover the OTP path, the lockout and the clear-on-change rule on the backend, web and mobile.
  - **Review, 2026-10-14.** `OtpPurpose` today is `Registration`, `PasswordReset` and `AdminStepUp` (`GHCAA.Domain/Enums.cs:18`), so `EmailVerify` is a new value. The verify path today is `RegistrationController.cs:89-94` to `MemberService.VerifyEmailAsync`.
  - **Walkthrough, 2026-11-13.** Done also needs the step in the membership walkthrough: after the first login the member sees the email status badge and verifies by code from the profile (plan rule 4).
  - **Card note, 2026-11-20.** Members cannot change their own email today; only `AdminUpdateMemberAsync` can. Cards S63 and S64 cover the server and both clients.

# Work Package 98 — Performance pass across database, API, web and mobile (raised by user 2026-10-14: "i want all specs plans, tasks for performance improvement, that mat db, api, FE,design or else first, than start fix")

Spec 024 (`docs/specs/024-performance/`, the performance spec with its plan and task list) holds the findings and their evidence. Four read-only audits of 2026-10-14 covered the database, the API, the web client with its assets, and the mobile client. Nothing found fails at today's scale. The items below cost time or data on every visit, or grow without bound. Finished work is not repeated: 8.3, 8.4, 8.6, 96.13, 28.4, 28.18, 44.17, 45.6. Open 8.5 and 8.7 stay where they are.

Raised by user 2026-10-14: "make sure nothing left open of perprmance,and relevan, test cover all services, review and fix". Every item below is to be closed in this pass, each service it changes gets tests in the same change, and the whole package gets a code review before handoff. While running the CI gates, `GHCAA.Mobile/test/router_test.dart` failed with MissingPluginException because it built the router without a secure-storage mock. It now mocks the channel and disposes its container.

98.7 [TODO] **Priority: P4 | Depends on: 98.6.** Static assets are compressed on each request and nothing serves pre-compressed files. Worth doing only if 98.6 leaves a measurable cost.
Deferred 2026-10-14. It needs a measurement on the deployed site after 98.6, which has not shipped yet.
**Acceptance:** Brotli files served for the built chunks, or the item closed with the measurement.

98.34 [DONE 2026-12-30] **Priority: P4 | Depends on: none.** The API moved to .NET 11 and the crypto package line moved to 11.0.1. `System.Security.Cryptography.Pkcs`, `System.Security.Cryptography.Xml` and `Microsoft.Bcl.Cryptography` now resolve to 11.0.1, and `dotnet list package --vulnerable --include-transitive` reports no vulnerable packages for API, Domain, Application, Infrastructure or Tests. The earlier 9.0.x hold is closed.

98.43 [PARTIAL 2026-11-07, non-secret unread keys commented out; the 4 secret or connection keys wait on the owner] **Priority: P2 | Depends on: none.** Hold lifted by the owner on 2026-11-02 for this item: add the missing keys to the env files, commented where a value changes behaviour (as in 99.5), and remove keys no code reads from `appsettings*.json` after the owner sees the list. Config keys checked against the code that reads them. Read only, key names only: the hold means the user edits `appsettings*.json` and `.env*`. Read by the code but in no file: `EmailSettings:Provider`, `BrevoSettings:ApiKey`, `BrevoSettings:SenderEmail` and `SenderName` (preprod sends mail through Brevo), `AppSettings:PublicApiBaseUrl` (the gateway callback throws without it), `AppSettings:StepUpTtlMinutes` outside the base file, `ContactUsSettings:Recipients`, `PaymentGateways:Bkash:ProductionPassword` and `Username`. Not read by any code: `Jwt:ExpiryMinutes` (`TokenService` fixes 60 minutes), `OtpSettings:MaxAttempts`, `FileStorage:WebRootPath` and both MIME lists, `GeneralSettings:PortalBaseUrl` (the portal URL comes from the org profile), `ConnectionStrings:MySqlConnection`, the Nagad and Rocket URLs, and the `DGePay` `BaseUrl`, `ClientId`, `ClientSecret` and `ApiKey` (DGePay takes its credentials from the database). `appsettings.Production.json` has no `AllowedOrigins` or `ClientUrl`, and startup refuses a non-Development run without origins, so the host has to set both. The `GHCAA.API/.env*` files lack `ORG_PROFILE`, `OtpSettings__HashKey` and `AppSettings__ClientUrl`, which the root files have. `docs/ENV_REVIEW.md`, the environment variable guide, says `DotNetEnv.Env.Load()` reads the root `.env`. It reads `.env` in the working directory, which is `GHCAA.API/` under `dotnet run` there. Web and mobile keys match their code. Acceptance: the user decides which missing keys to add and which unread keys to drop or wire up, and ENV_REVIEW.md names the file that is actually loaded. Progress 2026-10-17: `TokenService` now reads `Jwt:ExpiryMinutes` and `OtpService` reads `OtpSettings:MaxAttempts`. Both fall back to the old 60 and 5 (`Defaults.AccessTokenExpiryMinutes`, `Defaults.OtpMaxAttempts`) when the key is missing or not positive, with tests in `TokenServiceTests` and `OtpServiceTests`. ENV_REVIEW.md now says the API reads `GHCAA.API/.env`. Still open: the missing keys, the other unread keys and the `GHCAA.API/.env*` gaps, which wait on the user's config edits. Progress 2026-11-02: `.env.dev.example` now lists the missing keys, commented out, each with a line on what it does: `PORT`, `DatabaseProvider`, `AppSettings__PublicApiBaseUrl`, `AppSettings__StepUpTtlMinutes` (code default 30, `StepUpClaim.DefaultTtlMinutes`), `GeneralSettings__PortalBaseUrl`, `ProtectedSuperAdmins`, `SuperAdminBootstrapPasswordFilePath`, `RealDataPath`, `ForcePasswordResetOnBoot`, `ContactUsSettings__Recipients__0`, the `FileStorage` and S3 keys, and the three AWS SDK variables. `GeneralSettings:PortalBaseUrl` is read again since 62.11, as an override of the profile's portal address (`OrgConfigService.cs:64`), so it leaves the unread list. Unread keys to show the owner before any removal: `ConnectionStrings:MySqlConnection`, the Nagad and Rocket sandbox and production URLs, and the `DGePay` `BaseUrl`, `ClientId`, `ClientSecret` and `ApiKey`. Owner answer 2026-11-07: show the list first. Next: re-grep every `appsettings*.json` key against the code that reads it, env var overrides included, and give the owner a table of key, file and where it is read or "not read". The owner picks which keys go; secrets and connection strings stay with the owner. **Owner answer, 2026-11-07.** Comment out the unread keys that hold no secret; leave the rest to the owner. Done the same day: `FileStorage:WebRootPath`, both MIME lists, the Nagad and Rocket URLs and `DGePay:BaseUrl` are commented out in `GHCAA.API/appsettings.json`, each with the reason. `run-app.ps1` now strips `//` lines before `ConvertFrom-Json`, which PowerShell 5.1 needs. The `GeneralSettingsOptions` comment was wrong (FinancialService takes the option but never reads it; `PaymentCallbackOrchestrator` reads the key from `IConfiguration`) and now says so. API build clean; 166 config, options, payment and file validation tests pass. Still with the owner: `ConnectionStrings:MySqlConnection` and the `DGePay` `ClientId`, `ClientSecret` and `ApiKey`.

# Work Package 99 — Master execution plan and wave 1 (raised by user 2026-11-01: "Produce and maintain a complete, implementation-ready execution plan covering every outstanding requirement ... execute it systematically")

99.3 [DONE 2026-11-26] **Priority: P2 | Depends on: 99.2.** Wave 1: defects and PARTIAL items that code alone can close. Built 2026-11-01: 7.22 (mobile preprod URL), 84.21 (`FamilyService` merged into `FamilyLinkService`), 84.31 (second spec 010 renumbered to 027), and the 90.4 text fix. Evidence for each is in the plan's progress log.
**Acceptance:** each item closed with its evidence, a code review over the wave, and a full `python scripts/ci-local.py` run. Done when the owner reviews the wave.
**Evidence (S07, 2026-11-26):** full `python scripts/ci-local.py` passed 17 of 17 steps: backend guard, format-verify, authz-catalog, authz-catalog-tests, restore-locked, vulnerable-packages, tests-release; contract api-build-release, tool-restore, swagger-generate, swagger-diff; web type-check, unit-tests, build, audit; mobile analyze, tests. No failures, so no new items. format-verify noted 13 CRLF-only differences in unchanged files, which the Linux runner judges. Owner accepted wave 1 on 2026-11-26.

99.7 [DONE 2026-11-03] **Priority: P3 | Depends on: none.** Raised by user 2026-11-03: "check all scripts, docs plan, fix with current implementations, keep valids". Owner chose to delete what is obsolete. Every script in `scripts/`, `GHCAA.Tools/`, the root `.bat` files, `docs/api`, `docs/Elections`, `docs/presentation`, `tools/` and `GHCAA.Web`, and every plan file in `docs/` and `docs/specs/`, was checked against the code.
- Fixed scripts: `visual-check.ps1` polls `/health/live` and updates baselines only when asked. `fix-local-test-passwords.ps1` looks under `GHCAA.API\bin\...\net9`. `new-institution.mjs` hint text. `GHCAA.Tools/run-app.ps1` drops `MySql`. `CI-Deploy.ps1` passes `--context PgSqlApplicationDbContext`, copies `dist\GHCAA.Web\browser` and uses `npm ci`. `test_registration.ps1` uses the current admin member routes. `GHCAA.Tools/README.md` lists what is there.
- Fixed plans: MASTER (auth Part A timing), `AUTH_AND_DEVICE_FIX_PLAN.md`, `WHITE_LABEL_PLAN.md`, `TEST_COVERAGE_PLAN.md`, and spec plans 001, 004, 007, 008, 009, 023 (plan, delivery plan, officials plan) and 024. The 023 delivery plan had marked 37.1p and 37.16e as built; neither is.
- Deleted: `BACKLOG_EXECUTION_PLAN.md` and `NON_ELECTION_BACKLOG_EXECUTION_PLAN.md` (all items done or carried into MASTER); `GHCAA.Tools` `seed-mock-data.ps1`, `setup-test-data.ps1`, `cleanup-test-data.ps1`, `run-visual-tests.ps1` (dead routes; cleanup force-deleted `Seed\Visual`), `check_user.ps1` (unused database name), `delete_all_members_except_seed.sql` (wrong column names, errors swallowed); `GHCAA.Web/src/app/admin/_rw.py` and `refactor-tests.mjs` (one-off helpers, no references).
- Kept as history although finished: `FORUM_PLAN_2026-05.md` and `UI_FIX_PLAN.md` (cited by the book's methodology chapter and outline), `implementation_plan.md` (TODO_ARCHIVE cites it for the approved exceptions). Each already opens with a closed-record status line.
- Owner review 2026-11-03: the deletions above are accepted, except `GHCAA.Tools/TestData/`. Its six JSON files were restored, since JSON data is not edited or removed without the owner. They are unused now. The audit had also saved four files with CRLF endings (`visual-check.ps1`, `fix-local-test-passwords.ps1`, `run-app.ps1`, `GHCAA.Tools/README.md`); they were set back to LF so the diff shows only the real edits.
**Evidence:** `backlog_inventory.py --check` on MASTER: 0 problems before and after. `pytest scripts/test_*.py`: 18 passed. `pytest docs/api/test_authz_catalog.py`: 12 passed. `authz_catalog.py --check` passes. `node --check` and `py_compile` pass on the touched scripts; every `.ps1` in `GHCAA.Tools` parses. The `.ps1` and `.bat` changes were read against the code, not run.

99.8 [TODO 2026-11-03] **Priority: P3 | Depends on: owner decision.** Left open by the 99.7 audit.
- `GHCAA.Tools/db_diag.cs`, `db_sync.cs`, `list_users.cs` and `fix_shalin_login.csx` are dead one-offs (no csproj, old `ApplicationDbContext` and `DefaultConnection` names). They were not deleted because the book counts them: chapter 7, section 7.2 (solution structure) calls `GHCAA.Tools` a project with three files, Table 7.1 has a `GHCAA.Tools` row, and `docs/book/build/wbs.py` measures `GHCAA.Tools/*.cs`. `GHCAA.sln` has no `GHCAA.Tools` project, so the "nine projects" sentence is already wrong. Deleting them means rewording section 7.2, dropping the row, rerunning the counts and `build.py --pdf --strict`.
- Tracked files hold known credentials: `test_login.bat` (superadmin password), `test_login.ps1` and `test_registration.ps1` (local logins), `fix_shalin_login.csx`, and bcrypt hashes of known passwords in `restore_admin.sql` and `reset_superadmin_password.sql`.
- `GHCAA.Tools/HRAGANGIAN Alumni Registration May 2026 02.csv` is tracked and no script uses it. If it holds real member data it is a PII leak in the repository (see the 62 package PII work).
- Spec 001's plan now gives 49 controllers (counted 2026-11-03), but the four election controllers `ElectionAppointments`, `ElectionContent`, `ElectionPersonas`, `ElectionRulesUnlock` are still missing from its ownership check. Spec 004 `spec.md` link fixed in 99.7.
- Spec 006 (Agentra) is a draft with no tracker item. The owner decides whether to schedule it or mark it deferred. Spec 007 is tracked: Work Package 87 in TODO_ARCHIVE built it. The 84.27 wording was corrected on 2026-11-03.
- `GHCAA.Tools/TestData/` was restored on owner review. The six JSON files have no user now; the owner decides whether 84.7 seeding needs them.
**Acceptance:** the owner decides each point; the book rebuilds clean if section 7.2 changes.

99.9 [DONE 2026-11-03] **Priority: P3 | Depends on: 99.7.** Raised by user 2026-11-03: "make master plan as only open plan, bring other open plan in master and sync", then "make sure all reopen and newly open tasks are opened after checking current implementation".
- `docs/MASTER_EXECUTION_PLAN.md` is now the only open plan. All 102 open tracker items were already named in it. Section 3 gained the stream E order (from the auth plan and the spec 023 delivery plan), the white-label order notes and a table of design references. The other plan files now say they are design references or closed records; spec 006's plan says it is a draft. `CLAUDE.md`, `AGENTS.md`, `GEMINI.md` and `.github/copilot-instructions.md` say the same.
- Every item opened or reopened since 2026-10-31 was checked against the code: 7.16, 27.1, 37.16e to 37.16h, 49.3.C, 51.4, 51.5, 84.54 to 84.69, 98.43, 99.3 and 99.8. All are still open or partly built. Two entries were corrected: 84.68 is [PARTIAL] because the admin revoke route already exists without step-up or an audit entry, and 84.59 now lists the three `IMentorshipService` methods. Spec 013 records the 84.68 finding.
**Evidence:** `backlog_inventory.py --check` on MASTER: 0 problems. 27.1 and 99.3 were checked against their entries only, since they track reports and a wave rather than code.

99.10 [DONE 2026-11-21] **Priority: P2 | Depends on: none.** Raised by the owner 2026-11-14: every session card in `docs/MASTER_EXECUTION_PLAN.md` must be exact enough that the weakest agent builds it without mistakes. Widened 2026-11-15 to the whole plan: "implementation of plan shouldn't left gaps, bugs or drawbacks any how", then "make sure all docs are synced, except books contents".
- Each card gets eleven parts; the template is in section 4 of the plan, where the session cards are. Every file, route, method and test name is checked against the code before the card lands. A wrong name in an old card is fixed in the new card and noted on the tracker entry it belongs to.
- Built 2026-11-21: track H (H00 to H09), with tracker notes on 78.10 and 73.5. The chapter 11 tracker figures in the book outline are refreshed in card H02, since the book changes only in track H.
- Built 2026-11-20: phase I (S110 to S130; S122 was already done), with tracker notes on 100.3, 100.4, 100.9, 100.10, 100.11, 100.12, 100.14, 100.16, 100.17 and 100.19, and spec 029's plan and tasks corrected to the `api/admin/comm` and `api/unsubscribe` routes and the existing `MembersOnly` flag; phase G (S84 to S97, S99 to S109 and S131), with tracker notes on 84.57, 84.62, 84.23, 84.69, 84.66, 84.95, 84.94, 51.5 and 62.56; phase E (S45 to S51), with tracker notes on 95.2, 95.4, 95.5, 95.12 and 37.13f; phase F (S52 to S83), with tracker notes on 84.4, 84.97, 49.3.C, 97.1, 92.2, 62.2 and 73.5. Built 2026-11-15: phases A, B, C and D (S01 to S44). `scripts/backlog_inventory.py --check` now checks the cards in the phases the `card-template` marker names: all eleven parts present, each step ends with a check, named files exist, and a "(new)" file counts only from the card that creates it. `--card <id>` prints a card skeleton with the tracker entry. `CLAUDE.md`, `AGENTS.md`, `GEMINI.md`, `.github/copilot-instructions.md` and both copies of the `ghcaa-project-orchestrator` skill describe the same.
- Open: nothing. Track H ran under the owner's 23% weekly cap set 2026-11-21.
- Review 2026-11-21, after the close: all 139 cards read against the section 3 rows, the ledger and the tree. Fixed: S14 now waits for S111 and runs after migration 2a, and an event reminder asks the mail preference check while a due reminder always goes; the After column of S02, S14, S15 and H05 and the S51 card now agree; seven row item labels match their card headers; S114 no longer lists 100.6 and now runs migration 14a on PostgreSQL; S81's coverage file is renamed `scripts/ci-coverage-baseline.json`, since a name starting "coverage" is gitignored; section 1 no longer says the phase I cards are short.
**Evidence:** `backlog_inventory.py --check` on MASTER, 2026-11-21: 0 problems after track H landed; the `card-template` marker names A to I. `python -m unittest discover -s scripts -p test_backlog_inventory.py`: 34 of 34 OK.

# Work Package 100 — Public site, admin and member experience gaps (raised by user 2026-11-17: "can you add gap details plans, todo, tasks specs considering changes on member and mobile app too")

Two reviews on 2026-11-17 compared the public site and the admin site with what alumni and club
systems usually offer. The code was read, not run. Each item below says what changes on the public
site, the admin site, the member portal, the mobile app and the API. The design is in
`docs/specs/029-public-admin-member-experience-gaps/` (spec, plan and task list for these items).

**Reconciliation done before writing these items.** The tracker was searched for each gap. These
were already tracked and get no new item: dues and event reminders (84.81), the arrears report
(84.94), the scholarships admin page (84.65), site content pages on mobile (84.69), directory
search and location (84.84), saved reports (90.1 to 90.4), shared header and search components
(96.3), cohorts and reunions (37.4), the memorial register (37.5), the Bengali web switch (37.7)
and mobile strings (8.8), chapters (37.9), the impact report (37.10), vacant governance seats
(95.4, which also replaces the fixed "Vacant" cards in `ec-preview.html`), sending push (84.61),
mobile mark-all-read (84.64), and the college name and registrar text in templates (Work Package
62). No entry was found for the fifteen items below.

**Not confirmed by reading the code:** whether `CommunicationService` checks the `Notify*` flags
before sending (100.3), whether the member registration DTO returns `TicketCode` (100.10), and
whether the mobile admin area has a batch email screen (100.4). Each item starts with that check.

### Public site

100.1 [DONE] **Priority: P1 | Depends on: none.** Public links send visitors to the sign-in page, and the header has no Join button. `public/landing/sections/news-preview/news-preview.html:27` links to `/portal/news` and `jobs-preview.html:41` to `/portal/jobs`, so a visitor who clicks either lands on sign-in. The public header offers sign-in but no link to registration. Web public: every link under `app/public/` and `layouts/public-layout/` goes to a public route, and the header gets a Join button that hides for a signed-in member. Member portal: no change. Mobile: no change; the app has its own register entry. API: none. **Acceptance:** a spec fails when a template under `app/public/` or `public-layout/` holds a `/portal` link other than sign-in; the Join button shows signed out and hides signed in; browser check at phone and desktop width.
  - **Done, 2026-12-14 (plan session S110).** The landing news preview links to `/news`, and the jobs preview links to `/jobs` and shows the link only when `enableJobHub` is on, as the route guard does (`jobs-preview.ts` gained the flag, outside the card's file list). The public header shows a Join link to `/register` with the shared `btn btn-accent btn-sm` classes, only when no one is signed in. Evidence: `public-links.guard.spec.ts` :: `public templates hold no portal link` (seen failing on the two preview links before the fix), `public-layout.spec.ts` :: `shows Join when signed out`, `hides Join when signed in`; the S110 web run passes 135 of 135 and type-check is clean. Browser check at 1366 and 390 px, signed out and signed in, with a mocked API: Join shows signed out and is gone signed in, and both preview links point at public routes.

100.2 [DONE] **Priority: P1 | Depends on: none.** `GHCAA.Web/src/index.html` publishes a personal name and email and fixes the site address. Line 12 is an `author` meta tag with a person's name and email, readable by anyone and by crawlers. Lines 13 and 23 to 24 set the canonical link and the JSON-LD `url` and `logo` to the onrender.com preprod host, so a production domain would point search engines at preprod. Owner, 2026-11-17: the author tag stays as it is, name and email included. Web: set canonical and JSON-LD at run time from the page address and the OrgConfig name and logo. Member portal and mobile: none. API: none. Work Package 62 (white-label) owns the college name; this item owns only `index.html`. **Acceptance:** `index.html` holds no fixed host and still holds the author tag; a spec checks the canonical link follows the current route; the white-label guard test covers `index.html` and allows the author tag.
  - **Done, 2026-12-14 (plan session S110).** `index.html` no longer holds the canonical link or the JSON-LD block, so no onrender.com host is left; the author tag is untouched. `PageMetaService` writes one canonical link from the current address (query and fragment dropped) and one `AlumniOrganization` JSON-LD block from the OrgConfig full name, short name and logo, with a relative logo made absolute against the site origin. The public layout calls it on each navigation and again when OrgConfig arrives. Evidence: `page-meta.service.spec.ts` :: `canonical follows the current route`, `JSON-LD uses the OrgConfig name and logo`, plus an absolute logo and a no-config case; `public-links.guard.spec.ts` :: `index.html names no fixed host and keeps the author tag`. The WP62.41 white-label e2e test reads only rendered page text, not `index.html`, so the guard spec carries the `index.html` check instead. Browser check: the canonical link and JSON-LD follow the local origin and the mocked OrgConfig name.

100.5 [TODO 2026-11-17] **Priority: P2 | Depends on: 100.2.** Shared links show no preview, every public page has the same title, and the sitemap is fixed. `public-layout.ts:61-77` resets the title; there are no `og:` tags; `GHCAA.Web/public/sitemap.xml` lists nine addresses and no news, event or job page. No client offers a share action for a news post, event or job. Web public: a title per route, Open Graph and description tags on news, event and job pages, and a sitemap built from published content. Member portal: a share button on news, events and jobs that shares the public address (`navigator.share`, copy link as fallback). Mobile: the same share action, using the public address. API: a sitemap route or build step that lists public content; members-only news (spec 028 FR-16) stays out. Tags set in the browser are not read by most link previews, so the tags must be in the served HTML. Owner, 2026-11-17 (decision D1 of spec 029): prerender the public routes at build time. A post published after the last build has no preview until the next build, and the item records that limit where the owner will see it. **Acceptance:** a pasted news link shows its title and image in a preview checker; the sitemap lists a new public news post and leaves out a members-only one, with a backend test for both; share works from the portal and the app.

100.6 [PARTIAL 2026-11-17] **Priority: P2 | Depends on: none.** There is no privacy policy, terms or FAQ page. The only consent text is in `public/register/register.html:406` and mobile `register_screen.dart:545-552`, and neither links to a policy. Web public: `/privacy`, `/terms` and `/faq` routes fed by the existing anonymous `SiteContentController`, linked from the footer and the registration consent line. Admin: the three pages are edited in the existing site content screen. Member portal: links in the footer or help menu. Mobile: the registration consent line and the drawer open the same content through the screens that 84.69 (site content pages on mobile) adds. API: three content keys with their first text. Owner, 2026-11-17, second answer to decision D7 of spec 029, replacing the first of the same day: the analyst drafts standard privacy, terms and FAQ text that matches what the system stores and does, and it ships as site content an admin can edit. The draft is not legal advice; the association reads it before relying on it. The owner also asked for the web and API part to be built now, ahead of its place in the plan; the mobile links stay with 84.69. **Acceptance:** the three pages render from site content on web and mobile; the consent line links to them on both; an empty page shows "Not published yet", not a blank screen. **Progress 2026-11-17:** web and API built. Migration `SeedPolicySiteContent` adds the three rows to the `policy` group; `PolicyContentSeeder` adds them at startup on a database built without migrations, and only while the group is empty, so an admin's edit, rename or delete stays. An admin hides a page by unticking Active or deleting the row. Pages: `public/policy-page` at `/privacy`, `/terms`, `/faq`; links in the footer and the registration consent line. Tests: `PolicyContentSeederTests` and `policy-page.spec.ts`. The sequence step of the migration has not been run on PostgreSQL. Still open: the run of migration `SeedPolicySiteContent` on PostgreSQL (S114, step 5), the mobile links (S130, after 84.69) and the association's review of the text.

100.7 [TODO 2026-11-17] **Priority: P2 | Depends on: none.** The layouts have no skip link and the menu button does not report its state. A grep of `GHCAA.Web/src/app/layouts/` finds no skip link and no `aria-expanded`. Web: a skip link to the main content in the public, portal and admin layouts, and `aria-expanded` and `aria-controls` on each menu toggle. Mobile: none; the drawer reports its state through the framework. This prepares the manual screen-reader run in 37.13g and does not replace it. **Acceptance:** the first Tab on each layout lands on the skip link and Enter moves focus to the main content; a spec checks `aria-expanded` changes when the menu opens.

100.8 [TODO 2026-11-17] **Priority: P2 | Depends on: 100.1.** The home page does not show what membership costs. `GET api/financials/fees/applicable` is anonymous (`FinancialsController.cs:24-26`) but the landing page does not call it, so a visitor learns the fee only inside the registration form. Web public: a membership section on the home page listing each type and fee from that route, with the Join button from 100.1. Member portal: none. Mobile: the first step of the registration screen shows the same list if it does not already. API: none. **Acceptance:** the section shows the live fees and hides when the route returns none; a spec covers both; labels come from OrgConfig.

### Communication

100.3 [DONE 2026-12-15] **Priority: P1 | Depends on: none.** A member cannot change which emails they get, and no email has an unsubscribe link. `Member.cs:50-55` holds five `Notify*` flags. `MemberService_Profile.cs:260-263` saves four of them and leaves out `NotifyRelevantUpdates`. The web profile has no control for them. Mobile sets them at registration and never again (`profile_edit_screen.dart` has no toggle). API: save all five; a signed, no-login unsubscribe route that turns off one kind of mail; every batch and reminder send skips members who opted out; four kinds of mail always send (owner, 2026-11-17, decision D8 of spec 029): account and security mail (sign-in codes, password reset, email verification, account-change notices), payment receipts, election notices the rules require, and membership status mail (application approved or rejected, expiry and dues-owed notices). An always-sent mail carries no unsubscribe link. So of the 84.81 reminders, the dues ones always send and the event ones follow the member's preference. Web public: an unsubscribe page that confirms and offers to undo. Member portal: an "Email preferences" section on the profile. Mobile: the same toggles on profile edit. Admin: the batch screen shows how many recipients were skipped. 84.81 (dues and event reminders) must use the same check. **Acceptance:** backend tests show an opted-out member is skipped for each kind and still gets a sign-in code; the unsubscribe link works signed out and rejects a changed token; both clients show and save all five flags; routes recorded in `docs/API_CONTRACT_REGISTRY.md`. **Found 2026-12-14 (S111):** no email send read the flags at all; `CommunicationService` sent every batch, type, custom and templated mail without a check. **API part done 2026-12-14 (S111):** the profile save keeps `NotifyRelevantUpdates`. `Constants.MailKinds` names the five flag kinds and the four always-sent kinds and maps each template code to one; a code with no mapping counts as a relevant update, which includes election notices sent by batch, since no election template code exists yet. Family link request and accepted mail counts as account security and always sends. `IMailPreferenceService` is the one check: `MayReceiveAsync` for `SendEmailByCodeAsync`, and `MayReceive` on members already loaded for the batch, type and custom sends, so a batch makes no query per recipient. Those sends now return how many members were skipped. `GET api/unsubscribe?token=` and `POST api/unsubscribe/undo` are anonymous under the `unsubscribe` rate-limit policy and answer 400 `UNSUBSCRIBE_TOKEN_INVALID` for a changed, unknown or missing token. Mail of a flag kind sent to a member carries a "Stop getting emails like this" footer link; always-sent mail does not. Choices made without asking: tokens never expire; the direct admin message to one member (`SendMemberCustomEmailAsync`) is not gated; an address in a manual list with no member behind it is always sent and not counted. Evidence: `MailPreferenceServiceTests`, `UnsubscribeControllerTests`, `CommunicationServiceTests` (SendBatch_SkipsOptedOutMember, SendOtp_SentWithEveryFlagOff), `MemberServiceTests.UpdateProfile_SavesAllFiveNotifyFlags`. **Clients done 2026-12-15 (S112):** the public `/unsubscribe` page calls the GET once when it opens, shows which mail was turned off and offers Undo; a missing token shows "This link is not valid." without a call, and a bad one shows the server's message. The web profile has an "Email Preferences" section with five `<app-notify-toggle>` switches built from `EMAIL_PREFERENCES` in `app.constants.ts`, plus a line naming the mail that always sends. Mobile profile edit has the same five switches. `ProfileService` gained `unsubscribe` and `undoUnsubscribe` (outside the card's file list; public pages call services). The page links to sign-in, not to the portal profile, because the public link guard forbids portal links. Evidence: `unsubscribe.spec.ts` (4 tests), `profile.spec.ts` "saves all five email preferences", `profile_edit_screen_test.dart` "email preference switch is saved"; browser check in light and dark with a mocked API on 2026-12-15; public and profile specs 142 of 142 after the link fix, web type-check and build pass, mobile analyze and tests pass. Left for S113: the skipped count on the admin compose screen, which that session rebuilds. **Closed 2026-12-15 (S113):** the batch confirm dialog shows how many opted out, the queued toast repeats it, and the progress panel shows the skipped count. Type and custom sends still report `skipped` only in the API reply; their screen was not rebuilt.
  - **Card note, 2026-11-20.** Email sends ignore the member's notification flags today, and the profile save drops `NotifyRelevantUpdates`. The admin send routes are under `api/admin/comm`, not `api/communication`. Cards S111 (API, with the unsubscribe route at `api/unsubscribe`) and S112 (web and mobile) build it.

100.4 [DONE 2026-12-15] **Priority: P1 | Depends on: none.** A batch email goes out with no count and no confirm step, and the API says "queued" while it sends inside the request. The three send routes (`CommunicationController.cs:67-100`) send at once. `CommunicationService.cs:274-286` loops over the recipients inside the request, so a large batch can time out half sent. API: a preview route that returns the recipient count and the count skipped by 100.3; the send moves to a background worker with a status the admin can read, and a second run does not mail the same member twice. Admin web: a confirm dialog with the count, then a progress line. Mobile: if the admin area has a batch send screen it gets the same confirm; if not, none. Member portal: none. Scheduled sending is left out. **Acceptance:** tests for the preview count, a send that survives a failed recipient, and no duplicate on retry; the dialog shows the count before any mail leaves; the response text matches what the server does. **Done 2026-12-15 (S113):** `POST api/admin/comm/send-batch/preview` returns `{ recipients, optedOut }` from the same query as the send. `send-batch` writes a `MailBatch` row and one `MailBatchRecipient` row per eligible member (unique on batch and member, migration `AddMailBatches`, ledger row 2a) and answers 202 with the batch id. `MailBatchWorker` (a hosted service next to `DataRetentionSweep`) first marks rows left in Sending by a stopped server as Failed, then every 10 seconds claims up to 50 Pending rows at a time by moving them to Sending in one update, so a row is never picked twice. Each row ends Sent, Failed with the error, or Skipped when the member was archived or opted out after queuing. A row cut off by a restart is not resent: the choice is a missed mail over a doubled one. `GET api/admin/comm/batches/{id}` gives status and counts. Web: the Broadcast tab previews, shows a confirm dialog with the counts (Send disabled at 0), then polls the status route every 3 seconds and shows a progress bar until Completed. The `send-type` and `send-custom` replies now say "sent", not "queued", since they still send inside the request (not queued by this item). Mobile: the admin area has no batch email screen (checked 2026-11-20), so no change. Render runs one instance that may sleep: the worker is in-process, so queued rows wait while it sleeps and resume when it wakes. Outside the card's file list: `ICommunicationService.cs`, `EmailDtos.cs`, `Constants.cs` (`MailBatches`), `app.constants.ts` (`MAIL_BATCH_POLL_MS`, `MAIL_BATCH_STATUS`); `SendBatchEmailAsync` was removed, as nothing else called it. Evidence: `CommunicationServiceTests` (preview and queue, FR-29), `MailBatchWorkerTests` (6, NFR-R5: failed recipient, retry, restart, chunking, a failed pass, recovery before sending), `CommunicationControllerTests` (202, 400, preview, status, 404); `admin-comm.spec.ts` (counts before sending, cancel, progress after confirm, percent, preview failure) and `admin-comm.service.spec.ts` (preview, status); migration applied on the local PostgreSQL database; code-reviewer on the migration found nothing; browser check with a mocked API on 2026-12-15.
  - **Card note, 2026-11-20.** Mobile has no batch send screen (checked 2026-11-20). Card S113 adds the count and confirm step on web, runs the send in the background, and stops a retry from mailing a member twice.

100.9 [TODO 2026-11-17] **Priority: P2 | Depends on: none.** The web portal has no notifications page or bell, and push links point at a web route that does not exist. The batch routes in `CommunicationController.cs` set the link to `/portal/notifications`; no such route is defined. `alert.service.ts:23-49` polls and shows a panel on the member dashboard only. Mobile has a notification screen. Member portal: a bell with the unread count in the portal layout and a `/portal/notifications` page with mark read and mark all read. Admin: the same bell in the admin layout. Mobile: no new screen; 84.64 (mobile mark-all-read) adds mark all read. API: the link value moves to a constant both clients map to their own route. Sending push stays with 84.61 (push not sent). **Acceptance:** the bell count matches the list on every portal page; opening the link from a notification lands on the page on web and on the notification screen on mobile; specs for the bell and the page.
  - **Card note, 2026-11-20.** The portal links `/finance/history` and `/portal/notifications` lead nowhere today. Card S116 adds the notifications page and points both links at real routes.

### Events

100.10 [TODO 2026-11-17] **Priority: P2 | Depends on: none.** A member's event pass has no scannable code, and check-in exists only in the mobile app. The model has `TicketCode`, `IsCheckedIn` and `CheckedInAt` (`EventRegistration.cs:40-42`) and `POST api/events/admin/checkin/qr` (`EventsController.cs:259-268`). The mobile admin scanner exists (`gatekeeper_screen.dart`). The portal pass draws CSS bars, not a code (`common/events/events.html:355`). Member portal and mobile: the pass shows a QR code of the ticket code. Admin web: a check-in page with code entry or camera scan, and an attendance list per event with checked-in time and CSV export. Mobile admin: the attendance list. API: the ticket code on the member's own registration only, an attendance list route for admins, and check-in refuses a cancelled registration. **Acceptance:** tests for the list route, a second scan of the same code, and a cancelled pass; the event walkthrough gains a check-in step and a refusal probe, with its README table updated; route and DTO changes in the registry.
  - **Card note, 2026-11-20.** `EventDto` has no ticket code, and check-in already refuses a registration that is not Approved. Card S117 adds the code and keeps that rule.

### Admin

100.11 [TODO 2026-11-17] **Priority: P2 | Depends on: none.** The admin dashboard shows totals with no trend, and a "Live System Status" badge that checks nothing (`admin-dashboard.html:4`). `GET api/admin/stats` returns an untyped object (`AdminController.cs:28-33`). API: a typed stats DTO that keeps the existing field names and adds new members per month, dues collected per month, pending approvals by kind and upcoming events. Admin web: charts drawn with theme tokens, a "needs attention" list linking to each queue, and the badge either reads the health endpoint or goes. Mobile: `/admin_dashboard` reads the same route, so the old fields must stay; the new figures show as plain tiles. Member portal: none. **Acceptance:** a contract test pins the old field names; tests for a month with no data; the badge turns red when the health call fails; both clients render the new figures.
  - **Card note, 2026-11-20.** The dashboard stats come back as an anonymous object, not a DTO. Card S118 adds a typed DTO before adding trends.

100.12 [TODO 2026-11-17] **Priority: P2 | Depends on: 88.5.** Lists have no shared sort, paging, row selection or export. 27 admin files and 3 member portal files build their own `data-table`; no portal file uses `app-pagination`. Web: one table component in `src/app/common/` with sortable headers, paging, row selection with bulk actions, and CSV export, built on the grid that 88.5 (editable import grid) adds if it fits, so two grids do not appear. Admin pages move to it a few per session, members and payments first. Member portal: the three portal tables get paging and sort. Mobile: none; its lists page by scroll. API: a list route found without paging is recorded as its own item, not fixed here. **Acceptance:** the component has specs for sort, paging, select-all on the current page and export; a guard spec counts hand-built `data-table` files and fails when the count rises.
  - **Card note, 2026-11-20.** There are 31 `data-table` templates in the web app. Card S119 builds one shared table for the admin members list and the member payments and giving tables, with a guard against new hand-built tables, and decides whether the 88.5 import grid can serve as that table.

100.13 [TODO 2026-11-17] **Priority: P2 | Depends on: none.** Leaving a half-filled form loses the work without a warning. No route uses `canDeactivate`. Web: one guard and a small dirty-form contract, applied to the admin editors and to the member profile and registration forms. Mobile: a confirm on back for profile edit and the admin editors. API: none. **Acceptance:** a spec shows the prompt on a changed form and none on an untouched or saved one; a widget test does the same for profile edit.

100.14 [TODO 2026-11-17] **Priority: P3 | Depends on: 96.3.** An admin cannot look up a member, payment or event from the header. The compact search bar filters menu entries only. Admin web: the header search also returns members (name, number, phone), payments (reference) and events, through the search routes that exist. Member portal and mobile: none. API: none unless a search route is missing; record it here if so. **Acceptance:** a search for a membership number opens that member; results respect the admin's role; spec with a mocked API.
  - **Card note, 2026-11-20.** There is no admin payment search route. Card S121 searches members and events and records the payment gap; the item stays PARTIAL until a route exists.

### Owner decisions

100.15 [DONE 2026-11-17] **Priority: P3 | Depends on: none.** Five gaps need an owner answer before any design. Each gets a build item only on a "build" answer. (a) Public articles: articles are members only on web and mobile; default, keep them so and let an author mark one public. (b) Newsletter sign-up and alumni spotlights for visitors: no model in any layer; default, spotlights as a news category, no newsletter list. (c) Installable web app (manifest and service worker): default, no, since the mobile app covers it. (d) Refunds: only enum values exist (`Enums.cs:18`, `:22`), with no record or route; default, record a refund as a ledger entry with a reason, no gateway call. (e) Android links: `AndroidManifest.xml:27-32` has no web link filter, so a shared address opens the browser, not the app; default, add it once the production domain is set. **Acceptance:** each of the five carries a dated owner answer on this item, and a new item exists for every "build" answer. **Owner answers, 2026-11-17:** (a) build a per-article public switch, members only by default: 100.16. (b) build both: spotlights as a news category (100.17) and a newsletter sign-up for non-members with double opt-in, unsubscribe and an admin send (100.18). (c) no installable web app; no item. (d) build a refund ledger where a second person, the treasurer, approves through the existing approval workflow, with no gateway call: 100.19. (e) build Android app links now on the preprod host, with a second pass when the production domain arrives: 100.20. Closed: all five carry a dated answer and each "build" answer has its item.

### Built from the owner's answers of 2026-11-17

The owner answered the five questions of 100.15 on 2026-11-17. Each "build" answer has an item here. Priorities are the analyst's first setting, not the owner's.

100.16 [TODO 2026-11-17] **Priority: P3 | Depends on: 100.5.** A visitor cannot read any article. Owner, 2026-11-17 (100.15a): articles stay members only, and the author or an admin can mark one public. API: one `IsPublic` flag on the article, off by default, added by a migration; an anonymous list route and read route that return approved public articles only; the member routes do not change. Web public: an articles page and a read page, listed in the sitemap and carrying the link preview tags of 100.5. Member portal: a "Show to visitors" switch on the author's own article form, with a line that says who can then read it. Admin: the same switch on the article moderation screen and a filter for public articles. Mobile: the switch on the article form; the share action uses the public address for a public article. An article switched back to members only leaves the public page and the sitemap at once. **Acceptance:** backend tests show the anonymous routes return a public approved article and refuse a members-only, a pending and a rejected one; every existing article is still members only after the migration; the switch saves from web and mobile; the public page shows the article signed out; routes recorded in `docs/API_CONTRACT_REGISTRY.md`.
  - **Card note, 2026-11-20.** `NewsPost.MembersOnly` already exists and defaults to false, so approved member articles are public today. Card S123 asks the owner to use `MembersOnly` instead of a new `IsPublic` column (default yes) and adds a data step only if the owner says yes (section 7 ledger row 18).

100.17 [TODO 2026-11-17] **Priority: P3 | Depends on: 100.1.** The site has no alumni spotlights. Owner, 2026-11-17 (100.15b): build them as a news category. The item starts by reading how news categories are held today (a lookup row or an enum value) and adds "Spotlight" the same way. API: the public news route filters by category. Web public: a spotlights section on the home page with the latest three, hidden when there are none, each linking to its public news page. Admin: the news editor offers the category; no new screen. Member portal and mobile: the news list shows the category label and can filter by it. **Acceptance:** a news post saved as a spotlight shows in the home page section signed out; the section is absent with no spotlight; a backend test covers the category filter; the portal and the app show the label.
  - **Card note, 2026-11-20.** The news category filter already exists and is the `ArticleCategory` enum. Card S124 adds a spotlight value to it rather than a new mechanism.

100.18 [TODO 2026-11-17] **Priority: P3 | Depends on: 100.3, 100.4.** A visitor who is not a member cannot sign up for news by email. Owner, 2026-11-17 (100.15b): build a newsletter with double opt-in, an unsubscribe link and an admin send. API: a subscriber table (email, state of pending, confirmed or unsubscribed, and the time and source of each consent step) added by a migration; an anonymous, rate-limited sign-up route that sends a confirmation mail and gives the same answer whether or not the address is already known; a confirm route and an unsubscribe route that use the signed token of 100.3; an admin send that runs on the batch worker of 100.4 and mails confirmed subscribers only. A send to members and subscribers together mails a shared address once. Web public: a sign-up field in the footer, and the confirm and unsubscribe pages. Admin: a subscriber list with state, CSV export and delete of one subscriber; "newsletter subscribers" as an audience on the batch screen, counted in the preview. Member portal and mobile: no change, since both are for members, who get mail by their own preferences. Privacy: the privacy page of 100.6 names this list, and an address left unconfirmed is deleted after a number of days held in OrgConfig. **Acceptance:** backend tests show an unconfirmed address gets no newsletter, a confirmed one does, an unsubscribed one does not, a changed token is refused, and the sign-up answer does not reveal a known address; the consent times are stored; the admin send shows its count before it goes; routes recorded in `docs/API_CONTRACT_REGISTRY.md`.

100.19 [TODO 2026-11-17] **Priority: P2 | Depends on: 84.92.** A refund cannot be recorded. Only enum values exist (`Enums.cs:18`, `:22`), with no record or route. Owner, 2026-11-17 (100.15d): an admin records the refund and a second person, the treasurer, approves it through the existing approval workflow; the money is returned by hand and no gateway is called. The item starts by reading which approval mechanism in the code can hold a refund; 92.2 (configurable approval policies) may later change where that rule is set. API: a refund record against one payment (amount, reason, date returned, who recorded it, who approved it, state of requested, approved or rejected) added by a migration; the amount cannot exceed what is left of the payment; the person who records it cannot approve it; only an approved refund changes the payment status and the report totals; each step is audited. Admin web: "Record refund" on the payment detail, the request in the treasurer's approval queue, and reports that show refunds and net totals. Member portal and mobile: the member's payment history shows the refund with its amount and date. Mobile admin: approve or reject from the approval list, if that list exists on mobile (checked first). **Acceptance:** backend tests cover a full and a part refund, an amount over the remainder, self-approval refused, a rejected request leaving the payment unchanged, and the audit rows; a refunded membership fee shows on web and mobile; the dues report nets it off; routes recorded in `docs/API_CONTRACT_REGISTRY.md`.
  - **Card note, 2026-11-20.** There is no generic approval mechanism to reuse. Cards S127 (API) and S128 (clients) build the second-person approval for refunds only.

100.20 [TODO 2026-11-17] **Priority: P3 | Depends on: 100.5.** A shared site address opens the browser on Android, not the app (`AndroidManifest.xml:27-32` has no web link filter). Owner, 2026-11-17 (100.15e): add app links now on the preprod host and repeat the step when the production domain arrives. Mobile: an `autoVerify` web link filter for the public news, event and job addresses, with the host taken from the build environment and not written into the manifest; the router opens the matching screen and hands an address it does not know to the browser. Web: `/.well-known/assetlinks.json` under `GHCAA.Web/public/`, holding the package name and the SHA-256 fingerprint of the release signing key. The owner reads the fingerprint from the keystore; it is never guessed. API: none. iOS links are not part of this item. **Acceptance:** on an Android phone with the preprod build, a tapped news link opens the app on that post and an unknown path opens the browser; `adb shell pm get-app-links` reports the host as verified; the item lists the steps to repeat for the production domain. The phone check is the owner's.

## WORK PACKAGE 101: ENTITY CHANGE HISTORY (raised by the owner, 2026-12-27)

101.1 [TODO 2026-12-27] **Priority: P2 | Depends on: owner approval of spec 030.** Officials cannot see who changed a record, when, or what the old value was. `ActivityLog` holds hand-written events and `AuditLogMiddleware` writes one line per write request with no record id and no field values. Wanted: one history component that any detail screen can add, with tracked entity types and viewer roles set by SuperAdmin. Owner decisions, 2026-12-27: capture with an EF save interceptor, purpose is admin accountability, web only in the first version, settings on an admin page. Owner, 2026-12-28: direct database writes on tracked types become normal saves, and Admin is the only viewer role with a screen at first. Security and architecture review of the draft, 2026-12-28; owner decisions on it: payment verify and reject keep their guarded updates and write their own history rows, only business activity events with a member id are kept past a year (IP and user agent cleared), NID is stored masked to the last 4 characters, and SuperAdmin can redact a member's values. Design: `docs/specs/030-entity-change-history/spec.md`, draft, not approved. No code yet.

101.2 [TODO 2026-12-28] **Priority: P2 | Depends on: nothing.** Bulk archive archives members and users before it updates their EC terms, family link requests and news posts (`MemberService_Approval.BulkArchiveInactiveMembersAsync`). The query filters on those sets hide rows of archived members, so the three updates most likely match nothing and terms stay open. Found by reading the code, not yet reproduced. Wanted: a failing test, then the fix.
