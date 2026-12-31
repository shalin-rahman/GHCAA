![IIT logo](figures/iit-logo-grey.png)

Institute of Information Technology, University of Dhaka

# GHCAA Alumni Association Platform

## Design, Development and Evaluation of a Specification-Driven, Reusable Alumni Management Platform for Resource-Constrained Institutions

**Md Habibur Rahman**

Roll 2507220, 7th Batch

{{build-month-year}}

---

Design, Development and Evaluation of a Specification-Driven, Reusable Alumni Management Platform for Resource-Constrained Institutions: The GHCAA Case

A Project

Presented to the

University of Dhaka, Bangladesh

In Partial Fulfillment

Of the Requirements for the Degree

Master in Information Technology (MIT)

By

**Md Habibur Rahman**

Roll 2507220, 7th Batch

{{build-month-year}}

---

## Signature Page

**PROJECT:** Design, Development and Evaluation of a Specification-Driven, Reusable Alumni Management Platform for Resource-Constrained Institutions: The GHCAA Case

**AUTHOR:** Md Habibur Rahman<br>Roll 2507220, 7th Batch<br>Master in Information Technology (MIT)

**DATE SUBMITTED:** {{build-month-year}}

**SUPERVISED BY:** Dr. Kazi Muheymin-Us-Sakib<br>Professor<br>Institute of Information Technology, University of Dhaka

**SUPERVISOR'S APPROVAL:** ______________________________<br>Date: ______________

---

## Declaration of Originality

I declare that this dissertation and the software artefact it describes are my own work. Where the
work of others has been used it is cited in the text and listed in the References. The platform
described in Part III was written by me as sole maintainer; the main third-party libraries are
listed in Chapter 7, and no part of the codebase has been submitted for any other
award.

The governing documents of the Association reproduced or summarised in this dissertation, that is
the Constitution v4.2 and the seven election documents, are the property of the Association and are
used with its permission. They are the source of the domain constraints in Section 3.7, not my invention.

Signature: ____________________   Date: ____________

---

## Acknowledgements

I thank Dr. Kazi Muheymin-Us-Sakib, Professor at the Institute of Information Technology, University
of Dhaka, who supervised this work.

Three officers of the Association gave time this project could not have done without. The President
made the case for it to the Executive Committee and settled the questions only the chair could
settle. The Member Secretary sat through the sessions that turned the membership rules into
requirements, and corrected me on how the roll is actually kept rather than how the constitution
describes it. The Law Secretary read the constitutional articles against the rules I had encoded from
them, and found the two places where my reading was wrong before any of it reached a member.

I thank the college administration for permission to use the institutional name and crest under
Article I Section 5, and the members who tested registration and payment on their own handsets, over
their own mobile data, and reported what did not work.

Officers and members are identified here by office rather than by name, for the reason given in
Section 4.8, on research ethics.

---

## Abstract

Many alumni associations at public colleges in Bangladesh run on paper. Rolls are kept in
spreadsheets or ledgers, subscriptions are collected in cash at reunions, and the constitution is a
printed document whose current version only the officers holding it can be sure of. The Govt. Haraganga
College Alumni Association is representative: founded in 2025 with a written constitution, an elected
fifteen-position Executive Committee and a three-year election cycle, it had no digital record of who
its members were.

This dissertation reports the design, construction and evaluation of a platform for that
association, conducted as a design science research study. The problem is not a lack of alumni
software. Commercial products assume what this institution cannot supply: payment gateway
credentials, a licence budget, technical staff and a bandwidth-rich membership. The institution
also has a written constitution whose provisions the software must respect, not reinterpret.

The artefact is a clean-architecture ASP.NET Core 11 API exposing 443 endpoints across 50
controller files over 93 persisted entity sets, with an Angular 21 web client and a Flutter mobile
client. Three design positions distinguish it. Constitutional rules are written as
business rules, each traced to the article that mandates it, so a change to voting rights, committee
composition or membership tiers can be checked against the governing document. Payment is manual on
purpose: members pay through a displayed wallet or bank channel and upload proof, and an officer
verifies it. The platform then needs no gateway credentials and holds no card data. The database
schema is updated by migration at startup, and text that can be amended, such as the constitution,
is synchronised separately, because a migration would tie it to the release that shipped it.

Evaluation follows the plan in Chapter 4. All 38 Must requirements trace to a tagged
automated test. Product quality is read against ISO/IEC 25010, and security is the author's own
assessment against OWASP ASVS. Performance under load was not measured, and the planned usability and
acceptance sessions were not held. The main finding is that legitimate procedure, more than technical
capability, limits how much institutional governance can be moved into software: nine of the sixteen
constitutional constraints can be decided by code, and seven need a person.

**Keywords.** Alumni management systems; design science research; clean architecture; requirements engineering;
institutional governance; digital constitution; ISO/IEC 25010; low-resource deployment; ASP.NET
Core; Angular; Flutter.

---

## Table of Contents












| Part, chapter and section | Page |
| --- | --- |
| Signature Page | iii |
| Declaration of Originality | iv |
| Acknowledgements | v |
| Abstract | vi |
| List of Tables | x |
| List of Figures | xi |
| List of Abbreviations and Acronyms | xii |
| Glossary of Domain Terms | xiii |
| Statement of Contributions | xiv |
| Ethics Statement and Data-Protection Declaration | xv |
| **PART I — PROBLEM AND CONTEXT** | 1 |
| **Chapter 1 — Introduction** | 1 |
| 1.1 Research Context: Alumni Relations as an Institutional Function | 1 |
| 1.2 Problem Domain: the Govt. Haraganga College Alumni Association | 1 |
| 1.3 Problem Statement | 1 |
| 1.4 Conceptual Framework | 1 |
| 1.5 Research Questions | 1 |
| 1.6 Aims and Objectives | 2 |
| 1.7 Scope, Delimitations and Assumptions | 2 |
| 1.8 Research Method in Brief | 2 |
| 1.9 Contributions of this Work | 2 |
| 1.10 Stakeholders and Beneficiaries | 3 |
| 1.11 Structure of the Dissertation | 3 |
| **Chapter 2 — Literature Review and Related Work** | 4 |
| 2.1 Review Objectives and Questions | 4 |
| 2.2 Review Protocol | 4 |
| 2.3 Alumni Relations and Engagement: the Institutional Literature | 4 |
| 2.4 Community and Membership Platforms: Academic Treatment | 4 |
| 2.5 Architectural Literature | 4 |
| 2.6 Web and Mobile Engineering Literature | 5 |
| 2.7 Digital Governance, Electronic Voting and Procedural Legitimacy | 5 |
| 2.8 Security and Privacy Engineering Baselines | 5 |
| 2.9 Survey of Existing Systems and Products | 5 |
| 2.10 Comparative Analysis and Evaluation Criteria | 6 |
| 2.11 Research Gap | 6 |
| 2.12 Summary | 6 |
| **Chapter 3 — Requirements Engineering** | 9 |
| 3.1 Sources of the Requirements | 9 |
| 3.2 Requirements Analysis and Negotiation | 9 |
| 3.3 Requirements Specification | 9 |
| 3.4 Non-Functional Requirements and Quality-Attribute Scenarios | 10 |
| 3.5 Use Cases, User Stories and the Definition of Done | 10 |
| 3.6 Requirements Prioritisation and Traceability | 10 |
| 3.7 Domain Constraints | 10 |
| 3.8 Feasibility Analysis and Requirements Validation | 11 |
| 3.9 Specification-Driven Development and the Spec Kit Artefacts | 11 |
| 3.10 Summary | 11 |
| **PART II — METHOD AND DESIGN** | 14 |
| **Chapter 4 — Methodology** | 14 |
| 4.1 Research Paradigm and Philosophical Position | 14 |
| 4.2 Design Science Research as the Governing Method | 14 |
| 4.3 Mapping Design Science Activities to the Work Performed | 14 |
| 4.4 Software Process Model and its Justification | 14 |
| 4.5 Evaluation Strategy and Metrics | 14 |
| 4.6 Data Collection and Analysis Procedures | 15 |
| 4.7 Risk Management: the RMMM Plan | 16 |
| 4.8 Research Ethics | 16 |
| 4.9 Limitations of the Chosen Method | 16 |
| 4.10 Summary | 16 |
| **Chapter 5 — System Analysis and Behavioural Modelling** | 18 |
| 5.1 Analysis Approach | 18 |
| 5.2 Structured Analysis: Data-Flow Modelling | 18 |
| 5.3 Object-Oriented and Behavioural Analysis | 18 |
| 5.4 State Modelling of Long-Lived Entities | 18 |
| 5.5 Business Rules Catalogue | 18 |
| 5.6 Data Modelling and Analysis Model Review | 19 |
| 5.7 Summary | 19 |
| **Chapter 6 — System Architecture and Design** | 23 |
| 6.1 Design Goals, Principles and Constraints | 23 |
| 6.2 Architectural Alternatives Considered and the Decision Taken | 23 |
| 6.3 Architectural Design — Clean Architecture | 23 |
| 6.4 Component and Interface Design | 23 |
| 6.5 Data Design | 23 |
| 6.6 Security Architecture | 24 |
| 6.7 Web and Mobile User-Interface Design | 24 |
| 6.8 Configuration-Driven Design | 24 |
| 6.9 Design Principles and Patterns | 24 |
| 6.10 Architecture Decision Records and Design Verification | 25 |
| 6.11 Summary | 25 |
| **PART III — CONSTRUCTION AND VALIDATION** | 31 |
| **Chapter 7 — Implementation** | 31 |
| 7.1 Development Environment, Toolchain and Reproducibility | 31 |
| 7.2 Solution and Module Structure | 31 |
| 7.3 Coding Standards, Conventions and Static Enforcement | 31 |
| 7.4 Implementation of the Domain and Persistence Layers | 31 |
| 7.5 Implementation of the Application and Business Services | 31 |
| 7.6 Implementation of the API Layer | 32 |
| 7.7 Web Client, Mobile Client and Real-Time Features | 32 |
| 7.8 Security Implementation | 32 |
| 7.9 Document Generation | 32 |
| 7.10 Constitution Publication Pipeline | 32 |
| 7.11 Third-Party Libraries: selection criteria | 32 |
| 7.12 Software Configuration Management | 32 |
| 7.13 Notable Implementation Challenges and Their Resolution | 33 |
| 7.14 Institution Profile Packs and White-Label Configuration | 33 |
| 7.15 Summary | 33 |
| **Chapter 8 — Security, Privacy and Trust** | 34 |
| 8.1 Security Objectives and Assumptions | 34 |
| 8.2 Threat Modelling (STRIDE) | 34 |
| 8.3 Authentication and Session Security | 34 |
| 8.4 Authorisation Model and the Role–Permission Matrix | 34 |
| 8.5 Input Validation, Output Sanitisation and File Uploads | 34 |
| 8.6 Transport Security, Browser Policy and Rate Limiting | 34 |
| 8.7 Payment-Related Risk and the No-Gateway-Keys Posture | 35 |
| 8.8 Governance Integrity | 35 |
| 8.9 Personal Data: Lawful Basis, Minimisation, Consent, Retention and Subject Rights | 35 |
| 8.10 Audit Logging and Non-Repudiation | 35 |
| 8.11 OWASP ASVS Conformance and Residual Risks | 35 |
| 8.12 Summary | 35 |
| **Chapter 9 — Verification, Validation and Quality Assurance** | 39 |
| 9.1 Verification and Validation Strategy and Test Levels | 39 |
| 9.2 Software Quality Assurance Plan | 39 |
| 9.3 Test-Case Design Techniques Applied | 39 |
| 9.4 Unit and Component Testing | 39 |
| 9.5 Widget and Golden Testing | 40 |
| 9.6 Integration, System and End-to-End Testing | 40 |
| 9.7 Regression Testing and Test Selection | 40 |
| 9.8 Security Testing | 40 |
| 9.9 Performance and Load Testing | 40 |
| 9.10 Usability and Accessibility Testing | 40 |
| 9.11 User Acceptance Testing | 40 |
| 9.12 Product Metrics, Static Analysis and Defect Analysis | 40 |
| 9.13 Summary | 41 |
| **Chapter 10 — Deployment and Operations** | 42 |
| 10.1 Deployment Architecture, Environments and Containers | 42 |
| 10.2 Continuous Integration and Continuous Deployment | 42 |
| 10.3 Database Provisioning, Configuration and Secrets | 42 |
| 10.4 Observability | 42 |
| 10.5 Backup, Recovery, Release and Rollback | 42 |
| 10.6 Operating Cost, Maintenance and Handover | 42 |
| 10.7 Summary | 42 |
| **Chapter 11 — Project Management** | 43 |
| 11.0 The Four P's Applied | 43 |
| 11.1 Process Model in Practice and its Deviations from Plan | 43 |
| 11.2 Work Breakdown Structure | 43 |
| 11.3 Scheduling, Task Network and Critical Path | 43 |
| 11.4 Effort Estimation | 44 |
| 11.5 How the Implementation Time Was Optimised | 45 |
| 11.6 Progress Tracking and Earned Value | 45 |
| 11.7 Team Structure and Responsibilities | 45 |
| 11.8 Configuration and Change Management in Practice | 45 |
| 11.9 Risk Monitoring Record | 46 |
| 11.10 Quality Assurance Activities Performed | 46 |
| 11.11 Lessons in Project Management | 46 |
| 11.12 Summary | 46 |
| **PART IV — EVALUATION AND CLOSURE** | 47 |
| **Chapter 12 — Results** | 47 |
| 12.1 Overview of the Delivered Artefact | 47 |
| 12.2 Functional Evaluation | 47 |
| 12.3 Quality Evaluation against ISO/IEC 25010 | 47 |
| 12.4 Performance, Security and Usability Results | 48 |
| 12.5 Stakeholder and Expert Evaluation | 48 |
| 12.6 Answering the Research Questions | 48 |
| 12.7 Discussion | 48 |
| 12.8 Comparison against the Existing Manual System | 48 |
| 12.9 Threats to Validity | 48 |
| 12.10 Limitations of the Artefact | 49 |
| 12.11 Reflection on the Design Science Contribution | 49 |
| 12.12 Summary | 49 |
| **Chapter 13 — Conclusion** | 50 |
| 13.1 Summary of the Work and its Contributions | 50 |
| 13.2 Practical Implications for Similar Institutions | 50 |
| 13.3 Lessons Learned | 50 |
| 13.4 Future Work | 50 |
| 13.5 Concluding Remarks | 50 |
| **References** | 51 |
| **Appendix A — Requirement Tables** | 53 |
| **Appendix B — Traceability Matrix** | 59 |
| **Appendix C — Data Dictionary** | 60 |

---

## List of Tables

| Table | Title | Page |
| --- | --- | --- |
| 2.1 | Review protocol summary | 6 |
| 2.2 | Feature and capability comparison | 7 |
| 2.3 | Gap table | 8 |
| 3.1 | Feasibility summary | 13 |
| 4.1 | Metric definitions | 15 |
| 4.2 | RMMM table | 16 |
| 4.3 | Evaluation plan | 17 |
| 5.1 | Business rules catalogue | 18 |
| 5.2 | CRC card set for the analysis classes with the widest collaboration surface | 20 |
| 6.1 | API endpoint catalogue (main controllers) | 26 |
| 6.2 | Design pattern catalogue | 27 |
| 6.3 | Anti-patterns | 28 |
| 6.4 | ADR index | 28 |
| 6.5 | Quality-attribute scenario to architectural tactic mapping | 30 |
| 7.1 | Size metrics by layer: files and lines of code | 31 |
| 7.2 | Selected third-party dependencies | 33 |
| 8.1 | STRIDE threat enumeration with mitigations and their implementation location | 36 |
| 8.2 | Role × capability matrix | 37 |
| 8.3 | OWASP ASVS conformance checklist (self-assessment, ASVS 4.0.3, level 2) | 37 |
| 8.4 | Personal-data inventory: element, purpose, lawful basis, retention | 37 |
| 8.5 | Residual risk register | 37 |
| 9.1 | Test-case design techniques and where they were used | 39 |
| 9.2 | Test coverage by part, 21 December 2026 | 41 |
| 11.1 | Component activity list, CPM summary ordered by float | 43 |
| 11.2 | Unadjusted function-point count | 44 |
| 11.3 | General system characteristics and technical complexity factor | 44 |
| 11.4 | Delivered size by kind, at a stated production rate | 45 |
| 12.1 | Quality metrics: target and result | 48 |


---

## List of Figures

| Figure | Title | Page |
| --- | --- | --- |
| 1.1 | Context diagram (DFD Level 0): platform boundary and external entities | 3 |
| 2.1 | Study selection flow | 7 |
| 2.2 | As-is process model of current manual practice (BPMN, abstracted) | 7 |
| 2.3 | Positioning chart: governance depth against annual operating cost | 8 |
| 3.1 | Domain model, analysis level: membership, obligations and payment | 12 |
| 3.2 | Domain model, analysis level: participation, governance and content | 12 |
| 3.3 | Quality-attribute utility tree | 12 |
| 3.4 | System-level use-case diagram, packaged | 13 |
| 3.5 | Actor generalisation hierarchy | 13 |
| 4.1 | Design Science Research framework with this project's instantiation labelled | 17 |
| 4.2 | Process model diagram of the adopted incremental lifecycle | 17 |
| 4.3 | Risk exposure matrix | 17 |
| 5.1 | DFD Level 1 | 20 |
| 5.2 | Activity diagram: registration and administrative approval | 20 |
| 5.3 | Activity diagram: payment declaration and verification | 20 |
| 5.4 | BPMN process diagram of the election cycle | 21 |
| 5.5 | Sequence diagram: payment declaration and verification | 21 |
| 5.6 | State-machine diagram: member lifecycle | 21 |
| 5.7 | State-machine diagram: payment and declaration | 22 |
| 5.8 | Sequence diagram: login with OTP, token issue | 22 |
| 6.1 | High-level architecture diagram | 25 |
| 6.2 | Entity–relationship diagram, identity and records sub-model | 26 |
| 6.3 | Entity–relationship diagram, standing and money sub-model | 26 |
| 6.4 | Entity–relationship diagram, events and participation sub-model | 27 |
| 6.5 | Entity–relationship diagram, governance sub-model | 27 |
| 6.6 | Entity–relationship diagram, election roll and nominations sub-model | 28 |
| 6.7 | Entity–relationship diagram, voting and count sub-model | 29 |
| 6.8 | Component diagram with provided and required interfaces | 29 |
| 6.9 | Middleware pipeline diagram | 29 |
| 6.10 | Navigation and route map | 30 |
| 8.1 | Threat model data-flow diagram with trust boundaries, STRIDE-annotated | 36 |
| 8.2 | Attack tree: member account takeover or fraudulent payment credit | 36 |
| 8.3 | Personal-data classification and flow diagram, with retention points | 37 |
| 12.1 | Approvals queue of the admin portal, with two pending applications | 47 |
| 12.2 | Member dashboard after the first login | 47 |
| 12.3 | Digital membership card | 47 |


---

## List of Abbreviations and Acronyms

| Term | Expansion |
| --- | --- |
| ADR | Architecture Decision Record |
| AGM | Annual General Meeting |
| API | Application Programming Interface |
| ASVS | Application Security Verification Standard (OWASP) |
| BPMN | Business Process Model and Notation |
| CRC | Class, Responsibilities, Collaborators |
| CRM | Customer Relationship Management |
| DFD | Data-Flow Diagram |
| DSR | Design Science Research |
| DTO | Data Transfer Object |
| EC | Executive Committee |
| EF Core | Entity Framework Core |
| FR | Functional Requirement |
| FURPS+ | Functionality, Usability, Reliability, Performance, Supportability, plus constraints |
| GHC | Govt. Haraganga College |
| GHCAA | Govt. Haraganga College Alumni Association |
| HSC | Higher Secondary Certificate |
| JWT | JSON Web Token |
| MFS | Mobile Financial Service |
| MoSCoW | Must have, Should have, Could have, Won't have |
| NFR | Non-Functional Requirement |
| NID | National Identity document number |
| OTP | One-Time Password |
| QAS | Quality-Attribute Scenario |
| RMMM | Risk Mitigation, Monitoring and Management |
| RQ | Research Question |
| STRIDE | Spoofing, Tampering, Repudiation, Information disclosure, Denial of service, Elevation of privilege |
| SUS | System Usability Scale |
| WCAG | Web Content Accessibility Guidelines |

---

## Glossary of Domain Terms

**Active member.** A member whose application has been approved, whose registration and annual dues
are settled, and who therefore appears in the directory and may exercise whatever rights the tier
carries.

**Associate member.** A verified former student who did not complete HSC but studied at least one
academic year, or who chooses the non-voting tier. Pays a registration fee only.

**Founding member.** The senior tier defined by Article III Section C: at least twenty years since
HSC, a bachelor's degree, a documented contribution to the institution, no partisan political
office, and a signed declaration of non-political engagement. Founding members hold lifetime status
and vote.

**General member.** The ordinary voting tier. At least five years since HSC, dues paid, nothing
outstanding.

**Good standing.** A member with no outstanding dues and no live disciplinary sanction. The phrase
is constitutional, and Article IX Section 3 attaches it to the right to vote.

**Membership number.** The identifier minted at approval, of the form `GHC-<year>-<serial>`, which
then doubles as the login identifier.

**Ratified version.** The single Constitution row flagged active. Earlier rows are superseded rather
than deleted, so that amendment votes cast against them survive.

**Security stamp.** A per-user value that participates in token validation, so that suspending or
terminating a member invalidates every live session on every client.

**Voting member.** A member of the Founding, Executive or General tier. Associate, Honorary and
Advisory members do not vote unless specifically granted, per Article III Section B.

---

## Statement of Contributions

This section separates what is claimed as novel from what is competent engineering and what is
reused, because the distinction changes how Chapter 12 should be read.

**Claimed as a contribution.**

1. A method for encoding the written constitution of a voluntary association as traceable software
   business rules. Every rule carries the article that mandates it. A five-class scheme
   (deterministic, state, evidence, procedural, authority) decides what the software may do with
   each rule. The boundary between what may be automated and what stays with the officers becomes a
   property of the rule, read from the constitution, not a matter of the designer's restraint. Applied to all sixteen constraints in Section 3.7, the
   domain-constraint catalogue; enforced through the business rules of Section 5.5 and pinned, for eight of
   them, by the tagged tests of Section 9.4.3; and used to answer RQ3 in Section 12.6.
2. An account of what an alumni platform becomes when payment gateway credentials are unavailable
   by policy rather than by oversight, together with the security and operational consequences of
   displaying manual payment instructions and verifying uploaded proof (§8.7).
3. A characterisation of the requirements of an alumni association operating under a
   single-maintainer, zero-licence-budget constraint, with the architectural decision recorded
   against those constraints instead of against a hypothetical growth curve (Chapter 6).

**Engineering rather than research contribution.** The two clients, the 443-endpoint API, the schema
of 93 entity sets, the CI pipeline, the document-generation subsystem and the shared control
library are engineering. They are the artefact the research is about, and their quality is measured
in Chapter 12, but no novelty is claimed for the techniques used to build them.

**Reused.** Clean architecture as a layering scheme [1]; the enterprise patterns catalogued by
Fowler [2]; the design patterns of Gamma et al. [3]; ASP.NET Core, Entity Framework Core, Angular,
Flutter and the libraries catalogued in Chapter 7; the design science framework of Hevner et al. [4] and the
process model of Peffers et al. [5]; the ISO/IEC 25010 quality model [6]; the OWASP ASVS checklist
[7].

---

## Ethics Statement and Data-Protection Declaration

The platform holds personal data about identifiable people: name, date of birth, national identity
number, mobile number, email address, permanent address, blood group, parents' names, photograph,
academic and employment history, and payment records. That is a sensitive collection, and the
dissertation treats it as one.

**Consent and purpose.** Members supply their data through the registration wizard for the stated
purpose of membership administration. Nothing in the platform sells, shares or profiles that data.
The privacy toggles described in FR-03 let a member decide, field by field, whether other members
see the value or a masked form of it.

**Minimisation.** Section 8.9 records the lawful basis and retention position for every element in
the personal-data inventory. Where a field was requested during elicitation but could not be
justified against a specific requirement, it was dropped.

**Research data.** Interview material was collected with verbal consent and no written consent form.
No usability or acceptance session was held, so no session records exist. Participants were told what the
material would be used for. Participants are identified in this dissertation by role and never by
name. The absence of a documented consent procedure is a limitation of the study, set out with its
consequences in Section 4.8, not an omission from this statement.

**Real data in the dissertation.** Every screenshot in Chapter 12 uses seeded or anonymised records.
No real member's identity number, address, telephone number or photograph appears anywhere in this
document.

**Approval.** No institutional ethics committee reviewed this study. Permission to conduct it, and
to use the Association's records, governing documents and membership data, was given by the
Government Haraganga College Alumni Association. That permission was verbal: no approval letter was
issued, no reference number exists, and no date was recorded. Section 4.8 states what follows from
that.
