# Chapter 11 — Project Management

This chapter reports how the project ran against its plan. Every figure is counted from the code or the work tracker, or is labelled as a judgement.

## 11.0 The Four P's Applied

Pressman and Maxim organise project management around people, product, process and project [44].

**People.** One person held every role from requirements to deployment. They brought about two decades of professional experience and a personal library of 2024 projects on the same technologies. Section 11.5 finds that 17.7% of this codebase came from that library. This, not a larger team, is why the schedule held.

**Product.** One API, one web client and one mobile client serve one alumni association.

**Process.** Section 4.4 argues for the incremental, test-gated process. Section 11.1 shows how much unplanned work it had to absorb.

**Project.** One artefact, the work tracker, was the plan, the change log and the defect log.

## 11.1 Process Model in Practice and its Deviations from Plan

A count on 30 December 2026 sorted the tracker's 101 work packages and 1,306 tasks by how each arrived. Of the work packages, 31 (31%) were planned. The other 70 (69%) were not: 43 came from stakeholder feedback, 16 from defects and 11 from reviews. Of the tasks, 1,058 (81%) arrived after the work they belong to had started: 550 (42%) as feedback, 377 (29%) as review findings and 131 (10%) as defects.

A work breakdown drawn before the first line of code would have missed most of this. Section 11.3 therefore builds its network afterwards, from the finished codebase. Table 11.1 counts 1,128 of the tasks. It leaves out the other 178, in five later packages, mostly one engineering audit.

## 11.2 Work Breakdown Structure

A tracker task is the smallest unit planned and closed. A work package groups the tasks of one initiative. An activity is one of eighteen components, C1 to C18, each a group of source folders tied to the work packages that produced it. Activities exist only for the schedule and effort figures here.

The work falls into five streams. Three rest on the record of changes: the eighteen code components, the eight documentation deliverables, and the work packages of the tracker. The fourth is the research and design done before the first code change, thirty working days. It is a reconstruction, because no diary was kept. The fifth is work whose length is calculated from a stated rate, such as the review sessions.

## 11.3 Scheduling, Task Network and Critical Path

The task network has one activity for each of the eighteen components. It is retrospective, so there is no earlier estimate to compare it with. Table 11.1 lists the components by float. The eight at zero are the critical path: C1, C2, C3, C5, C8, C13, C15 and C17, 99 working days in all.

The project has recorded code changes on 135 working days, and 321 calendar days separate the first, on 9 February 2026, from the last, on 27 December. The step from 99 to 135 is work on components that could run in parallel, which one person cannot do at the same moment. The step from 135 to 321 is availability, because a volunteer project fits around a full-time job.

Security (C12) took four days of effort but stayed open for 219 working days, because each new endpoint needs an access check. Every task had one person throughout, so nothing could be shortened by adding people. Reuse and the Won't-have set of Section 3.6 shortened the schedule instead.

## 11.4 Effort Estimation

Function points were counted from the delivered system, because no count was made before the code existed. The result measures size and is not an independent estimate of cost.

On 21 December 2026 the API had 432 endpoints: 249 that change data, counted as external inputs, and 183 that read, counted as external inquiries. None is counted as an external output, which undercounts any read that performs a real calculation. The 93 entity sets of that date are the internal files. There are seven external interfaces: four payment gateways, one SMS gateway, one email gateway and social sign-in. Table 11.2 gives the count. Every weight is IFPUG's average, because the data fields behind each element were not counted, so the total may differ from a full count.

I rated the fourteen general system characteristics from 0 (absent) to 5 (essential). The single ratings are my judgement and are not printed here. They add up to 45, which gives a value adjustment factor of 0.65 + 0.45 = 1.10 and 2,707 × 1.10 ≈ 2,978 adjusted function points. Turning these into effort or cost needs a productivity rate for a comparable team, and this project has no independent source for one. No figure is derived. COCOMO II is not attempted for the same reason: it was calibrated on team projects.

The task counts of Table 11.1 cannot replace that rate. Governance and elections has 181 tasks in three days of effort, and persistence has 23 tasks in fourteen, so no single rate converts tasks into days.

The record can evidence 260 days of effort: 135 days with code changes, 91 with document changes, 30 of earlier research and design, and 4 for the review sessions and stakeholder discussions. The last two are stated, not recorded. The figure is a lower bound, because reading, debugging and thinking leave no recorded change.

## 11.5 How the Implementation Time Was Optimised

One unpaid maintainer built this system in a little over ten months. Table 11.3 sizes the delivered code, counted on 21 December 2026, at a stated production rate for each kind. The rates are my judgement. At eight hours a day, 10,478 hours is 1,310 working days, which is what the codebase would cost if every line were written by hand. Four things reduced that.

- **Reuse from earlier projects, ×0.86, measured.** Authentication, payment adapters, file handling, the web client's shared controls and the design-token stylesheet were carried over: 33,960 of 192,015 lines, 17.7%. About 78% of that came over unchanged. The line count is measured; the 78% is an estimate.
- **Framework scaffolding and code generation, ×0.80, judged.** The tools generate migrations, bind requests to models and create the shell of each component.
- **Shared components within the project, ×0.85, judged.** A shared control is written once and used on dozens of screens.
- **AI-assisted and rapid-development tooling, ×0.70, judged.** This is the largest reduction. A drafted piece of code still has to be read, corrected and tested, and the remaining 70% pays for that.

Together they give about 0.41, or 538 working days as the reuse-adjusted size of the delivered code. Against the 260 days the record evidences, the ratio is 2.1. The first figure is the work the system represents after reuse. The second is the least that can be shown to have happened. The tooling factor is the least certain, because tool use was not logged at the time. At 0.85 the total rises from 538 to about 653 days.

Reuse also has a cost. The library belongs to the maintainer, and an association with no development budget could not have commissioned it. The generated migrations are large enough that the Render build has run out of memory. The carried-over payment adapters were shaped by another project's payment flow and not by the Association's approval process.

## 11.6 Progress Tracking and Earned Value

No weekly earned-value record was kept and there was no resourced plan, so neither the schedule index (SPI) nor the cost index (CPI) is computed.

One figure can be rebuilt for the end of the project. On 30 December 2026 about 17 working days of work were outstanding. With them the finished project comes to about 555 reuse-adjusted days and 277 evidenced days, and 277/555 is about 50%. This is the share of the adjusted size that the record can evidence, not the share that is finished.

## 11.7 Team Structure and Responsibilities

One person was the developer, tester, reviewer and release manager, and also interviewed the ten participants of Section 4.6. Nobody else reviewed a change before it shipped, and the person who decided how a payment rule should work also wrote the test that checked it. The safeguards were mechanical: the numbered tracker and the test suite. Neither replaces a second person's view of a design decision. Section 12.9 treats that as a threat to the validity of this report's own figures as well as to the software.

## 11.8 Configuration and Change Management in Practice

There was no change-control board and no separate ticketing system. The tracker did that work in three respects. Every change is numbered and tied to the code that closed it. Every change is dated, which made the count in Section 11.1 possible. Nothing was dropped silently, because an item no longer wanted is put on hold with its reason. What the tracker could not do is catch a decision that seemed sound to the one person who made and reviewed it.

## 11.9 Risk Monitoring Record

Table 4.2, the RMMM table of Section 4.7, lists eight risks with their exposure and outcome. Five are closed and three remain open. The two with the highest exposure, 25 each, are the two that happened: the date-format drift, and the startup call that left the schema and seed data stale.

One risk has no closing action: the single maintainer being unavailable for an extended period (probability medium, impact high, exposure 15). A project map, the tracker, architecture notes and this dissertation are written so that a successor could find their way. The risk comes from how the project is staffed, and no code change can fix it.

## 11.10 Quality Assurance Activities Performed

The definition of done in Section 3.5 was applied to each item, but not every part of it can be shown to have been met. The test suites, the access check on every new endpoint and the deployment to preprod are enforced by the pipeline of Section 10.2.1. Acceptance criteria, traceability and documentation were checked by the maintainer alone.

Pressman's 40-20-40 guideline gives 40% of effort to testing. Of the 10,478 nominal hours in Table 11.3, 1,953 are automated tests, about 19%, so testing was well under the guideline. The 131 defect tasks and 377 review findings were all raised after the code existed, so quality work here mostly followed construction.

Defect removal efficiency is DRE = E / (E + D). E is the problems found by review: the 5 specification defects, listed in the requirements catalogue, and the 15 items of the September 2026 architecture audit. D is the failures found after deployment: the database migration incident of 27 August 2026 and the stale-page incident of 28 August. DRE = 20 / (20 + 2) ≈ 0.91. Both counts were kept by the person who wrote the code, and the audit took place after the platform was first deployed, so the figure shows how problems were found more than how many were stopped before release. Mean time to correction was not measured.

## 11.11 Lessons in Project Management

First, the tracker should have recorded how each item arrived, because each had to be classified afterwards by reading it. Second, one maintainer needs mechanical checks more than a team does. Both incidents after deployment were in mechanisms that nothing was checking. Third, effort for a project like this should be stated as a measured size, named reduction factors with their evidence, and an open gap where no source exists.

---

## Figures and Tables

### Table 11.1 — Component activity list, CPM summary ordered by float

| Component | Effort (days) | ES | EF | LS | LF | Float | After | Tasks | Done |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| C1 Persistence and migrations | 14 | 0 | 14 | 0 | 14 | 0 | — | 23 | 21 |
| C2 Authentication and access | 5 | 14 | 19 | 14 | 19 | 0 | C1 | 67 | 67 |
| C3 Registry and membership | 8 | 19 | 27 | 19 | 27 | 0 | C1, C2 | 36 | 33 |
| C5 Events and attendance | 4 | 27 | 31 | 27 | 31 | 0 | C3 | 6 | 6 |
| C8 Gallery and albums | 2 | 31 | 33 | 31 | 33 | 0 | C5 | 29 | 27 |
| C13 Web client | 22 | 33 | 55 | 33 | 55 | 0 | C3-C11 | 157 | 151 |
| C15 Quality and testing | 21 | 55 | 76 | 55 | 76 | 0 | C12, C13 | 67 | 64 |
| C17 Standards, docs and dissertation | 23 | 76 | 99 | 76 | 99 | 0 | C14-C16 | 294 | 244 |
| C4 Payments and finance | 4 | 27 | 31 | 29 | 33 | 2 | C3 | 9 | 9 |
| C6 Governance and elections | 3 | 27 | 30 | 30 | 33 | 3 | C3 | 181 | 160 |
| C10 Networking, forum and messaging | 3 | 27 | 30 | 30 | 33 | 3 | C3 | 25 | 25 |
| C9 Careers and job board | 2 | 27 | 29 | 31 | 33 | 4 | C3 | 2 | 1 |
| C7 Content and communication | 4 | 19 | 23 | 29 | 33 | 10 | C2 | 35 | 20 |
| C16 Deployment and operations | 8 | 55 | 63 | 68 | 76 | 13 | C13 | 10 | 10 |
| C11 Configuration and white-label | 4 | 14 | 18 | 29 | 33 | 15 | C1 | 74 | 65 |
| C12 Security and hardening | 4 | 19 | 23 | 51 | 55 | 32 | C2 | 66 | 55 |
| C14 Mobile client | 13 | 31 | 44 | 63 | 76 | 32 | C3-C5 | 42 | 37 |
| C18 Ad-hoc reporting | 1 | 31 | 32 | 98 | 99 | 67 | C3, C4 | 5 | 0 |

*Source: count of 30 December 2026. Effort is days with recorded code changes, shared among the
components changed that day and rounded up. ES, EF, LS and LF are the early and late start and
finish, in working days from the first code change. After names the components that must finish first, and Tasks counts tracker tasks. C18 is planned work with no code yet, and its one day is a placeholder.*

Float follows how self-contained a component is. Security and configuration support every other
component but do not depend on their timing. Float does not follow the amount of work raised:
security and the mobile client have the widest float of any built component, yet security has 66 tasks.

### Table 11.2 — Unadjusted function-point count

| Element type | Count | IFPUG average weight | Function points |
| --- | --- | --- | --- |
| External input (EI) | 249 | 4 | 996 |
| External inquiry (EQ) | 183 | 4 | 732 |
| Internal logical file (ILF) | 93 | 10 | 930 |
| External interface file (EIF) | 7 | 7 | 49 |
| **Unadjusted total (UFP)** | | | **2,707** |

### Table 11.3 — Delivered size by kind, at a stated production rate

| Kind | Lines | Rate (lines/hour) | Hours |
| --- | --- | --- | --- |
| Backend C# (excluding generated migrations) | 42,693 | 12 | 3,558 |
| Web client: TypeScript, templates, stylesheets | 74,490 | 25 | 2,980 |
| Mobile client: Dart | 35,766 | 18 | 1,987 |
| Automated tests | 39,066 | 20 | 1,953 |
| **Total** | **192,015** | | **10,478** |
