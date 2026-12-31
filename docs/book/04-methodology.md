# PART II — METHOD AND DESIGN

# Chapter 4 — Methodology

This chapter states the method and fixes, before any measurement, what counts as success. Chapter 12 is read
against the criteria set here.

## 4.1 Research Paradigm and Philosophical Position

The work is pragmatist. The question was not what is true of alumni platforms in general, but what artefact, built
and evaluated in this setting, resolves the problem of Section 1.3, and what building it teaches.

Claims are therefore local. "The manual payment path is the correct design for this institution" means that it
held for this Association under the constraints of Section 1.7, on the evidence of Chapter 12. Where the literature
disagrees with a choice made here, Section 12.7, the discussion, says so.

## 4.2 Design Science Research as the Governing Method

A design science study must produce something built and evaluate it against stated criteria. Hevner et al. organise
this around three cycles [4], which Figure 4.1 labels with what each carried in this project.

The **relevance cycle** connects the Association, its constitution and its current practice to the research. It
supplies the requirements of Chapter 3 and takes the artefact back for field testing. The formal technical review of 3 July
2026, held with an officer of the Association and reported in Section 3.8, closed this cycle once before the end.

The **rigour cycle** connects the research to the literature of Chapter 2 and the standards listed in the front
matter. The choices of Chapter 6 are checked against them, and Section 6.2, on architectural alternatives, records where
their default advice was rejected and why.

The **design cycle** is the inner loop of building and evaluating, repeated across the increments of Chapter 7 and
gated as Section 4.4 describes. The code changes from 9 February to 21 December 2026
are its evidence.

## 4.3 Mapping Design Science Activities to the Work Performed

Peffers et al. give six activities [5]. The table states what was done for each.

| DSR activity | What was done | Reported in |
| --- | --- | --- |
| Problem identification and motivation | Observation of the paper application, the cash-and-ledger collection and the constitution circulated on Facebook | §§1.2, 1.3 |
| Objectives of a solution | Eight objectives, each traced to a research question | §1.6 |
| Design and development | One hundred and one numbered work packages, most opened on a stakeholder's request; ninety-three mapped entities, fifty API controllers and two client applications | Chs. 5–7 |
| Demonstration | The artefact run on a seeded database, shown in the formal technical review and deployed to pre-production | §3.8, Ch. 10 |
| Evaluation | Carried out against the plan of §4.5 | Chs. 9, 12 |
| Communication | This dissertation and the project documentation for a successor maintainer | Whole document |

This chapter and Chapter 11 count the same project in different units, such as work packages, tasks and code
changes. Section 11.2, the work breakdown structure, defines them.

## 4.4 Software Process Model and its Justification

**Waterfall** freezes the specification before design begins. This one changed on formal technical review (§3.8),
after code existed. A single maintainer may also stop for months, and an interrupted single pass leaves no
working system.

**Spiral development**, Boehm's risk-driven model, needs a formal risk assessment before each cycle. That is out of
proportion for one developer. Risks are reported in Section 4.7.

**Named agile methods** such as Scrum presuppose a team. What was kept is the principle
behind them: working software after every increment, and requirements that change with what it reveals [43], [44].

The process followed is incremental, evolutionary delivery, which fits Lehman's view of a live system [45]. Each work package was opened when a problem was found or requested, and closed
against a gate and not a date: no task is done until its test passes. The remediation phases of July 2026, for
example, could close only when the API tests, the Flutter analyser and the Angular build were green. Tying
verification to the unit of work is borrowed from the V-model. Figure 4.2 draws the loop, and Section 3.5 gives the
definition of done it applies.

Specification-driven development came late, on 21 September 2026 (§3.9, on the Spec Kit artefacts).

## 4.5 Evaluation Strategy and Metrics

The commitments below were made before the measurements of Chapters 8, 9 and 12. Table 4.1 defines the metrics and
Table 4.3 ties them to the research questions. What was not carried out as planned is:

- performance was planned as a concurrent-load measurement and reduced to single-client latency, which the host
  then refused, so no figure was taken (§§4.5.3 and 9.9, performance and load testing);
- security was planned as conformance against OWASP ASVS and is delivered as a self-assessment (§4.5.4);
- mutation testing was planned and not run (§9.12.5, test adequacy);
- coupling and the maintainability index were planned and not measured (§§9.12.3 and 9.12.4);
- usability and acceptance sessions were planned and not held (§§9.10 and 9.11).

Section 12.9, on threats to validity, discusses this gap and the cost of the researcher and the builder being one person.

### 4.5.1 Functional evaluation

Coverage is read from the requirement tags on the tests. Appendix B prints an extract. A Must requirement counts as covered only if it traces
to a passing automated test. One traced to code without a test is reported as uncovered. Section 12.2, on functional
evaluation, gives the verdicts.

### 4.5.2 Quality evaluation

Quality is read against the characteristics of ISO/IEC 25010 [6], each evidenced by a metric of Table 4.1 or a test
result. Figures are reported per layer, because one blended figure would hide the difference between domain and
presentation code.

### 4.5.3 Performance evaluation

The workload is the one implied by scenarios QAS-01 and QAS-02 of Section 3.4: concurrent reads of the directory and event
listings, and a cold page load on a mid-range handset. What was set up is less. One client sends a fixed number of
sequential requests to the pre-production deployment of Chapter 10, and the script records the ninety-fifth
percentile per endpoint.

That is a latency measurement and not a load test, and it cannot show the concurrent use QAS-01 assumes.
Pre-production is a shared instance, so a concurrency figure would measure the hosting plan. The host refused the requests, so no result is reported (§9.9, on performance testing).

### 4.5.4 Security evaluation

Two instruments are used together. The STRIDE threat model of Chapter 8, built from the data-flow diagrams of Section 5.2,
covers classes of attack. The OWASP ASVS level 2 checklist [7] covers families of control. The 2021 edition, 4.0.3,
is used. ASVS 5.0.0 of May 2025 [60] restructures the standard, so a result under 4.0.3 does not transfer to it. A
control is scored conformant only where a specific code location or setting enforces it. Section 9.8 reports the testing
and Section 8.11 the assessment.

The assessment is by the person who wrote the code. No independent assessor saw it and no
penetration test was commissioned. Self-assessment is weakest on controls the author never considered, so Section 8.11
claims conformance as assessed, not as verified.

### 4.5.5 Usability evaluation

Three instruments are planned: task sessions against the completion criterion of NFR-U2, the System Usability Scale
against the published benchmark of 68 [29] for NFR-U3, and a walkthrough against Nielsen's heuristics [31] for the
flows the sessions do not reach.

There are four task scripts, because the Association's work divides by office: one for ordinary members, and one
each for the Treasurer, the General Secretary and the President, built from what those offices do. Each session ends
with the SUS form and open questions for the office. The instruments are delivered beside this dissertation.

Two properties limit what the sessions can show. The author runs them, is known to every participant and
maintains the platform, which pressures participants to agree. There is also no control condition, so the study can
report whether people completed a task, but not that the platform is better than an alternative.

### 4.5.6 Expert and stakeholder evaluation

This is the formal technical review of Section 3.8, read again in Section 12.5. The reviewer was an officer of the Association, reading for the domain and not as a software professional.

### Table 4.1 — Metric definitions

| Metric | Formula or method | Tool | Target |
| --- | --- | --- | --- |
| Statement and branch coverage | Lines and branches exercised ÷ total | `coverlet.collector` with NUnit, through `dotnet test` | Weighted by module risk, §9.12.5 |
| Mutation score | Mutants killed ÷ mutants generated | Planned, not run | Not reported |
| Cyclomatic complexity | McCabe's independent-path count per method [47] | Static analysis | Flagged above 10 per method |
| Coupling and instability | Chidamber and Kemerer's coupling between objects [46]; efferent ÷ (afferent + efferent) | Planned, not measured | Martin's main sequence |
| Maintainability index | Oman and Hagemeister's composite [48] | Planned, not measured | No fixed target |
| Response latency | Request to first byte, 95th percentile | Sequential requests from one client, §9.9 | NFR-P1, NFR-P2, NFR-P5 |
| System Usability Scale | Ten items, Brooke's scoring [29] | Form, one per participant | ≥ 68 |
| ASVS conformance | Satisfied, not satisfied or not applicable, by family | Self-assessment against ASVS 4.0.3 [7] | All applicable level 2 families |
| Requirement coverage | Must requirements traced to a passing test ÷ all Must requirements | Requirement tags on the tests | 100% of Must |

## 4.6 Data Collection and Analysis Procedures

### 4.6.1 Elicitation techniques

**Document analysis** carried the most weight, because most of the rules were already written down. The corpus was the constitution at version 4.2, effective 1 July 2026, with twelve articles; the
seven documents of the election code; and the treasurer's ledger pages and paper application forms. Each
normative clause was classified as a domain constraint, a functional requirement, a quality requirement or of no
software consequence. That produced the domain constraints of Section 3.7 and about a third of the functional requirements.

**Stakeholder interviews** were semi-structured and organised around the respondent's own tasks.

**Observation of current practice** gave two findings that asking would not. Application forms were routinely
accepted with the certificate field empty because an officer recognised the applicant (Figure 2.2), which led to the
thirty-day verification requirement FR-23. The ledger recorded receipts but not who received them, which led to
FR-21 and the separation of duty in Section 8.7.

**Competitor analysis** (§2.9) added capabilities nobody had asked for. The waitlist of FR-15 and the segmented bulk
messages of FR-29 survived prioritisation.

### 4.6.2 Participants, sampling and instruments

Sampling was purposive. Few people know the Association's processes and most hold an office, so the frame was the
office holders plus a convenience sample of members attending the reunion where registration was collected.

Ten people were interviewed, including the President, the Treasurer and the General Secretary. The rest were
ordinary members, approached directly, one member to another. The sample is biased towards people already
engaged. Participants are not named, for the reasons in Section 4.8.

The author is one of the ten, and is also the Association's Information and Technology Secretary and the platform's
sole maintainer. That account is not independent evidence, so every requirement traced to interview in Appendix A
was stated by at least one other participant.

Sessions ran thirty to forty minutes. The period over which they ran was not recorded and is not reconstructed; no
figure in this dissertation depends on it. The instruments were an interview guide per role, an observation
checklist, and a coding sheet mapping each clause to its classification and identifier. The guides are
delivered beside this dissertation.

### 4.6.3 Analysis procedures

- **Test results and coverage** are aggregated over the whole run.
- **Static-analysis output** is read by threshold and distribution (§9.12.2), because a mean would hide the worst
  methods.
- **Review findings** keep the module, layer and severity given when they were logged.
- **Usability data** is descriptive, with the sample size beside every figure.

## 4.7 Risk Management: the RMMM Plan

The plan follows Pressman and Maxim's RMMM structure [44]. Each risk was
a dated work item in the project tracker, closed against a test, and Table 4.2 is built from those records.
Figure 4.3 plots the same risks.

Exposure is probability times impact, RE = P × C, on a scale of 1 to 5 with Low as 1, Medium as 3 and High as 5. The
bands come from the record. The numbers were added when the table was written, to rank the rows. The two highest
risks, date-format drift and stale schema and seed data, both happened. The second was raised from Medium to High impact on
27 August 2026, after twenty-one migrations were found missing.

### Table 4.2 — RMMM table

| Risk | Category | P | C | RE | Mitigation | Monitoring signal | Outcome |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Display and wire date formats differ and corrupt data | Technical | 5 | 5 | 25 | ISO 8601 fixed on the wire; converter and parsers reconciled | 21 converter tests | Closed, 22 August 2026 |
| Seed data and schema go stale on a non-empty database | Technical | 5 | 5 | 25 | Startup sync of revisable data; migrations applied at startup | Boot log; HTTP 500 rate on new endpoints | Closed twice, §6.5.5 |
| Single maintainer unavailable for a long period | Project | 3 | 5 | 15 | Documentation written for a successor | Time since the last recorded change | Open; mitigated only |
| Gateway amount not compared with the original | Security | 3 | 5 | 15 | Callback amount compared with the original | Payment integration tests | Closed, July 2026 |
| Administrative action recorded against a fixed identifier | Audit | 3 | 5 | 15 | Acting admin read from the token | Code review; audit-log check | Closed, July 2026 |
| Event capacity exceeded by concurrent registrations | Technical | 3 | 3 | 9 | Places counted across statuses; insert guarded | Concurrent-registration test | Closed, July 2026 |
| Payment backlog grows beyond the officers' time | Operational | 3 | 3 | 9 | Queue ordered by age; thirty-day flag | Age of the oldest unverified item | Open; not measured |
| Officer turnover loses operating knowledge | Project | 3 | 3 | 9 | Console usable without a developer; documentation | Three-year term (DC-09) | Open; mitigated only |

Every closed row was closed by a test that fails if the defect returns. The three open rows come from
the Association's size and volunteer structure and have no technical fix.

## 4.8 Research Ethics

The first question concerns the people interviewed. The study was not reviewed by a university ethics committee. Permission
to conduct it, to use the Association's records and to work with its members was given by the Government Haraganga
College Alumni Association. No written approval, reference number or approval date exists, and this is not
equivalent to institutional review.

Consent from interview participants was verbal and not documented. Participation was voluntary and unpaid, and
participants were told how the material would be used. They are identifiable members of a small association, so none
is named. Consent to this study from members whose records the test environment holds was also verbal.

Three limitations follow. A participant who wished to withdraw has no documented statement to withdraw. The scope of
consent can be asserted but not shown. A later study could not establish that these people agreed to reuse. Section 13.2
therefore recommends a written line on research use in the registration form.

The second question concerns the members' personal data, which the test environment holds and which the maintainer saw
during development. The front matter's Ethics Statement and Section 8.9, on personal data, answer it with purpose
limitation, minimisation, default non-disclosure and a stated retention position, because Bangladesh's data-protection
statute was in draft. No real member data appears in this dissertation. Every figure, screenshot and fixture
is synthesised.

## 4.9 Limitations of the Chosen Method

The dual role of researcher and sole developer is the limitation that matters most. Every finding in Chapter 9 and
every judgement in Section 12.7 was reached by the person who wrote the code. The formal technical review of Section 3.8 is the
one point where someone else, an officer of the Association, checked the work.

The requirements and the architecture were not fixed before building began. This dissertation presents the state
reached by December 2026; Section 11.8, on change management, records the changes.

This is a single-case study in Runeson and Höst's sense [10]. Carrying its results to another association needs the
argument of Section 12.11, the reflection on what transfers.

## 4.10 Summary

The method is design science research, run as three cycles and six activities, and delivered through
one hundred and one work packages gated by automated tests. Section 4.5 names the parts of the evaluation plan that were
not carried out. Participants' consent was verbal, and that gap stays open. Chapter 5 models the system.

---

## Figures and Tables

### Table 4.3 — Evaluation plan

| RQ | Criterion | Metric | Instrument | Threshold |
| --- | --- | --- | --- | --- |
| RQ1 | Requirement set fit for the domain | Requirement coverage; FTR defect count | Requirement tags on the tests; findings log | 100% of Must traced; FTR defects resolved or recorded |
| RQ2 | Architecture satisfies quality-attribute scenarios at bounded cost | Coupling, cohesion, maintainability; running cost | Static analysis, §9.12; cost estimate, §10.6 | Thresholds of Table 4.1; cost within the Association's means |
| RQ3 | Governance rules encoded without loss of procedural legitimacy | DC-to-code trace; ASVS on governance endpoints | Appendix B, DC column; §8.11 | Every DC of priority M traced and enforced |
| RQ4 | Measured quality against ISO/IEC 25010 | All metrics of Table 4.1 | As listed | As listed |

### Figure 4.1 — Design Science Research framework with this project's instantiation labelled

```mermaid
flowchart TB
    subgraph ENV["Environment"]
      direction LR
      E1[GHC Alumni Association] ~~~ E2[Constitution v4.2, election papers] ~~~ E3[Manual: paper, cash, ledger]
    end
    subgraph DSR["Design Science Research"]
      direction LR
      B[Build: Ch 5–7 artefact] <--> E[Evaluate: Ch 9, 12]
    end
    subgraph KB["Knowledge base"]
      direction LR
      K1[Literature review, Ch 2] ~~~ K2[ISO/IEC 25010, 29148, 42010] ~~~ K3[OWASP ASVS]
    end
    ENV <-->|"Relevance cycle: requirements<br/>and field test down,<br/>artefact and findings up"| DSR
    DSR <-->|"Rigour cycle: theories<br/>and methods up, additions<br/>to knowledge down, §13.1"| KB
```

### Figure 4.2 — Process model diagram of the adopted incremental lifecycle

```mermaid
flowchart LR
    S([Work item: defect,<br/>request, finding]) --> D[Design against<br/>the architecture] --> C[Construct,<br/>self-test] --> G{{Done?<br/>§3.5 list}}
    G -->|fails| C
    G -->|passes| M[Merge, update<br/>project map] --> R[Deploy to pre-<br/>production, Ch 10]
    R -.->|next item| S
```

### Figure 4.3 — Risk exposure matrix

```mermaid
quadrantChart
    x-axis Low Probability --> High Probability
    y-axis Low Impact --> High Impact
    quadrant-1 Act first
    quadrant-2 Monitor closely
    quadrant-3 Accept
    quadrant-4 Act, low urgency
    Maintainer absent: [0.40, 0.92]
    Payment bypass: [0.40, 0.84]
    Admin attribution: [0.40, 0.76]
    Capacity race: [0.40, 0.69]
    Verification backlog: [0.40, 0.62]
    Officer turnover: [0.40, 0.55]
    Date-format drift: [0.86, 0.90]
    Stale schema and seed: [0.86, 0.76]
```
