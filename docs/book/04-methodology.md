# PART II — METHOD AND DESIGN

# Chapter 4 — Methodology

This chapter states the method and fixes, before any measurement, what counts as success. Chapter 12 is read
against the criteria set here.

## 4.1 Research Paradigm and Philosophical Position

The work is pragmatist. The question was not what is true of alumni platforms in general, but what artefact, built
and evaluated in this setting, resolves the problem of Section 1.3, and what building it teaches. Claims are
therefore local. "The manual payment path is the correct design for this institution" means that it held for this
Association under the constraints of Section 1.7, on the evidence of Chapter 12.

## 4.2 Design Science Research as the Governing Method

A design science study must produce something built and evaluate it against stated criteria. Hevner et al. organise
this around three cycles [4], drawn in Figure 4.1. The **relevance cycle** connects the Association, its
constitution and its current practice to the research. It supplies the requirements of Chapter 3 and takes the
artefact back for field testing; the formal technical review of 3 July 2026 closed it once before the end. The
**rigour cycle** connects the research to the literature of Chapter 2 and the standards the book uses. Section 6.2,
on architectural alternatives, records where their default advice was rejected and why. The **design cycle** is the
inner loop of building and evaluating, repeated across the increments of Chapter 7. The code changes from 9 February
to 27 December 2026 are its evidence.

## 4.3 Mapping Design Science Activities to the Work Performed

Peffers et al. give six activities [5]. *Problem identification* was observation of the paper application, the
cash-and-ledger collection and the constitution circulated on Facebook (§§1.2, 1.3). *Objectives* are the eight of
Section 1.6. *Design and development* took one hundred and one numbered work packages, forty-three of them
opened on a stakeholder's request, and produced ninety-four mapped entities, fifty API controllers and two client applications
(Chapters 5 to 7). *Demonstration* was the artefact run on a seeded database, shown in the formal technical review
and deployed to pre-production. *Evaluation* follows the plan of Section 4.5 and is reported in Chapters 9 and 12.
*Communication* is this dissertation and the documentation for a successor maintainer.

## 4.4 Software Process Model and its Justification

**Waterfall** freezes the specification before design begins. This one changed on formal technical review, after code
existed, and a single maintainer who stops for months would leave no working system. **Spiral development** needs a
formal risk assessment before each cycle, which is out of proportion for one developer. **Named agile methods** such
as Scrum presuppose a team. What was kept is the principle behind them: working software after every increment, and
requirements that change with what it reveals [43], [44].

The process followed is incremental, evolutionary delivery, which fits Lehman's view of a live system [45]. Each work
package was opened when a problem was found or requested, and closed against a gate and not a date: no task is done
until its test passes and the definition of done in Section 3.5 is met. Tying verification to the unit of work is
borrowed from the V-model.

## 4.5 Evaluation Strategy and Metrics

The commitments below were made before the measurements of Chapters 8, 9 and 12. Table 4.1 defines the metrics. Each
research question has its own criterion:

- **RQ1:** every Must requirement traced to a passing test, and review defects resolved or recorded.
- **RQ2:** the thresholds of Table 4.1 met, at a running cost within the Association's means.
- **RQ3:** every mandatory domain constraint traced to code and enforced, and governance endpoints conformant to ASVS.
- **RQ4:** the measured quality of the whole platform against ISO/IEC 25010.

**Functional evaluation.** A Must requirement counts as covered only if it traces to a passing automated test. One
traced to code without a test is reported as uncovered.

**Quality evaluation.** Quality is read against the characteristics of ISO/IEC 25010 [6], each evidenced by a metric
or a test result. Figures are reported per layer, because one blended figure would hide the difference between
domain and presentation code.

**Performance evaluation.** Two scenarios set the load. QAS-01 has fifty members reading the directory at once, and
QAS-02 opens the public home page on a mid-range handset over 3G. What was set up is less: one client sends a fixed number of sequential requests to
pre-production and records the ninety-fifth percentile per endpoint. That is a latency measurement and not a load
test.

**Security evaluation.** The STRIDE threat model of Chapter 8 covers classes of attack, and the OWASP ASVS level 2
checklist [7] covers families of control. Edition 4.0.3 of 2021 is used; ASVS 5.0.0 [60] restructures the standard,
so a result does not transfer to it. A control is scored conformant only where a specific code location or setting
enforces it. The assessor is the person who wrote the code. No independent assessor saw it and no penetration test
was commissioned, so Section 8.11 claims conformance as assessed, not as verified.

**Usability evaluation.** Three instruments are planned: task sessions against NFR-U2, the System Usability Scale
against the published benchmark of 68 [29] for NFR-U3, and a walkthrough against Nielsen's heuristics [31]. There is
one task script for ordinary members and one each for the Treasurer, the General Secretary and the President. The
author would run the sessions and is known to every participant, which pressures them to agree, and there is no
control condition.

**Stakeholder evaluation** is the formal technical review of Section 3.8. The reviewer was an officer of the
Association, reading for the domain and not as a software professional.

Not carried out as planned:

- performance was planned as a concurrent-load measurement and reduced to single-client latency, which the host
  then refused, so no figure was taken (§9.9, performance and load testing);
- security was planned as conformance against OWASP ASVS and is delivered as a self-assessment;
- mutation testing was planned and not run (§9.12, software measurement);
- coupling and the maintainability index were planned and not measured (§9.12, software measurement);
- usability and acceptance sessions were planned and not held (§§9.10 and 9.11).

## 4.6 Data Collection and Analysis Procedures

### 4.6.1 Elicitation techniques

**Document analysis** carried the most weight, because most of the rules were already written down. The corpus was
the constitution at version 4.2, effective 1 July 2026, with twelve articles; the seven documents of the election
code; and the treasurer's ledger pages and paper application forms. Each normative clause was classified as a domain
constraint, a functional requirement, a quality requirement or of no software consequence. That produced the domain
constraints of Section 3.7 and about a third of the functional requirements.

**Stakeholder interviews** were semi-structured and organised around the respondent's own tasks.

**Observation of current practice** gave two findings that asking would not. Forms were routinely accepted with the
certificate field empty because an officer recognised the applicant, which led to the thirty-day verification
requirement FR-23. The ledger recorded receipts but not who received them, which led to FR-21 and the separation of
duty in Section 8.7.

**Competitor analysis** (§2.9) added the waitlist of FR-15 and the segmented bulk messages of FR-29.

### 4.6.2 Participants, sampling and instruments

Sampling was purposive: the office holders, plus a convenience sample of members attending the reunion where
registration was collected. Ten people were interviewed, including the President, the Treasurer and the General
Secretary. The sample is biased towards people already engaged.

The author is one of the ten, and is also the Association's Information and Technology Secretary and the platform's
sole maintainer. That account is not independent evidence, so every requirement traced to interview in Appendix A was
stated by at least one other participant.

Sessions ran thirty to forty minutes. The period over which they ran was not recorded and is not reconstructed; no
figure in this dissertation depends on it. The instruments were an interview guide per role, an observation checklist
and a coding sheet mapping each clause to its classification.

### 4.6.3 Analysis procedures

Test results and coverage are aggregated over the whole run. Static-analysis output is read by threshold and
distribution, because a mean would hide the worst methods. Review findings keep the module, layer and severity given
when they were logged.

Each result is reported at one of four levels, and a claim goes no further than its level. *Measured* means a tool
produced a number, as with coverage and complexity. *Tested* means an automated test tried the behaviour and passed,
which shows it for the cases tried. *Assessed* means I compared the system with a checklist and nobody independent
checked the verdict. *Not measured* means the work was planned and not done. Tables 12.1 and 12.2 follow these levels.

The literature search has a similar limit. Section 2.2 gives the sources, the search terms and the total at each stage,
but not the count from each source. The search can be repeated, but its screening cannot be checked record by record.

## 4.7 Risk Management: the RMMM Plan

The plan follows Pressman and Maxim's RMMM structure [44]. Each risk was a dated work item in the project tracker,
closed against a test, and Table 4.2 is built from those records. Exposure is probability times impact, RE = P × C, on
a scale of 1 to 5. The bands come from the record; the numbers were added when the table was written, to rank the
rows. The two highest risks both happened. The second was raised from Medium to High impact on 27 August 2026, after
twenty-one migrations were found missing. The three open rows come from the Association's size and volunteer
structure and have no technical fix.

## 4.8 Research Ethics

The study was not reviewed by a university ethics committee. Permission to conduct it, to use the Association's records
and to work with its members was given verbally by the Government Haraganga College Alumni Association. No written
approval, reference number or approval date exists, and this is not equivalent to institutional review.

Consent from interview participants was verbal and not documented. Participation was voluntary and unpaid, and
participants were told how the material would be used. They are identifiable members of a small association, so they
are described by role and none is named. Consent to this study from members whose records the test environment holds
was also verbal. No usability or acceptance session was held, so no session records exist.

Three limitations follow. A participant who wished to withdraw has no documented statement to withdraw. The scope of
consent can be asserted but not shown. A later study could not establish that these people agreed to reuse. Section
13.2 therefore recommends a written line on research use in the registration form. Whether verbal consent is enough
under the Personal Data Protection Act 2026 (§2.8) has not been assessed.

The members' personal data, which the test environment holds and which the maintainer saw during development, is not
sold, shared or used for profiling. Fields that no requirement justified were dropped. Section 8.9, on personal data,
gives the purpose limitation, default non-disclosure and retention position, adopted as design
obligations. No real member data appears in this dissertation. Every screenshot uses made-up people.

## 4.9 Limitations of the Chosen Method

The dual role of researcher and sole developer matters most. Every finding in Chapter 9 and every judgement in Section
12.7 was reached by the person who wrote the code. The formal technical review and the Law Secretary's reading are the two
points where someone else checked the work.

The requirements and the architecture were not fixed before building began. This dissertation presents the state
reached by December 2026; Section 11.8, on change management, records the changes. This is also a single-case study in
Runeson and Höst's sense [10]. Carrying its results to another association needs the argument of Section 12.11, the
reflection on what transfers.

---

## Figures and Tables

### Figure 4.1 — Design Science Research framework with this project's instantiation labelled

```mermaid
flowchart TB
    subgraph ENV["Environment"]
      direction LR
      E1[GHC Alumni Association] ~~~ E2[Constitution v4.2, election papers] ~~~ E3[Manual: paper, cash, ledger]
    end
    subgraph DSR["Design Science Research"]
      direction LR
      B[Build: Ch 5-7 artefact] <--> E[Evaluate: Ch 9, 12]
    end
    subgraph KB["Knowledge base"]
      direction LR
      K1[Literature review, Ch 2] ~~~ K2[ISO/IEC 25010, 29148, 42010] ~~~ K3[OWASP ASVS]
    end
    ENV <-->|"Relevance cycle: requirements<br/>and field test down,<br/>artefact and findings up"| DSR
    DSR <-->|"Rigour cycle: theories<br/>and methods up, additions<br/>to knowledge down, §13.1"| KB
```

### Table 4.1 — Metric definitions

| Metric | Formula or method | Tool | Target |
| --- | --- | --- | --- |
| Statement and branch coverage | Lines and branches exercised ÷ total | `coverlet.collector` with NUnit, through `dotnet test` | No fixed target; reported per layer, §9.12.5 |
| Mutation score | Mutants killed ÷ mutants generated | Planned, not run | Not reported |
| Cyclomatic complexity | McCabe's independent-path count per method [47] | Static analysis | Flagged above 10 per method |
| Coupling and instability | Chidamber and Kemerer's coupling between objects [46]; efferent ÷ (afferent + efferent) | Planned, not measured | Martin's main sequence |
| Maintainability index | Oman and Hagemeister's composite [48] | Planned, not measured | No fixed target |
| Response latency | Request to first byte, 95th percentile | Sequential requests from one client, §9.9 | NFR-P1, NFR-P2, NFR-P5 |
| System Usability Scale | Ten items, Brooke's scoring [29] | Form, one per participant | ≥ 68 |
| ASVS conformance | Satisfied, not satisfied or not applicable, by family | Self-assessment against ASVS 4.0.3 [7] | All applicable level 2 families |
| Requirement coverage | Must requirements traced to a passing test ÷ all Must requirements | Requirement tags on the tests | 100% of Must |

### Table 4.2 — RMMM table

| Risk | P | C | RE | Mitigation | Outcome |
| --- | --- | --- | --- | --- | --- |
| Display and wire date formats differ and corrupt data | 5 | 5 | 25 | ISO 8601 fixed on the wire; converter and parsers reconciled | Closed, 22 August 2026 |
| Seed data and schema go stale on a non-empty database | 5 | 5 | 25 | Startup sync of revisable data; migrations applied at startup | Closed twice, §6.5.5 |
| Single maintainer unavailable for a long period | 3 | 5 | 15 | Documentation written for a successor | Open; mitigated only |
| Gateway amount not compared with the original | 3 | 5 | 15 | Callback amount compared with the original | Closed, July 2026 |
| Administrative action recorded against a fixed identifier | 3 | 5 | 15 | Acting admin read from the token | Closed, July 2026 |
| Event capacity exceeded by concurrent registrations | 3 | 3 | 9 | Places counted across statuses; insert guarded | Closed, July 2026 |
| Payment backlog grows beyond the officers' time | 3 | 3 | 9 | Queue ordered by age; thirty-day flag | Open; not measured |
| Officer turnover loses operating knowledge | 3 | 3 | 9 | Console usable without a developer; documentation | Open; mitigated only |
