![IIT logo](figures/iit-logo-grey.png)

Institute of Information Technology, University of Dhaka

# GHCAA Alumni Association Platform

## Design, Development and Evaluation of a Specification-Driven, Reusable Alumni Management Platform for Resource-Constrained Institutions

**Md Habibur Rahman**

Roll 220, 7th Batch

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

Roll 220, 7th Batch

{{build-month-year}}

---

## Signature Page

**PROJECT:** Design, Development and Evaluation of a Specification-Driven, Reusable Alumni Management Platform for Resource-Constrained Institutions: The GHCAA Case

**AUTHOR:** Md Habibur Rahman, Roll 220, 7th Batch, Master in Information Technology (MIT)

**DATE SUBMITTED:** {{build-month-year}}

**SUPERVISED BY:** Dr. Kazi Muheymin-Us-Sakib, Professor, Institute of Information Technology, University of Dhaka

**SUPERVISOR'S APPROVAL:** ______________________________   **Date:** ______________

---

## Declaration of Originality

I declare that this dissertation and the software artefact it describes are my own work. Where the
work of others has been used it is cited in the text and listed in the References. The platform
described in Part III was written by me as sole maintainer; third-party libraries are catalogued
with their licences in Chapter 7, and no part of the codebase has been submitted for any other
award.

The governing documents of the Association reproduced or summarised in this dissertation, that is
the Constitution v4.2 and the seven election documents, are the property of the Association and are
used with its permission. They are the source of the domain constraints in §3.7, not my invention.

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
§4.8, on research ethics.

---

## Abstract

Alumni associations at public colleges in Bangladesh run on paper. Rolls live in spreadsheets or
ledgers, subscriptions are collected in cash at reunions, and the constitution exists as a printed
document whose current version is known reliably only to the officers holding it. The Govt. Haraganga
College Alumni Association is representative: founded in 2025 with a written constitution, an elected
fifteen-position Executive Committee and a three-year election cycle, it had no digital record of who
its members were.

This dissertation reports the design, construction and evaluation of a platform for that
association, conducted as a design science research study. The problem is not a lack of alumni
software. Commercial products assume what this institution cannot supply: payment gateway
credentials, a licence budget, technical staff and a bandwidth-rich membership. The institution
also has a written constitution whose provisions the software must respect, not reinterpret.

The artefact is a clean-architecture ASP.NET Core 11 API exposing 436 endpoints across 50
controllers over 93 persisted entity sets, with an Angular 21 web client and a Flutter mobile
client. Three design positions distinguish it. Constitutional rules are encoded as testable
business rules traced to the article that mandates them, so that voting rights, committee
composition and membership tiers cannot drift from the governing document. Payment is deliberately
manual: members pay through a displayed wallet or bank channel and upload proof, which removes the
gateway-credential dependency and any custody of card data at the cost of an administrative
verification step. Schema is applied by migration at boot, and revisable reference data such as the
constitution is synchronised separately at the same point, because seed data carried by a migration
would pin amendable text to whichever migration shipped it.

Evaluation follows the plan declared in Chapter 4 and covers requirement coverage, ISO/IEC 25010
product quality, static product metrics over the 517-case backend suite and the 381-case web suite,
security conformance against OWASP ASVS, and usability. The finding of interest is that procedural
legitimacy, rather than technical capability, is what bounds how much institutional governance can
be moved into software.

**Word count:** 342.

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
| 1.3 Problem Statement | 2 |
| 1.4 Conceptual Framework | 2 |
| 1.5 Research Questions | 2 |
| 1.6 Aims and Objectives | 3 |
| 1.7 Scope, Delimitations and Assumptions | 3 |
| 1.8 Research Method in Brief | 4 |
| 1.9 Contributions of this Work | 4 |
| 1.10 Stakeholders and Beneficiaries | 4 |
| 1.11 Structure of the Dissertation | 4 |
| **Chapter 2 — Literature Review and Related Work** | 6 |
| 2.1 Review Objectives and Questions | 6 |
| 2.2 Review Protocol | 6 |
| 2.3 Alumni Relations and Engagement: the Institutional Literature | 6 |
| 2.4 Community and Membership Platforms: Academic Treatment | 7 |
| 2.5 Architectural Literature | 7 |
| 2.6 Web and Mobile Engineering Literature | 8 |
| 2.7 Digital Governance, Electronic Voting and Procedural Legitimacy | 8 |
| 2.8 Security and Privacy Engineering Baselines | 9 |
| 2.9 Survey of Existing Systems and Products | 9 |
| 2.10 Comparative Analysis and Evaluation Criteria | 10 |
| 2.11 Research Gap | 11 |
| 2.12 Summary | 11 |
| **Chapter 3 — Requirements Engineering** | 14 |
| 3.1 Sources of the Requirements | 14 |
| 3.2 Requirements Analysis and Negotiation | 14 |
| 3.3 Requirements Specification | 14 |
| 3.4 Non-Functional Requirements and Quality-Attribute Scenarios | 17 |
| 3.5 Use Cases, User Stories and the Definition of Done | 19 |
| 3.6 Requirements Prioritisation and Traceability | 19 |
| 3.7 Domain Constraints | 20 |
| 3.8 Feasibility Analysis and Requirements Validation | 21 |
| 3.9 Specification-Driven Development and the Spec Kit Artefacts | 22 |
| 3.10 Summary | 22 |
| **PART II — METHOD AND DESIGN** | 27 |
| **Chapter 4 — Methodology** | 27 |
| 4.1 Research Paradigm and Philosophical Position | 27 |
| 4.2 Design Science Research as the Governing Method | 27 |
| 4.3 Mapping Design Science Activities to the Work Performed | 27 |
| 4.4 Software Process Model and its Justification | 28 |
| 4.5 Evaluation Strategy and Metrics | 28 |
| 4.6 Data Collection and Analysis Procedures | 30 |
| 4.7 Risk Management: the RMMM Plan | 31 |
| 4.8 Research Ethics | 32 |
| 4.9 Limitations of the Chosen Method | 32 |
| 4.10 Summary | 33 |
| **Chapter 5 — System Analysis and Behavioural Modelling** | 35 |
| 5.1 Analysis Approach | 35 |
| 5.2 Structured Analysis: Data-Flow Modelling | 35 |
| 5.3 Object-Oriented and Behavioural Analysis | 35 |
| 5.4 State Modelling of Long-Lived Entities | 36 |
| 5.5 Business Rules Catalogue | 36 |
| 5.6 Data Modelling and Analysis Model Review | 37 |
| 5.7 Summary | 37 |
| **Chapter 6 — System Architecture and Design** | 42 |
| 6.1 Design Goals, Principles and Constraints | 42 |
| 6.2 Architectural Alternatives Considered and the Decision Taken | 42 |
| 6.3 Architectural Design — Clean Architecture | 42 |
| 6.4 Component and Interface Design | 43 |
| 6.5 Data Design | 43 |
| 6.6 Security Architecture | 45 |
| 6.7 Web and Mobile User-Interface Design | 45 |
| 6.8 Configuration-Driven Design | 46 |
| 6.9 Design Principles and Patterns | 46 |
| 6.10 Architecture Decision Records and Design Verification | 48 |
| 6.11 Summary | 48 |
| **PART III — CONSTRUCTION AND VALIDATION** | 57 |
| **Chapter 7 — Implementation** | 57 |
| 7.1 Development Environment, Toolchain and Reproducibility | 57 |
| 7.2 Solution and Module Structure | 57 |
| 7.3 Coding Standards, Conventions and Static Enforcement | 58 |
| 7.4 Implementation of the Domain and Persistence Layers | 58 |
| 7.5 Implementation of the Application and Business Services | 58 |
| 7.6 Implementation of the API Layer | 59 |
| 7.7 Web Client, Mobile Client and Real-Time Features | 59 |
| 7.8 Security Implementation | 59 |
| 7.9 Document Generation | 60 |
| 7.10 Constitution Publication Pipeline | 60 |
| 7.11 Third-Party Libraries: selection criteria | 60 |
| 7.12 Software Configuration Management | 61 |
| 7.13 Notable Implementation Challenges and Their Resolution | 61 |
| 7.14 Institution Profile Packs and White-Label Configuration | 61 |
| 7.15 Summary | 63 |
| **Chapter 8 — Security, Privacy and Trust** | 64 |
| 8.1 Security Objectives and Assumptions | 64 |
| 8.2 Threat Modelling (STRIDE) | 64 |
| 8.3 Authentication and Session Security | 64 |
| 8.4 Authorisation Model and the Role–Permission Matrix | 65 |
| 8.5 Input Validation, Output Sanitisation and File Uploads | 65 |
| 8.6 Transport Security, Browser Policy and Rate Limiting | 66 |
| 8.7 Payment-Related Risk and the No-Gateway-Keys Posture | 66 |
| 8.8 Governance Integrity | 67 |
| 8.9 Personal Data: Lawful Basis, Minimisation, Consent, Retention and Subject Rights | 67 |
| 8.10 Audit Logging and Non-Repudiation | 68 |
| 8.11 OWASP ASVS Conformance and Residual Risks | 68 |
| 8.12 Summary | 69 |
| **Chapter 9 — Verification, Validation and Quality Assurance** | 73 |
| 9.1 Verification and Validation Strategy and Test Levels | 73 |
| 9.2 Software Quality Assurance Plan | 73 |
| 9.3 Test-Case Design Techniques Applied | 73 |
| 9.4 Unit and Component Testing | 74 |
| 9.5 Widget and Golden Testing | 75 |
| 9.6 Integration, System and End-to-End Testing | 75 |
| 9.7 Regression Testing and Test Selection | 75 |
| 9.8 Security Testing | 75 |
| 9.9 Performance and Load Testing | 75 |
| 9.10 Usability and Accessibility Testing | 76 |
| 9.11 User Acceptance Testing | 76 |
| 9.12 Product Metrics, Static Analysis and Defect Analysis | 76 |
| 9.13 Summary | 77 |
| **Chapter 10 — Deployment and Operations** | 78 |
| 10.1 Deployment Architecture, Environments and Containers | 78 |
| 10.2 Continuous Integration and Continuous Deployment | 78 |
| 10.3 Database Provisioning, Configuration and Secrets | 78 |
| 10.4 Observability | 79 |
| 10.5 Backup, Recovery, Release and Rollback | 79 |
| 10.6 Operating Cost, Maintenance and Handover | 79 |
| 10.7 Summary | 79 |
| **Chapter 11 — Project Management** | 80 |
| 11.0 The Four P's Applied | 80 |
| 11.1 Process Model in Practice and its Deviations from Plan | 80 |
| 11.2 Work Breakdown Structure | 80 |
| 11.3 Scheduling, Task Network and Critical Path | 81 |
| 11.4 Effort Estimation | 82 |
| 11.5 How the Implementation Time Was Optimised | 84 |
| 11.6 Progress Tracking and Earned Value | 85 |
| 11.7 Team Structure and Responsibilities | 86 |
| 11.8 Configuration and Change Management in Practice | 86 |
| 11.9 Risk Monitoring Record | 86 |
| 11.10 Quality Assurance Activities Performed | 87 |
| 11.11 Lessons in Project Management | 87 |
| 11.12 Summary | 87 |
| **PART IV — EVALUATION AND CLOSURE** | 89 |
| **Chapter 12 — Results** | 89 |
| 12.1 Overview of the Delivered Artefact | 89 |
| 12.2 Functional Evaluation | 90 |
| 12.3 Quality Evaluation against ISO/IEC 25010 | 90 |
| 12.4 Performance, Security and Usability Results | 90 |
| 12.5 Stakeholder and Expert Evaluation | 90 |
| 12.6 Answering the Research Questions | 90 |
| 12.7 Discussion | 91 |
| 12.8 Comparison against the Existing Manual System | 91 |
| 12.9 Threats to Validity | 91 |
| 12.10 Limitations of the Artefact | 91 |
| 12.11 Reflection on the Design Science Contribution | 91 |
| 12.12 Summary | 91 |
| **Chapter 13 — Conclusion** | 92 |
| 13.1 Summary of the Work and its Contributions | 92 |
| 13.2 Practical Implications for Similar Institutions | 92 |
| 13.3 Lessons Learned | 92 |
| 13.4 Future Work | 92 |
| 13.5 Concluding Remarks | 93 |
| **References** | 94 |

---

## List of Tables

| Table | Title | Page |
| --- | --- | --- |
| 2.1 | Review protocol summary | 12 |
| 2.2 | Feature and capability comparison | 13 |
| 2.3 | Gap table | 13 |
| 3.1 | Use-case descriptions, four highest-value cases | 25 |
| 3.2 | Requirements traceability matrix | 25 |
| 3.3 | Feasibility summary | 26 |
| 3.4 | Specification defects found by the formal technical review | 26 |
| 3.5 | As-built domain specifications | 26 |
| 4.1 | Metric definitions | 30 |
| 4.2 | RMMM table | 31 |
| 4.3 | Evaluation plan | 34 |
| 5.1 | Business rules catalogue | 36 |
| 5.2 | CRC card set for the analysis classes with the widest collaboration surface | 38 |
| 5.3 | Process specifications for the Level-2 processes | 41 |
| 5.4 | Data-store definitions (analysis level) | 41 |
| 6.1 | ADR index | 48 |
| 6.2 | Data dictionary (representative slice; the full dictionary is generated from the schema) | 56 |
| 6.3 | API endpoint catalogue (by controller; the full catalogue is the generated OpenAPI document) | 56 |
| 6.4 | Design pattern catalogue (selected entries; full catalogue is §6.9 in full) | 56 |
| 6.5 | Quality-attribute scenario to architectural tactic mapping | 56 |
| 6.6 | Anti-patterns detected and remediated | 56 |
| 7.1 | Size metrics by layer: files and lines of code | 57 |
| 7.2 | Selected third-party dependencies | 63 |
| 8.1 | STRIDE threat enumeration with mitigations and their implementation location | 70 |
| 8.2 | Role × capability matrix | 71 |
| 8.3 | OWASP ASVS conformance checklist (self-assessment, ASVS 4.0.3, level 2) | 71 |
| 8.4 | Personal-data inventory: element, purpose, lawful basis, retention | 71 |
| 8.5 | Residual risk register | 72 |
| 11.1 | Component activity list, CPM summary ordered by float | 82 |
| 11.2 | Unadjusted function-point count | 83 |
| 11.3 | General system characteristics and technical complexity factor | 83 |
| 11.4 | Delivered size by kind, at a stated production rate | 84 |
| 11.5 | Risk exposure, computed from Table 4.2 | 86 |


---

## List of Figures

| Figure | Title | Page |
| --- | --- | --- |
| 1.1 | Context diagram (DFD Level 0): platform boundary and external entities | 5 |
| 2.1 | Study selection flow | 11 |
| 2.2 | As-is process model of current manual practice (BPMN, abstracted) | 12 |
| 2.3 | Positioning chart: governance depth against annual operating cost | 12 |
| 3.1 | System-level use-case diagram, packaged | 23 |
| 3.2 | Actor generalisation hierarchy | 23 |
| 3.3 | Domain model, analysis level: membership, obligations and payment | 24 |
| 3.4 | Domain model, analysis level: participation, governance and content | 24 |
| 3.5 | Quality-attribute utility tree | 25 |
| 4.1 | Design Science Research framework with this project's instantiation labelled | 33 |
| 4.2 | Process model diagram of the adopted incremental lifecycle | 33 |
| 4.3 | Risk exposure matrix | 34 |
| 5.1 | DFD Level 1 | 38 |
| 5.2 | Activity diagram: registration and administrative approval | 38 |
| 5.3 | Activity diagram: payment declaration and verification | 39 |
| 5.4 | BPMN process diagram of the election cycle | 39 |
| 5.5 | State-machine diagram: member lifecycle | 39 |
| 5.6 | State-machine diagram: payment and declaration | 40 |
| 5.7 | Sequence diagram: login with OTP, token issue | 40 |
| 5.8 | Sequence diagram: payment declaration and verification | 41 |
| 6.1 | High-level architecture diagram | 50 |
| 6.2 | Entity–relationship diagram, identity and records sub-model | 51 |
| 6.3 | Entity–relationship diagram, standing and money sub-model | 51 |
| 6.4 | Entity–relationship diagram, events and participation sub-model | 52 |
| 6.5 | Entity–relationship diagram, governance sub-model | 52 |
| 6.6 | Entity–relationship diagram, election roll and nominations sub-model | 53 |
| 6.7 | Entity–relationship diagram, voting and count sub-model | 54 |
| 6.8 | Component diagram with provided and required interfaces | 55 |
| 6.9 | Middleware pipeline diagram | 55 |
| 6.10 | Navigation and route map | 55 |
| 8.1 | Threat model data-flow diagram with trust boundaries, STRIDE-annotated | 69 |
| 8.2 | Attack tree: member account takeover or fraudulent payment credit | 70 |
| 8.3 | Personal-data classification and flow diagram, with retention points | 70 |
| 12.1 | Approvals queue of the admin portal, with two pending applications | 89 |
| 12.2 | Member dashboard after the first login | 89 |
| 12.3 | Digital membership card | 90 |


---

## List of Abbreviations and Acronyms

| Term | Expansion |
| --- | --- |
| ADR | Architecture Decision Record |
| AGM | Annual General Meeting |
| API | Application Programming Interface |
| ASVS | Application Security Verification Standard (OWASP) |
| BPMN | Business Process Model and Notation |
| CBO | Coupling Between Objects |
| CEC | Chief Election Commissioner |
| CI/CD | Continuous Integration and Continuous Deployment |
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
| LCOM | Lack of Cohesion of Methods |
| MFS | Mobile Financial Service |
| MoSCoW | Must have, Should have, Could have, Won't have |
| NFR | Non-Functional Requirement |
| NID | National Identity document number |
| OTP | One-Time Password |
| PII | Personally Identifiable Information |
| QAS | Quality-Attribute Scenario |
| RBAC | Role-Based Access Control |
| RMMM | Risk Mitigation, Monitoring and Management |
| RQ | Research Question |
| SPA | Single-Page Application |
| SRS | Software Requirements Specification |
| STRIDE | Spoofing, Tampering, Repudiation, Information disclosure, Denial of service, Elevation of privilege |
| SUS | System Usability Scale |
| UAT | User Acceptance Testing |
| WCAG | Web Content Accessibility Guidelines |

---

## Glossary of Domain Terms

**Active member.** A member whose application has been approved, whose registration and annual dues
are settled, and who therefore appears in the directory and may exercise whatever rights the tier
carries.

**Applied member.** An applicant who has submitted the registration wizard but has not been
approved. Applied members are invisible in the directory and confined to the onboarding view.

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

**Soft delete.** Archival by flag rather than row removal, filtered out globally in the persistence
layer so that archived records stay auditable without leaking into any read path.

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
   property of the rule, read from the constitution, not a matter of the designer's restraint. Applied to all sixteen constraints in §3.7, the
   domain-constraint catalogue; enforced through the business rules of §5.5 and pinned by the
   constitutional tests of §9.4.5; and used to answer RQ3 in §12.6.
2. An account of what an alumni platform becomes when payment gateway credentials are unavailable
   by policy rather than by oversight, together with the security and operational consequences of
   displaying manual payment instructions and verifying uploaded proof (§8.7).
3. A characterisation of the requirements of an alumni association operating under a
   single-maintainer, zero-licence-budget constraint, with the architectural decision recorded
   against those constraints instead of against a hypothetical growth curve (Chapter 6).

**Engineering rather than research contribution.** The three clients, the 436-endpoint API surface,
the 53-entity schema, the CI pipeline, the document-generation subsystem and the shared control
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

**Minimisation.** Section 9.9 records the lawful basis and retention position for every element in
the personal-data inventory. Where a field was requested during elicitation but could not be
justified against a specific requirement, it was dropped; the negotiation record is in §3.2.

**Research data.** Interview material, usability session records and acceptance-test observations
were collected with verbal consent and no written consent form. Participants were told what the
material would be used for. Participants are identified in this dissertation by role and never by
name. The absence of a documented consent procedure is a limitation of the study, set out with its
consequences in §4.8, not an omission from this statement.

**Live data in the dissertation.** Every screenshot in Chapter 12 uses seeded or anonymised records.
No real member's identity number, address, telephone number or photograph appears anywhere in this
document.

**Approval.** No institutional ethics committee reviewed this study. Permission to conduct it, and
to use the Association's records, governing documents and membership data, was given by the
Government Haraganga College Alumni Association. That permission was verbal: no approval letter was
issued, no reference number exists, and no date was recorded. Section 4.8 states what follows from
that.
