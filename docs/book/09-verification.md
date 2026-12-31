# Chapter 9 — Verification, Validation and Quality Assurance

This chapter says how the system was checked and what each method cannot show. Chapter 12 reads the results against the commitments of Section 4.5.

## 9.1 Verification and Validation Strategy and Test Levels

Verification asks whether I built the system the specification describes. Validation asks whether that system is the one the Association needs. A test can pass against a rule that was written down wrongly, and only a person who holds the office can say the rule is wrong.

There are four levels. Unit tests check one service or component on its own. Integration tests start the API host in memory and send it requests. End-to-end tests drive a browser through a whole workflow. Acceptance is done by people who follow task scripts. Most tests are unit tests, because they are cheap to run and point at the fault when they fail.

## 9.2 Software Quality Assurance Plan

Every change passes the same automated gates before it reaches the shared environment (§10.2.1). The compiler checks the dependency rule of NFR-M1, and a layer test confirms it on the built assemblies.

Two formal reviews were held. The specification review of 3 July 2026 (§3.8) found five defects in the specification. The architecture and engineering audit of 4 September 2026 was run against an external brief and produced fifteen tracked items. Two of its research streams did not complete, and its report says so.

## 9.3 Test-Case Design Techniques Applied

Table 9.1 lists the standard techniques, where each was used, and its limit here.

## 9.4 Unit and Component Testing

The backend carries the business rules, so it carries most of the tests.

### 9.4.1 Framework and the definition of a unit

Backend tests use NUnit, Moq and FluentAssertions. A unit is one service method with the domain objects it uses, because the rules live at the service boundary. Each test sets up its own data, and none relies on another having run first.

### 9.4.2 Test doubles

Mocks replace collaborators such as the email sender. The EF Core in-memory provider replaces the database for simple reads and writes, and SQLite replaces it where a test needs constraints. A query that passes on SQLite can still fail on PostgreSQL. The one test written for PostgreSQL is skipped unless a server is supplied, so no backend test runs against PostgreSQL in the pipeline. Section 12.9 returns to this threat to validity.

### 9.4.3 Testing the business rules that carry constitutional force

A fault in a rule taken from the constitution is the system acting against the Association's own law. Tests of such rules carry a tag for the constraint of Section 3.7 they serve. Eight of the sixteen constraints have a tagged test:

- DC-03, who may vote: a non-voting tier or a member in arrears is refused.
- DC-06, the tier is assigned by the Association: a tier sent by the applicant is ignored.
- DC-07, termination: the change is refused without a reason and recorded with one.
- DC-10, the reserved seats: a candidate for President, General Secretary or Treasurer must be a Founding Member or carry a recorded check.
- DC-11, the quorum: it is half of the elected members, and advisors are not counted.
- DC-13, amendments: the circulation time is enforced and the two-thirds result is reported, not applied.
- DC-14, financial records are kept: a deleted payment record stays in the database with the name of the person who deleted it.
- DC-16, the constitution in force: the latest version by effective date is returned, and the earlier one is kept.

The other eight have no tagged test. Some are procedures the software only records. Others, such as the committee's composition, are reached by tests tagged with a functional requirement.

### 9.4.4 Failure and exception paths

The main rules are tested in both directions: the caller who may act, and the caller who may not. The integration tests also check that errors leave the API in one response shape.

### 9.4.5 Web client tests

The web client is tested with Vitest, including the case of several calls failing at once and waiting for a single token refresh. These tests use hand-written responses, which can drift from what the API sends. Two things limit the drift: the pipeline fails if the regenerated API description differs from the committed one, and the walkthroughs of Section 9.6 use the real API.

## 9.5 Widget and Golden Testing

Mobile widget tests build one screen with fake services and check what it shows and how it responds to a tap. No test runs on a physical device. A golden test compares a rendered screen with a stored image, so it catches a layout change nobody intended, but it cannot say whether the stored image was right. Rendering differs between operating systems, so golden tests run on my machine only.

## 9.6 Integration, System and End-to-End Testing

Integration tests call the API in memory over HTTP. They cover the order of the middleware, the output cache, the error shape and the serving of the web client's files. End-to-end tests use Playwright. Three walkthroughs drive real browsers against the local stack, with a separate session for each role. They need a full running stack, so they run on my machine and not in the hosted pipeline.

## 9.7 Regression Testing and Test Selection

Every push to the shared branch runs the whole backend, web and mobile suites, apart from the golden tests. The rule for a fault is a test that fails before the fix and passes after it.

## 9.8 Security Testing

Security tests follow the threat model of Section 8.2. They try the forbidden action and expect a refusal, and authorisation is the largest group. A script in the pipeline also compares every endpoint's declared access rule with a committed catalogue and fails on a change that was not recorded.

Since 21 December 2026, CodeQL reads the C#, the TypeScript and the workflow files on each push and once a week, and the pipeline checks the NuGet and npm packages for known vulnerabilities. Nothing scans the Dart code, the container image or the running system. The assessment against OWASP ASVS 4.0.3 level 2 (§8.11) is my own. There was no independent audit and no penetration test.

## 9.9 Performance and Load Testing

Section 4.5 reduced this commitment from a load test to the 95th-percentile response time of a single client on the shared preprod tier. Even that was not taken. On 21 December 2026 the host's bot challenge refused every request of the script with HTTP 429, so no response time was recorded and the targets of Section 3.4 are not confirmed.

## 9.10 Usability and Accessibility Testing

Usability was to be tested with one task script for each office: member, Treasurer, General Secretary and President. The participant then completes the System Usability Scale [29], read against the usual benchmark of 68. A separate walkthrough applies Nielsen's heuristics [31]. The scripts and forms are delivered beside this dissertation. No session has been held and no score exists. Such a study would have no control condition, so it could not say the system is more usable than another.

An automated accessibility check was run with axe-core on 22 December 2026, on the 15 public pages, against WCAG 2.0 and 2.1 levels A and AA. Eleven pages had no violation. The other four had low contrast on the home page, a select without an accessible name on the contact and directory pages, and a link marked only by colour on the elections page. All were fixed, and a second run the same day found none.

The check ran on the development server with no data behind it, in the light theme at 1280 pixels. Signed-in pages, the dark theme, narrow screens, keyboard use and screen readers were not checked, so NFR-U1 is not shown to hold for all member-facing pages.

## 9.11 User Acceptance Testing

Acceptance means the office holders agree that the system does their work as the constitution requires. The checklist covers membership, events and elections, and names participants by office. No acceptance session has been held, so it has no sign-off.

## 9.12 Product Metrics, Static Analysis and Defect Analysis

Section 4.5 defines the metrics and their thresholds, and Section 12.3 reads the values. Defects are counted from the tracker. NFR-M2 concerns the work of adding one field end to end; neither the files touched nor the time taken was recorded.

### 9.12.1 Size

On 21 December 2026 the codebase held 192,015 lines: 42,693 of backend C#, 74,490 of web client, 35,766 of Dart and 39,066 of tests.

### 9.12.2 Complexity

On the same day the tool lizard counted cyclomatic complexity in the four backend projects, without migrations. It found 1,728 methods, with a mean of 3.8, a median of 2 and a 90th percentile of 8. Of these, 102 (5.9%) score above 10 and 27 (1.6%) above 20. The highest is `MemberImportService.ImportMembersAsync` at 100.

### 9.12.3 Coupling and cohesion

Not measured. Lizard does not compute these, and no other tool was run.

### 9.12.4 Maintainability index and technical-debt estimate

Not measured, for the same reason.

### 9.12.5 Test adequacy: coverage

Table 9.2 gives the coverage measured on 21 December 2026, without migrations. The backend run passed 2,343 tests with one skipped. The web run passed 1,240 tests in 138 files. Mobile coverage was not read for this report.

Coverage says which lines ran during the tests, not that the tests checked anything useful. A high figure is weak evidence and a low one is strong evidence of a gap. Mutation testing would close part of that gap. It was planned and was not run.

---

## Figures and Tables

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

### Table 9.2 — Test coverage by part, 21 December 2026

| Part | Lines | Branches |
| --- | --- | --- |
| API | 69.3% | 50.9% |
| Application | 83.5% | 66.1% |
| Domain | 88.9% | 83.9% |
| Infrastructure | 77.3% | about 67% |
| Web client | 62.3% | 50.8% |


