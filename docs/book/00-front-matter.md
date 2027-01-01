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
written by me as sole maintainer, with AI-assisted tools and with code reused from my earlier projects, as
Section 11.5 reports. Third-party libraries are used, and Section 7.11 reports how many. No part of the
codebase has been submitted for any other award.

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
| **Chapter 2 — Literature Review and Related Work** | 4 |
| 2.1 Review Objectives and Questions | 4 |
| 2.2 Review Protocol | 4 |
| 2.3 Alumni Relations and Engagement: the Institutional Literature | 4 |
| 2.4 Community and Membership Platforms: Academic Treatment | 4 |
| 2.5 Architectural Literature | 4 |
| 2.6 Web and Mobile Engineering Literature | 4 |
| 2.7 Digital Governance, Electronic Voting and Procedural Legitimacy | 4 |
| 2.8 Security and Privacy Engineering Baselines | 5 |
| 2.9 Survey of Existing Systems and Products | 5 |
| 2.10 Comparative Analysis and Evaluation Criteria | 5 |
| 2.11 Research Gap | 5 |
| **Chapter 3 — Requirements Engineering** | 7 |
| 3.1 Sources of the Requirements | 7 |
| 3.2 Requirements Analysis and Negotiation | 7 |
| 3.3 Requirements Specification | 7 |
| 3.4 Non-Functional Requirements and Quality-Attribute Scenarios | 7 |
| 3.5 Use Cases, User Stories and the Definition of Done | 7 |
| 3.6 Requirements Prioritisation and Traceability | 7 |
| 3.7 Domain Constraints | 8 |
| 3.8 Feasibility Analysis and Requirements Validation | 8 |
| 3.9 Specification-Driven Development and the Spec Kit Artefacts | 9 |
| **PART II — METHOD AND DESIGN** | 10 |
| **Chapter 4 — Methodology** | 10 |
| 4.1 Research Paradigm and Philosophical Position | 10 |
| 4.2 Design Science Research as the Governing Method | 10 |
| 4.3 Mapping Design Science Activities to the Work Performed | 10 |
| 4.4 Software Process Model and its Justification | 10 |
| 4.5 Evaluation Strategy and Metrics | 10 |
| 4.6 Data Collection and Analysis Procedures | 10 |
| 4.7 Risk Management: the RMMM Plan | 11 |
| 4.8 Research Ethics | 11 |
| 4.9 Limitations of the Chosen Method | 11 |
| **Chapter 5 — System Analysis and Behavioural Modelling** | 13 |
| 5.1 Analysis Approach | 13 |
| 5.2 Structured Analysis: Data-Flow Modelling | 13 |
| 5.3 Object-Oriented and Behavioural Analysis | 13 |
| 5.4 State Modelling of Long-Lived Entities | 13 |
| 5.5 Business Rules Catalogue | 13 |
| 5.6 Data Modelling and Analysis Model Review | 14 |
| **Chapter 6 — System Architecture and Design** | 16 |
| 6.1 Design Goals, Principles and Constraints | 16 |
| 6.2 Architectural Alternatives Considered and the Decision Taken | 16 |
| 6.3 Architectural Design — Clean Architecture | 16 |
| 6.4 Component and Interface Design | 16 |
| 6.5 Data Design | 16 |
| 6.6 Security Architecture | 17 |
| 6.7 Web and Mobile User-Interface Design | 17 |
| 6.8 Configuration-Driven Design | 17 |
| 6.9 Design Principles and Patterns | 17 |
| 6.10 Architecture Decision Records and Design Verification | 17 |
| **PART III — CONSTRUCTION AND VALIDATION** | 21 |
| **Chapter 7 — Implementation** | 21 |
| 7.1 Development Environment, Toolchain and Reproducibility | 21 |
| 7.2 Solution and Module Structure | 21 |
| 7.3 Coding Standards, Conventions and Static Enforcement | 21 |
| 7.4 Implementation of the Domain and Persistence Layers | 21 |
| 7.5 Implementation of the Application and Business Services | 21 |
| 7.6 Implementation of the API Layer | 21 |
| 7.7 Web Client, Mobile Client and Real-Time Features | 21 |
| 7.8 Security Implementation | 22 |
| 7.9 Document Generation | 22 |
| 7.10 Constitution Publication Pipeline | 22 |
| 7.11 Third-Party Libraries: selection criteria | 22 |
| 7.12 Software Configuration Management | 22 |
| 7.13 Notable Implementation Challenges and Their Resolution | 22 |
| 7.14 Institution Profile Packs and White-Label Configuration | 22 |
| **Chapter 8 — Security, Privacy and Trust** | 23 |
| 8.1 Security Objectives and Assumptions | 23 |
| 8.2 Threat Modelling (STRIDE) | 23 |
| 8.3 Authentication and Session Security | 23 |
| 8.4 Authorisation Model and Roles | 23 |
| 8.5 Input Validation, Output Sanitisation and File Uploads | 23 |
| 8.6 Transport Security, Browser Policy and Rate Limiting | 23 |
| 8.7 Payment-Related Risk and the No-Gateway-Keys Posture | 23 |
| 8.8 Governance Integrity | 23 |
| 8.9 Personal Data: Lawful Basis, Minimisation, Consent, Retention and Subject Rights | 24 |
| 8.10 Audit Logging and Non-Repudiation | 24 |
| 8.11 OWASP ASVS Conformance and Residual Risks | 24 |
| **Chapter 9 — Verification, Validation and Quality Assurance** | 26 |
| 9.1 Verification and Validation Strategy and Test Levels | 26 |
| 9.2 Software Quality Assurance Plan | 26 |
| 9.3 Test-Case Design Techniques Applied | 26 |
| 9.4 Unit and Component Testing | 26 |
| 9.5 Widget and Golden Testing | 26 |
| 9.6 Integration, System and End-to-End Testing | 26 |
| 9.7 Regression Testing and Test Selection | 26 |
| 9.8 Security Testing | 26 |
| 9.9 Performance and Load Testing | 27 |
| 9.10 Usability and Accessibility Testing | 27 |
| 9.11 User Acceptance Testing | 27 |
| 9.12 Product Metrics, Static Analysis and Defect Analysis | 27 |
| **Chapter 10 — Deployment and Operations** | 28 |
| 10.1 Deployment Architecture, Environments and Containers | 28 |
| 10.2 Continuous Integration and Continuous Deployment | 28 |
| 10.3 Database Provisioning, Configuration and Secrets | 28 |
| 10.4 Observability | 28 |
| 10.5 Backup, Recovery, Release and Rollback | 28 |
| 10.6 Operating Cost, Maintenance and Handover | 28 |
| **Chapter 11 — Project Management** | 29 |
| 11.0 The Four P's Applied | 29 |
| 11.1 Process Model in Practice and its Deviations from Plan | 29 |
| 11.2 Work Breakdown Structure | 29 |
| 11.3 Scheduling, Task Network and Critical Path | 29 |
| 11.4 Effort Estimation | 29 |
| 11.5 How the Implementation Time Was Optimised | 29 |
| 11.6 Progress Tracking and Earned Value | 29 |
| 11.7 Team Structure and Responsibilities | 30 |
| 11.8 Configuration and Change Management in Practice | 30 |
| 11.9 Risk Monitoring Record | 30 |
| 11.10 Quality Assurance Activities Performed | 30 |
| 11.11 Lessons in Project Management | 30 |
| **PART IV — EVALUATION AND CLOSURE** | 32 |
| **Chapter 12 — Results** | 32 |
| 12.1 Overview of the Delivered Artefact | 32 |
| 12.2 Functional Evaluation | 32 |
| 12.3 Quality Evaluation against ISO/IEC 25010 | 32 |
| 12.4 Performance, Security and Usability Results | 33 |
| 12.5 Stakeholder and Expert Evaluation | 33 |
| 12.6 Answering the Research Questions | 33 |
| 12.7 Discussion | 34 |
| 12.8 Comparison against the Existing Manual System | 34 |
| 12.9 Threats to Validity | 34 |
| 12.10 Limitations of the Artefact | 34 |
| 12.11 Reflection on the Design Science Contribution | 34 |
| **Chapter 13 — Conclusion** | 35 |
| 13.1 Summary of the Work and its Contributions | 35 |
| 13.2 Practical Implications for Similar Institutions | 35 |
| 13.3 Lessons Learned | 35 |
| 13.4 Future Work | 35 |
| 13.5 Concluding Remarks | 35 |
| **References** | 36 |
| **Appendix A — Requirement Tables** | 38 |
| **Appendix B — Traceability Matrix** | 40 |

---

## List of Tables

| Table | Title | Page |
| --- | --- | --- |
| 2.1 | Standards used and their newer editions | 6 |
| 2.2 | Feature and capability comparison | 6 |
| 4.1 | Metric definitions | 12 |
| 4.2 | RMMM table | 12 |
| 5.1 | Business rules catalogue | 13 |
| 6.1 | ADR index | 18 |
| 7.1 | Size metrics by layer: files and lines of code | 21 |
| 8.1 | STRIDE threat enumeration with mitigations and their implementation location | 24 |
| 8.2 | OWASP ASVS conformance checklist (self-assessment, ASVS 4.0.3, level 2) | 25 |
| 8.3 | Residual risk register | 25 |
| 9.1 | Test-case design techniques and where they were used | 27 |
| 9.2 | Test coverage by part, 21 December 2026 | 27 |
| 11.1 | Component activity list, CPM summary ordered by float | 30 |
| 11.2 | Unadjusted function-point count | 31 |
| 11.3 | Delivered size by kind, at a stated production rate | 31 |
| 12.1 | Quality metrics: target and result | 32 |
| 12.2 | Technical assurance: claims, checks and gaps | 33 |
| 12.3 | One constraint of each class, from clause to evidence | 34 |


---

## List of Figures

| Figure | Title | Page |
| --- | --- | --- |
| 1.1 | Context diagram (DFD Level 0): platform boundary and external entities | 3 |
| 2.1 | As-is process model of current manual practice (BPMN, abstracted) | 6 |
| 3.1 | Domain model, analysis level: membership, obligations and payment | 9 |
| 3.2 | System-level use-case diagram, packaged | 9 |
| 4.1 | Design Science Research framework with this project's instantiation labelled | 11 |
| 5.1 | DFD Level 1 | 14 |
| 5.2 | Activity diagram: registration and administrative approval | 14 |
| 5.3 | Sequence diagram: payment declaration and verification | 15 |
| 5.4 | BPMN process diagram of the election cycle | 15 |
| 5.5 | State-machine diagram: member lifecycle | 15 |
| 6.1 | High-level architecture diagram | 18 |
| 6.2 | Entity-relationship diagram, standing and money sub-model | 18 |
| 6.3 | Entity-relationship diagram, governance sub-model | 19 |
| 6.4 | Entity-relationship diagram, election roll and nominations sub-model | 19 |
| 6.5 | Entity-relationship diagram, voting and count sub-model | 20 |
| 8.1 | Threat model data-flow diagram with trust boundaries, STRIDE-annotated | 25 |
| 8.2 | Attack tree: member account takeover or fraudulent payment credit | 25 |
| 12.1 | Approvals queue of the admin portal, with two pending applications | 32 |
| 12.2 | Member dashboard after the first login | 32 |
| 12.3 | Digital membership card | 32 |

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
