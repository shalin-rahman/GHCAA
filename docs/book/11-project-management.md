# Chapter 11 — Project Management

**What this chapter owns.** The project as it actually ran, against the plan: breakdown, schedule,
estimate, effort, risk and what changed. Its figures are counted from the code and the task list rather than recalled.

**What it must not repeat.** Process-model justification, which is §4.4. Generic project-management
theory has no place here at all; the chapter's value is the gap between plan and outcome and the
reason for each gap.

## 11.0 The Four P's Applied

Pressman and Maxim's four P's are people, product, process and project. Each is stated here against
the single-maintainer case this project actually is, rather than against the team the framework
assumes.

**People.** One person held every role from requirements through deployment: developer, tester,
reviewer and release manager. He came to the project with about two decades of professional
development experience and a personal library of his own 2024 codebases on the same technology
generation; ASP.NET Core, Angular, Flutter. §11.5 measures what that library contributed: 30,100 of
the 172,880 lines in this codebase, 17.4%, are modules carried over from it rather than written for
this project. That prior asset, not a larger team, is the reason the schedule of §11.3 held at all.

**Product.** A clean-architecture ASP.NET Core 9 API behind an Angular web client and a Flutter
mobile client, delivering one alumni association's membership register, payments, elections, events,
gallery, careers board, forum and messaging. §6.1 describes the architecture; §11.4 sizes it.

**Process.** §4.4 already argues the case for the incremental, test-gated process this project ran and
why a plan-driven alternative was rejected; that argument is not repeated here. What this chapter adds
is the evidence for how much of the work the process had to absorb without warning: §11.1 shows that
most of it did not exist when the project began.

**Project.** Managed through one artefact rather than a change-control board or a project-management
tool: the work tracker, which is simultaneously the plan, the change log and the defect log. §11.8
reports what that cost and what it caught.

None of Pressman's four organisational paradigms (closed, random, open, synchronous) describes a
team of one, because all four are ways of dividing work between people. A team of one has nobody to
divide work with. That is the finding this section states rather than the label it withholds: below a
certain team size, the paradigm question stops applying, and forcing this project into one of the four
would misdescribe it.

## 11.1 Process Model in Practice and its Deviations from Plan

A count run on 21 December 2026 classifies every one of the 100 work packages
the tracker has raised, and every one of the 1,304 tracker tasks under them, by how it arrived: planned
before the work started, or reactively, as stakeholder feedback, a review finding or a defect.

Counted by work package, 30 (30%) were planned and 70 (70%) were not: 43 (43%) arrived as feedback
from a stakeholder, 16 (16%) as a defect, and 11 (11%) as a finding from one of the review sessions of
§3.8 or the September 2026 architecture audit. Counted by task, the reactive share is larger still. 1,058 of 1,304 tasks (81%) arrived after the work they belong to had started. Most came as feedback (550 tasks, 42%) or as review findings (377 tasks, 29%). Defects are a smaller share (131 tasks, 10%) than the package count suggests. Most defects closed in one or two tasks each, while a handful of review sessions each seeded dozens.

A work breakdown structure drawn from the requirements of Chapter 3, before the first line of code, would
have covered less than a quarter of what the project went on to do. That is not a failure of
planning; it is what an incremental process run against a living association, whose feedback and whose
defects are only discovered by using the system, looks like in the record. A critical path computed
over such a structure would describe work that mostly did not exist yet, which is why §11.3 builds the
network retrospectively, from the components the finished codebase actually has, rather than from a
plan this project never drew.

## 11.2 Work Breakdown Structure

**Five units, one vocabulary.** This chapter and Chapter 4 count the project five different ways,
and the counts disagree because the units are different, not because one of them is wrong. Each is
defined once, here, and used by name everywhere else in the book:

- **Code change.** One recorded change to the code. It is a unit of code, not of planning; several code changes usually close one tracker task.
- **Tracker task.** One numbered line in the tracker, such as `62.41`. This is the smallest unit
  the project plans, tracks and closes; it is what carries a `[TODO]`/`[DONE]` state and a priority.
- **Numbered work package.** A numbered work package heading in the tracker, grouping the tracker
  tasks raised for one initiative (a feature request, an audit, a defect sweep). A work package closes
  when every task under it does.
- **WBS activity.** One of the eighteen components this chapter defines (`C1` … `C18`),
  each a named cluster of source paths ("Persistence and migrations", "Authentication and access"
  and so on) mapped to the tracker work packages that produced it. Activities exist only for this
  chapter's schedule and effort figures; the tracker itself has no concept of them.
- **Feature.** A capability described from the user's side, as the feature list or the SRS's
  functional requirements state it (for example, "digital ID cards"). A feature can span several work
  packages, and a work package can deliver only part of a feature, the two lists are not the same
  shape.

The tracker had 100 numbered work packages holding 1,304 tracker tasks between them, tied to 18 WBS
activities, as of 22 December 2026; five different
counts of one project, each answering a different question about it.

Five streams, one of them carrying no code change at all: the back-scheduled P1–P5 research and design
work of §11.1, which the code record cannot date because it produced no code, sits alongside the eighteen
code components C1–C18 and the eight documentation deliverables D1–D8 that do. The activity list has
one entry per component, each a cluster of source paths grouped by directory and rolls up to
the tracker work packages that raised the changes inside it; Table 11.1 in §11.3.1 lists all
eighteen with their tracker areas. C18, Ad-hoc reporting, is planned work with no code change yet. A component's place on the critical path is not the same as how long it took on the calendar. C1, Persistence and migrations, carries fourteen working days of effort, yet its last code change landed on 20 December 2026, more than ten months after its first. C17, Standards, docs and dissertation, carries twenty-one days of effort spread across 186 working days, from its first code change on 6 April to its last on 21 December.
The activity list and the tracker are the same data read two ways. One groups it by source path, the other by the work package a change was raised under. The build check fails if a component has no tracker area, or has no code change although its files exist or its tracker items are done. That keeps the two lists from drifting apart.

## 11.3 Scheduling, Task Network and Critical Path

An activity-on-node network is built by the precedence diagram method over the eighteen
components of §11.2, dating each by its own record of code changes rather than by a plan drawn in advance.
Every activity's early and late start and finish come from that network; there is no separate
estimate to compare them against, because no network existed before the code did.

The critical path is C1 (Persistence and migrations) → C2 (Authentication and access) → C3 (Registry
and membership) → C5 (Events and attendance) → C8 (Gallery and albums) → C13 (Web client) → C15
(Quality and testing) → C17 (Standards, docs and dissertation), 95 working days end to end. Against
that, 131 working days are evidenced by a recorded code change somewhere in the project (§11.1), and the first
change to the last spans 9 February to 21 December 2026, 315 elapsed calendar days. Ninety-five
planned days, a hundred and thirty-one worked days, three hundred and fifteen elapsed days: the three numbers
diverge for different reasons. The gap between 95 and 131 is components running in parallel, which a
single maintainer cannot actually do at the same moment, so total work exceeds the shortest possible
path through it. The gap between 131 and 315 is availability rather than dependency, a volunteer
project fits around a full-time job, and nothing in the network says a day off is a defect.

Two components do not sit on the critical path but were touched on far more days than their own
duration would suggest, which is what Pressman calls a hammock activity: work stretched across the
whole span rather than boxed at a fixed point in it. C12, Security and hardening, carries four days
of effort and a float of thirty, the widest of any component except the mobile client, yet it stayed
open for 219 working days between its first code change on 12 February and its last on 14 December. C11,
Configuration and white-label, carries four days of effort and a float of fourteen, and stayed open for
203 working days between 6 March and 14 December. Both are the kind of work a single maintainer keeps returning to as
other components change under it (a new endpoint needs an authorisation check, a new setting needs a
white-label default) rather than work with a start and a finish of its own. Drawing either as a
short box at its early start would misrepresent it; the schedule that follows lists the float instead,
which is where that difference actually shows.

### 11.3.1 CPM summary ordered by float

Table 11.1 lists all eighteen components ordered by float rather than by sequence, so the schedule
reads by slack: the eight at float zero are the critical path above, and the rest are ordered by how
much room the record shows they had.

### Table 11.1 — Component activity list, CPM summary ordered by float

| Component | Effort (days) | ES | EF | LS | LF | Float | Predecessors | Tracker tasks | Done |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| C1 Persistence and migrations | 14 | 0 | 14 | 0 | 14 | 0 | — | 23 | 21 |
| C2 Authentication and access | 5 | 14 | 19 | 14 | 19 | 0 | C1 | 67 | 67 |
| C3 Registry and membership | 7 | 19 | 26 | 19 | 26 | 0 | C1, C2 | 36 | 33 |
| C5 Events and attendance | 4 | 26 | 30 | 26 | 30 | 0 | C3 | 6 | 6 |
| C8 Gallery and albums | 2 | 30 | 32 | 30 | 32 | 0 | C5 | 29 | 27 |
| C13 Web client | 21 | 32 | 53 | 32 | 53 | 0 | C3–C11 | 157 | 151 |
| C15 Quality and testing | 21 | 53 | 74 | 53 | 74 | 0 | C12, C13 | 67 | 64 |
| C17 Standards, docs and dissertation | 21 | 74 | 95 | 74 | 95 | 0 | C15, C16, C14 | 294 | 244 |
| C4 Payments and finance | 4 | 26 | 30 | 28 | 32 | 2 | C3 | 9 | 9 |
| C6 Governance and elections | 3 | 26 | 29 | 29 | 32 | 3 | C3 | 181 | 160 |
| C10 Networking, forum and messaging | 3 | 26 | 29 | 29 | 32 | 3 | C3 | 25 | 25 |
| C9 Careers and job board | 2 | 26 | 28 | 30 | 32 | 4 | C3 | 2 | 1 |
| C7 Content and communication | 4 | 19 | 23 | 28 | 32 | 9 | C2 | 35 | 20 |
| C16 Deployment and operations | 8 | 53 | 61 | 66 | 74 | 13 | C13 | 10 | 10 |
| C11 Configuration and white-label | 4 | 14 | 18 | 28 | 32 | 14 | C1 | 74 | 64 |
| C12 Security and hardening | 4 | 19 | 23 | 49 | 53 | 30 | C2 | 64 | 55 |
| C14 Mobile client | 13 | 30 | 43 | 61 | 74 | 31 | C3, C4, C5 | 42 | 37 |
| C18 Ad-hoc reporting | 1 | 30 | 31 | 94 | 95 | 64 | C3, C4 | 5 | 0 |

*Source: count run 21 December 2026, against the tracker and the record of code changes as it stood that day. Effort is apportioned days with recorded code changes. ES/EF/LS/LF are in working days
from the first code change. "Tracker tasks" counts the numbered items in the component's tracker areas,
and "Done" the ones closed. C18 is planned work with no code change yet, so its effort is a stated
one-day placeholder in the network, not a measurement.*

Two things stand out reading it this way rather than in sequence. Float correlates with how self-
contained a component is: C12, among the widest of the built components, and C11 are both cross-cutting concerns that every other component depends on without depending on
their timing, a security check or a white-label default can be added on any day and still be in place
when the component that needs it ships. C18 has the widest float of all only because nothing has been
built for it yet. And float does not correlate with the work raised: C12 has the second-widest float of any
built component (30 days, behind only the mobile client) and 64 tracker tasks, more than all but six others, which is the hammock pattern of
§11.3 stated as a number rather than an observation.

### 11.3.2 Crashing analysis

Classical crashing shortens a critical path by adding a resource to a task on it, trading cost for
time. That lever does not exist here: the critical path runs through C1, C2, C3, C5, C8, C13, C15 and
C17 in series, and every one of them had exactly one available resource, the same person, throughout
the project. Assigning a second developer to compress C13 or C15 was never an option, so this section
reports the honest result rather than a crashing table that would only formalise something that could
not happen: nothing on the critical path was crashed, because nothing could be.

What did shorten the delivered schedule against what a from-scratch build would have taken is
recorded elsewhere in this chapter and in §3.6, not here; reuse (§11.5) and scope deferral into the
Won't-have set of the MoSCoW negotiation of §3.6 did the work that adding a resource would have
done on a team with one to add. Deferring a requirement removes it from the network rather than
compressing it, which is a different mechanism from crashing and is named as such.

## 11.4 Effort Estimation

Function points are counted here from the delivered system rather than from a specification written
in advance, because no function-point count was made before the code existed. That makes this a size
measurement of what was built, not an independent estimate of what it should have cost, a distinction
§11.4.2 returns to.

`GHCAA.API/Controllers` carries 432 endpoint attributes across 50 controller files
(`grep -rhoE '\[(HttpGet|HttpPost|HttpPut|HttpDelete|HttpPatch)' GHCAA.API/Controllers --include=*.cs`,
21 December 2026): 183 `HttpGet`, 180 `HttpPost`, 31 `HttpPut`, 32 `HttpDelete`, 6 `HttpPatch`. IFPUG
counts external inputs (EI), outputs (EO) and inquiries (EQ) separately by whether a transaction
changes stored data, derives new data or only retrieves it, which needs reading each endpoint's body
to classify. That was not done here in this pass; instead every data-modifying verb (POST, PUT,
PATCH, DELETE; 249 endpoints) is counted as an EI, and every GET (183 endpoints) as an EQ, treating
none as a distinct EO. That is a simplification, stated as one: it undercounts wherever a GET performs
a real calculation rather than a plain lookup, and it is the reason this section's function-point
total is a lower bound on the standard method's own count, not the count itself.

`ApplicationDbContext.cs` declares 93 `DbSet<>` properties (`grep -c "public DbSet<"
GHCAA.Infrastructure/Data/ApplicationDbContext.cs`), each an internal logical file (ILF). The system integrates seven external interfaces (EIF). Four are payment gateways: Bkash, DGePay, Nagad and SSLCommerz, confirmed in `GHCAA.Infrastructure/Gateways/`. One is an SMS gateway (`GreenwebSmsService.cs`) and one is an email gateway (`GmailEmailService.cs`). The seventh is social sign-in, counted as one EIF for both providers it covers (`GoogleLoginAsync` and `FacebookLoginAsync` in `AuthService.cs`). Both are read through the one `SocialAuthConfigs` abstraction, and neither adds a distinct interface contract. Table 11.2 turns these four counts into an unadjusted function-point total.

### Table 11.2 — Unadjusted function-point count

| Element type | Count | IFPUG average weight | Function points |
| --- | --- | --- | --- |
| External input (EI) | 249 | 4 | 996 |
| External inquiry (EQ) | 183 | 4 | 732 |
| Internal logical file (ILF) | 93 | 10 | 930 |
| External interface file (EIF) | 7 | 7 | 49 |
| **Unadjusted function points (UFP)** | | | **2,707** |

No external output (EO) is counted, for the reason stated above. Every weight used is IFPUG's
"average" complexity band rather than a low or high band assigned per element, because assigning
complexity correctly needs the file and data-element counts (FTR, DET) that a full IFPUG count reads
off each transaction and file; work this pass did not do. That is a second simplification on top of
the first, and it pulls the total in the same direction: toward understating it.

The technical complexity factor is judged rather than measured; Pressman and Maxim's fourteen general
system characteristics are properties of the whole system, not counts a grep can produce, so each is
rated 0 (not present) to 5 (essential) by the author, against the delivered system as built. Table 11.3
lists all fourteen ratings and the total degree of influence they sum to.

### Table 11.3 — General system characteristics and technical complexity factor

| # | Characteristic | Rating (0–5) | Basis |
| --- | --- | --- | --- |
| 1 | Data communications | 4 | Every client, web and mobile, talks to the API over HTTP only |
| 2 | Distributed data processing | 2 | One API process, one database; no distributed processing tier |
| 3 | Performance | 3 | No published SLA; ordinary interactive response expected throughout |
| 4 | Heavily used configuration | 3 | One hosting target (Render) with Postgres and SQLite both supported |
| 5 | Transaction rate | 2 | One association's membership, not a high-volume consumer system |
| 6 | Online data entry | 5 | Almost all data entry, member and admin, is through a form |
| 7 | End-user efficiency | 4 | Search, filters, breadcrumbs and a shared control set across screens |
| 8 | Online update | 4 | Most entities are updatable online, not batch-loaded |
| 9 | Complex processing | 3 | Election counting, payment reconciliation and access rules; not scientific computation |
| 10 | Reusability | 4 | A shared component and design-token library was built explicitly for reuse (§11.5) |
| 11 | Ease of installation | 3 | One documented deploy path; no installer or multi-environment rollout |
| 12 | Ease of operation | 3 | Administration console exists, but payment verification is still manual |
| 13 | Multiple sites | 1 | One deployed instance for one organisation; white-label config exists but is not live multi-tenant |
| 14 | Facilitate change | 4 | Organisation settings and provider adapters are configuration-driven |
| | **Total degree of influence (TDI)** | **45** | |

VAF = 0.65 + 0.01 × TDI = 0.65 + 0.45 = 1.10. Adjusted function points, AFP = UFP × VAF = 2,707 ×
1.10 ≈ 2,978.

Converting 2,978 AFP into an effort or cost figure needs a productivity factor (hours per function
point for a comparable system and process) and this project has no independent source for one: it is
a team of one working from a personal component library, which is not the population any published
productivity table describes. No effort or cost figure is derived from the count above. **COCOMO II is not attempted for the same
reason, at one remove further out**: its five scale factors and seventeen effort multipliers are
calibrated against team-based historical projects, and applying them to a process with one person and
no comparable calibration data would produce a number with the appearance of rigour and none of its
substance.

### 11.4.1 Two estimates compared

Table 11.1 carries two estimates of each component's size side by side: its effort in apportioned
days with recorded code changes, and the number of tracker tasks raised against it. If tasks were a steady unit of work the
two would rise together. They do not. Across the sixteen components with code changes and more than a
handful of tasks, tasks per effort-day run from about 1 to 60. Governance and elections (C6, 181 tasks
on three days of effort), configuration (C11, 74 on four), authentication (C2, 67 on five), standards
and the dissertation (C17, 294 on twenty-one) and security (C12, 64 on four) look heavy by task count,
because the tracker holds many small items there. Persistence (C1, 23 tasks on fourteen days), events (C5,
6 on four), deployment (C16, 10 on eight), payments (C4, 9 on four) and the mobile client (C14, 42 on
thirteen) look heavy by effort, because a handful of items each took days. C9 (two tasks) is too small to
read and C18 has no code change.

Task granularity varies by more than an order of magnitude between components, so any estimate built
on task counts inherits that noise. That is the result of the comparison, and it is a stronger one than
either estimate gives alone: neither column can be converted into the other with a single rate.

### 11.4.2 The estimate against the actual

The function-point count above (2,707 unadjusted, 2,978 adjusted) is a size figure: it describes how
large the delivered system is by a standard method, counted from what actually exists. §11.1 and
§11.5 report a different kind of figure: 252 days of effort the record can evidence, and 538 days the
same work would represent built without this project's particular reuse. These are not directly
comparable without the missing productivity factor named in §11.4, so no over-prediction ratio is
computed here; one that could be, given only a placeholder rate, would be a fabricated number wearing
a real one's shape, which is exactly what this chapter's sourcing rule exists to prevent.

What can be said without that missing rate is qualitative and still worth stating: a function-point
count assumes a team-shaped cost structure (coordination overhead, a separate test or quality role,
specification written before code) that this project did not have. Wherever that structure is
assumed but absent, a size count converted through a team-calibrated productivity table would read as
larger, in effort terms, than what one person actually spent building it. The direction of that gap is
known; its size, honestly, is not, until a defensible productivity factor for this kind of project is
found.

## 11.5 How the Implementation Time Was Optimised

A reader who reaches this point already has the scale: one unpaid maintainer, over ten months, a
system of 432 endpoints, 93 entities, two clients and (§9's own count, cross-referenced there) several hundred
automated tests. The honest answer to how that got built is not that the work was small; §11.4 puts
its unadjusted size at 2,707 function points. It is that four things compounded: what the framework
generated rather than a person writing it, what the project's own screens reused from each other, what
the author's earlier projects supplied intact, and what tooling drafted for review rather than for
authorship. This section prices each of the four instead of asserting that they mattered.

### 11.5.1 Sizing the delivered code

The delivered source is counted by kind. It excludes generated migrations and the dissertation's own build scripts. It applies a production rate per kind, not one blended rate, because a line of Dart and a line of stylesheet are not produced at the same speed. The rates are: backend C# at 12 lines an hour, web TypeScript, templates and stylesheets at 25, Dart at 18, and automated tests at 20.
Table 11.4 gives the resulting hours by kind and their sum.

### Table 11.4 — Delivered size by kind, at a stated production rate

| Kind | Lines | Rate (lines/hour) | Hours |
| --- | --- | --- | --- |
| Backend C# (excluding generated migrations) | 42,693 | 12 | 3,558 |
| Web client: TypeScript, templates, stylesheets | 74,490 | 25 | 2,980 |
| Mobile client: Dart | 35,766 | 18 | 1,987 |
| Automated tests | 39,066 | 20 | 1,953 |
| **Total** | **192,015** | | **10,478** |

*Source: count run 21 December 2026, against the working tree that day.*

10,478 hours, at eight hours a working day, is 1,310 working days; what this codebase would cost built conventionally, one line at a time, with no reduction for
anything reused, generated or assisted. That figure is the baseline the rest of this section reduces,
not a claim about how the project actually ran.

### 11.5.2 The four reductions, each with its evidence

Four multiplicative reductions apply to the 1,310-day baseline, and they are stated in decreasing order
of how directly each is evidenced rather than in the order they act during a build.

**Reuse from the author's own earlier projects, ×0.86 (measured, not judged.** The tree is totalled for five
carried-over modules against the tree: authentication, OTP, tokens and the middleware pipeline (2,067
lines); payment-gateway adapters (1,024); file handling, validation and storage (226); the front-end
grid, shared controls, core services and layouts (26,683); and the design-token stylesheet (3,960)) 33,960 of 192,015 lines, 17.7% of the codebase. At roughly 78% of each module carried over intact from
the author's 2024 projects rather than rewritten for this one, that is about 13.7% of the total build
effectively already paid for, which is where the 0.86 factor comes from directly rather than by
judgement.

**Framework scaffolding and code generation, ×0.80.** ASP.NET Core's Entity Framework tooling, model
binding and dependency injection, and Angular's CLI-generated component and module boilerplate,
produce working code from a declaration rather than from typed lines; this factor is judged, not
measured line by line, but it is a conservative one against a codebase where the scaffolded proportion
is visibly large: 62 service interfaces and their EF-backed implementations, 93 entities each with a
generated migration, and every Angular component's routing and module wiring.

**Reuse of shared components within the project, ×0.85.** A screen built from an existing shared
control (`app-page-header`, `app-search-bar`, `app-breadcrumb`, and the design-token system that backs
all of them) costs less than one built from raw markup, because the control was priced once, in the
line count above, and used again on dozens of screens without being priced again.

**AI-assisted and rapid-development tooling, ×0.70.** A draft generated by an assistant still needs
review, correction and, where it changes behaviour, a test; none of that time is removed by this
factor, which is why it is the smallest reduction of the four rather than the largest.

The four multiply rather than add, because they are not competing for the same effort: a screen built
from an existing control, scaffolded by the framework and finished with assistant help is cheaper than
any one of the three would make it alone, and the arithmetic has to say so.

### 11.5.3 The result and its sensitivity

0.80 × 0.85 × 0.86 × 0.70 ≈ 0.41. Applied to the 1,310-day baseline, that is 538 working days; what the
delivered codebase represents as reuse-adjusted effort. Against the 252 days the code-change and tracker
record can actually evidence (§11.1), the ratio is 2.1×: for every day the record can prove, the
delivered system represents a little over two days of conventionally-built equivalent. Both
figures answer different questions and neither replaces the other, the 538-day figure is what the
system represents as work if none of it had been reused or generated; the 252-day figure is a lower
bound on what actually happened, because reading, debugging and design leave no recorded change to count.

The two factors that carry most of the 0.41 differ in kind, and the difference matters to how much the
result should be trusted. Prior-project reuse (×0.86) is measured from the tree, line by line; the
other three are judged. Of those, the tooling factor (×0.70) is the least certain, because "AI-assisted
and rapid development tooling" was not logged as a separate activity at the time; it is a retrospective
estimate of how much of the drafted code needed only review rather than composition. Moving that one
factor from 0.70 to a less generous 0.85 would move the reuse-adjusted total from 538 to about 653
working days; the conclusion that reuse and generation, not raw effort, explain the delivered scope
would still hold, but the specific multiplier should be read as the least firm number in this chain.

With 25 working days still outstanding (§11.6 and the "still to do" projection below), the completed
project's reuse-adjusted total is about 563 working days, and its evidenced total about 277.

### 11.5.4 What this cost

Reuse buys speed and spends independence, and the largest single input behind the ×0.87 factor is a
person, not a technique: the author's own 2024 codebases, which an association with no development
budget cannot commission and cannot hire in the way a client with a budget could commission a
contractor's reusable library. That dependency does not appear in a line count.

Three concrete costs sit behind the reduction figures rather than under them. The generated migration
corpus is large enough on disk that the Render build has run out of memory during a deploy (§11.7's
mitigation for that is operational, not architectural). The carried-over payment-gateway adapters
brought a model shaped around a personal 2024 project's payment flows, not around GHCAA's own
committee-approval workflow, which is part of why §6's gateway abstraction layer exists; to fit an
inherited adapter to a process it was not written for. And assistant-drafted code is not free at the
×0.70 factor; it is priced at 70% of nominal specifically because the other 30% still has to be spent
reading, correcting and, where behaviour changed, testing it. This section reports the trade, not only
the saving it produced.

## 11.6 Progress Tracking and Earned Value

No weekly earned-value record was kept while this project ran, and this section does not pretend one
was. BCWS, BCWP, BAC and ACWP are conventionally sampled on a calendar cadence against a resourced
plan; this project had no resourced plan to sample against; §11.1 already establishes that most of
the work did not exist as a plan before it was done.

What can be reconstructed, honestly labelled as a reconstruction rather than a contemporaneous record,
is a single end-of-project snapshot rather than a time series. Take the reuse-adjusted total for the finished project, 563 working days (§11.5.3), as a proxy for budget at completion (BAC). Take the 277 evidenced working days at completion as a proxy for budgeted cost of work performed (BCWP) against the same total scope. The completion ratio is 277/563, about 49%, as of 21 December 2026. A little under half of the reuse-adjusted work has code or document evidence behind it so far. The rest is what §11.4 and the "still to do" projection below still owe.

SPI and CPI both need a time-phased baseline (planned value against a schedule, actual cost against a
calendar) that this project did not record, so neither is computed. Stating a single-point completion
ratio and declining to manufacture a schedule-performance index from data that cannot support one is
the position this chapter takes throughout: a number not sourced from a real record is a placeholder,
not an estimate dressed as one.

## 11.7 Team Structure and Responsibilities

One person held every role the four P's of §11.0 assign to separate people: developer, tester,
reviewer, release manager and, for the elicitation of §4.6, the interviewer of the ten participants he
also built the system for. That has one structural cost. Nobody reviewed a change before it shipped except the person who wrote it. Nobody but that same person decided whether a payment rule was correct and then wrote the test that checked it. §4.7's RMMM table already lists this as its first risk, "single maintainer unavailable for an extended period", and §11.9 reports it with a risk-exposure score and not only a description.

The mitigation actually used was mechanical, because there was no second person to share the risk. The tracker recorded every change as a numbered, dated item before it counted as done. The automated test suite (§9) stood in for an independent reviewer. It failed when a change broke something the tracker had already promised was fixed. Neither
replaces a second pair of eyes on a design decision before it is made; §12.9 treats that gap as a
validity threat to the project's own self-assessment, not only to the software, since a claim this
report makes about its own numbers is subject to the same absence of independent review as the code.

## 11.8 Configuration and Change Management in Practice

There was no change-control board, no separate configuration-management tool, and no ticketing system
distinct from the tracker. There was one tracker, split for length into two files on 15 September 2026: one holds open work packages and the other holds closed ones. Together they run to 11,139 lines as of 21 December 2026. The one tracker served as the project plan (the P1–P5 pre-development items and the planned work packages of §11.1), the change log (every item that arrived reactively, 1,058 of 1,304 tasks in §11.1), the defect log (the 131 tasks classified as defects) and the decision record. A work package that changes direction says why in its own entry, not in a separate minute.

That single file did the configuration-management job a formal board would have done in three
respects a reader can check directly. Every change is numbered and traceable to the code changes that
closed it, because a work package's tasks stay open until the code and its test both exist. Every
change is dated, which is what let each one be classified as planned or reactive in §11.1 without
asking anyone to remember which it was. And nothing was silently dropped: an item that is no longer
wanted is marked `ONHOLD` with a reason in place, rather than deleted, so the record of a decision not
to do something survives as well as the record of what was done. What this arrangement could not do,
because it needed a second person and never had one, is catch a decision that seemed sound to the one
person who made it and reviewed it, the same gap §11.7 already names.

## 11.9 Risk Monitoring Record

Table 4.2 in §4.7 lists eight risks by category, probability, impact, mitigation, monitoring signal and
outcome, in Pressman and Maxim's qualitative form. This section adds a numeric risk exposure to the
same eight rows, RE = P × C, so they can be ranked rather than only read. Pressman's probability and impact bands are the qualitative Low, Medium and High of Table 4.2. Converting each to a number needs a scale, and none was fixed when the risks were logged. The mapping used here (Low = 1, Medium = 3, High = 5 on each axis) is a convention the author adopted now, for this table. It is not a measurement recovered from the project record. Table 11.5 applies it to all eight risks and ranks
them by the resulting exposure.

### Table 11.5 — Risk exposure, computed from Table 4.2

| Risk | P | C | RE = P × C | Outcome |
| --- | --- | --- | --- | --- |
| Date format inconsistency between display and wire format | 5 (High) | 5 (High) | 25 | Closed and test-pinned, 2026-08-22 |
| `EnsureCreated()` no-op leaving seeded data and schema stale | 5 (High) | 5 (High) | 25 | Closed twice, §6.5.6 |
| Single maintainer unavailable for an extended period | 3 (Medium) | 5 (High) | 15 | Open; mitigated, not eliminated |
| Payment amount not verified against the originating record | 3 (Medium) | 5 (High) | 15 | Closed, Phase 2 |
| Administrative action attributed to a hardcoded identifier | 3 (Medium) | 5 (High) | 15 | Closed, Phase 2 |
| Event capacity exceeded under concurrent registration | 3 (Medium) | 3 (Medium) | 9 | Closed, Phase 1 |
| Manual payment verification backlog exceeding officer capacity | 3 (Medium) | 3 (Medium) | 9 | Open; monitored, §12.4 |
| Volunteer officer turnover losing institutional knowledge | 3 (Medium) | 3 (Medium) | 9 | Open; structural mitigation only |

The two highest-exposure risks, both scored 25, are the same two §4.7 already names as the ones that
went on to happen. That is not a coincidence the RE column manufactures; both were rated High on
probability at the time, before either materialised, because each concerned a mechanism (a format
crossing a client boundary, a startup no-op) the project had already seen behave unreliably elsewhere.
The numeric score adds a ranking on top of a judgement §4.7 had already made correctly.

**Risk information sheet; single maintainer unavailable for an extended period.**
Risk ID: matches Table 4.2, row 1. Category: project. Probability: Medium. Impact: High. RE: 15.
Context: every role in §11.0's four P's is held by one person, and §11.7 states the resulting gap
plainly; no independent review exists for any decision this project made. Mitigation in place: a
documentation corpus (the project map, the tracker, the architecture notes, and this dissertation
itself) written so that a successor could orient without the author present, rather than a second
developer, which the project's resourcing does not support. Monitoring signal: elapsed time since the
last recorded code change; a gap large enough to be visible in that record would itself be the indicator this risk had
materialised. Current status: open. This is the one risk in the table with no closing action available; it is a property of the project's staffing, not a defect a code change can fix, and it is reported as open
for that reason rather than left off the record because it cannot be closed.

## 11.10 Quality Assurance Activities Performed

Pressman's 40-20-40 allocation splits effort roughly evenly between up-front analysis and design,
construction, and validation. This project's measured effort (§11.5.1's hour breakdown) does not match it. Of the 10,478 nominal hours the delivered code represents, 1,953 are attributed to automated tests. That is about 19% of the total, well under the 40% the model prescribes for validation. The rest is split across backend, web and mobile construction, with no separate analysis and design phase at all, because §4.4 already shows that this project ran incrementally and not in Pressman's staged form.

That gap is reported rather than explained away. A single maintainer with no separate QA role has to choose where review time goes. The record shows it went mostly into fixing what testing found, not into writing more tests. §11.1 shows 131 tasks classified as defects and 377 as review findings. Both arrived after code existed to find something wrong with. That is a retrospective form of quality assurance, not the 40% up-front and 40% back-end split Pressman's model assumes a resourced team can afford.

Defect removal efficiency, DRE = E / (E + D), can be computed from two evidenced counts rather than
estimated. E, defects and issues found before delivery: the 5 specification defects of Table 3.4 (§4.7's
U3) plus the 15 tracker items raised by the September 2026 architecture and engineering audit
(82.14–82.28), 20 in total. D, defects found in production after delivery: the 2 confirmed, dated
deployment incidents of §4.7's U5 (the `MigrationBootstrapper` legacy-database incident of 27 August
2026, and the stale-chunk-caching and `AuthService` NG0200 incidents of 28 August 2026, counted as one
dated incident each per the corrected figure in §4.7). DRE = 20 / (20 + 2) ≈ 0.91.

Ninety-one per cent is a plausible figure for a system this size, but it rests on a review process
and a production-incident record that were both run by the one person who also wrote the code; the
same independent-review gap §11.7 names, applied here to the number that is supposed to measure how
well defects were caught. Mean time to correction, MTTC, is what QAS-06 already measures (§3, quality
attribute scenarios); its value is not restated here because §9.12, where it is measured against the
delivered test suite, has not yet been written; this section names what QAS-06 measures rather than
quoting a figure that does not yet exist.

## 11.11 Lessons in Project Management

Three things this project would do differently, stated plainly rather than as a list of virtues.

First, the tracker should have separated the plan from the change log from the start, even while both lived in the same file. §11.1 and §11.8 show that most of the tracker's 1,304 tasks arrived reactively. Nothing in the file's structure tells a planned work package from one raised by a defect, except the prose in its own heading. That is why each one had to be classified by pattern-matching its wording, not by a field recorded at the time.

Second, a single maintainer needs the mechanical checks §11.7 describes (the tracker and the test
suite) more than a resourced team does, not less, because they are the only substitute available for
a second person's review. Where those checks were thin (before Chapter 9's test suite reached its
current size, and before the seeding and migration bugs of §4.7's RMMM table were caught), the record
shows the cost directly: two production incidents, both from mechanisms nothing was checking.

Third, effort estimation for a project like this one should be stated in the terms §11.4 and §11.5
actually use (a measured baseline size, named reduction factors with their evidence class stated, and
an honest gap where a figure cannot be sourced) rather than in a single number presented as if it
came from a method built for a resourced team. The function-point count of §11.4 is useful as a size
measurement precisely because it does not claim to be an effort prediction it cannot support.

## 11.12 Summary

This chapter counted the same project five different ways and did not let the counts agree by
force. The critical path is 95 working days; 131 are evidenced by a code change; 315 elapsed on the
calendar between the first and the last. The delivered codebase, priced at conventional rates with no
reduction, represents 1,310 working days; four reductions, three of them judged and one measured, bring
that to 538; the record can evidence 252. Eighty-one per cent of the tracker's 1,304 tasks arrived
after the work they belong to had already started. A function-point count of the delivered system,
simplified and stated as such, comes to 2,707 unadjusted points, and could not be converted to an
effort or cost figure without a productivity rate this project has no defensible source for; recorded
here as an open gap rather than filled with an invented one. Defect removal efficiency, from an
evidenced 20 pre-delivery findings against 2 post-delivery incidents, is about 0.91, computed by a
process with no independent reviewer to check it. None of these figures individually proves the
project was run well or badly; together, sourced and dated, they are what the plan-against-outcome
question this chapter set out to answer actually looks like for one person building this system in
a little over ten months.

## Figures and Tables

Tables 11.1 through 11.5 are made and appear above, each generated from a command run against the
tree or drawn directly from the counts, cited where it stands. The chapter's
Mermaid diagrams (the seventeen per-component activity diagrams for the components with code changes and the chapter-level dependency,
WBS, arrival-profile, float-distribution, estimate-comparison and reduction-waterfall charts the
outline lists) are outside this chapter's scope and are not drawn here.

