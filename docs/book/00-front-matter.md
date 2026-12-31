![IIT logo](figures/iit-logo-grey.png)

Institute of Information Technology, University of Dhaka

# GHCAA Alumni Association Platform

## Design, Development and Evaluation of a Requirements-Traceable, Reusable Alumni Management Platform for Resource-Constrained Institutions

**Md Habibur Rahman**

Roll 2507220, 7th Batch

{{build-month-year}}

---

Design, Development and Evaluation of a Requirements-Traceable, Reusable Alumni Management Platform for Resource-Constrained Institutions: The GHCAA Case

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

**PROJECT:** Design, Development and Evaluation of a Requirements-Traceable, Reusable Alumni Management Platform for Resource-Constrained Institutions: The GHCAA Case

**AUTHOR:** Md Habibur Rahman<br>Roll 2507220, 7th Batch<br>Master in Information Technology (MIT)

**DATE SUBMITTED:** {{build-month-year}}

**SUPERVISED BY:** Dr. Kazi Muheymin-Us-Sakib<br>Professor<br>Institute of Information Technology, University of Dhaka

**SUPERVISOR'S APPROVAL:** ______________________________<br>Date: ______________

---

## Declaration of Originality

I declare that this dissertation and the software artefact it describes are my own work. Where the
work of others has been used it is cited in the text and listed in the References. The platform was
written by me as sole maintainer. The main third-party libraries are listed in Chapter 7, and no part
of the codebase has been submitted for any other award.

The Constitution v4.2 and the seven election documents are the property of the Association and are
used with its permission. They are the source of the domain constraints in Section 3.7, not my invention.

Signature: ____________________   Date: ____________

---

## Acknowledgements

I thank Dr. Kazi Muheymin-Us-Sakib, Professor at the Institute of Information Technology, University
of Dhaka, who supervised this work.

Three officers of the Association gave their time. The President made the case for the project to the
Executive Committee. The Member Secretary explained how the roll is actually kept. The Law Secretary read
the constitutional articles against the rules I had encoded and found the two places where my reading was
wrong. I also thank the college administration for permission to use the institutional name and crest, and
the members who tested registration and payment on their own handsets. Officers and members are identified
by office, not by name, for the reason given in Section 4.8, on research ethics.

---

## Abstract

Many alumni associations at public colleges in Bangladesh run on paper. The Govt. Haraganga College Alumni
Association is representative: founded in 2025 with a written constitution, a fifteen-position Executive
Committee and a three-year election cycle, it had no digital record of who its members were. Commercial
alumni software assumes what this institution cannot supply: payment gateway credentials, a licence budget
and technical staff. The software must also respect the constitution, not reinterpret it.

This dissertation reports the design, construction and evaluation of a platform for that association,
conducted as a design science research study. The artefact is a clean-architecture ASP.NET Core 11 API
exposing 449 endpoints across 50 controller files over 94 persisted entity sets, with an Angular 21 web
client and a Flutter mobile client. Constitutional rules are written as business rules, each traced to the
article that mandates it. Payment is manual on purpose: members pay through a displayed wallet or bank
channel and upload proof, and an officer verifies it, so the platform needs no gateway credentials and holds
no card data.

Evaluation follows the plan in Chapter 4. All 38 Must requirements trace to a tagged automated test. Product
quality is read against ISO/IEC 25010, and security is the author's own assessment against OWASP ASVS.
Performance under load was not measured, and the planned usability and acceptance sessions were not held. The
main finding is that legitimate procedure, more than technical capability, limits how much institutional
governance can be moved into software: nine of the sixteen constitutional constraints can be decided by code,
and seven need a person.

**Keywords.** Alumni management systems; design science research; clean architecture; requirements engineering;
institutional governance; digital constitution; ISO/IEC 25010; low-resource deployment.

---

## Table of Contents





| Part, chapter and section | Page |
| --- | --- |
| Signature Page | iii |
| Declaration of Originality | iv |
| Acknowledgements | v |
| Abstract | vi |
| List of Tables | x |
| List of Figures | x |
| List of Abbreviations and Acronyms | x |
| **PART I — PROBLEM AND CONTEXT** | 1 |
| **Chapter 1 — Introduction** | 1 |
| 1.1 Research Context: Alumni Relations as an Institutional Function | 1 |
| 1.2 Problem Domain: the Govt. Haraganga College Alumni Association | 1 |
| 1.3 Problem Statement | 1 |
| 1.4 Conceptual Framework | 1 |
| 1.5 Research Questions | 1 |
| 1.6 Aims and Objectives | 1 |
| 1.7 Scope, Delimitations and Assumptions | 2 |
| 1.8 Research Method in Brief | 2 |
| 1.9 Contributions of this Work | 2 |
| 1.10 Stakeholders and Beneficiaries | 2 |
| 1.11 Structure of the Dissertation | 2 |
| **Chapter 2 — Literature Review and Related Work** | 3 |
| 2.1 Review Objectives and Questions | 3 |
| 2.2 Review Protocol | 3 |
| 2.3 Alumni Relations and Engagement: the Institutional Literature | 3 |
| 2.4 Community and Membership Platforms: Academic Treatment | 3 |
| 2.5 Architectural Literature | 3 |
| 2.6 Web and Mobile Engineering Literature | 3 |
| 2.7 Digital Governance, Electronic Voting and Procedural Legitimacy | 3 |
| 2.8 Security and Privacy Engineering Baselines | 4 |
| 2.9 Survey of Existing Systems and Products | 4 |
| 2.10 Comparative Analysis and Evaluation Criteria | 4 |
| 2.11 Research Gap | 4 |
| **Chapter 3 — Requirements Engineering** | 6 |
| 3.1 Sources of the Requirements | 6 |
| 3.2 Requirements Analysis and Negotiation | 6 |
| 3.3 Requirements Specification | 6 |
| 3.4 Non-Functional Requirements and Quality-Attribute Scenarios | 6 |
| 3.5 Use Cases, User Stories and the Definition of Done | 6 |
| 3.6 Requirements Prioritisation and Traceability | 6 |
| 3.7 Domain Constraints | 7 |
| 3.8 Feasibility Analysis and Requirements Validation | 7 |
| 3.9 Specification-Driven Development and the Spec Kit Artefacts | 8 |
| **PART II — METHOD AND DESIGN** | 9 |
| **Chapter 4 — Methodology** | 9 |
| 4.1 Research Paradigm and Philosophical Position | 9 |
| 4.2 Design Science Research as the Governing Method | 9 |
| 4.3 Mapping Design Science Activities to the Work Performed | 9 |
| 4.4 Software Process Model and its Justification | 9 |
| 4.5 Evaluation Strategy and Metrics | 9 |
| 4.6 Data Collection and Analysis Procedures | 9 |
| 4.7 Risk Management: the RMMM Plan | 10 |
| 4.8 Research Ethics | 10 |
| 4.9 Limitations of the Chosen Method | 10 |
| **Chapter 5 — System Analysis and Behavioural Modelling** | 12 |
| 5.1 Analysis Approach | 12 |
| 5.2 Structured Analysis: Data-Flow Modelling | 12 |
| 5.3 Object-Oriented and Behavioural Analysis | 12 |
| 5.4 State Modelling of Long-Lived Entities | 12 |
| 5.5 Business Rules Catalogue | 12 |
| 5.6 Data Modelling and Analysis Model Review | 13 |
| **Chapter 6 — System Architecture and Design** | 15 |
| 6.1 Design Goals, Principles and Constraints | 15 |
| 6.2 Architectural Alternatives Considered and the Decision Taken | 15 |
| 6.3 Architectural Design — Clean Architecture | 15 |
| 6.4 Component and Interface Design | 15 |
| 6.5 Data Design | 15 |
| 6.6 Security Architecture | 16 |
| 6.7 Web and Mobile User-Interface Design | 16 |
| 6.8 Configuration-Driven Design | 16 |
| 6.9 Design Principles and Patterns | 16 |
| 6.10 Architecture Decision Records and Design Verification | 16 |
| **PART III — CONSTRUCTION AND VALIDATION** | 20 |
| **Chapter 7 — Implementation** | 20 |
| 7.1 Development Environment, Toolchain and Reproducibility | 20 |
| 7.2 Solution and Module Structure | 20 |
| 7.3 Coding Standards, Conventions and Static Enforcement | 20 |
| 7.4 Implementation of the Domain and Persistence Layers | 20 |
| 7.5 Implementation of the Application and Business Services | 20 |
| 7.6 Implementation of the API Layer | 20 |
| 7.7 Web Client, Mobile Client and Real-Time Features | 20 |
| 7.8 Security Implementation | 20 |
| 7.9 Document Generation | 21 |
| 7.10 Constitution Publication Pipeline | 21 |
| 7.11 Third-Party Libraries: selection criteria | 21 |
| 7.12 Software Configuration Management | 21 |
| 7.13 Notable Implementation Challenges and Their Resolution | 21 |
| 7.14 Institution Profile Packs and White-Label Configuration | 21 |
| **Chapter 8 — Security, Privacy and Trust** | 22 |
| 8.1 Security Objectives and Assumptions | 22 |
| 8.2 Threat Modelling (STRIDE) | 22 |
| 8.3 Authentication and Session Security | 22 |
| 8.4 Authorisation Model and Roles | 22 |
| 8.5 Input Validation, Output Sanitisation and File Uploads | 22 |
| 8.6 Transport Security, Browser Policy and Rate Limiting | 22 |
| 8.7 Payment-Related Risk and the No-Gateway-Keys Posture | 22 |
| 8.8 Governance Integrity | 22 |
| 8.9 Personal Data: Lawful Basis, Minimisation, Consent, Retention and Subject Rights | 23 |
| 8.10 Audit Logging and Non-Repudiation | 23 |
| 8.11 OWASP ASVS Conformance and Residual Risks | 23 |
| **Chapter 9 — Verification, Validation and Quality Assurance** | 25 |
| 9.1 Verification and Validation Strategy and Test Levels | 25 |
| 9.2 Software Quality Assurance Plan | 25 |
| 9.3 Test-Case Design Techniques Applied | 25 |
| 9.4 Unit and Component Testing | 25 |
| 9.5 Widget and Golden Testing | 25 |
| 9.6 Integration, System and End-to-End Testing | 25 |
| 9.7 Regression Testing and Test Selection | 25 |
| 9.8 Security Testing | 25 |
| 9.9 Performance and Load Testing | 25 |
| 9.10 Usability and Accessibility Testing | 26 |
| 9.11 User Acceptance Testing | 26 |
| 9.12 Product Metrics, Static Analysis and Defect Analysis | 26 |
| **Chapter 10 — Deployment and Operations** | 27 |
| 10.1 Deployment Architecture, Environments and Containers | 27 |
| 10.2 Continuous Integration and Continuous Deployment | 27 |
| 10.3 Database Provisioning, Configuration and Secrets | 27 |
| 10.4 Observability | 27 |
| 10.5 Backup, Recovery, Release and Rollback | 27 |
| 10.6 Operating Cost, Maintenance and Handover | 27 |
| **Chapter 11 — Project Management** | 28 |
| 11.0 The Four P's Applied | 28 |
| 11.1 Process Model in Practice and its Deviations from Plan | 28 |
| 11.2 Work Breakdown Structure | 28 |
| 11.3 Scheduling, Task Network and Critical Path | 28 |
| 11.4 Effort Estimation | 28 |
| 11.5 How the Implementation Time Was Optimised | 28 |
| 11.6 Progress Tracking and Earned Value | 28 |
| 11.7 Team Structure and Responsibilities | 29 |
| 11.8 Configuration and Change Management in Practice | 29 |
| 11.9 Risk Monitoring Record | 29 |
| 11.10 Quality Assurance Activities Performed | 29 |
| 11.11 Lessons in Project Management | 29 |
| **PART IV — EVALUATION AND CLOSURE** | 31 |
| **Chapter 12 — Results** | 31 |
| 12.1 Overview of the Delivered Artefact | 31 |
| 12.2 Functional Evaluation | 31 |
| 12.3 Quality Evaluation against ISO/IEC 25010 | 31 |
| 12.4 Performance, Security and Usability Results | 32 |
| 12.5 Stakeholder and Expert Evaluation | 32 |
| 12.6 Answering the Research Questions | 32 |
| 12.7 Discussion | 32 |
| 12.8 Comparison against the Existing Manual System | 33 |
| 12.9 Threats to Validity | 33 |
| 12.10 Limitations of the Artefact | 33 |
| 12.11 Reflection on the Design Science Contribution | 33 |
| **Chapter 13 — Conclusion** | 34 |
| 13.1 Summary of the Work and its Contributions | 34 |
| 13.2 Practical Implications for Similar Institutions | 34 |
| 13.3 Lessons Learned | 34 |
| 13.4 Future Work | 34 |
| 13.5 Concluding Remarks | 34 |
| **References** | 35 |
| **Appendix A — Requirement Tables** | 37 |
| **Appendix B — Traceability Matrix** | 39 |

---

## List of Tables

| Table | Title | Page |
| --- | --- | --- |
| 2.1 | Standards used and their newer editions | 5 |
| 2.2 | Feature and capability comparison | 5 |
| 4.1 | Metric definitions | 10 |
| 4.2 | RMMM table | 11 |
| 5.1 | Business rules catalogue | 12 |
| 6.1 | ADR index | 17 |
| 7.1 | Size metrics by layer: files and lines of code | 20 |
| 8.1 | STRIDE threat enumeration with mitigations and their implementation location | 23 |
| 8.2 | OWASP ASVS conformance checklist (self-assessment, ASVS 4.0.3, level 2) | 24 |
| 8.3 | Residual risk register | 24 |
| 9.1 | Test-case design techniques and where they were used | 26 |
| 9.2 | Test coverage by part, 21 December 2026 | 26 |
| 11.1 | Component activity list, CPM summary ordered by float | 29 |
| 11.2 | Unadjusted function-point count | 29 |
| 11.3 | Delivered size by kind, at a stated production rate | 30 |
| 12.1 | Quality metrics: target and result | 31 |
| 12.2 | Technical assurance: claims, checks and gaps | 32 |
| 12.3 | One constraint of each class, from clause to evidence | 32 |


---

## List of Figures

| Figure | Title | Page |
| --- | --- | --- |
| 1.1 | Context diagram (DFD Level 0): platform boundary and external entities | 2 |
| 2.1 | As-is process model of current manual practice (BPMN, abstracted) | 5 |
| 3.1 | Domain model, analysis level: membership, obligations and payment | 8 |
| 3.2 | System-level use-case diagram, packaged | 8 |
| 4.1 | Design Science Research framework with this project's instantiation labelled | 10 |
| 5.1 | DFD Level 1 | 13 |
| 5.2 | Activity diagram: registration and administrative approval | 13 |
| 5.3 | Sequence diagram: payment declaration and verification | 14 |
| 5.4 | BPMN process diagram of the election cycle | 14 |
| 5.5 | State-machine diagram: member lifecycle | 14 |
| 6.1 | High-level architecture diagram | 17 |
| 6.2 | Entity–relationship diagram, standing and money sub-model | 17 |
| 6.3 | Entity–relationship diagram, governance sub-model | 18 |
| 6.4 | Entity–relationship diagram, election roll and nominations sub-model | 18 |
| 6.5 | Entity–relationship diagram, voting and count sub-model | 19 |
| 8.1 | Threat model data-flow diagram with trust boundaries, STRIDE-annotated | 23 |
| 8.2 | Attack tree: member account takeover or fraudulent payment credit | 24 |
| 12.1 | Approvals queue of the admin portal, with two pending applications | 31 |
| 12.2 | Member dashboard after the first login | 31 |
| 12.3 | Digital membership card | 31 |

---

## List of Abbreviations and Acronyms

| Term | Expansion |
| --- | --- |
| ADR | Architecture Decision Record |
| API | Application Programming Interface |
| ASVS | Application Security Verification Standard (OWASP) |
| ATAM | Architecture Tradeoff Analysis Method |
| BPMN | Business Process Model and Notation |
| BR | Business Rule |
| CPM | Critical Path Method |
| CRM | Customer Relationship Management |
| DC | Domain Constraint |
| DFD | Data-Flow Diagram |
| DSR | Design Science Research |
| DTO | Data Transfer Object |
| EC | Executive Committee |
| EF Core | Entity Framework Core |
| FR | Functional Requirement |
| FURPS+ | Functionality, Usability, Reliability, Performance, Supportability, plus constraints |
| GHC | Govt. Haraganga College |
| GHCAA | Govt. Haraganga College Alumni Association |
| IFPUG | International Function Point Users Group |
| JWT | JSON Web Token |
| MFS | Mobile Financial Service |
| MoSCoW | Must have, Should have, Could have, Won't have |
| NFR | Non-Functional Requirement |
| QAS | Quality-Attribute Scenario |
| RMMM | Risk Mitigation, Monitoring and Management |
| STRIDE | Spoofing, Tampering, Repudiation, Information disclosure, Denial of service, Elevation of privilege |
| WCAG | Web Content Accessibility Guidelines |

---
