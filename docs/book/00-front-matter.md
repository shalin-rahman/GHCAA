# GHCAA Alumni Association Platform

## Design, Development and Evaluation of a Specification-Driven, Reusable Alumni Management Platform for Resource-Constrained Institutions

---

*Front matter is numbered in lower-case Roman numerals. The body restarts at Arabic 1.*

---

## i. Title Page

**Title.** Design, Development and Evaluation of a Specification-Driven, Reusable Alumni Management Platform for Resource-Constrained Institutions: The GHCAA Case

**Presented to.** A project presented to the University of Dhaka, Bangladesh, in partial fulfilment of the requirements for the degree of Master in Information Technology (MIT)

**Subject of the study.** The Govt. Haraganga College Alumni Association (HARAGANGIAN), Bangladesh

**Artefact under study.** A three-client platform comprising an ASP.NET Core 9 REST API, an Angular 21 web application and a Flutter mobile application, deployed on a free-tier managed host.

**Author.** Md Habibur Rahman, Roll 220, 7th Batch, Master in Information Technology (MIT)

**Supervisor.** Dr. Kazi Muheymin-Us-Sakib, Professor, Institute of Information Technology, University of Dhaka

**Department and institution.** Master in Information Technology (MIT) programme, Batch 7, Institute of Information Technology (IIT), University of Dhaka, Dhaka, Bangladesh

**Submitted.** {{build-month-year}}

---

## ii. Declaration of Originality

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

## iii. Certificate of Approval

*To be completed by the supervisor and the examiner.*

**Project.** Design, Development and Evaluation of a Specification-Driven, Reusable Alumni Management Platform for Resource-Constrained Institutions: The GHCAA Case

**Author.** Md Habibur Rahman, Roll 220, 7th Batch, Master in Information Technology (MIT)

**Date submitted.** {{build-month-year}}

**Supervised by.** Dr. Kazi Muheymin-Us-Sakib, Professor, Institute of Information Technology, University of Dhaka

This is to certify that the work presented in this dissertation was carried out by the candidate
named above under my supervision, and that it is of a standard suitable for submission.

Supervisor's approval: ____________________   Date: ____________

Examiner: ______________________   Date: ____________

---

## iv. Acknowledgements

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
§4.8.

---

## v. Abstract

Alumni associations at public colleges in Bangladesh run on paper. Rolls live in spreadsheets or
ledgers, subscriptions are collected in cash at reunions, and the constitution exists as a printed
document whose current version is known reliably only to the officers holding it. The Govt. Haraganga
College Alumni Association is representative: founded in 2025 with a written constitution, an elected
fifteen-position Executive Committee and a three-year election cycle, it had no digital record of who
its members were.

This dissertation reports the design, construction and evaluation of a platform for that
association, conducted as a design science research study. The problem is not an absence of alumni
software but the mismatch between what commercial products assume and what this institution can
supply: no payment gateway credentials, no licence budget, no technical staff, a mobile-first and
bandwidth-constrained membership, and a written constitution whose provisions the software must
respect rather than reinterpret.

The artefact is a clean-architecture ASP.NET Core 9 API exposing 333 endpoints across 45
controllers over 71 persisted entity sets, with an Angular 21 web client and a Flutter mobile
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

**Word count:** 349.

---

## vi. Keywords

Alumni management systems; design science research; clean architecture; requirements engineering;
institutional governance; digital constitution; ISO/IEC 25010; low-resource deployment; ASP.NET
Core; Angular; Flutter.

---

## vii. Table of Contents




























Section numbers are as printed in the body. Page numbers are the folios the PDF carries; a rebuild renumbers them, so they are filled in from the printed copy rather than kept by hand.

| Part, chapter and section | Page |
| --- | --- |
| **PART I — PROBLEM AND CONTEXT** | 6 |
| **Chapter 1 — Introduction** | 6 |
| 1.1 Research Context: Alumni Relations as an Institutional Function | 6 |
| 1.2 Problem Domain: the Govt. Haraganga College Alumni Association | 6 |
| 1.3 Problem Statement | 6 |
| 1.4 Conceptual Framework | 6 |
| 1.5 Research Questions | 7 |
| 1.6 Aims and Objectives | 7 |
| 1.7 Scope, Delimitations and Assumptions | 7 |
| 1.8 Research Method in Brief | 7 |
| 1.9 Contributions of this Work | 7 |
| 1.10 Stakeholders and Beneficiaries | 8 |
| 1.11 Structure of the Dissertation | 8 |
| **Chapter 2 — Literature Review and Related Work** | 9 |
| 2.1 Review Objectives and Questions | 9 |
| 2.2 Review Protocol | 9 |
| 2.3 Alumni Relations and Engagement: the Institutional Literature | 9 |
| 2.4 Community and Membership Platforms: Academic Treatment | 9 |
| 2.5 Architectural Literature | 9 |
| 2.6 Web and Mobile Engineering Literature | 10 |
| 2.7 Digital Governance, Electronic Voting and Procedural Legitimacy | 10 |
| 2.8 Security and Privacy Engineering Baselines | 10 |
| 2.9 Survey of Existing Systems and Products | 11 |
| 2.10 Comparative Analysis and Evaluation Criteria | 11 |
| 2.11 Research Gap | 11 |
| 2.12 Summary | 12 |
| **Chapter 3 — Requirements Engineering** | 15 |
| 3.1 Sources of the Requirements | 15 |
| 3.2 Requirements Analysis and Negotiation | 15 |
| 3.3 Requirements Specification | 15 |
| 3.4 Non-Functional Requirements and Quality-Attribute Scenarios | 17 |
| 3.5 Use Cases, User Stories and the Definition of Done | 19 |
| 3.6 Requirements Prioritisation and Traceability | 19 |
| 3.7 Domain Constraints | 19 |
| 3.8 Feasibility Analysis and Requirements Validation | 20 |
| 3.9 Specification-Driven Development and the Spec Kit Artefacts | 21 |
| 3.10 Summary | 21 |
| **PART II — METHOD AND DESIGN** | 25 |
| **Chapter 4 — Research Methodology** | 25 |
| 4.1 Research Paradigm and Philosophical Position | 25 |
| 4.2 Design Science Research as the Governing Method | 25 |
| 4.3 Mapping Design Science Activities to the Work Performed | 25 |
| 4.4 Software Process Model and its Justification | 25 |
| 4.5 Evaluation Strategy and Metrics | 26 |
| 4.6 Data Collection and Analysis Procedures | 27 |
| 4.7 Risk Management: the RMMM Plan | 27 |
| 4.8 Research Ethics | 28 |
| 4.9 Limitations of the Chosen Method | 28 |
| 4.10 Summary | 28 |
| **Chapter 5 — System Analysis and Behavioural Modelling** | 30 |
| 5.1 Analysis Approach | 30 |
| 5.2 Structured Analysis: Data-Flow Modelling | 30 |
| 5.3 Object-Oriented and Behavioural Analysis | 30 |
| 5.4 State Modelling of Long-Lived Entities | 30 |
| 5.5 Business Rules Catalogue | 31 |
| 5.6 Data Modelling and Analysis Model Review | 31 |
| 5.7 Summary | 31 |
| **Chapter 6 — System Architecture and Design** | 35 |
| 6.1 Design Goals, Principles and Constraints | 35 |
| 6.2 Architectural Alternatives Considered and the Decision Taken | 35 |
| 6.3 Architectural Design — Clean Architecture | 35 |
| 6.4 Component and Interface Design | 35 |
| 6.5 Data Design | 36 |
| 6.6 Security Architecture | 37 |
| 6.7 Web and Mobile User-Interface Design | 37 |
| 6.8 Configuration-Driven Design | 37 |
| 6.9 Design Principles and Patterns | 37 |
| 6.10 Architecture Decision Records and Design Verification | 39 |
| 6.11 Summary | 39 |
| **PART III — CONSTRUCTION AND VALIDATION** | 47 |
| **Chapter 7 — Implementation** | 47 |
| 7.1 Development Environment, Toolchain and Reproducibility | 47 |
| 7.2 Solution and Module Structure | 47 |
| 7.3 Coding Standards, Conventions and Static Enforcement | 47 |
| 7.4 Implementation of the Domain and Persistence Layers | 47 |
| 7.5 Implementation of the Application and Business Services | 48 |
| 7.6 Implementation of the API Layer | 48 |
| 7.7 Web Client, Mobile Client and Real-Time Features | 48 |
| 7.8 Security Implementation | 48 |
| 7.9 Document Generation | 48 |
| 7.10 Constitution Publication Pipeline | 49 |
| 7.11 Third-Party Libraries: selection criteria | 49 |
| 7.12 Software Configuration Management | 49 |
| 7.13 Notable Implementation Challenges and Their Resolution | 49 |
| 7.14 Institution Profile Packs and White-Label Configuration | 49 |
| 7.15 Summary | 50 |
| **Chapter 8 — Security, Privacy and Trust** | 51 |
| 8.1 Security Objectives and Assumptions | 51 |
| 8.2 Threat Modelling (STRIDE) | 51 |
| 8.3 Authentication and Session Security | 51 |
| 8.4 Authorisation Model and the Role–Permission Matrix | 51 |
| 8.5 Input Validation, Output Sanitisation and File Uploads | 51 |
| 8.6 Transport Security, Browser Policy and Rate Limiting | 52 |
| 8.7 Payment-Related Risk and the No-Gateway-Keys Posture | 52 |
| 8.8 Governance Integrity | 52 |
| 8.9 Personal Data: Lawful Basis, Minimisation, Consent, Retention and Subject Rights | 52 |
| 8.10 Audit Logging and Non-Repudiation | 53 |
| 8.11 OWASP ASVS Conformance and Residual Risks | 53 |
| 8.12 Summary | 54 |
| **Chapter 9 — Verification, Validation and Quality Assurance** | 57 |
| 9.1 Verification and Validation Strategy and Test Levels | 57 |
| 9.2 Software Quality Assurance Plan | 57 |
| 9.3 Test-Case Design Techniques Applied | 57 |
| 9.4 Unit and Component Testing | 57 |
| 9.5 Widget and Golden Testing | 58 |
| 9.6 Integration, System and End-to-End Testing | 58 |
| 9.7 Regression Testing and Test Selection | 58 |
| 9.8 Security Testing | 58 |
| 9.9 Performance and Load Testing | 59 |
| 9.10 Usability and Accessibility Testing | 59 |
| 9.11 User Acceptance Testing | 59 |
| 9.12 Product Metrics, Static Analysis and Defect Analysis | 59 |
| 9.13 Summary | 59 |
| **Chapter 10 — Deployment and Operations** | 60 |
| 10.1 Deployment Architecture, Environments and Containers | 60 |
| 10.2 Continuous Integration and Continuous Deployment | 60 |
| 10.3 Database Provisioning, Configuration and Secrets | 60 |
| 10.4 Observability | 60 |
| 10.5 Backup, Recovery, Release and Rollback | 60 |
| 10.6 Operating Cost, Maintenance and Handover | 60 |
| 10.7 Summary | 61 |
| **Chapter 11 — Project Management** | 62 |
| 11.0 The Four P's Applied | 62 |
| 11.1 Process Model in Practice and its Deviations from Plan | 62 |
| 11.2 Work Breakdown Structure | 62 |
| 11.3 Scheduling, Task Network and Critical Path | 62 |
| 11.4 Effort Estimation | 63 |
| 11.5 How the Implementation Time Was Optimised | 64 |
| 11.6 Progress Tracking and Earned Value | 65 |
| 11.7 Team Structure and Responsibilities | 65 |
| 11.8 Configuration and Change Management in Practice | 65 |
| 11.9 Risk Monitoring Record | 66 |
| 11.10 Quality Assurance Activities Performed | 66 |
| 11.11 Lessons in Project Management | 66 |
| 11.12 Summary | 66 |
| **PART IV — EVALUATION AND CLOSURE** | 68 |
| **Chapter 12 — Results, Evaluation and Discussion** | 68 |
| 12.1 Overview of the Delivered Artefact | 68 |
| 12.2 Functional Evaluation | 68 |
| 12.3 Quality Evaluation against ISO/IEC 25010 | 69 |
| 12.4 Performance, Security and Usability Results | 69 |
| 12.5 Stakeholder and Expert Evaluation | 69 |
| 12.6 Answering the Research Questions | 69 |
| 12.7 Discussion | 69 |
| 12.8 Comparison against the Existing Manual System | 69 |
| 12.9 Threats to Validity | 69 |
| 12.10 Limitations of the Artefact | 69 |
| 12.11 Reflection on the Design Science Contribution | 69 |
| 12.12 Summary | 69 |
| **Chapter 13 — Conclusion and Future Work** | 71 |
| 13.1 Summary of the Work and its Contributions | 71 |
| 13.2 Practical Implications for Similar Institutions | 71 |
| 13.3 Lessons Learned | 71 |
| 13.4 Future Work | 71 |
| 13.5 Concluding Remarks | 71 |
| **References** | 72 |

---

## viii. List of Listings

*None in Part I. Code extracts begin in Chapter 6 and are concentrated in Chapter 7. Complete
listings are not reproduced in this document.*

---

## ix. List of Abbreviations and Acronyms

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

## x. Glossary of Domain Terms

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

## xi. Statement of Contributions

This section separates what is claimed as novel from what is competent engineering and what is
reused, because the distinction changes how Chapter 12 should be read.

**Claimed as a contribution.**

1. A method for encoding the written constitution of a voluntary association as traceable software
   business rules, in which every rule carries the article that mandates it, and a five-class
   scheme, being deterministic, state, evidence, procedural and authority, that decides for each
   rule what the software is permitted to do with it. The boundary between what may be automated
   and what must stay with the officers becomes a property of the rule, read from the constitution,
   rather than a matter of the designer's restraint. Applied to all sixteen constraints in §3.7, the
   domain-constraint catalogue; enforced through the business rules of §5.5 and pinned by the
   constitutional tests of §9.4.5; and used to answer RQ3 in §12.6.
2. An account of what an alumni platform becomes when payment gateway credentials are unavailable
   by policy rather than by oversight, together with the security and operational consequences of
   displaying manual payment instructions and verifying uploaded proof (§8.7).
3. A characterisation of the requirements of an alumni association operating under a
   single-maintainer, zero-licence-budget constraint, with the architectural decision recorded
   against those constraints instead of against a hypothetical growth curve (Chapter 6).

**Engineering rather than research contribution.** The three clients, the 284-endpoint API surface,
the 53-entity schema, the CI pipeline, the document-generation subsystem and the shared control
library are engineering. They are the artefact the research is about, and their quality is measured
in Chapter 12, but no novelty is claimed for the techniques used to build them.

**Reused.** Clean architecture as a layering scheme [1]; the enterprise patterns catalogued by
Fowler [2]; the design patterns of Gamma et al. [3]; ASP.NET Core, Entity Framework Core, Angular,
Flutter and the libraries catalogued in Chapter 7; the design science framework of Hevner et al. [4] and the
process model of Peffers et al. [5]; the ISO/IEC 25010 quality model [6]; the OWASP ASVS checklist
[7].

---

## xii. Ethics Statement and Data-Protection Declaration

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
