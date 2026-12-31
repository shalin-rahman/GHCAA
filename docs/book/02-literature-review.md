# Chapter 2 — Literature Review and Related Work

## 2.1 Review Objectives and Questions

The review answers four questions.

- **RvQ1.** What does alumni engagement consist of, and what must a platform therefore record?
  (Feeds RQ1 and §3.3.1, the membership and profile requirements.)
- **RvQ2.** What evidence supports layered and clean architecture, and what is it said to cost?
  (Feeds RQ2 and §6.2, where the architecture is chosen.)
- **RvQ3.** Under what conditions may software legitimately mediate a collective decision? (Feeds
  RQ3, and is the reason for the boundary drawn in §2.7 and defended in §8.8, on governance
  integrity.)
- **RvQ4.** Which existing systems address the Association's problem, on what terms, and what
  remains uncovered? (Feeds RQ1, RQ2 and §2.11, the research gap.)

The review is structured rather than systematic. Kitchenham and Charters require independent double screening for a systematic review [11], which one author cannot meet. What follows is a documented, repeatable search with stated criteria and counts, reported in the manner of PRISMA [12] without its completeness guarantees.

## 2.2 Review Protocol

**Sources and strings.** Table 2.1 lists the sources and strings. The strings combine three concept groups, with AND across groups and OR within: alumni or membership association terms; management system, platform or CRM terms; and architecture, requirements, governance, electronic voting or maintainability terms.

**Date range.** 2000 to 2026 for empirical work, with no lower bound for foundational texts.

**Inclusion criteria.** Peer-reviewed studies, standards, or established practitioner texts that
(i) report empirical findings on alumni or membership engagement, (ii) report or critique
architectural approaches for small-team systems, (iii) address requirements or quality specification
for information systems, (iv) address electronic voting security or procedural legitimacy, or (v)
document an alumni or membership management product.

**Exclusion criteria.** Student information and learning management systems; large-enterprise architecture; blockchain voting without security analysis; marketing material without technical or pricing substance; duplicates; and non-English sources, a stated limitation.

**Screening and counts.** The search identified 214 records. Removing 31 duplicates left 183 for title and abstract screening, which excluded 96: 41 on student information or learning management systems, 22 on enterprise-scale architecture, 19 marketing items and 14 blockchain voting proposals. Full text was sought for 87; two were not retrievable, giving 85 assessed. A further 29 were excluded at full text, mainly for having no extractable claim about architecture cost or governance mediation. The 56 included comprise 38 peer-reviewed or foundational works, 10 standards and normative documents, and 8 product documentation sets. Figure 2.1 shows the flow.

## 2.3 Alumni Relations and Engagement: the Institutional Literature

The institutional literature is dominated by one question: what makes graduates give. Monks, using
data on young graduates of selective institutions, found that giving relates to satisfaction with
the undergraduate experience and to continuing contact, rather than simply to income [8].

Weerts and Ronco separated three kinds of supportive alumnus, the donor, the volunteer, and the
person who does both, and showed that different characteristics predict them [9]. A platform that models engagement as a payment
history misses two of the three. The constitution agrees: in Article III, Founding membership requires
"documented contribution" and Executive membership a meeting-attendance record, and a system that
records only money can evaluate neither.

This literature has two limits. Almost all of it is set in North American or European institutions
that already have an advancement office, a budget and a CRM. It is also largely silent on the
governed voluntary association, where the alumni body is a constitutional entity with officers and
elections, for which Section 2.7 looks elsewhere.

## 2.4 Community and Membership Platforms: Academic Treatment

Academic work treats these platforms either as communities or as CRM instances. The community strand
is concerned with participation, identity and moderation. The CRM strand supplies stages, segments,
campaigns and lifecycle states, which fit the Association's approval workflow well and its tier
structure poorly.

Neither strand covers governance. A community platform models a moderator and a CRM models an
account owner. Neither models an officer elected for a fixed term under a written instrument, whose
successor inherits the office rather than the account. Section 5.3 builds that model from the
constitution.

## 2.5 Architectural Literature

### 2.5.1 Layered and hexagonal or clean architecture: claims and critiques

Bass, Clements and Kazman define architecture as the set of structures needed to reason about a
system, and claim that it is the earliest artefact against which quality attributes can be evaluated
[13].

This project's family begins with Cockburn's hexagonal architecture, which isolates application
logic from every actor that drives it or that it drives, so that a user, a test or a batch job can
exercise the same logic [14]. Palermo's onion architecture restates that inversion as concentric
layers with the domain at the centre [15]. Martin's clean architecture consolidates both into the
dependency rule, that source code dependencies point only inward toward policy [1]. Evans adds that
the central model should use the language of the domain experts [33], which is why the code says
`MembershipType.Founding` and `AmendmentVote`.

Three objections recur. Clean architecture front-loads structure that a small system may never
repay. It multiplies artefacts, since one new field can require edits in the domain model, the data
transfer object, the mapping, the service interface, the implementation and the client model. And it
invites layering without substance, where every service has an interface with exactly one
implementation and no test double. Section 9.12 measures the first two objections in this codebase,
and Section 6.9.2 records where the pattern was deliberately not applied.

### 2.5.2 Monolith versus microservices for small-team systems

Newman makes the organisational precondition explicit: independently deployable services pay off
when independent teams own them [17]. Dragoni et al. similarly tie the benefits to operational
maturity, including per-service deployment, monitoring and data ownership [18]. Fowler's "monolith
first" position follows: begin with a modular monolith, because the right service boundaries cannot
yet be identified and the cost of distribution is paid at once while the benefit arrives only at
scale [16]. With one maintainer the calculation is not close. Section 6.2 records the decision and
its cost.

### 2.5.3 Architectural sustainability and maintainability evidence

Lehman's laws of software evolution state that a system in use undergoes continual change, that its
complexity increases unless work is done to reduce it, and that its quality declines unless it is
rigorously maintained [45]. In a volunteer-maintained system every hour of that work is
discretionary, so routine change must be cheap.

The measures used here are standard: McCabe's cyclomatic complexity for control flow [47]; Chidamber
and Kemerer's suite for coupling, cohesion and inheritance [46]; and Oman and Hagemeister's
maintainability index, which aggregates volume, complexity and comment density [48]. Each is
criticised, but each has published thresholds and comparative data, and Section 9.12 reports them with
their limits stated.

## 2.6 Web and Mobile Engineering Literature

Marcotte's responsive web design establishes the position adopted here, that one document served to
varying viewports is preferable to parallel device-specific sites [32]. The binding constraint is
stronger than layout, however. Members reach the platform mostly on mid-range Android handsets over
mobile data, so payload size and time to interactive matter most, and NFR-P3 in Section 3.4 is therefore
stated as a byte budget and a bundle budget.

For the interface, Nielsen's heuristics give a checklist for evaluation without users, and the
System Usability Scale gives a short post-task instrument with published norms [31], [29]. WCAG 2.1
supplies the accessibility criteria, targeted at level AA [21]. The mobile client is a single
codebase compiled to native; Section 6.2 records that trade-off and the alternatives rejected.

## 2.7 Digital Governance, Electronic Voting and Procedural Legitimacy

Tyler's work on procedural justice establishes that acceptance of a decision depends heavily on
whether the process was perceived as fair, sometimes more than on the outcome itself [52]. Ostrom's
design principles for self-governing collectives include that those affected by the rules take part
in modifying them, and that conflict resolution is locally accessible [50]. Fung shows that who is
in the room, how they communicate and what authority the process carries can vary independently [51].
Dunleavy et al. caution that digitising an administrative process reorganises the authority around
it rather than merely automating it [53].

Software is good at providing a transparent and traceable process. Publishing the governing
instrument, showing which version is in force, recording who is entitled to vote and why, and
preserving past decisions all increase procedural legitimacy at low risk.

The ballot is a different matter. The security literature on binding electronic elections records
failures found in deployed systems. Springall et al. reported weaknesses in Estonia's
internet voting system that would permit undetected result manipulation [25]. Halderman and Teague
examined the New South Wales iVote system during a live election and found a transport-layer
vulnerability and flaws in its verification mechanism [26]. Bernhard et al. state the standard the
field has converged on: an election must produce public evidence that the announced result is
correct, without requiring trust in the software or its operators [24]. Park et al. conclude that
blockchain voting worsens the position, because it adds failure modes without addressing the
client-side and verifiability ones [27].

The question for this project is therefore whether it can produce public evidence of correctness
under the threat model it faces, and that model is unfavourable. There is one maintainer, who is also a member and could be a candidate. No one independent has the technical skill to audit the code. There is a single hosted database under one administrative account. And the constitution gives election conduct to an Election Commission with its own documents, including a manual ballot procedure, a ballot-sealing certificate and a counting authorisation. Under those
conditions software cannot supply the evidence Bernhard et al. require.

The project therefore takes the following position. The platform runs the ballot
mechanics the Commission directs; authority over conduct and result stays with the Commission. It maintains the authoritative voter roll, the artefact the manual
process most needs and least reliably has. It publishes the constitution, the amendment history and
the committee record. It runs constitutional amendment voting and non-binding member polls, where
the constitution itself sets the threshold and the outcome is a recorded expression of the
membership rather than the transfer of an office. For an office, it seals and counts the ballots only
under the Commission's officials, and the result is theirs to declare. Section 8.8, on governance integrity, gives the full argument, and Section 12.6
revisits whether the line was drawn in the right place.

This is the substance of the answer to RQ3: software can encode *eligibility* and *record*, which are matters of fact traceable to a written
rule, with a large gain in legitimacy. It should not encode *adjudication* under a threat model that
prevents it from proving it did so honestly.

## 2.8 Security and Privacy Engineering Baselines

Threats are identified with STRIDE as Shostack presents it, an enumeration of
spoofing, tampering, repudiation, information disclosure, denial of service and elevation of
privilege over data-flow diagrams of the system [23].

For verification requirements it uses the OWASP Application Security Verification Standard, with the
OWASP Top Ten as a coverage cross-check [7], [22]. Both have since been revised, ASVS to version
5.0.0 in May 2025 [60] and the Top Ten to its 2025 edition [61]. The work was carried out against the
editions cited, and Section 4.5.4, the security-evaluation strategy, states why a conformance claim is not
carried across a revision. ASVS is used at level 2, because the system holds identity documents and
financial evidence but is not itself a payment processor. Section 8.11, the conformance assessment
against ASVS, gives the control mapping and the requirements the project does not meet.

The cryptography follows published specifications. Passwords use bcrypt, with its adjustable cost [39]. Bearer authentication uses JSON Web Tokens as RFC 7519 defines them [40], whose flexibility is itself a hazard that Section 8.3, on authentication and session security, addresses. Federated sign-in uses OAuth 2.0 as RFC 6749 defines it [41]. The verification codes of Section 3.3.2 follow the time-based one-time password model of RFC 6238 [42].

For privacy the operative principle is Cavoukian's privacy by design, in particular default
protection and end-to-end lifecycle management [34]. It takes the form of the per-field visibility
control of FR-03 and the masking protocol in Section 8.9, on personal data. Bangladesh's data protection
framework was still in draft at the time of writing, so purpose limitation, minimisation and
retention are treated as design obligations and not as compliance with a statute.

## 2.9 Survey of Existing Systems and Products

Prices were read from the vendors' own pages on 1 September 2026. Some are published. Hivebrite lists a Core plan from US$895 per month billed annually and a Flex
plan from US$1,995 per month [54], so the entry plan is of the order of US$10,700 a year. Zoho CRM
lists US$14 per user per month on annual billing at its Standard tier, rising to US$52 at Ultimate
[56]. Paid Memberships Pro lists a free tier and paid tiers at US$499, US$999 and US$2,999 a year
[58]. CiviCRM has no licence cost.

Salesforce's Power of Us programme grants ten free
Enterprise Edition licences to non-profits with 501(c)(3) status or a documented local equivalent
[57]. Whether a registered alumni association in Bangladesh qualifies is not established here.

Almabase and Anthology's Encompass quote on request [55]. Secondary listings give roughly US$8,000 a year for
Almabase, which is not relied on. The gap argued in Section 2.11 turns on the Association's annual income against the
cheapest published entry price among the dedicated platforms.

### 2.9.1 Commercial alumni platforms

Dedicated platforms such as Hivebrite, Almabase, Graduway and Vaave, and institutional suites such
as Anthology's Encompass, are the closest functional match. They provide directories, events, giving
campaigns, email, mentoring and mobile access, generally better than this project does. Three properties make them unsuitable here. Where their price is published at all, it is higher than the Association's whole annual income. Their giving module assumes a payment gateway and a merchant account, which the Association cannot get. Their data model of constituents, gift records and campaigns has no place for a five-tier membership with different voting rights, a fifteen-position committee with fixed terms, or an amendment vote.

### 2.9.2 Open-source community and membership systems

CiviCRM is the strongest candidate in this class. It is a mature system built for non-profits, with
membership types, renewals, contribution records, event registration and a permission model, and no
licence cost. Its difficulties are operational and structural. It requires a host CMS, typically
Drupal or WordPress, so there are two applications to maintain. Its extension model is PHP, which
this maintainer cannot support. It expresses tiers as pricing and duration and not as rights. Offline
contributions are supported but secondary to a gateway. WordPress with a membership plugin such as
Paid Memberships Pro shares the last two problems and adds frequent plugin updates. Discourse and
similar community software solve discussion well and membership governance not at all.

### 2.9.3 General-purpose CRM adapted to alumni use

Salesforce with the Nonprofit Success Pack, Zoho CRM and HubSpot offer strong configurability,
workflow automation and reporting. What the Association needs must still be built. Membership tiers become
picklists, eligibility becomes validation rules and the committee record becomes a custom object,
and none of it can be traced to Article III in a way a reviewer could audit. The configuration
also lives in a platform the Association does not control, so committee turnover applies equally to
whoever holds the administrator seat.

## 2.10 Comparative Analysis and Evaluation Criteria

Table 2.2 uses eight criteria, each derived from a requirement or constraint of Chapter 1. Figure 2.3 plots
the products and this platform on the two that decide the outcome, governance depth and annual cost.

- **C1 Governance depth.** Are constitutional membership tiers with differentiated rights,
  fixed-term officer positions, a versioned governing instrument and amendment voting representable
  as first-class concepts?
- **C2 Manual payment as a primary path.** Is payment without a gateway, evidenced by uploaded proof
  and verified by an officer, a supported workflow rather than a fallback?
- **C3 Recurring cost.** Total annual operating cost at the Association's scale, licences and
  hosting together.
- **C4 Single-maintainer feasibility.** Can one part-time volunteer with the maintainer's actual
  skill set operate, extend and recover the system?
- **C5 Data sovereignty and exit, which is vendor lock-in measured from the buyer's side.** Can the
  Association hold its own data and leave without loss?
- **C6 Mobile fitness.** Usable on a mid-range handset over mobile data.
- **C7 Localisation fitness.** Bengali content, local financial channels, local naming and identity
  conventions including national identity numbers.
- **C8 Auditability of rules.** Can a reviewer trace an enforced rule to its clause?

Every alternative fails C8, the criterion that matters most for RQ3.

## 2.11 Research Gap

The institutional literature assumes an advancement infrastructure this Association does not have
(§2.3). The community and CRM literature does not model constitutional officers (§2.4). The
architectural literature has measured the cost of its guidance mostly in team-based settings and not
for a single maintainer (§2.5). The governance and voting literature is clear about what software
must not claim about a ballot, and less clear about what it may usefully do around one (§2.7). The
products cost more than the Association earns, or assume a payment gateway it cannot obtain, or
represent constitutional rules as configuration that cannot be audited (§2.9).

Figure 2.2 draws the manual practice the platform replaces, abstracted from the treasurer's ledger
pages and the paper application forms described in Section 4.6.1.

The gap is therefore a combination: an alumni platform whose constitutional rules are first-class, traceable
and testable, whose main payment path is manual and evidence-based, and which one volunteer runs on tens of
dollars a year, evaluated against ISO/IEC 25010 with its costs reported. Table 2.3 sets the residual gaps
against the best available system for each capability.

Two qualifications apply. None of the four elements is novel by itself; the claim is about the
combination and the recorded reasoning, as the contributions of Section 1.9 state. The gap is also defined partly by a
constraint, one maintainer and no budget. That is the normal condition of most voluntary associations, and a
literature that addresses only the resourced case leaves them unserved.

## 2.12 Summary

Clean architecture suits this system at a measurable cost, and a modular monolith suits a team of this size.
Software can publish the rules, keep the roll and run the ballot mechanics, but cannot honestly adjudicate a binding election here. No existing product combines governance depth with a cost the Association can bear.
Chapter 3 turns that position into a specification.

---

## Figures and Tables

### Table 2.1 — Review protocol summary

| Source | Search string issued (abbreviated) | Hits | Screened |
| --- | --- | --- | --- |
| ACM Digital Library | ("alumni" OR "membership association") AND ("information system" OR platform) | 38 | 31 |
| IEEE Xplore | (architecture OR maintainability) AND ("small team" OR "single developer" OR sustainability) | 41 | 36 |
| IEEE Xplore | "electronic voting" AND (security OR verifiability) | 27 | 24 |
| ScienceDirect | alumni AND (giving OR engagement OR volunteering) | 24 | 19 |
| SpringerLink | ("clean architecture" OR "hexagonal architecture" OR "layered architecture") AND evaluation | 22 | 17 |
| Google Scholar (citation chasing) | forward and backward from [1], [9], [13], [25] | 34 | 30 |
| ISO / IEEE catalogues | 25010, 29148, 29119, 42010, 1016, 730, 828 | 10 | 10 |
| OWASP project site | ASVS 4.x, Top Ten 2021 | 3 | 3 |
| Vendor documentation | product docs and pricing pages, 8 products | 15 | 13 |
| **Total** | | **214** | **183** |

### Figure 2.1 — Study selection flow

```mermaid
flowchart LR
    A["Identified, n = 214"] --> C["Screened, n = 183"] --> E["Full text sought, n = 87"] --> G["Assessed, n = 85"] --> I["Included, n = 56"]
    A --> B["Duplicates, n = 31"]
    C --> D["Excluded, n = 96"]
    E --> F["Not retrievable, n = 2"]
    G --> H["Excluded, n = 29"]
```

### Figure 2.2 — As-is process model of current manual practice (BPMN, abstracted)

```mermaid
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

### Table 2.2 — Feature and capability comparison

Legend: ● full, ◐ partial or by configuration, ○ absent.

| Criterion | GHCAA platform | Hivebrite | Almabase | Anthology Encompass | Salesforce NPSP | Zoho CRM | CiviCRM | WP + PMPro |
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

### Figure 2.3 — Positioning chart: governance depth against annual operating cost

```mermaid
quadrantChart
    title Governance depth vs annual operating cost at this scale
    x-axis "Low annual cost" --> "High annual cost"
    y-axis "Shallow governance model" --> "Deep governance model"
    quadrant-1 "Deep but unaffordable"
    quadrant-2 "Target quadrant"
    quadrant-3 "Cheap and shallow"
    quadrant-4 "Costly and shallow"
    "GHCAA platform": [0.12, 0.90]
    "CiviCRM + Drupal": [0.32, 0.62]
    "WordPress + membership plugin": [0.30, 0.24]
    "Discourse": [0.35, 0.10]
    "Zoho CRM": [0.58, 0.25]
    "Salesforce NPSP": [0.62, 0.34]
    "Almabase / Graduway": [0.76, 0.42]
    "Hivebrite": [0.84, 0.34]
    "Anthology Encompass": [0.88, 0.22]
```

### Table 2.3 — Gap table

| Required capability | Best covering system | Residual gap | Addressed in |
| --- | --- | --- | --- |
| Membership tiers with different rights | CiviCRM (as priced membership types) | Tiers model price and duration, not rights | §§3.3.1, 5.5 |
| Fixed-term officer positions with succession | Salesforce NPSP (custom object) | No term, quorum or ex-officio rules; no record apart from user accounts | §§3.3.6, 5.3 |
| Versioned governing document with a reader | None | The governing document is never versioned data | §§3.3.6, 7.10 |
| Amendment voting at a constitutional threshold | None | Polls exist; the two-thirds rule and eligibility gate do not | §§3.3.6, 5.5 |
| Payment without a gateway, officer-verified | CiviCRM (offline contributions) | Secondary path; no proof upload and verification with an audit trail | §§3.3.4, 8.7 |
| Trace from rule to clause | None | Gives behaviour, not a trace | §3.7, Appendix B |
| Operation at tens of dollars per year by one volunteer | WordPress + plugin | Achievable only by abandoning C1, C2 and C8 | §10.6 |
