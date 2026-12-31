# Chapter 8 — Security, Privacy and Trust

This chapter gives the threat model, the control that answers each threat, and the risk that is left. The reasons behind the security architecture are in Section 6.6, the code of three mechanisms is described in Section 7.8, and the security tests are in Section 9.8. Facts about the code were checked on 31 December 2026.

## 8.1 Security Objectives and Assumptions

The work answers to NFR-S1 through NFR-S9 of Section 3.4: ASVS level 2 with every gap recorded, adaptive password hashing, rate limits, unique identity details, prompt session invalidation, no disclosure across members, safe uploads, sanitised rich text, and private communication history.

Three assumptions bound the threat model.

**One maintainer.** One person has administrative access to the database, the file store and the deployment pipeline. The person who writes the code could also alter the data. The controls protect against outside attackers and against a compromised member or officer account. They do not protect against a maintainer acting in bad faith, which is a question of governance.

**No payment processor.** The system holds no merchant account, gateway credential or cardholder data. Section 8.7 gives the reasoning.

**The platform is not the returning officer.** Section 2.7 sets out why the system supports governance without claiming the evidence that Bernhard et al. require of a binding election [24]. Section 8.8 states what a vote recorded here can be trusted to mean.

## 8.2 Threat Modelling (STRIDE)

Table 8.1 follows the STRIDE categories described by Shostack [23]. The assets are member personal data, financial records, governance records and session credentials. The entry points are the public and signed-in HTTP API, the two SignalR hubs, the static file server and the two upload folders of Section 8.5. Figure 8.1 draws the trust boundary: every request crosses the middleware pipeline before it reaches a controller, the database or the file store. Figure 8.2 starts from an attacker's goal instead, and traces the ways to take over an account or credit a false payment.

Two rows of Table 8.1 are marked partial. A governance action, such as ending a committee term, rests on the id of the administrator recorded with it. There is no signature over the action, so an attacker using a stolen administrator account would be recorded as that administrator. The SignalR hubs accept only signed-in connections, but nothing limits how many messages one connection may send. Both are carried into Table 8.5.

## 8.3 Authentication and Session Security

There are three threats to a session. Section 7.8 describes the mechanism that answers each.

**A token that should be dead.** A token stays valid until it expires, even if the account has been disabled or the password changed. `SecurityStampMiddleware` compares a stamp in the token with the stored one on each request and refuses the token when they differ.

**A stolen refresh token.** Each refresh token is used once and replaced, but that alone does not show a theft if the thief uses the copy first. When a used token is presented again, `TokenService` takes it as a sign of theft and revokes every refresh token of that user.

**A session left open.** A valid session does not prove that the same person is still at the keyboard. `RequireStepUpAttribute` guards 75 actions in twelve controllers and asks for a confirmation of identity no older than 30 minutes.

## 8.4 Authorisation Model and the Role–Permission Matrix

NFR-S6 is met only when two layers agree. The caller must hold a permitted role and, for data about one member, must own that data.

**Role layer.** There are four roles: `SuperAdmin`, `Admin`, `Member` and `ElectionOfficial`, which is held by people appointed to run an election. Four policies are built from them. `SuperAdminOnly` accepts one role, `AdminOnly` accepts the two administrator roles, `MemberOnly` accepts those two and `Member`, and `ElectionStaff` accepts the administrators and election officials. An endpoint that names no policy still requires a signed-in user, so an action added without a rule is not public by accident. Table 8.2 sets the roles against what they can do.

**Ownership layer.** A role check alone would let one member read another's payments. Endpoints that return or change one member's data also compare the owner with the id in the caller's token. Communication history (NFR-S9) goes further: the member's route takes no member id at all, so there is nothing to alter. Section 9.8, on security testing, covers the tests of both layers.

The model has no permission for each single feature. For an association with one maintainer that was judged to be more than it needs. The cost is that a narrower grant, such as a treasurer who cannot approve members, would need a new role.

## 8.5 Input Validation, Output Sanitisation and File Uploads

**Rich text.** A filter in the browser does not protect the API from a request sent straight to it, so NFR-S8 requires cleaning on the server. News articles, site content, forum posts and discussion posts all pass through one shared HTML sanitiser before they are stored. Plain-text fields are not sanitised, because Angular escapes them when it displays them. That has not been checked in every template, so it is an open item in Table 8.5.

**Checking a file.** An upload must pass four checks: its size, its declared type, its extension, and its first bytes. The extension is checked separately because a real JPEG named `x.html` could otherwise be served back as a web page from the application's own address.

**Storing a file.** Certificates, payment proofs and signatures go to a secure folder outside the public uploads and are served only to an authorised request. Everything else goes to the public folder. With local storage, the application refuses to start if the secure folder lies inside the web root. Stored names are random. Photographs and news images are recompressed, but certificates, payment proofs and signatures are never re-encoded, because that would alter the evidence.

## 8.6 Transport Security, Browser Policy and Rate Limiting

**Headers.** Responses carry `nosniff`, a ban on framing, a referrer policy and a Content-Security-Policy that names the outside hosts it allows. Strict transport security is sent over HTTPS only.

**Cookies and forged requests.** Authentication cookies are `HttpOnly`, `SameSite=Strict`, and `Secure` outside development. A separate anti-forgery cookie can be read by Angular, which returns its value in a header. A state-changing request that carries the access cookie is refused if the two do not match.

**Allowed origins.** The list comes from configuration. Outside development the application refuses to start if the list is empty, holds a wildcard or an address without HTTPS, or leaves out the client's own address. A change to the list is written to the activity log, because it is set outside the application and would otherwise go unseen. The redirect from the `www` address has not been checked on a deployed site, because on 5 October 2026 the production and pre-production domains did not resolve.

**Rate limits.** Nine named limits cover the exposed routes. Those keyed by source address include sign-in (5 a minute, as NFR-S3 requires), the other authentication routes (10 a minute), token refresh (20 a minute), password reset (5 in fifteen minutes) and credential verification (30 in fifteen minutes). Registration is one shared window of 10 requests in five minutes. A global limit of 100 requests a minute runs beside them. It was once a named policy on all controllers, and because ASP.NET Core applies only the last named policy on an endpoint, it silently replaced every narrower limit. The limiter runs before authentication.

## 8.7 Payment-Related Risk and the No-Gateway-Keys Posture

Payment is manual by design. A member uploads proof, and an officer checks it against the Association's own bank or mobile-money record before it counts as received. Adapters for bKash, Nagad, SSLCommerz and DGePay exist in the code, but none has live credentials and none is in use.

ADR-04 of Section 6.10 records the reasoning. A gateway credential is itself something to protect, and the Association has none, because it holds no merchant account. Using a gateway without one would mean collecting through a person's own account, which is the arrangement the officer-checked path exists to end. The accepted cost is permanent work for the officers. I estimate it at some minutes per payment; it has not been measured.

The remaining risk is in the schema that waits for a gateway. `PaymentConfiguration` stores the gateway's public and secret keys as plain text columns. The API masks them in its responses, and they are empty today, but a real key would be stored unencrypted. The columns should be protected before a gateway is switched on.

## 8.8 Governance Integrity

Section 2.7 sets the boundary: the platform runs the ballot mechanics the Commission directs, and authority over conduct and result stays with the Commission. It does not claim that software alone makes an institutional election binding. The wording of the forms and their adoption remain with the Election Commission.

The two kinds of vote are protected differently. For member polls, `PollVote` stores the member, the option and the time. The vote can be traced to the member, which suits a poll of opinion but not a secret ballot. A poll or an amendment vote has no hash chain or other proof against tampering. Its result rests on an authorised administrator and the audit log, which is a real limit when one person controls the database.

The election engine keeps the voter apart from the choice. It records that a member has voted for a seat, and it stores the choices sealed and with no link to the member. A voter receives a tracking code, and each entry in the election's audit trail carries the hash of the one before it. The engine also checks the phase, uses a frozen voter roll and allows one vote per seat. These protections have been tested only by the project's own test suite. Nobody independent has verified a count or audited the design, and it has not been used in a live election. They are therefore not offered as proof of a secure election.

Two governance rules were weaker in the code than on paper and have been corrected. An amendment vote now checks arrears as well as the membership tier and any earlier vote, and it stores why the member was admitted (FR-36, §5.5). The quorum count leaves out advisory members (BR-14).

## 8.9 Personal Data: Lawful Basis, Minimisation, Consent, Retention and Subject Rights

Bangladesh's data protection statute was in draft at the time of writing (§3.8), so the system claims no compliance with a specific law. It treats purpose limitation, minimisation, non-disclosure by default and stated retention as design obligations. Table 8.4 lists the personal data held, and Figure 8.3 follows it from registration onward.

**Minimisation.** Five flags on the member record control whether the mobile number, email, address, national identity number and family details are shown. Each starts as false. Another member sees a masked value or the word "Confidential" unless the owner has opted in. Administrators see the full value. The networking search respects the email flag as well as the displayed result. Otherwise a member could learn a hidden address by searching for it.

Two other features hide data in the query itself and not on the screen. A scholarship reviewer receives no applicant name, contact detail or membership history. The public credential check returns only the validity, name, tier, issue date and status.

**Consent.** Registration requires two separate confirmations: acceptance of the Association's terms, and consent to the processing of personal information. The time of the second is stored. The form labels it "Data Privacy & GDPR", which is only the form's wording and not a claim that the GDPR applies.

**Retention and subject rights.** A daily job deletes old operational records, such as one-time codes after 7 days, email logs after 180 days and most activity entries after a year. No such schedule covers the member's own data, which stays as long as the member record exists. There is also no way to erase it. Archiving protects financial and governance evidence, but the same mechanism keeps a rejected applicant's record, which is not evidence of that kind. A retention period and an erasure path for such records remain open.

## 8.10 Audit Logging and Non-Repudiation

Two separate mechanisms are used.

**The request log.** `AuditLogMiddleware` writes an activity entry for each successful state-changing request by a signed-in user. It records the user and the route, not what the data was. The vote route is treated differently: its entry holds the date but no time, so that it cannot be matched with a ballot.

**Archive-only records.** The architecture rules call an entity Class A when a row of it is evidence: money, a governance decision, a membership status, or anything a member could later dispute. Members, users, payments, dues, ledger records, membership history, committee members, constitutions and polls are in this class. Their rows are archived and not deleted, and ordinary queries leave archived rows out. Archiving a payment, ledger record, committee member or poll requires the id of the acting administrator. Archiving a member does not pass that id, so only the request log shows who did it. All other data is Class B and may be deleted.

## 8.11 OWASP ASVS Conformance and Residual Risks

NFR-S1 commits the system to OWASP ASVS level 2 with every gap recorded [7]. The edition used is 4.0.3. Version 5.0.0 appeared in May 2025, and Section 2.8 explains why a claim is not carried from one edition to the next. Table 8.3 is my own assessment and not an independent audit. Such an assessment is weakest on the controls its author never thought of.

Authentication, session management, file handling and communications are met. Access control is met by role and ownership, without finer permissions. Validation is partial because plain-text fields were not checked, and three families were not assessed at all.

Table 8.5 lists what remains open. The gateway key columns and the missing retention and erasure path touch personal and financial data most directly. The build pipeline is only partly hardened: one of eight workflows pins its third-party actions by commit hash, and although .NET and npm packages are scanned for known vulnerabilities, the container image is not. None of these items makes the system unfit on its own. Sign-in, session and transport controls are the most mature, and the next effort should go to data retention and the build pipeline.

## 8.12 Summary

Each control in this chapter answers a named threat. The strongest are those for sessions, access, uploads and transport. The payment path avoids holding a gateway key by keeping an officer in it, and the governance features stop short of claiming a binding election. The recorded gaps are the plain-text fields, retention and erasure, the unprotected key columns, the build pipeline and two governance rules. Chapter 9 reports the tests of these controls, and Section 12.6, where the research questions are answered, returns to the governance boundary.

---

## Figures and Tables

### Table 8.1 — STRIDE threat enumeration with mitigations and their implementation location

| STRIDE category | Threat | Mitigation | Where |
|---|---|---|---|
| Spoofing | Stale or forged session token accepted | Security stamp checked on every request | `SecurityStampMiddleware`, §8.3 |
| Spoofing | Password guessing at sign-in | Limit per source address | Rate limiter, §8.6 |
| Spoofing | Stolen refresh token used after theft | Reuse revokes all the user's refresh tokens | `TokenService`, §8.3 |
| Tampering | Cross-site request forgery | Cookie and header must match | `XsrfMiddleware`, §8.6 |
| Tampering | File content differs from its declared type | Type, extension and first bytes checked | `FileValidationService`, §8.5 |
| Tampering | Stored script in rich text | HTML sanitised on the server | Shared sanitiser, §8.5 |
| Repudiation | Evidence record deleted without a trace | Archived, not deleted; request logged | Class A rule, §8.10 |
| Repudiation | Governance action by a stolen administrator account | Administrator id recorded; no signature | **Partial**, §8.2 |
| Information disclosure | Member reads another member's data | Ownership check; fields masked by default | §§8.4, 8.9 |
| Information disclosure | Certificate or payment proof served publicly | Separate secure folder | File storage services, §8.5 |
| Denial of service | Too many messages on the SignalR hubs | Sign-in required; no limit per connection | **Partial**, §8.2 |
| Elevation of privilege | Member performs an administrator's action | Role policies; sign-in required by default | Authorisation policies, §8.4 |

### Figure 8.1 — Threat model data-flow diagram with trust boundaries, STRIDE-annotated

```mermaid
flowchart TB
    subgraph R1[" "]
      direction LR
      CLIENT["Web / mobile client<br/>outside trust boundary"] --> CORS["CORS check (S)"] --> TLS["HTTPS + HSTS (T/I)"] --> HDR["Security headers (T)"]
    end
    subgraph R2[" "]
      direction LR
      RL["Rate limiter (D)"] --> AUTHN["Auth + security stamp (S/E)"] --> XSRF["Anti-forgery check (T)"] --> AUTHZ["Role + ownership check (E/I)"]
    end
    subgraph R3[" "]
      direction LR
      DB[("Database (R)")]
      SEC[("Secure upload folder (I)")]
      PUB[("Public upload folder (I)")]
    end
    R1 --> R2 --> R3
    style R1 fill:none,stroke:none
    style R2 fill:none,stroke:none
    style R3 fill:none,stroke:none
```

### Figure 8.2 — Attack tree: member account takeover or fraudulent payment credit

```mermaid
flowchart LR
    GOAL["Account takeover or\nfraudulent credit"]
    A["Steal a live session"]
    B["Forge a payment record"]
    A1["Replay stale JWT<br/>blocked §8.3"]
    A2["Replay rotated refresh token<br/>blocked §8.3"]
    A3["Forged cross-site request<br/>blocked §8.6"]
    A4["Brute-force login<br/>limited §8.6"]
    B1["Forge upload's type<br/>blocked §8.5"]
    B2["Edit a settled record<br/>logged §8.10"]
    B3["Read plaintext gateway key<br/>open §8.11"]

    GOAL --> A
    GOAL --> B
    A --> A1
    A --> A2
    A --> A3
    A --> A4
    B --> B1
    B --> B2
    B --> B3
```

### Table 8.2 — Role × capability matrix

| Capability | SuperAdmin | Admin | Election official | Member |
|---|---|---|---|---|
| Manage own profile, view masked directory | Yes | Yes | If also a member | Yes |
| View unmasked member details | Yes | Yes | No | No |
| Approve applications, record dues and payments | Yes | Yes | No | No |
| Manage amendments, committee members and polls | Yes | Yes | No | No |
| Archive a payment, committee member or poll | Yes | Yes | No | No |
| Run an election | Yes | Yes | For the appointed duty | No |
| Archive or restore a member; reverse a ledger entry; edit fees or settings | Yes | No | No | No |
| Manage administrator accounts and roles | Yes | No | No | No |

### Figure 8.3 — Personal-data classification and flow diagram, with retention points

```mermaid
flowchart TB
    REG["Registration form:\nterms and privacy consent,\nconsent time stored"] --> MEMBER["Member record:\nNID, date of birth, contact, photo"]
    MEMBER --> VIS{"Five visibility flags,\nall false at first"}
    VIS -->|opted in, or administrator| FULL["Full value shown"]
    VIS -->|not opted in| MASK["Masked or Confidential"]
    MEMBER --> ARCHIVE["Removal: record archived,\nno erasure or retention period"]
    MEMBER --> LOGS["Codes, tokens, email and activity logs:\ndeleted by the daily job"]
```

### Table 8.3 — OWASP ASVS conformance checklist (self-assessment, ASVS 4.0.3, level 2)

| ASVS chapter | Verdict | Evidence |
|---|---|---|
| V2 Authentication | Met | Adaptive hashing, rate limits, equal response time for unknown users (§8.6) |
| V3 Session management | Met | Security stamp, refresh-token reuse detection (§8.3) |
| V4 Access control | Met, coarse-grained | Role policies and ownership checks; no permission per feature (§8.4) |
| V5 Validation, sanitisation, encoding | Partial | Rich text sanitised; plain-text fields not checked (§8.5) |
| V7 Error handling and logging | Not assessed | No evidence collected |
| V8 Data protection | Partial | Masking by default; gateway keys not encrypted, no erasure (§§8.7, 8.9) |
| V9 Communications | Met | HTTPS outside development, HSTS, security headers (§8.6) |
| V10 Malicious code | Not assessed | Package and code scans run in CI, but the family was not assessed (§8.11) |
| V11 Business logic | Not assessed | No evidence collected |
| V12 Files and resources | Met | Type, extension and content checks; separate secure folder (§8.5) |
| V13 API and web service | Met | Named limits on exposed routes and a global limit (§8.6) |
| V14 Configuration | Partial | Unsafe origins stop startup; actions not all pinned (§§8.6, 8.11) |

### Table 8.4 — Personal-data inventory: element, purpose, lawful basis, retention

| Data element | Purpose | Basis (design principle, §8.9) | Retention |
|---|---|---|---|
| National identity number | Unique identity (NFR-S4) | Needed for membership | Life of the member record |
| Date of birth, gender, blood group | Membership record, emergency use | Needed for membership | Life of the member record |
| Mobile number, email | Contact, sign-in, directory | Needed for the account; consent for the directory | Life of the member record |
| Address | Directory, correspondence | Needed for contact; consent for the directory | Life of the member record |
| Photograph, signature | ID card, certificate | Needed for the credential | Life of the member record |
| Payment proof | Evidence of a payment | Needed for verification | Archived, not deleted (§8.10) |
| Consent flags and time | Record of consent | Recorded when given | Life of the member record |

### Table 8.5 — Residual risk register

| ID | Risk, all open | Where discussed |
|---|---|---|
| RR-1 | Gateway key columns are not encrypted | §8.7 |
| RR-2 | No retention period or erasure path for a member's personal data | §8.9 |
| RR-3 | Polls, amendment votes and committee records have no proof against tampering beyond the recorded administrator; kept open on purpose under §2.7 | §§8.8, 8.10 |
| RR-4 | Seven of eight CI workflows name third-party actions by a tag that can be moved | §8.11 |
| RR-5 | The container image is not scanned for known vulnerabilities | §8.11 |
| RR-6 | No message limit per connection on the SignalR hubs | §8.2 |
| RR-7 | Plain-text fields have not been checked for injected script | §8.5 |
