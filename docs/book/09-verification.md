# Chapter 9 — Verification, Validation and Quality Assurance

This chapter says how the system was checked and what each method cannot show. Chapter 12 reads the
results against the commitments of Section 4.5, the evaluation strategy.

## 9.1 Verification and Validation Strategy and Test Levels

Verification asks whether I built the system the specification describes. Validation asks whether that
system is the one the Association needs. The two fail in different ways: a test can pass against a rule
that was written down wrongly, and only a person who holds the office can say the rule is wrong.

There are four levels. Unit tests check one service or one component on its own. Integration tests start
the API host in memory and send it requests. End-to-end tests drive a browser through a whole workflow,
such as an election from nomination to result. Acceptance is done by people, who follow task scripts and
say whether the outcome is the one they expect. Most tests are unit tests, because they are cheap to run
and point at the fault when they fail.

## 9.2 Software Quality Assurance Plan

Rules are written before code. Every change passes the same automated gates before it reaches the shared
environment (§10.2.1, on the build pipeline). The compiler checks the dependency rule of NFR-M1, and a
layer test reads the built assemblies to confirm it. Design and specification are also reviewed by reading.

Two formal reviews were held. The specification review of 3 July 2026 (§3.8, feasibility and requirements
validation) found five defects in the specification. The architecture and engineering audit of 4 September
2026 was run against an external brief, not a checklist of my own, and produced fifteen tracked items. Two
of its research streams did not complete, and its report says so.

## 9.3 Test-Case Design Techniques Applied

Table 9.1 lists the standard techniques, where each was used, and its limit here.

### Table 9.1 — Test-case design techniques and where they were used

| Technique | Where it was used | Limit |
| --- | --- | --- |
| Equivalence partitioning | API request tests: a valid request, a missing field, a caller without the role | One case for each class |
| Boundary values | First and last day of a period, an empty list, a seat count of one | Chosen by reading the rule |
| Decision table | Voting right by membership type: one parameterised case for each type | Other dues and eligibility rules are tested by example, not from a full table |
| State transition | Allowed and refused moves of the state machines in §5.4, for elections and membership | Not every refused move has a test |
| Basis path [47] | Not applied; complexity is measured in §9.12.2 instead | No control-flow graph was drawn |
| Use case and scenario | Three walkthroughs: elections, membership approval, events and participation | Run on my machine only |
| Exploratory | Used throughout the build; findings went to the tracker | No charters were written |

## 9.4 Unit and Component Testing

The backend carries the business rules, so it carries most of the tests.

### 9.4.1 Framework and the definition of a unit

Backend tests use NUnit, with Moq for mocks and FluentAssertions for readable checks. They sit in one
project whose folders mirror the layers. A unit is one service method with the domain objects it uses,
because the rules live at the service boundary. Controller tests prove little beyond routing and
authorisation, and repository tests prove that a query runs, not that a rule holds. Both exist in smaller
number.

Each test sets up its own data, makes one call and checks the outcome. Its name gives the method, the
condition and the expected result. No test relies on another having run first.

### 9.4.2 Test doubles

Mocks replace collaborators such as the email sender. The EF Core in-memory provider replaces the database
where only simple reads and writes matter. SQLite replaces it where a test needs relational behaviour, such
as constraints.

Each gives up some fidelity. The in-memory provider enforces no constraints or transactions. SQLite does,
but a query that passes there can still fail on PostgreSQL. One test in the suite is written for PostgreSQL
and is skipped unless a server is supplied, so no backend test runs against PostgreSQL in the pipeline. Section 12.9,
threats to validity, returns to this.

### 9.4.3 Testing the business rules that carry constitutional force

A fault in a rule taken from the constitution is the system acting against the Association's own law. Tests
of such rules carry a tag for the constraint of Section 3.7 they serve, so the trace runs from rule to test. Eight of
the sixteen constraints have a tagged test:

- DC-03, who may vote: a voting tier is accepted, and a non-voting tier or a member in arrears is refused.
- DC-06, the tier is assigned by the Association: a tier sent by the applicant is ignored.
- DC-07, termination: the status change is refused without a reason and recorded with one.
- DC-10, the reserved seats: a candidate for President, General Secretary or Treasurer must be a Founding
  Member or carry a recorded check.
- DC-11, the quorum: it is half of the elected members, and advisors are not counted.
- DC-13, amendments: the circulation time is enforced and the two-thirds result is reported, not applied.
- DC-14, financial records are kept: a deleted payment record stays in the database with the name of the
  person who deleted it.
- DC-16, the constitution in force: the latest version by effective date is returned, and the earlier one is
  kept.

The other eight have no tagged test. Some are procedures the software only records. Others, such as the
committee's composition, are reached by tests tagged with a functional requirement and not with the
constraint.

### 9.4.4 Failure and exception paths

The main rules are tested in both directions: the caller who may act, and the caller who may not. The
integration tests also check that errors leave the API in one response shape, so a client can rely on it.

### 9.4.5 Web client tests

The web client is tested with Vitest. Services, guards, interceptors and pipes are tested as plain classes,
and components through Angular's test harness. A test of client state sets a source signal and checks that
the derived value and the view follow. The interceptor tests cover several calls failing at once and waiting
for a single token refresh.

Web tests do not call the API. They return hand-written responses, which can drift from what the API sends.
Two things limit the drift. The pipeline regenerates the API description and fails if it differs from the
committed one, and the walkthroughs of Section 9.6, on integration and end-to-end testing, use the real API.

## 9.5 Widget and Golden Testing

Mobile widget tests build one screen or control with fake services and check what it shows and how it
responds to a tap. Service tests check how the client reads API responses, including errors. No test runs on
a physical device.

A golden test compares a rendered screen with a stored image, so it catches a layout change nobody intended.
It cannot say whether the stored image was right. Rendering differs between operating systems, so golden
tests are left out of the pipeline and run on my machine only.

## 9.6 Integration, System and End-to-End Testing

Each feature was joined to the running system as it was finished, so a fault could be traced to the join that
caused it. Integration tests call the API in memory over HTTP. They cover the order of the middleware, the
output cache, the error shape and the serving of the web client's files.

End-to-end tests use Playwright. The three walkthroughs drive real browsers against the local stack, with a
separate session for each role. They need a full running stack and take longer than the other suites, so they
run on my machine and not in the hosted pipeline.

## 9.7 Regression Testing and Test Selection

Every push to the shared branch runs the whole backend, web and mobile suites, apart from the golden tests.
The suites are small enough to run in full, and a wrong selection would cost more than the minutes saved. On
my machine the check script can run one layer at a time. The rule for a fault is a test that fails before the
fix and passes after it.

## 9.8 Security Testing

Security tests follow the threat model of Section 8.2, STRIDE. They try the forbidden action and expect a refusal,
and authorisation is the largest group. A script in the pipeline also compares every endpoint's declared
access rule with a committed catalogue and fails on a change that was not recorded.

Static analysis was added on 21 December 2026. CodeQL reads the C#, the TypeScript and the workflow files on
each push and once a week, and the pipeline checks the NuGet and npm packages for known vulnerabilities.
Section 10.2.2, security in the pipeline, gives the detail. Nothing scans the Dart code, the container image or the
running system.

Conformance was assessed against OWASP ASVS 4.0.3 at level 2 (§8.11, ASVS conformance and residual risks).
That assessment is my own. There was no independent audit and no penetration test.

## 9.9 Performance and Load Testing

Section 4.5, the evaluation strategy, reduced this commitment from a load test to the 95th-percentile response time
of a single client on the shared preprod tier. That would show how long one user waits and nothing about many
users at once. Even that was not taken. On 21 December 2026 the host's bot challenge refused every request of
the script with HTTP 429, so no response time was recorded and the targets of Section 3.4 are not confirmed.

## 9.10 Usability and Accessibility Testing

Usability was to be tested with one task script for each office: member, Treasurer, General Secretary and
President. An observer fills in a checklist, and the participant then completes the System Usability Scale
[29], read against the usual benchmark of 68. A separate walkthrough applies Nielsen's heuristics [31]. The
scripts and forms are delivered beside this dissertation. No session has been held and no score exists. A
study with them would have no control condition, so it could not say the system is more usable than another.

An automated accessibility check was run with axe-core on 22 December 2026, on the 15 public pages, against
WCAG 2.0 and 2.1 levels A and AA. Eleven pages had no violation. The other four had low contrast on the home
page, a select without an accessible name on the contact and directory pages, and a link marked only by colour
on the elections page. All were fixed, and a second run the same day found none.

The check ran on the development server with no data behind it, in the light theme at 1280 pixels. Signed-in
pages, the dark theme, narrow screens, keyboard use and screen readers were not checked, so NFR-U1 is not
shown to hold for all member-facing pages.

## 9.11 User Acceptance Testing

Acceptance means the office holders agree that the system does their work as the constitution requires. The
checklist has membership, events and election sections, and names participants by office, as Section 4.8 on research
ethics requires. No acceptance session has been held, so it has no sign-off.

## 9.12 Product Metrics, Static Analysis and Defect Analysis

Section 4.5 defines the metrics and their thresholds, and Section 12.3, the quality evaluation, reads the values. Defects are
counted from the tracker, where each has an entry. NFR-M2 concerns the work of adding one field
end to end. Neither the files touched nor the time taken was recorded.

### 9.12.1 Size

On 21 December 2026 the codebase held 192,015 lines: 42,693 of backend C#, 74,490 of web client, 35,766 of Dart
and 39,066 of tests. The function-point count is in Section 11.4, on estimation.

### 9.12.2 Complexity

On the same day the tool lizard counted cyclomatic complexity in the four backend projects, without
migrations. It found 1,728 methods, with a mean of 3.8, a median of 2 and a 90th percentile of 8. Of these, 102
(5.9%) score above 10 and 27 (1.6%) above 20. The three highest are `MemberImportService.ImportMembersAsync` at
100, `MemberService.GetAllMembersAsync` at 57 and `MemberService.GetProfileAsync` at 43.

### 9.12.3 Coupling and cohesion

Not measured. Lizard does not compute these, and no other tool was run.

### 9.12.4 Maintainability index and technical-debt estimate

Not measured, for the same reason.

### 9.12.5 Test adequacy: coverage

Table 9.2 gives the coverage measured on 21 December 2026, without migrations. The backend run passed 2,343
tests with one skipped. The web run passed 1,240 tests in 138 files. Mobile coverage was not read for this
report.

### Table 9.2 — Test coverage by part, 21 December 2026

| Part | Lines | Branches |
| --- | --- | --- |
| API | 69.3% | 50.9% |
| Application | 83.5% | 66.1% |
| Domain | 88.9% | 83.9% |
| Infrastructure | 77.3% | about 67% |
| Web client | 62.3% | 50.8% |

Coverage says which lines ran during the tests, not that the tests checked anything useful. A high figure is
weak evidence and a low one is strong evidence of a gap. Mutation testing would close part of that gap. It was
planned and was not run.

## 9.13 Summary

The system was checked at three of the four levels, with most tests at the unit level. Five things were promised and not
delivered: the response-time measurement, the usability and acceptance sessions, mutation testing, the coupling
and maintainability metrics, and an assessment of security by anyone but me.
