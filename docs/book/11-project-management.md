# Chapter 11 — Project Management

This chapter reports how the project ran against its plan. Every figure is counted from the code or
the work tracker, or is labelled as a judgement.

## 11.0 The Four P's Applied

Pressman and Maxim organise project management around people, product, process and project [44].

**People.** One person held every role from requirements to deployment. They brought about two
decades of professional experience and a personal library of 2024 projects on the same technologies.
Section 11.5, on how the time was reduced, finds that 17.7% of this codebase came from that library. This,
not a larger team, is why the schedule held.

**Product.** One API, one web client and one mobile client serve one alumni association. Section 6.1 gives
the design goals and Section 11.4 the size.

**Process.** Section 4.4 argues for the incremental, test-gated process. Section 11.1 shows how much unplanned work
it had to absorb.

**Project.** One artefact, the work tracker, was the plan, the change log and the defect log. Section 11.8
reports what that cost and what it caught.

Pressman's four team paradigms (closed, random, open and synchronous) are ways of dividing work
between people. With one person there is nothing to divide, so none of them describes this project.

## 11.1 Process Model in Practice and its Deviations from Plan

A count on 30 December 2026 sorted the tracker's 101 work packages and 1,306 tasks by how each
arrived. Of the work packages, 31 (31%) were planned. The other 70 (69%) were not: 43 came from
stakeholder feedback, 16 from defects and 11 from the reviews of Section 3.8 or the September 2026
architecture audit. By task the unplanned share is larger. 1,058 of 1,306 tasks (81%) arrived after
the work they belong to had started: 550 (42%) as feedback, 377 (29%) as review findings and 131
(10%) as defects. Most defects closed in one or two tasks, while a few review sessions each raised
dozens.

A work breakdown drawn before the first line of code would have covered less than a quarter of what
the project went on to do. In an incremental process, feedback and defects appear only once the
system is in use. Section 11.3 therefore builds its network afterwards, from the components the finished
codebase has.

## 11.2 Work Breakdown Structure

The book counts the project in five units:

- **Code change.** One recorded change to the code. Several usually close one task.
- **Tracker task.** One numbered line in the tracker, with a state and a priority. It is the
  smallest unit planned and closed.
- **Work package.** A numbered heading that groups the tasks of one initiative. It closes when all
  of them do.
- **Activity.** One of eighteen components, C1 to C18, each a group of source folders tied to the
  work packages that produced it. Activities exist only for the schedule and effort figures here.
- **Feature.** A capability as a user would describe it, such as digital identity cards. A feature
  may span several work packages, and a work package may deliver part of one.

The work falls into five streams. Three rest on the record of changes: the eighteen code components,
the eight documentation deliverables, and the work packages of the tracker. The fourth is the research
and design done before the first code change, thirty working days placed in the order the work had to
happen. It is a reconstruction, because no diary was kept. The fifth is work whose length is
calculated from a stated rate, such as the review sessions.

The components and the tracker are the same work read two ways. A build check fails if a component
has no tracker area, or has files but no recorded change, which keeps the two from drifting apart.

## 11.3 Scheduling, Task Network and Critical Path

The network is an activity-on-node diagram over the eighteen components. It is retrospective: each
component's effort comes from its own recorded changes, so there is no earlier estimate to compare it
with.

The critical path is C1 (persistence and migrations) → C2 (authentication and access) → C3 (registry
and membership) → C5 (events) → C8 (gallery) → C13 (web client) → C15 (quality and testing) → C17
(standards, documents and dissertation), 99 working days in all. The project has recorded code
changes on 135 working days, and 321 calendar days separate the first, on 9 February 2026, from the
last, on 27 December. The three numbers differ for different reasons. The step from 99 to 135 is work
on components that could run in parallel, which one person cannot do at the same moment. The step
from 135 to 321 is availability, because a volunteer project fits around a full-time job.

Effort is not the same as time on the calendar. Persistence took fourteen days of effort, yet its
last change came more than ten months after its first. Security and hardening (C12) took four days of
effort but stayed open for 219 working days, and configuration (C11) took four over 203. Pressman
calls such work a hammock activity. A new endpoint needs an access check and a new setting needs a
default, so both were returned to as other components changed.

### 11.3.1 CPM summary ordered by float

Table 11.1 lists the components by float. The eight at zero are the critical path.

### Table 11.1 — Component activity list, CPM summary ordered by float

| Component | Effort (days) | ES | EF | LS | LF | Float | Predecessors | Tracker tasks | Done |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| C1 Persistence and migrations | 14 | 0 | 14 | 0 | 14 | 0 | — | 23 | 21 |
| C2 Authentication and access | 5 | 14 | 19 | 14 | 19 | 0 | C1 | 67 | 67 |
| C3 Registry and membership | 8 | 19 | 27 | 19 | 27 | 0 | C1, C2 | 36 | 33 |
| C5 Events and attendance | 4 | 27 | 31 | 27 | 31 | 0 | C3 | 6 | 6 |
| C8 Gallery and albums | 2 | 31 | 33 | 31 | 33 | 0 | C5 | 29 | 27 |
| C13 Web client | 22 | 33 | 55 | 33 | 55 | 0 | C3–C11 | 157 | 151 |
| C15 Quality and testing | 21 | 55 | 76 | 55 | 76 | 0 | C12, C13 | 67 | 64 |
| C17 Standards, docs and dissertation | 23 | 76 | 99 | 76 | 99 | 0 | C15, C16, C14 | 294 | 244 |
| C4 Payments and finance | 4 | 27 | 31 | 29 | 33 | 2 | C3 | 9 | 9 |
| C6 Governance and elections | 3 | 27 | 30 | 30 | 33 | 3 | C3 | 181 | 160 |
| C10 Networking, forum and messaging | 3 | 27 | 30 | 30 | 33 | 3 | C3 | 25 | 25 |
| C9 Careers and job board | 2 | 27 | 29 | 31 | 33 | 4 | C3 | 2 | 1 |
| C7 Content and communication | 4 | 19 | 23 | 29 | 33 | 10 | C2 | 35 | 20 |
| C16 Deployment and operations | 8 | 55 | 63 | 68 | 76 | 13 | C13 | 10 | 10 |
| C11 Configuration and white-label | 4 | 14 | 18 | 29 | 33 | 15 | C1 | 74 | 65 |
| C12 Security and hardening | 4 | 19 | 23 | 51 | 55 | 32 | C2 | 66 | 55 |
| C14 Mobile client | 13 | 31 | 44 | 63 | 76 | 32 | C3, C4, C5 | 42 | 37 |
| C18 Ad-hoc reporting | 1 | 31 | 32 | 98 | 99 | 67 | C3, C4 | 5 | 0 |

*Source: count of 30 December 2026. Effort is days with recorded code changes, shared among the
components changed that day and rounded up. ES, EF, LS and LF are the early and late start and
finish, in working days from the first code change. C18 is planned work with no code yet, and its one day is a placeholder.*

Float follows how self-contained a component is. Security and configuration support every other
component but do not depend on their timing. Float does not follow the amount of work raised:
security has the widest float of any built component, equal to the mobile client, and 66 tasks, more
than all but six others.

### 11.3.2 Crashing analysis

Crashing shortens a critical path by adding a person to a task on it. Every task here had one person
throughout, so nothing could be crashed and nothing was. Two other things shortened the schedule:
reuse, which Section 11.5 measures, and moving requirements to the Won't-have set of Section 3.6. The second
removes work from the network. It does not compress it.

## 11.4 Effort Estimation

Function points were counted from the delivered system, because no count was made before the code
existed. The result measures size. It is not an independent estimate of cost.

On 21 December 2026 the API had 432 endpoints: 183 that read and 249 that change data. Each of the
249 is counted as an external input and each of the 183 as an external inquiry. None is counted as an
external output, which undercounts any read that performs a real calculation. The 93 entity sets are
the internal files. There are seven external interfaces: four payment gateways (bKash, DGePay, Nagad
and SSLCommerz), one SMS gateway, one email gateway, and social sign-in, which is counted once for its
two providers. Table 11.2 gives the count.

### Table 11.2 — Unadjusted function-point count

| Element type | Count | IFPUG average weight | Function points |
| --- | --- | --- | --- |
| External input (EI) | 249 | 4 | 996 |
| External inquiry (EQ) | 183 | 4 | 732 |
| Internal logical file (ILF) | 93 | 10 | 930 |
| External interface file (EIF) | 7 | 7 | 49 |
| **Unadjusted function points (UFP)** | | | **2,707** |

Every weight in Table 11.2 is IFPUG's average. Setting a low or high band for each element needs a
count of the data fields it touches, which was not done. The total is therefore a simplified count
and may differ from a full one.

Table 11.3 rates the fourteen general system characteristics from 0 (absent) to 5 (essential). The
ratings are the author's judgement of the system as built.

### Table 11.3 — General system characteristics and technical complexity factor

| # | Characteristic | Rating (0–5) | Basis |
| --- | --- | --- | --- |
| 1 | Data communications | 4 | Every client, web and mobile, talks to the API over HTTP only |
| 2 | Distributed data processing | 2 | One API process, one database; no distributed processing tier |
| 3 | Performance | 3 | No published SLA; ordinary interactive response expected throughout |
| 4 | Heavily used configuration | 3 | One hosting target with shared CPU and memory (Render) |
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

Turning 2,978 points into effort or cost needs a productivity rate for a comparable team, and this
project has no independent source for one. No figure is derived. COCOMO II is not attempted for the
same reason: its scale factors and effort multipliers were calibrated on team projects.

### 11.4.1 Two estimates compared

Table 11.1 holds two views of each component's size: days of effort and number of tasks. If tasks
were a steady unit of work the two would rise together. They do not. Leaving out C9 and C18, which
are too small to read, a day of effort covers from about one task to sixty. Governance and
elections (181 tasks in three days) looks heavy by tasks. Persistence (23 tasks in fourteen days)
looks heavy by effort. No single rate converts one column into the other, so an estimate built on
task counts would inherit that noise.

### 11.4.2 The estimate against the actual

The record can evidence 260 days of effort: 135 days with code changes, 91 with document changes, 30
of earlier research and design, and 4 for the review sessions and stakeholder discussions. The last
two are stated, not recorded. The figure is a lower bound, because reading, debugging and thinking
leave no recorded change.

The function-point count cannot be compared with those 260 days without the missing productivity
rate, so no ratio is given. The direction of the gap can be stated. A rate taken from team projects
includes coordination, a separate test role and a specification written before the code. This
project had none of those, so such a rate would give more effort than one person spent.

## 11.5 How the Implementation Time Was Optimised

One unpaid maintainer built this system in a little over ten months. The system is not small. Four
things reduced the work: code the framework generated, components shared between screens, code carried
over from earlier projects, and drafts produced by tools. This section puts a number on each.

### 11.5.1 Sizing the delivered code

The delivered source is counted by kind, leaving out generated migrations and the scripts that build
this book. Each kind has its own production rate, because a line of Dart and a line of stylesheet do
not take the same time. The rates are the author's judgement. Table 11.4 gives the hours.

### Table 11.4 — Delivered size by kind, at a stated production rate

| Kind | Lines | Rate (lines/hour) | Hours |
| --- | --- | --- | --- |
| Backend C# (excluding generated migrations) | 42,693 | 12 | 3,558 |
| Web client: TypeScript, templates, stylesheets | 74,490 | 25 | 2,980 |
| Mobile client: Dart | 35,766 | 18 | 1,987 |
| Automated tests | 39,066 | 20 | 1,953 |
| **Total** | **192,015** | | **10,478** |

*Source: count of 21 December 2026.*

At eight hours a day, 10,478 hours is 1,310 working days. That is what the codebase would cost if
every line were written by hand. It does not describe how the project ran.

### 11.5.2 The four reductions, each with its evidence

**Reuse from earlier projects, ×0.86, measured.** Five groups of modules were carried over:
authentication, one-time codes, tokens and middleware (2,067 lines); payment-gateway adapters
(1,024); file handling (226); the web client's grid, shared controls, core services and layouts
(26,683); and the design-token stylesheet (3,960). Together they are 33,960 of 192,015 lines, 17.7%.
About 78% of each came over unchanged, which is close to 14% of the whole build. The line count is
measured. The 78% is an estimate.

**Framework scaffolding and code generation, ×0.80, judged.** The framework tools generate
migrations, bind requests to models and wire services together, and the Angular tools generate the
shell of each component.

**Shared components within the project, ×0.85, judged.** A screen built from the shared page header,
search bar and design tokens costs less than one built from raw markup. The shared control is counted
once and used on dozens of screens.

**AI-assisted and rapid-development tooling, ×0.70, judged.** This is the largest reduction. A
drafted piece of code still has to be read, corrected and, where it changes behaviour, tested, and the
remaining 70% pays for that.

The four multiply, because one screen can benefit from all of them.

### 11.5.3 The result and its sensitivity

0.80 × 0.85 × 0.86 × 0.70 ≈ 0.41. Applied to 1,310 days, with the reuse factor carried unrounded,
this gives 538 working days as the reuse-adjusted size of the delivered code. Against the 260 days
the record evidences, the ratio is 2.1. The two answer different questions. The first is the work the
system represents after reuse. The second is the least that can be shown to have happened.

The tooling factor is the least certain. Tool use was not logged at the time, so 0.70 is an estimate
made afterwards. At 0.85 the total rises from 538 to about 653 days. Reuse and generation would still
explain most of the delivered scope, but the exact multiplier is not firm.

On 30 December 2026 about 17 working days of work were outstanding. With them the finished project
comes to about 555 reuse-adjusted days and 277 evidenced days.

### 11.5.4 What this cost

Reuse saves time and creates a dependency on one person. The library behind the 0.86 factor belongs
to the maintainer, and an association with no development budget could not have commissioned it.

There were two further costs. The generated migrations are large enough that the Render build has run
out of memory. The carried-over payment adapters were shaped by another project's payment flow and
not by the Association's approval process, which is one reason the gateway layer of Chapter 6 exists.

## 11.6 Progress Tracking and Earned Value

No weekly earned-value record was kept. Planned value and actual cost are normally sampled against a
resourced plan, and this project had none, so neither the schedule index (SPI) nor the cost index
(CPI) is computed.

One figure can be rebuilt for the end of the project. Taking 555 reuse-adjusted days as the budget at
completion and 277 evidenced days as the work performed gives 277/555, about 50%. This is the share of
the adjusted size that the record can evidence, not the share that is finished. Only about 17 of the
555 days were still outstanding on 30 December 2026.

## 11.7 Team Structure and Responsibilities

One person was the developer, tester, reviewer and release manager, and also interviewed the ten
participants of Section 4.6. Nobody else reviewed a change before it shipped, and the person who decided how
a payment rule should work also wrote the test that checked it.

The safeguards were mechanical. The tracker recorded each change as a numbered, dated item before it
counted as done, and the test suite failed when a change broke something already fixed. Neither
replaces a second person's view of a design decision. Section 12.9, on threats to validity, treats that as a
threat to this report's own figures as well as to the software.

## 11.8 Configuration and Change Management in Practice

There was no change-control board and no separate ticketing system. The tracker was the project plan,
the change log for the 1,058 tasks that arrived reactively, the defect log and the record of
decisions. On 30 December 2026 its two files, one for open and one for closed work packages, came to
11,156 lines.

It did a board's work in three respects. Every change is numbered and tied to the code that closed
it. Every change is dated, which made the count in Section 11.1 possible. And nothing was dropped silently,
because an item no longer wanted is put on hold with its reason. The changes of scope can be read
there too: a work package that changed direction says why in its own entry. What the tracker could not
do is catch a decision that seemed sound to the one person who made and reviewed it.

## 11.9 Risk Monitoring Record

Table 4.2, the RMMM table of Section 4.7, lists eight risks with their exposure and outcome. Five are closed
and three remain open. The two with the highest exposure, 25 each, are the two that happened: the
date-format drift, and the startup call that left the schema and seed data stale.

The risk with no closing action is recorded here in Pressman's information-sheet form.

**Single maintainer unavailable for an extended period.** Category: project. Probability: medium.
Impact: high. Exposure: 15. *Context:* one person holds every role in Section 11.0, and nobody reviews their
decisions. *Mitigation:* a project map, the tracker, architecture notes and this dissertation, written so
that a successor could find their way without the author. *Monitoring signal:* time since the last
recorded code change. *Status:* open. It comes from how the project is staffed, and no code change can
fix it.

## 11.10 Quality Assurance Activities Performed

The definition of done in Section 3.5 was applied to each item, but not every part of it can be shown to
have been met. The test suites, the access check on every new endpoint and the deployment to preprod
are enforced by the pipeline of Section 10.2.1. The dependency rule of NFR-M1 is enforced by the compiler and
a layer test. Acceptance criteria, traceability and documentation were checked by the maintainer
alone. Section 12.2, on functional evaluation, reports the tagged tests for the Must requirements.

Pressman's 40-20-40 guideline gives 40% of effort to analysis and design, 20% to construction and 40%
to testing. Of the 10,478 nominal hours in Table 11.4, 1,953 are automated tests, about 19%. The table
does not count analysis and design. Testing was therefore well under the guideline. The record shows
131 defect tasks and 377 review findings, all raised after the code existed, so quality work here
mostly followed construction.

Defect removal efficiency is DRE = E / (E + D). E is the problems found by review: the 5 specification
defects of Appendix A.13 and the 15 items raised by the September 2026 architecture audit, 20 in all.
D is the failures found after deployment: the database migration incident of 27 August 2026 and the
stale-page incident of 28 August, 2 in all. DRE = 20 / (20 + 2) ≈ 0.91. Both counts were kept by the
person who wrote the code, and the audit took place after the platform was first deployed, so the
figure shows how problems were found more than how many were stopped before release. Mean time to
correction was not measured.

## 11.11 Lessons in Project Management

First, the tracker should have recorded how each item arrived. Nothing but the wording separates a
planned work package from one raised by a defect, so each had to be classified afterwards by reading it.

Second, one maintainer needs mechanical checks more than a team does, because they are the only
substitute for a second person's review. Where the checks were thin, the project had two
incidents after deployment, both in mechanisms that nothing was checking.

Third, effort for a project like this should be stated as a measured size, named reduction factors
with their evidence, and an open gap where no source exists. A single number would hide which parts
were measured.

## 11.12 Summary

The critical path is 99 working days, the code record shows 135 days of work, and 321 calendar days
passed between the first change and the last. The delivered code represents 1,310 working days at
conventional rates and 538 after four reductions, one measured and three judged. The record evidences 260.
Of the tracker's 1,306 tasks, 81% arrived after the work they belong to had started. The system
measures 2,707 unadjusted function points, which could not be turned into effort without a rate this
project does not have. Defect removal efficiency is about 0.91, from counts nobody else reviewed.
