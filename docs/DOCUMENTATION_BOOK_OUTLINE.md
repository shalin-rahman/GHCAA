# GHCAA Alumni Association Platform — Contents of the Project Documentation Book

**Purpose of this document.** It sets out the chapter structure, section headings, diagram
inventory and reference standards of the project documentation book. It is not the book itself. The
book's build compares the two and fails when a chapter or section differs.

**Scale.** Four parts, thirteen chapters, front and back matter, thirty-six figures and twenty-eight
tables in the body, three appendices.

**Page budget: 70 to 75 pages from Chapter 1 to the end of the References.** Decided on 30 and 31
December 2026. The pages are counted in the Word file, with body text and tables at 11pt and line
spacing of 1.15, and the PDF that is handed in is saved from Word. Front matter and appendices are not
counted. Long tables sit in the appendices. The older targets of under 100 pages (27 September) and
80 to 90 pages counted from the HTML no longer apply.

Layout rules that already save pages, set in `docs/book/build/`:

- no Part divider pages; the Part heading sits at the top of its first chapter's first page
- diagrams are never enlarged past their natural size, and still pass the 7pt and overlap audit
- table rows are single-spaced and compact, and a table over six rows may split across pages with
  its header repeated, so no mid-sized table leaves a gap behind it

Pages per chapter in the Word file on 31 December 2026:

| Chapter | Pages |
|---|---|
| 1 Introduction | 5 |
| 2 Literature and systems review | 7 |
| 3 Requirements engineering | 8 |
| 4 Methodology | 6 |
| 5 System analysis and behavioural modelling | 6 |
| 6 System architecture and design | 11 |
| 7 Implementation | 5 |
| 8 Security, privacy and trust | 7 |
| 9 Verification, validation and quality assurance | 4 |
| 10 Deployment and operations | 2 |
| 11 Project management | 6 |
| 12 Results | 4 |
| 13 Conclusion | 1 |
| References | 3 |
| **Counted range** | **75** |

A chapter that has to grow takes the page from another chapter, and the change is written here. No
requirement, finding, limitation, figure or citation is dropped to save a page. Tracked as item 67.5
in `docs/TODO.md`.

**Appendix policy.** The appendices as originally specified came to 231–357 pages, which is longer
than the dissertation they support. That figure was not padding: it followed from what they promised
against real counts, being 276 endpoints for the API reference, 49 tables and their DDL for the data
dictionary, 898 automated tests for the test-case suite, and about forty-four remaining use-case
descriptions. Printing them
in full would have put the volume past 400 pages.

The decision is that only appendices an examiner needs in the bound copy are printed. Everything
exhaustive is a generated artefact in the repository, or a document delivered beside the
dissertation, and the book cites it precisely enough to be checked. This is the pattern the body
already uses: Table 6.1 lists the main controllers and names where the full catalogue lives. Nothing is lost that a reader could not open; a sixty-page printed API reference is not read
by anyone.

**Front matter to state the length.** State the page count on the title page or in the
contents, so a reader knows what they are holding.

**Figure and table numbers in this document.** The "Figures and tables" list under each chapter below
is taken from the book's captions. The book numbers in bound order, which
`docs/book/build/renumber.py` assigns. Where the two disagree, the book is right.

**Conventions applied throughout the book**

- Front matter numbered in lower-case Roman; the body restarts at Arabic 1.
- Figures numbered `Figure <chapter>.<n>` in bound order, tables `Table <chapter>.<n>`, code listings `Listing <chapter>.<n>`; tables and figures each carry a list in the front matter, rebuilt from the captions at build time.
- Every figure is drawn to print on one A4 page at a label size of at least 7pt, which the build measures and enforces; `docs/book/README.md` states how a diagram that does not meet that is fixed.
- Every figure caption states what the figure shows and the project artefact it was derived from, for example: *"Figure 6.3 — Entity–Relationship model of the 93 mapped entities; derived from `GHCAA.Infrastructure/Data/ApplicationDbContext.cs`."*
- Citations in IEEE numeric style; every non-obvious claim carries a citation.
- Code in the body appears as short illustrative extracts of no more than thirty lines, each discussed in the text; complete listings stay in the repository at the commit Section 7.1 names.
- UML 2.5 notation for all object-oriented models.

---

## Front Matter

In the order and style of `docs/book/sample_book/Project Report Template.docx`. Each starts a new page.

- Cover — grey, with the IIT logo; not in the sample
- Title page, in the sample's wording
- Signature Page (project, author, date submitted, supervisor, supervisor's approval)
- Declaration of Originality — not in the sample
- Acknowledgements
- Abstract, with the keywords beneath it — 250–350 words: context, problem, method, artefact, evaluation, finding.
- Table of Contents
- List of Tables
- List of Figures
- List of Abbreviations and Acronyms
- Glossary of Domain Terms
- Statement of Contributions — what is novel, what is engineering, what is reused
- Ethics Statement and Data-Protection Declaration

---

# PART I — PROBLEM AND CONTEXT

## Chapter 1 — Introduction

- **1.1** Research Context: Alumni Relations as an Institutional Function
- **1.2** Problem Domain: the Govt. Haraganga College Alumni Association
- **1.3** Problem Statement
- **1.4** Conceptual Framework — the whole in one view before the detail: the rule set, current practice and the operating reality as inputs; the platform as the designed artefact built and evaluated over increments; the artefact and the evidence about it as outputs; and the evaluation findings returning as requirements
- **1.5** Research Questions, each answerable by evidence presented in this document
  - RQ1 — What functional and quality requirements characterise an alumni-management platform for a resource-constrained institution in a low-bandwidth, mobile-first, cash-and-manual-payment context?
  - RQ2 — Which architectural approach best satisfies those requirements under a single-maintainer, low-budget sustainability constraint, and at what cost?
  - RQ3 — To what extent can institutional governance processes (constitution, elections, committee terms, member voting) be encoded as software without loss of procedural legitimacy?
  - RQ4 — What measurable quality is achieved by the resulting artefact against ISO/IEC 25010 characteristics, and what does that reveal about the approach?
- **1.6** Aims and Objectives, each objective mapped to a research question
- **1.7** Scope, Delimitations and Assumptions
- **1.8** Research Method in Brief, with forward reference to Chapter 4
- **1.9** Contributions of this Work
- **1.10** Stakeholders and Beneficiaries
- **1.11** Structure of the Dissertation

**Figures and tables**

- Figure 1.1 — Context diagram (DFD Level 0): platform boundary and external entities

---

## Chapter 2 — Literature Review and Related Work

Written to Kitchenham & Charters' guidance, scaled to a structured review; the protocol actually
followed is stated in Section 2.2.

- **2.1** Review Objectives and Questions
- **2.2** Review Protocol — sources searched, search strings, date range, inclusion and exclusion criteria, screening procedure, number of records at each stage
- **2.3** Alumni Relations and Engagement: the Institutional Literature
- **2.4** Community and Membership Platforms: Academic Treatment
- **2.5** Architectural Literature
  - **2.5.1** Layered and hexagonal/clean architecture: claims and critiques
  - **2.5.2** Monolith versus microservices for small-team systems
  - **2.5.3** Architectural sustainability and maintainability evidence
- **2.6** Web and Mobile Engineering Literature
- **2.7** Digital Governance, Electronic Voting and Procedural Legitimacy — the literature bounding RQ3, including the reasoning for which this system does not claim to be a secure-election system
- **2.8** Security and Privacy Engineering Baselines — OWASP ASVS, STRIDE, data-protection principles
- **2.9** Survey of Existing Systems and Products
  - **2.9.1** Commercial alumni platforms
  - **2.9.2** Open-source community and membership systems
  - **2.9.3** General-purpose CRM adapted to alumni use
- **2.10** Comparative Analysis and Evaluation Criteria
- **2.11** Research Gap — the argued transition from the literature to this work
- **2.12** Summary

**Figures and tables**

- Figure 2.1 — Study selection flow
- Figure 2.2 — As-is process model of current manual practice (BPMN, abstracted)
- Figure 2.3 — Positioning chart: governance depth against annual operating cost
- Table 2.1 — Review protocol summary
- Table 2.2 — Feature and capability comparison
- Table 2.3 — Gap table

---

## Chapter 3 — Requirements Engineering

- **3.1** Sources of the Requirements — the four sources named, and what the Source column of Section 3.3 records. How each was worked, who took part and the ethical position belong to the method and are in Sections 4.6 and 4.8; this chapter specifies from the output rather than restating the procedure
- **3.2** Requirements Analysis and Negotiation
- **3.3** Requirements Specification, structured to ISO/IEC/IEEE 29148
  - **3.3.1** Membership, Registration and Profile
  - **3.3.2** Authentication, OTP and Session Management
  - **3.3.3** Events, Registration, Attendance and Gallery
  - **3.3.4** Payments, Dues and Financial Records
  - **3.3.5** News, Notices and Communication
  - **3.3.6** Governance — Executive Committee terms, Constitution Hub, elections, polls and voting
  - **3.3.7** Administration, Configuration and Site Content
  - **3.3.8** Mobile Application Requirements
  - **3.3.9** Job Board — added after the elicitation of Section 3.1 closed, on a dated request recorded in the tracker; the Source column carries R for requirements of that provenance
- **3.4** Non-Functional Requirements and Quality-Attribute Scenarios — functional suitability, performance efficiency, compatibility, usability, reliability, security, maintainability, portability — cross-referenced to the FURPS+ model. The 2011 edition is named deliberately: 25010:2023 renames usability as interaction capability and portability as flexibility and adds safety, and the written Section 3.4 states why the identifiers were not reclassified
  - Quality-Attribute Scenarios — each non-functional requirement expressed as source, stimulus, artefact, response and response measure
- **3.5** Use Cases, User Stories and the Definition of Done
  - User Stories, Acceptance Criteria and the Definition of Done
- **3.6** Requirements Prioritisation and Traceability
  - Requirements Traceability — the chain from constitutional clause to requirement to rule to test, and its limits: the matrix in Appendix B is an extract, a script fills its Test column from the requirement tags on the tests, and a row without a tagged test is reported as a gap
- **3.7** Domain Constraints — constitutional and electoral rules the software must not violate, each classified as deterministic, state, evidence, procedural or authority, which fixes what the software is permitted to do with it and supplies the answer to RQ3 in Section 12.6, where the research questions are answered
- **3.8** Feasibility Analysis and Requirements Validation — technical, economic, operational, schedule, legal and ethical
  - Requirements Validation and Formal Technical Review
- **3.9** Specification-Driven Development and the Spec Kit Artefacts — the specification constitution, the thirty spec folders under `docs/specs/`, the as-built domain specs 012 to 020 with their Evidence and Gaps sections, and the limit that they were reverse-engineered from code already written
- **3.10** Summary

**Figures and tables**

- Figure 3.1 — Domain model, analysis level: membership, obligations and payment
- Figure 3.2 — Domain model, analysis level: participation, governance and content
- Figure 3.3 — Quality-attribute utility tree
- Figure 3.4 — System-level use-case diagram, packaged
- Figure 3.5 — Actor generalisation hierarchy
- Table 3.1 — Feasibility summary
- The requirement tables, use-case descriptions, review defects and as-built specifications are in Appendix A; the traceability matrix is Appendix B

---

# PART II — METHOD AND DESIGN

## Chapter 4 — Methodology

- **4.1** Research Paradigm and Philosophical Position — pragmatism; artefact-centred inquiry
- **4.2** Design Science Research as the Governing Method — Hevner's relevance, design and rigour cycles and Peffers' six activities, instantiated for this project
- **4.3** Mapping Design Science Activities to the Work Performed
- **4.4** Software Process Model and its Justification — incremental and iterative delivery evaluated against waterfall, spiral and agile alternatives, with the single-maintainer and unpaid-hours constraints as the deciding factors
- **4.5** Evaluation Strategy and Metrics — what is measured, with which instrument, against which baseline, and what result counts as failure; defined here, before Chapter 12 reports it
  - **4.5.1** Functional evaluation — requirement coverage and traceability closure
  - **4.5.2** Quality evaluation — static product metrics and test adequacy
  - **4.5.3** Performance evaluation — workload model, endpoints measured, environment, and the reduction from a concurrent-load measurement to a single-client latency measurement, with the reason
  - **4.5.4** Security evaluation — ASVS-level checklist and threat-model coverage, carried out as the author's self-assessment and labelled as one
  - **4.5.5** Usability evaluation — four task scripts, one for ordinary members and one for each of the three offices, the System Usability Scale, and a heuristic walkthrough for the flows the sessions do not reach; instruments delivered in `docs/book/instruments/`
  - **4.5.6** Expert and stakeholder evaluation — protocol and participants
  - Metrics Definition — formula, tool and interpretation threshold for each metric, stated in advance of measurement
- **4.6** Data Collection and Analysis Procedures
  - **4.6.1** Elicitation techniques — document analysis of the constitution and election rules, stakeholder interviews, observation of current practice, competitor analysis, in the order applied and each chosen for what the previous one could not reach
  - **4.6.2** Participants, sampling and instruments — purposive sampling, the ten participants by role, the author's own position among them, and the interview, observation and coding instruments
  - **4.6.3** Analysis procedures — the four kinds of data collected and the analysis treatment each receives
- **4.7** Risk Management: the RMMM plan — risk identification, projection by probability and impact, the RMMM table, and the risk-monitoring record kept during the project
- **4.8** Research Ethics — consent, anonymisation, personal-data handling, storage and retention. This section owns the research-ethics account, both the participant question and the live-member-data question; the front-matter declaration states the position and Chapter 3 does not repeat it
- **4.9** Limitations of the Chosen Method
- **4.10** Summary

**Figures and tables**

- Figure 4.1 — Design Science Research framework with this project's instantiation labelled
- Figure 4.2 — Process model diagram of the adopted incremental lifecycle
- Figure 4.3 — Risk exposure matrix
- Table 4.1 — Metric definitions
- Table 4.2 — RMMM table
- Table 4.3 — Evaluation plan

---

## Chapter 5 — System Analysis and Behavioural Modelling

- **5.1** Analysis Approach — structured and object-oriented models used complementarily, and why
- **5.2** Structured Analysis: Data-Flow Modelling
  - **5.2.1** Context and Level 1
  - **5.2.2** Level 2 decompositions of the critical processes, with the process specifications in Appendix A.15 and the data stores in Appendix A.16
- **5.3** Object-Oriented and Behavioural Analysis
  - **5.3.1** Noun and verb analysis; candidate classes
  - **5.3.2** CRC modelling — class, responsibilities, collaborators
  - **5.3.3** Relationships and flows
  - Behavioural Modelling — activity, sequence and interaction views
- **5.4** State Modelling of Long-Lived Entities
- **5.5** Business Rules Catalogue — including the rules imported from the association's constitution and election code, each tagged with the article that mandates it
- **5.6** Data Modelling and Analysis Model Review — conceptual only. The logical and physical progression belongs to Section 6.5.1 and is not repeated here; Section 5.6 stops where persistence concerns begin
  - **5.6.1** Conceptual to logical progression
  - **5.6.2** Multiplicities worth stating explicitly
  - Analysis Model Review and Validation
- **5.7** Summary

**Figures and tables**

- Figure 5.1 — DFD Level 1
- Figure 5.2 — Activity diagram: registration and administrative approval
- Figure 5.3 — Activity diagram: payment declaration and verification
- Figure 5.4 — BPMN process diagram of the election cycle
- Figure 5.5 — Sequence diagram: payment declaration and verification
- Figure 5.6 — State-machine diagram: member lifecycle
- Figure 5.7 — State-machine diagram: payment and declaration
- Figure 5.8 — Sequence diagram: login with OTP, token issue
- Table 5.1 — Business rules catalogue
- Table 5.2 — CRC card set for the analysis classes with the widest collaboration surface
- The DFD Level 0 view is Figure 1.1. The Level 2 process specifications are Appendix A.15 and the data stores Appendix A.16

---

## Chapter 6 — System Architecture and Design

- **6.1** Design Goals, Principles and Constraints
- **6.2** Architectural Alternatives Considered and the Decision Taken
- **6.3** Architectural Design — Clean Architecture
- **6.4** Component and Interface Design
- **6.5** Data Design
  - **6.5.1** Conceptual, logical and physical progression
  - **6.5.2** Normalisation and its deliberate exceptions
  - **6.5.3** Indexing strategy
  - **6.5.4** Multi-provider portability
  - **6.5.5** Seeding and runtime data-synchronisation strategy
- **6.6** Security Architecture
- **6.7** Web and Mobile User-Interface Design
- **6.8** Configuration-Driven Design
- **6.9** Design Principles and Patterns
  - **6.9.1** Principles applied
  - **6.9.2** Principles deliberately traded away
  - **6.9.3** Patterns applied
  - **6.9.4** Anti-patterns identified
- **6.10** Architecture Decision Records and Design Verification
- **6.11** Summary

**Figures and tables**

- Figure 6.1 — High-level architecture diagram
- Figure 6.2 — Entity–relationship diagram, identity and records sub-model
- Figure 6.3 — Entity–relationship diagram, standing and money sub-model
- Figure 6.4 — Entity–relationship diagram, events and participation sub-model
- Figure 6.5 — Entity–relationship diagram, governance sub-model
- Figure 6.6 — Entity–relationship diagram, election roll and nominations sub-model
- Figure 6.7 — Entity–relationship diagram, voting and count sub-model
- Figure 6.8 — Component diagram with provided and required interfaces
- Figure 6.9 — Middleware pipeline diagram
- Figure 6.10 — Navigation and route map
- Table 6.1 — API endpoint catalogue (main controllers)
- Table 6.2 — Design pattern catalogue
- Table 6.3 — Anti-patterns
- Table 6.4 — ADR index
- Table 6.5 — Quality-attribute scenario to architectural tactic mapping
- The data dictionary is Appendix C
- Class, package, object and composite-structure diagrams, wireframes and the trade-off radar chart are not drawn. The ER sub-models and Figure 6.8 carry the structure, and the system is built, so a wireframe drawn now would not show intent

---

# PART III — CONSTRUCTION AND VALIDATION

## Chapter 7 — Implementation

- **7.1** Development Environment, Toolchain and Reproducibility
- **7.2** Solution and Module Structure
- **7.3** Coding Standards, Conventions and Static Enforcement
- **7.4** Implementation of the Domain and Persistence Layers
- **7.5** Implementation of the Application and Business Services — persisted election workflow,
  communication delivery logging, channel-aware email/SMS dispatch, and member-scoped history
- **7.6** Implementation of the API Layer
- **7.7** Web Client, Mobile Client and Real-Time Features
  - Implementation of the Mobile Client
  - Real-Time Features
- **7.8** Security Implementation
- **7.9** Document Generation — identity cards, certificates, credential PDFs
- **7.10** Constitution Publication Pipeline — the always-latest invariant, the extraction tool, and why the naive approach fails on a live database
- **7.11** Third-Party Libraries: selection criteria, licence review and justification
- **7.12** Software Configuration Management — version control strategy, branching model, change control and release identification
- **7.13** Notable Implementation Challenges and Their Resolution, presented as symptom, hypothesis, evidence and resolution
- **7.14** Institution Profile Packs and White-Label Configuration — the profile-pack mechanism, the explicit-selection guard that keeps an unset `ORG_PROFILE` unchanged, and the two latent seed-loading defects its seed-data move exposed
- **7.15** Summary

**Figures and tables**

- Table 7.1 — Size metrics by layer: files and lines of code
- Table 7.2 — Selected third-party dependencies

---

## Chapter 8 — Security, Privacy and Trust

- **8.1** Security Objectives and Assumptions
- **8.2** Threat Modelling (STRIDE) — assets, entry points, trust boundaries, enumerated threats
- **8.3** Authentication and Session Security
- **8.4** Authorisation Model and the Role–Permission Matrix
- **8.5** Input Validation, Output Sanitisation and File Uploads
- **8.6** Transport Security, Browser Policy and Rate Limiting
- **8.7** Payment-Related Risk and the No-Gateway-Keys Posture — the security rationale for manual verification and its accepted operational cost
- **8.8** Governance Integrity — the attributable poll vote against the sealed election ballot, what
  neither can prove, the two governance rules the code does not enforce, with reference to Section 2.7
- **8.9** Personal Data: Lawful Basis, Minimisation, Consent, Retention and Subject Rights
- **8.10** Audit Logging and Non-Repudiation
- **8.11** OWASP ASVS Conformance and Residual Risks
- **8.12** Summary

**Figures and tables**

- Figure 8.1 — Threat model data-flow diagram with trust boundaries, STRIDE-annotated
- Figure 8.2 — Attack tree: member account takeover or fraudulent payment credit
- Figure 8.3 — Personal-data classification and flow diagram, with retention points
- Table 8.1 — STRIDE threat enumeration with mitigations and their implementation location
- Table 8.2 — Role × capability matrix
- Table 8.3 — OWASP ASVS conformance checklist (self-assessment, ASVS 4.0.3, level 2)
- Table 8.4 — Personal-data inventory: element, purpose, lawful basis, retention
- Table 8.5 — Residual risk register

---

## Chapter 9 — Verification, Validation and Quality Assurance

- **9.1** Verification and Validation Strategy and Test Levels
- **9.2** Software Quality Assurance Plan — the gates, the two formal reviews
- **9.3** Test-Case Design Techniques Applied — one table: technique, where used, limit
- **9.4** Unit and Component Testing
  - **9.4.1** Framework and the definition of a unit
  - **9.4.2** Test doubles — mocks, the in-memory provider, SQLite, and what each gives up
  - **9.4.3** Testing the business rules that carry constitutional force — the constraints with a tagged test
  - **9.4.4** Failure and exception paths
  - **9.4.5** Web client tests
- **9.5** Widget and Golden Testing — mobile client
- **9.6** Integration, System and End-to-End Testing
- **9.7** Regression Testing and Test Selection
- **9.8** Security Testing, mapped to the threat model of Chapter 8 and to OWASP ASVS
- **9.9** Performance and Load Testing — what was planned and why no figure exists
- **9.10** Usability and Accessibility Testing — instruments, the axe-core run, limits
- **9.11** User Acceptance Testing
- **9.12** Product Metrics, Static Analysis and Defect Analysis
  - **9.12.1** Size
  - **9.12.2** Complexity
  - **9.12.3** Coupling and cohesion — not measured
  - **9.12.4** Maintainability index and technical-debt estimate — not measured
  - **9.12.5** Test adequacy: coverage
- **9.13** Summary

**Figures and tables**

- Table 9.1 — Test-case design techniques and where they were used
- Table 9.2 — Test coverage by part, 21 December 2026

---

## Chapter 10 — Deployment and Operations

- **10.1** Deployment Architecture, Environments and Containers
- **10.2** Continuous Integration and Continuous Deployment
  - **10.2.1** Pipeline stages and the quality gates actually enforced
  - **10.2.2** Security in the pipeline — what is scanned since December 2026 and what is not
- **10.3** Database Provisioning, Configuration and Secrets
- **10.4** Observability — health addresses, logs, the missing alerting
- **10.5** Backup, Recovery, Release and Rollback
- **10.6** Operating Cost, Maintenance and Handover — the RQ2 evidence, and the bill that has not been itemised
- **10.7** Summary

**Figures and tables**

- None. The deployment is one container, one database and one file store, which Section 10.1 describes in words

---

## Chapter 11 — Project Management

Counts from the tracker carry the date they were taken and are not refreshed when the tracker moves.
`python docs/book/build/wbs.py` derives the schedule and effort figures.

- **11.0** The Four P's Applied
- **11.1** Process Model in Practice and its Deviations from Plan — the share of work that arrived unplanned
- **11.2** Work Breakdown Structure — the five units and the five streams
- **11.3** Scheduling, Task Network and Critical Path
  - **11.3.1** CPM summary ordered by float
  - **11.3.2** Crashing analysis
- **11.4** Effort Estimation — function points of the delivered system; no effort derived from them
  - **11.4.1** Two estimates compared
  - **11.4.2** The estimate against the actual
- **11.5** How the Implementation Time Was Optimised
  - **11.5.1** Sizing the delivered code
  - **11.5.2** The four reductions, each with its evidence
  - **11.5.3** The result and its sensitivity
  - **11.5.4** What this cost
- **11.6** Progress Tracking and Earned Value — no weekly record was kept, so SPI and CPI are not computed
- **11.7** Team Structure and Responsibilities
- **11.8** Configuration and Change Management in Practice
- **11.9** Risk Monitoring Record — reads Table 4.2; one information sheet
- **11.10** Quality Assurance Activities Performed — against the definition of done in Section 3.5
- **11.11** Lessons in Project Management
- **11.12** Summary

**Figures and tables**

- Table 11.1 — Component activity list, CPM summary ordered by float
- Table 11.2 — Unadjusted function-point count
- Table 11.3 — General system characteristics and technical complexity factor
- Table 11.4 — Delivered size by kind, at a stated production rate

---

## Chapter 12 — Results

This chapter reports the evaluation planned in Section 4.5, the evaluation strategy. Nothing is measured here
that was not defined there.

- **12.1** Overview of the Delivered Artefact
- **12.2** Functional Evaluation — Must requirements with and without a tagged test
- **12.3** Quality Evaluation against ISO/IEC 25010 — each metric of Table 4.1 beside its result
- **12.4** Performance, Security and Usability Results
- **12.5** Stakeholder and Expert Evaluation
- **12.6** Answering the Research Questions — each with its evidence and how far that evidence reaches
- **12.7** Discussion
- **12.8** Comparison against the Existing Manual System — a description, because no task was timed
- **12.9** Threats to Validity — construct, internal, external and conclusion validity
- **12.10** Limitations of the Artefact
- **12.11** Reflection on the Design Science Contribution
- **12.12** Summary

**Figures and tables**

- Figure 12.1 — Approvals queue of the admin portal, with two pending applications
- Figure 12.2 — Member dashboard after the first login
- Figure 12.3 — Digital membership card
- Table 12.1 — Quality metrics: target and result

---

## Chapter 13 — Conclusion

- **13.1** Summary of the Work and its Contributions
- **13.2** Practical Implications for Similar Institutions — with the consent recommendation of Section 4.8
- **13.3** Lessons Learned — technical, methodological and organisational
- **13.4** Future Work
  - **13.4.1** Near-term functional roadmap
  - **13.4.2** Technical debt and reengineering priorities
  - **13.4.3** Research directions opened by this work
- **13.5** Concluding Remarks

**Figures and tables:** none.

---

## Back Matter

- References — IEEE numeric style, every entry cited in the body

**Printed in the bound volume**, outside the page count of the body:

- Appendix A — Requirement Tables: the FR, NFR, use-case, inspection, process and data-store tables that Chapters 3 and 5 cite
- Appendix B — Traceability Matrix: a representative extract, its Test column generated from the requirement tags
- Appendix C — Data Dictionary: the columns that carry a business rule

Ethics is reported in Section 4.8, on research ethics. A similarity report is added at submission if the department asks for one.

**Delivered beside the dissertation, not bound into it.** Each is cited in the body precisely enough
to be checked, and each is a generated artefact or a standalone document rather than typeset prose:

| Material | Where it lives | Why it is not printed |
|---|---|---|
| Complete use-case descriptions | repository, `docs/SRS.md`; Appendix A.12 lists every case | full descriptions repeat one structure |
| Complete requirements specification | repository, `docs/SRS.md`; Appendix A carries the catalogue in full already | printing it twice adds pages, not evidence |
| Data dictionary and schema DDL | generated from `ApplicationDbContext` and the migrations | 93 tables would fill most of a volume; Appendix C prints the columns that carry a rule |
| Complete API reference | generated OpenAPI document | 443 endpoints would fill most of a volume; Table 6.1 lists the main controllers |
| Complete test-case suite and results | test-runner output, committed per release | more than 3,000 tests cannot be printed usefully; §9.12 reports the figures that matter |
| Source-code listings | the repository itself, at a named commit | the book quotes the extracts it discusses, in place, per the thirty-line rule |
| Literature review protocol, search strings, screening log | separate document | 4–6 pages read by nobody once §2.2 states the protocol |
| Evaluation instruments and raw evaluation data | separate document | needed for scrutiny, not for reading; cite and supply on request |
| Installation, user and administrator manuals | separate documents, versioned with the product | operational documents with their own lifecycle |
| Architecture decision records in full | repository, `docs/` | Table 6.4 indexes them; the full text is a living record, not a snapshot |

- Index — only if the programme requires one. It costs 4–6 pages and a full-text PDF is searchable.

---

## Diagram Inventory

Every figure the book prints, in bound order. Diagram types listed here before 31 December 2026 and
not below were dropped or set as text or tables.

| Figure | Depicts |
| --- | --- |
| 1.1 | Context diagram (DFD Level 0): platform boundary and external entities |
| 2.1 | Study selection flow |
| 2.2 | As-is process model of current manual practice (BPMN, abstracted) |
| 2.3 | Positioning chart: governance depth against annual operating cost |
| 3.1 | Domain model, analysis level: membership, obligations and payment |
| 3.2 | Domain model, analysis level: participation, governance and content |
| 3.3 | Quality-attribute utility tree |
| 3.4 | System-level use-case diagram, packaged |
| 3.5 | Actor generalisation hierarchy |
| 4.1 | Design Science Research framework with this project's instantiation labelled |
| 4.2 | Process model diagram of the adopted incremental lifecycle |
| 4.3 | Risk exposure matrix |
| 5.1 | DFD Level 1 |
| 5.2 | Activity diagram: registration and administrative approval |
| 5.3 | Activity diagram: payment declaration and verification |
| 5.4 | BPMN process diagram of the election cycle |
| 5.5 | Sequence diagram: payment declaration and verification |
| 5.6 | State-machine diagram: member lifecycle |
| 5.7 | State-machine diagram: payment and declaration |
| 5.8 | Sequence diagram: login with OTP, token issue |
| 6.1 | High-level architecture diagram |
| 6.2 | Entity–relationship diagram, identity and records sub-model |
| 6.3 | Entity–relationship diagram, standing and money sub-model |
| 6.4 | Entity–relationship diagram, events and participation sub-model |
| 6.5 | Entity–relationship diagram, governance sub-model |
| 6.6 | Entity–relationship diagram, election roll and nominations sub-model |
| 6.7 | Entity–relationship diagram, voting and count sub-model |
| 6.8 | Component diagram with provided and required interfaces |
| 6.9 | Middleware pipeline diagram |
| 6.10 | Navigation and route map |
| 8.1 | Threat model data-flow diagram with trust boundaries, STRIDE-annotated |
| 8.2 | Attack tree: member account takeover or fraudulent payment credit |
| 8.3 | Personal-data classification and flow diagram, with retention points |
| 12.1 | Approvals queue of the admin portal, with two pending applications |
| 12.2 | Member dashboard after the first login |
| 12.3 | Digital membership card |

---

## Standards and Sources the Book Is Written Against

| Area | Standard / source |
| --- | --- |
| Requirements specification | ISO/IEC/IEEE 29148 (supersedes IEEE 830) |
| Architecture description | ISO/IEC/IEEE 42010 |
| Design description | IEEE 1016 |
| Product quality model | ISO/IEC 25010 (primary); FURPS+ as practitioner cross-reference |
| Quality in use and usability | ISO 9241-11; ISO/IEC 25022 |
| Test documentation | ISO/IEC/IEEE 29119 (supersedes IEEE 829) |
| Software quality assurance planning | IEEE 730 |
| Configuration management | IEEE 828 |
| Accessibility | WCAG 2.1 AA |
| Application security verification | OWASP ASVS; OWASP Top 10 |
| Threat modelling | Shostack, *Threat Modeling*; Microsoft STRIDE |
| Research method | Hevner et al. (2004); Peffers et al. (2007); Runeson & Höst (2009) |
| Empirical method and validity | Wohlin et al., *Experimentation in Software Engineering* |
| Literature review protocol | Kitchenham & Charters, systematic review guidelines; PRISMA |
| Architecture evaluation | Bass, Clements & Kazman, *Software Architecture in Practice* (ATAM, utility trees) |
| Design patterns | Gamma et al.; Fowler, *Patterns of Enterprise Application Architecture*; Evans, *Domain-Driven Design* |
| Clean and hexagonal architecture | Martin, *Clean Architecture*; Cockburn, hexagonal architecture |
| Software engineering process, metrics, estimation, scheduling, risk and testing technique | Pressman & Maxim, *Software Engineering: A Practitioner's Approach*, 8th ed., reference [44] of the book. Chapters 24 to 28 of the 7th-edition slide set (project management concepts, process and project metrics, estimation, project scheduling, risk analysis) and a precedence-diagram-method exercise are held locally under `docs/materials/`, which is git-ignored: they are third-party copyrighted teaching material, for reading rather than redistribution, and nothing is quoted from them in the book |
| Estimation models | Boehm, COCOMO II; IFPUG function-point counting practices |
| Project management | PMBOK Guide |

---

## Source Material Available in the Project Repository

Most diagrams are derived from artefacts that already exist in the repository. Research framing,
evaluation data and literature are the material that must be produced.

| Chapter / diagram group | Derived from |
| --- | --- |
| Architecture, layering, middleware, data flows | `docs/ARCHITECTURE.md`, `docs/PROJECT_MAP.md` |
| Class diagrams, ER model, data dictionary, API catalogue | `docs/PROJECT_MAP.md`, `GHCAA.Infrastructure/Data/ApplicationDbContext.cs`, the API controllers |
| Use cases, functional requirements, traceability | `docs/SRS.md`, `docs/FEATURES.md` |
| Business rules, state machines, payment flow | `docs/BUSINESS_FINDINGS.md`, `docs/PAYMENT_GATEWAY_WORKFLOW.md` |
| Configuration-driven design and feature flags | `docs/CONFIG_DRIVEN_FRAMEWORK.md` |
| Deployment, CI/CD, environments, cost model | `docs/RENDER_DEPLOYMENT.md`, `Dockerfile`, the workflow files |
| Test strategy, coverage, defect analysis | `docs/BUSINESS_TEST_CHECKLIST.md`, `docs/archive/COVERAGE_SNAPSHOT_2026-05-26.md`, the test projects |
| User-interface design, tokens, shared controls | `docs/archive/UI_FIX_PLAN.md`, `docs/SHARED_PROFILE_COMPONENTS.md`, `GHCAA.Web/src/styles.scss` |
| Governance, constitution and election processes | `docs/CONSTITUTION_PUBLISHING.md`, `docs/Elections/`, the ratified constitution |
| Schedule, work breakdown, change log, decision records | `docs/TODO.md`, `docs/FORUM_PLAN_2026-05.md`, the version-control history |
| Product metrics — complexity, coupling, size | Static analysis over the solution, generated for §9.12 |
| Literature, evaluation data, validity analysis | Produced during the research; not present in the repository |
