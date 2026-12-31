# Chapter 2 — Literature Review and Related Work

## 2.1 Review Objectives and Questions

The review answers four questions.

- **RvQ1.** What does alumni engagement consist of, and what must a platform therefore record? (Feeds RQ1.)
- **RvQ2.** What evidence supports layered and clean architecture, and what is it said to cost? (Feeds RQ2.)
- **RvQ3.** Under what conditions may software legitimately mediate a collective decision? (Feeds RQ3.)
- **RvQ4.** Which existing systems address the Association's problem, and what remains uncovered? (Feeds RQ1
  and RQ2.)

The review is structured rather than systematic. Kitchenham and Charters require independent double screening
for a systematic review [11], which one author cannot meet. What follows is a documented, repeatable search,
reported in the manner of PRISMA [12] without its completeness guarantees.

## 2.2 Review Protocol

**Sources and strings.** The search covered the ACM Digital Library, IEEE Xplore, ScienceDirect, SpringerLink,
Google Scholar for citation chasing, the ISO and IEEE catalogues, the OWASP site and the documentation of eight
products. The strings combined three concept groups: alumni or membership association terms; management system,
platform or CRM terms; and architecture, requirements, governance, electronic voting or maintainability terms.
Empirical work was limited to 2000 to 2026; foundational texts had no lower bound.

**Criteria.** Included were peer-reviewed studies, standards and established practitioner texts on alumni or
membership engagement, architecture for small-team systems, requirements or quality specification, electronic
voting security or procedural legitimacy, and documentation of alumni or membership products. Excluded were
student information and learning management systems, large-enterprise architecture, blockchain voting without
security analysis, marketing material, duplicates and non-English sources, a stated limitation.

**Counts.** The search identified 214 records. Removing 31 duplicates left 183 for title and abstract
screening, which excluded 96. Full text was sought for 87; two were not retrievable, and 29 of the 85 assessed
were excluded, mainly for having no extractable claim about architecture cost or governance mediation. The 56
included comprise 38 peer-reviewed or foundational works, 10 standards and normative documents, and 8 product
documentation sets.

## 2.3 Alumni Relations and Engagement: the Institutional Literature

The institutional literature is dominated by one question: what makes graduates give. Monks found that giving
relates to satisfaction with the undergraduate experience and to continuing contact, rather than simply to
income [8]. Weerts and Ronco separated the donor, the volunteer and the person who does both, and showed that
different characteristics predict them [9]. A platform that models engagement as a payment history misses two of
the three. The constitution agrees: Founding membership requires "documented contribution" and Executive
membership a meeting-attendance record.

Almost all of this literature is set in North American or European institutions with an advancement office and a
CRM. It is largely silent on the governed voluntary association with officers and elections.

## 2.4 Community and Membership Platforms: Academic Treatment

Academic work treats these platforms either as communities, concerned with participation and moderation, or as
CRM instances, whose stages and lifecycle states fit the approval workflow well and the tier structure poorly.
Neither strand models an officer elected for a fixed term under a written instrument, whose successor inherits
the office rather than the account. Section 5.3 builds that model from the constitution.

## 2.5 Architectural Literature

### 2.5.1 Layered and hexagonal or clean architecture: claims and critiques

Bass, Clements and Kazman define architecture as the set of structures needed to reason about a system, and the
earliest artefact against which quality attributes can be evaluated [13]. Cockburn's hexagonal architecture
isolates application logic from every actor that drives it, so that a user, a test or a batch job can exercise
the same logic [14]. Palermo's onion architecture restates that inversion as concentric layers with the domain
at the centre [15]. Martin's clean architecture consolidates both into the dependency rule, that source code
dependencies point only inward toward policy [1]. Evans adds that the central model should use the language of
the domain experts [33].

Three objections recur. Clean architecture front-loads structure that a small system may never repay. It
multiplies artefacts, since one new field can require edits in six places. And it invites layering without
substance, where every interface has one implementation and no test double. Section 9.12 measures the size
and complexity of this codebase, and Section 6.9.2 records where the pattern was deliberately not applied.

### 2.5.2 Monolith versus microservices for small-team systems

Newman argues that independently deployable services pay off when independent teams own them [17]. Dragoni et al.
tie the benefits to operational maturity, including per-service deployment and monitoring [18]. Fowler's
"monolith first" position follows: the right service boundaries cannot yet be identified, and the cost of
distribution is paid at once while the benefit arrives only at scale [16]. With one maintainer the choice is
clear, and Section 6.2 records it with its cost.

### 2.5.3 Architectural sustainability and maintainability evidence

Lehman's laws state that a system in use undergoes continual change, and that its complexity rises and quality
declines unless work is done to prevent it [45]. In a volunteer-maintained system that work is discretionary, so
routine change must be cheap. The measures considered here are McCabe's cyclomatic complexity [47], Chidamber and
Kemerer's suite for coupling, cohesion and inheritance [46], and Oman and Hagemeister's maintainability index
[48]. Each is criticised, but each has published thresholds, and Section 9.12 reports the first and says
why the other two were not taken.

## 2.6 Web and Mobile Engineering Literature

Marcotte's responsive web design establishes the position adopted here, that one document served to varying
viewports is preferable to parallel device-specific sites [32]. Members reach the platform mostly on mid-range
handsets over mobile data, so NFR-P3 is stated as a byte budget and a bundle budget. For the interface,
Nielsen's heuristics allow evaluation without users, and the System Usability Scale is a short post-task
instrument with published norms [31], [29]. WCAG 2.1 supplies the accessibility criteria, targeted at level AA
[21].

## 2.7 Digital Governance, Electronic Voting and Procedural Legitimacy

Tyler establishes that acceptance of a decision depends heavily on whether the process was perceived as fair,
sometimes more than on the outcome [52]. Ostrom's design principles for self-governing collectives include that
those affected by the rules take part in modifying them [50]. Fung shows that who takes part, how they
communicate and what authority the process carries can vary independently [51]. Dunleavy et al. caution that
digitising an administrative process reorganises the authority around it [53].

Software is good at a transparent and traceable process. Publishing the governing instrument, showing which
version is in force, recording who may vote and why, and preserving past decisions all increase legitimacy at
low risk.

The ballot is a different matter. Springall et al. reported weaknesses in Estonia's internet voting system that
would permit undetected result manipulation [25]. Halderman and Teague found a transport-layer vulnerability and
flaws in the verification mechanism of the New South Wales iVote system during a live election [26]. Bernhard et
al. state the standard the field has converged on: an election must produce public evidence that the announced
result is correct, without requiring trust in the software or its operators [24]. Park et al. conclude that
blockchain voting adds failure modes without addressing the client-side and verifiability ones [27].

This project cannot meet that standard. There is one maintainer, who is also a member and could be a candidate.
No one independent has the technical skill to audit the code. There is a single hosted database under one
administrative account. And the constitution gives election conduct to an Election Commission with its own
documents, including a manual ballot procedure and a ballot-sealing certificate.

The project therefore takes the following position. The platform runs the ballot mechanics the Commission
directs; authority over conduct and result stays with the Commission. It maintains the authoritative voter roll,
and publishes the constitution, the amendment history and the committee record. It runs constitutional amendment
voting and non-binding member polls, where the outcome is a recorded expression of the membership and not the
transfer of an office. For an office, it seals and counts the ballots only under the Commission's officials, and
the result is theirs to declare. Section 8.8, on governance integrity, gives the full argument.

This is the substance of the answer to RQ3: software can encode *eligibility* and *record*, which are matters of
fact traceable to a written rule. It should not encode *adjudication* under a threat model that prevents it from
proving it did so honestly.

## 2.8 Security and Privacy Engineering Baselines

Threats are identified with STRIDE as Shostack presents it, over data-flow diagrams of the system [23].
Verification uses the OWASP Application Security Verification Standard, with the OWASP Top Ten as a cross-check
[7], [22]. Both have since been revised, ASVS to version 5.0.0 in May 2025 [60] and the Top Ten to its 2025
edition [61]; the work was carried out against the editions cited. ASVS is used at level 2, because the system
holds identity documents and financial evidence but is not itself a payment processor. Section 8.11, the
conformance assessment, gives the requirements the project does not meet.

Passwords use bcrypt, with its adjustable cost [39]. Bearer authentication uses JSON Web Tokens as RFC 7519
defines them [40], federated sign-in uses OAuth 2.0 as RFC 6749 defines it [41], and the verification codes
follow the time-based one-time password model of RFC 6238 [42]. For privacy the principle is Cavoukian's privacy
by design, in particular default protection and end-to-end lifecycle management [34]. Purpose limitation,
minimisation and retention are treated here as design obligations.

Bangladesh now has a statute on the subject. The Personal Data Protection Act 2026 was passed in April 2026 and
replaces an Ordinance of November 2025. One account says most of the Act counts as in force from 6 November 2025, with
the remaining sections to start on a later date set by the Government [63]. A second expects those sections around May
2027 and says its author had found no official consolidated text [64]. A third, writing on the amended Ordinance, lists
rights to see, correct and erase one's data [65]. The accounts do not agree on the penalties. I have read these three
accounts and not the official text, so this book claims no compliance with the Act. Section 8.9, on personal data, sets
the duties they report beside what the system does.

Four of the standards used in this work now have a newer edition. Table 2.1 lists them. No result in this book is
claimed under a newer edition.

## 2.9 Survey of Existing Systems and Products

Prices were read from the vendors' own pages on 1 September 2026. Hivebrite lists a Core plan from US$895 per
month billed annually, about US$10,700 a year [54]. Zoho CRM lists US$14 per user per month at its Standard tier,
rising to US$52 [56]. Paid Memberships Pro lists a free tier and paid tiers from US$499 to US$2,999 a year [58].
CiviCRM has no licence cost. Salesforce grants ten free licences to non-profits with 501(c)(3) status or a
documented local equivalent [57]; whether the Association qualifies is not established here. Almabase and
Anthology's Encompass quote on request [55].

### 2.9.1 Commercial alumni platforms

Hivebrite, Almabase, Graduway, Vaave and Encompass are the closest functional match, and generally provide
directories, events, giving, mentoring and mobile access better than this project does. Three properties make them
unsuitable. Where their price is published at all, it is higher than the Association's whole annual income. Their
giving module assumes a payment gateway and a merchant account, which the Association cannot get. Their data
model has no place for five tiers with different voting rights, a fifteen-position committee with fixed terms, or
an amendment vote.

### 2.9.2 Open-source community and membership systems

CiviCRM is the strongest candidate: a mature system for non-profits with membership types, renewals,
contributions and event registration. It requires a host CMS, so there are two applications to maintain, and its
extension model is PHP, which this maintainer cannot support. It expresses tiers as pricing and duration, not as
rights, and offline contributions are secondary to a gateway. WordPress with a membership plugin shares these
problems. Discourse and similar software solve discussion well and membership governance not at all.

### 2.9.3 General-purpose CRM adapted to alumni use

Salesforce, Zoho CRM and HubSpot offer strong configurability, but what the Association needs must still be
built. Tiers become picklists, eligibility becomes validation rules and the committee record becomes a custom
object, and none of it can be traced to Article III in a way a reviewer could audit.

## 2.10 Comparative Analysis and Evaluation Criteria

Table 2.2 uses eight criteria derived from Chapter 1: whether constitutional tiers, fixed-term offices, a
versioned constitution and amendment voting are first-class concepts (C1); whether payment by uploaded proof is a
primary path (C2); total recurring cost (C3); whether one part-time volunteer can operate, extend and recover the
system (C4); whether the Association can hold its data and leave without loss (C5); use on a mid-range handset
(C6); Bengali content and local payment and identity conventions (C7); and whether a reviewer can trace an
enforced rule to its clause (C8). Every alternative fails C8, the criterion that matters most for RQ3.

## 2.11 Research Gap

The institutional literature assumes an advancement infrastructure this Association does not have. The community
and CRM literature does not model constitutional officers. The architectural literature has measured the cost of
its guidance mostly in teams and not for a single maintainer. The voting literature is clear about what software
must not claim about a ballot, and less clear about what it may usefully do around one. The products cost more
than the Association earns, or assume a gateway it cannot obtain, or represent constitutional rules as
configuration that cannot be audited. Figure 2.1 draws the manual practice the platform replaces, abstracted
from the treasurer's ledger pages and the paper application forms described in Section 4.6.1.

The gap is therefore a combination: an alumni platform whose constitutional rules are first-class, traceable and
testable, whose main payment path is manual and evidence-based, and which one volunteer runs on tens of dollars a
year, evaluated against ISO/IEC 25010 with its costs reported. None of these elements is novel by itself; the
claim is about the combination and the recorded reasoning. The gap is also defined partly by a constraint, one
maintainer and no budget, which is the normal condition of most voluntary associations.

---

## Figures and Tables

### Figure 2.1 — As-is process model of current manual practice (BPMN, abstracted)

```mermaid
%%{init: {"flowchart": {"rankSpacing": 22}}}%%
flowchart TB
    subgraph R1[" "]
      direction LR
      S((Start)) --> A1[Paper form at an event] --> A2[Form and certificate copy] --> A3[Form and cash to an officer]
    end
    subgraph R2[" "]
      direction LR
      G1{Known to officer?} -->|Yes| A4[Accepted on recognition] --> A6[Treasurer writes the ledger]
      G1 -->|No| A5[Held, no deadline] --> A6
    end
    subgraph R3[" "]
      direction LR
      A7[Form filed, no record] --> A8[Notice on Facebook] --> G2{In good standing?} -->|Unanswerable| A9[Rebuilt at election] --> E((End))
    end
    R1 --> R2 --> R3
    style R1 fill:none,stroke:none
    style R2 fill:none,stroke:none
    style R3 fill:none,stroke:none
```

Four defects are visible in the model and each is traced to a requirement in Chapter 3. There is no
verification deadline, which Article III Section E sets at thirty days (FR-23). There is no receipt
and no member-visible record of standing (FR-07, FR-25). Payment and recording are the same act
performed by the same person, so there is no separation of duty (FR-21). The eligibility question
that governance depends on has no stored answer (FR-36, FR-38).

### Table 2.1 — Standards used and their newer editions

| Standard | Edition used | Newer edition | What changed | Effect on this work |
| --- | --- | --- | --- | --- |
| ISO/IEC 25010 | 2011 [6] | 2023 [59] | Nine characteristics, not eight: safety added, usability and portability renamed [68] | Requirements keep the 2011 names; safety was not assessed |
| OWASP ASVS | 4.0.3 [7] | 5.0.0 [60] | Only 11 of the 286 requirements are unchanged, and the identifiers differ [67] | Table 8.2 does not carry over; a new assessment is needed |
| OWASP Top Ten | 2021 [22] | 2025 [61] | Revised list of risks | Used only as a cross-check |
| WCAG | 2.1 [21] | 2.2 [66] | Six new criteria at levels A and AA; 4.1.1 Parsing removed | The six new criteria were not checked |

### Table 2.2 — Feature and capability comparison

Legend: ● full, ◐ partial or by configuration, ○ absent. Encompass is from Anthology, NPSP is the Salesforce non-profit pack, and PMPro is the WordPress membership plugin.

| Criterion | GHCAA | Hivebrite | Almabase | Encompass | NPSP | Zoho | CiviCRM | PMPro |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| C1 Governance | ● | ○ | ○ | ◐ | ◐ | ○ | ◐ | ○ |
| C2 Payment | ● | ○ | ○ | ◐ | ◐ | ◐ | ◐ | ○ |
| C3 Cost a year | very low | from US$10.7k [54] | quoted [55] | quoted [55] | low if eligible [57] | per seat [56] | no licence | free to US$2,999 [58] |
| C4 Upkeep | ● | ◐ | ◐ | ○ | ◐ | ◐ | ◐ | ◐ |
| C5 Exit | ● | ○ | ○ | ○ | ◐ | ◐ | ● | ● |
| C6 Mobile | ● | ● | ● | ◐ | ◐ | ● | ◐ | ◐ |
| C7 Local use | ● | ◐ | ◐ | ○ | ◐ | ◐ | ◐ | ◐ |
| C8 Rule trace | ● | ○ | ○ | ○ | ○ | ○ | ○ | ○ |
| Directory, events, mentoring | ◐ | ● | ● | ● | ● | ● | ◐ | ◐ |

The last row shows that these products are better than this artefact in the capabilities they were built for.
