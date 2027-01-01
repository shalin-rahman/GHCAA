# Chapter 8 — Security, Privacy and Trust

This chapter gives the threat model, the control that answers each threat, and the risk that is left. The code of three mechanisms is described in Section 7.8, and the security tests are in Section 9.8. Facts about the code were checked on 31 December 2026.

## 8.1 Security Objectives and Assumptions

The work answers to NFR-S1 through NFR-S9 of Section 3.4. Three assumptions bound the threat model.

**One maintainer.** One person has administrative access to the database, the file store and the deployment pipeline, and could also alter the data. The controls protect against outside attackers and against a compromised member or officer account. They do not protect against a maintainer acting in bad faith, which is a question of governance.

**No payment processor.** The system holds no merchant account, gateway credential or cardholder data. Section 8.7 gives the reasoning.

**The platform is not the returning officer.** Section 2.7 sets out why the system supports governance without claiming the evidence that Bernhard et al. require of a binding election [24]. Section 8.8 states what a vote recorded here can be trusted to mean.

## 8.2 Threat Modelling (STRIDE)

Table 8.1 follows the STRIDE categories described by Shostack [23]. The assets are member personal data, financial records, governance records and session credentials. Figure 8.1 draws the trust boundary: every request crosses the middleware pipeline before it reaches a controller, the database or the file store. Figure 8.2 sets out the ways to take over a member account or to credit a payment that was never made, and names the section that covers each one.

Two rows of Table 8.1 are marked partial. A governance action, such as ending a committee term, rests on the id of the administrator recorded with it. There is no signature over the action, so an attacker using a stolen administrator account would be recorded as that administrator. The SignalR hubs accept only signed-in connections, but nothing limits how many messages one connection may send. Both are carried into Table 8.3.

## 8.3 Authentication and Session Security

There are three threats to a session.

- **A token that should be dead.** Without a further check, a token would stay valid until it expires, even if the account has been disabled or the password changed. A security stamp is compared on each request, and a token with an old stamp is refused.
- **A stolen refresh token.** Each refresh token is used once and replaced. When a used token is presented again, `TokenService` takes it as a sign of theft and revokes every refresh token of that user.
- **A session left open.** A valid session does not prove that the same person is still at the keyboard. `RequireStepUpAttribute` guards 77 actions in twelve controllers and asks for a confirmation of identity no older than 30 minutes.

## 8.4 Authorisation Model and Roles

NFR-S6 is met only when two layers agree. The caller must hold a permitted role and, for data about one member, must own that data.

**Role layer.** There are four roles. A `Member` manages their own profile and sees the masked directory. An `Admin` also sees unmasked details, approves applications, records dues and payments, and manages amendments, committee members and polls. Only a `SuperAdmin` archives a member, reverses a ledger entry, edits fees or settings, or manages administrator accounts. An `ElectionOfficial` acts only in the election duty they are appointed to. An endpoint that names no policy still requires a signed-in user, so an action added without a rule is not public by accident.

**Ownership layer.** Endpoints that return or change one member's data also compare the owner with the id in the caller's token. The member's route to communication history (NFR-S9) takes no member id at all, so there is nothing to alter.

The model has no permission for each single feature. A narrower grant, such as a treasurer who cannot approve members, would need a new role.

## 8.5 Input Validation, Output Sanitisation and File Uploads

**Rich text.** NFR-S8 requires cleaning on the server, because a browser filter does not protect the API from a request sent straight to it. News articles, site content, forum posts and discussion posts all pass through one shared HTML sanitiser before they are stored. Plain-text fields are not sanitised, because Angular escapes them when it displays them. That has not been checked in every template, so it is an open item in Table 8.3.

**Files.** An upload must pass four checks: its size, its declared type, its extension, and its first bytes. Certificates, payment proofs and signatures go to a secure folder outside the public uploads and are served only to an authorised request. With local storage, the application refuses to start if that folder lies inside the web root. Stored names are random. Photographs and news images are recompressed, but evidence files are never re-encoded.

## 8.6 Transport Security, Browser Policy and Rate Limiting

**Headers and cookies.** Responses carry `nosniff`, a ban on framing, a referrer policy and a Content-Security-Policy, and strict transport security over HTTPS. Authentication cookies are `HttpOnly`, `SameSite=Strict`, and `Secure` outside development. A state-changing request that carries the access cookie is refused if the anti-forgery cookie and header do not match.

**Allowed origins.** Outside development the application refuses to start if the list is empty, holds a wildcard or an address without HTTPS, or leaves out the client's own address. The redirect from the `www` address has not been checked on a deployed site, because on 5 October 2026 the production and pre-production domains did not resolve.

**Rate limits.** Nine named limits cover the exposed routes, among them sign-in (5 a minute, as NFR-S3 requires), password reset (5 in fifteen minutes) and credential verification (30 in fifteen minutes). A global limit of 100 requests a minute runs beside them. It was once a named policy on all controllers, and because ASP.NET Core applies only the last named policy on an endpoint, it silently replaced every narrower limit.

## 8.7 Payment-Related Risk and the No-Gateway-Keys Posture

Payment is manual by design. A member uploads proof, and an officer checks it against the Association's own bank or mobile-money record before it counts as received. Adapters for bKash, Nagad, SSLCommerz and DGePay exist in the code, but none has live credentials and none is in use.

ADR-04 of Section 6.10 records the reasoning. The Association holds no merchant account. Using a gateway without one would mean collecting through a person's own account, which is the arrangement the officer-checked path exists to end. The accepted cost is permanent work for the officers. I estimate it at some minutes per payment; it has not been measured.

`PaymentConfiguration` stores a gateway's public and secret keys as plain text columns. They are empty today, but a real key would be stored unencrypted. The columns should be protected before a gateway is switched on.

## 8.8 Governance Integrity

The two kinds of vote are protected differently. For member polls, `PollVote` stores the member, the option and the time. The vote can be traced to the member, which suits a poll of opinion but not a secret ballot. A poll or an amendment vote has no hash chain or other proof against tampering. Its result rests on an authorised administrator and the audit log, which is a real limit when one person controls the database.

The election engine keeps the voter apart from the choice. It records that a member has voted for a seat, and it stores the choices sealed and with no link to the member. A voter receives a tracking code, and each entry in the election's audit trail carries the hash of the one before it. These protections have been tested only by the project's own test suite. Nobody independent has verified a count or audited the design, and it has not been used in a live election. They are therefore not offered as proof of a secure election.

Two governance rules were weaker in the code than on paper and have been corrected. An amendment vote now checks arrears as well as the membership tier and any earlier vote, and it stores why the member was admitted (FR-36, §5.5). The quorum count leaves out advisory members (BR-14).

## 8.9 Personal Data: Lawful Basis, Minimisation, Consent, Retention and Subject Rights

The system claims no compliance with a specific law. It treats purpose limitation, minimisation, non-disclosure by default and stated retention as design obligations. The Personal Data Protection Act 2026 is described in Section 2.8 from secondary accounts.

**What is held.** Identity number, date of birth, gender, blood group, mobile number, email, address, photograph and signature are kept for membership, contact and credentials, for the life of the member record. Payment proof is archived and not deleted. Personal data is not sold, shared or profiled.

**Minimisation.** Five flags on the member record control whether the mobile number, email, address, national identity number and family details are shown. Each starts as false. Another member sees a masked value or the word "Confidential" unless the owner has opted in. The networking search respects the email flag, because otherwise a member could learn a hidden address by searching for it. A scholarship reviewer receives no applicant name, contact detail or membership history.

**Consent.** Registration requires two separate confirmations: acceptance of the Association's terms, and consent to the processing of personal information. The time of the second is stored. The form labels it "Data Privacy & GDPR", which is only the form's wording and not a claim that the GDPR applies.

**Retention and subject rights.** A daily job deletes old operational records, such as one-time codes after 7 days, email logs after 180 days and most activity entries after a year. No such schedule covers the member's own data, and there is no way to erase it. Archiving protects financial and governance evidence, but the same mechanism keeps a rejected applicant's record, which is not evidence of that kind. A retention period and an erasure path for such records remain open.

**Against the reported duties of the Act.** The accounts read for Section 2.8 report rights to see, correct and erase personal data [65]. A member can see and correct their own profile. Erasure is not met. Consent is recorded with its time, but the record does not say which wording the member accepted. The accounts do not settle whether a small voluntary body is exempt, or how soon a breach must be reported. The Association should take legal advice on the official text before members use the system.

## 8.10 Audit Logging and Non-Repudiation

`AuditLogMiddleware` writes an activity entry for each successful state-changing request by a signed-in user. It records the user and the route, not what the data was. The vote route's entry holds the date but no time, so that it cannot be matched with a ballot.

Rows that are evidence of money, a governance decision or a membership status are called Class A. They are archived and not deleted, and ordinary queries leave archived rows out. Archiving a payment, ledger record, committee member or poll requires the id of the acting administrator. Archiving a member does not pass that id, so only the request log shows who did it. All other data is Class B and may be deleted.

## 8.11 OWASP ASVS Conformance and Residual Risks

NFR-S1 commits the system to OWASP ASVS level 2 with every gap recorded [7]. The edition used is 4.0.3; Section 2.8 explains why a claim is not carried from one edition to the next. Table 8.2 is my own assessment and not an independent audit.

Table 8.3 lists what remains open. The gateway key columns and the missing retention and erasure path touch personal and financial data most directly. The build pipeline is only partly hardened: one of eight workflows pins its third-party actions by commit hash, and although .NET and npm packages are scanned for known vulnerabilities, the container image is not. None of these items makes the system unfit on its own. The next effort should go to data retention and the build pipeline.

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
      DB[("Database (R)")] ~~~ SEC[("Secure upload folder (I)")] ~~~ PUB[("Public upload folder (I)")]
    end
    R1 --> R2 --> R3
    style R1 fill:none,stroke:none
    style R2 fill:none,stroke:none
    style R3 fill:none,stroke:none
```

### Table 8.2 — OWASP ASVS conformance checklist (self-assessment, ASVS 4.0.3, level 2)

| ASVS chapter | Verdict | Evidence |
|---|---|---|
| V2 Authentication | Met | Adaptive hashing, rate limits, equal response time for unknown users (§8.6) |
| V3 Session management | Met | Security stamp, refresh-token reuse detection (§8.3) |
| V4 Access control | Met, coarse-grained | Role policies and ownership checks; no permission per feature (§8.4) |
| V5 Validation, sanitisation, encoding | Partial | Rich text sanitised; plain-text fields not checked (§8.5) |
| V1 Architecture; V6 Stored cryptography; V7 Error handling; V10 Malicious code; V11 Business logic | Not assessed | No evidence collected for these five |
| V8 Data protection | Partial | Masking by default; gateway keys not encrypted, no erasure (§§8.7, 8.9) |
| V9 Communications | Met | HTTPS outside development, HSTS, security headers (§8.6) |
| V12 Files and resources | Met | Type, extension and content checks; separate secure folder (§8.5) |
| V13 API and web service | Met | Named limits on exposed routes and a global limit (§8.6) |
| V14 Configuration | Partial | Unsafe origins stop startup; actions not all pinned (§§8.6, 8.11) |

### Figure 8.2 — Attack tree: member account takeover or fraudulent payment credit

```mermaid
flowchart LR
    GOAL["Account takeover or<br/>fraudulent credit"]
    A["Steal a live session"]
    B["Forge a payment record"]
    A1["Replay revoked JWT<br/>blocked §8.3"]
    A2["Replay rotated refresh token<br/>blocked §8.3"]
    A3["Forged cross-site request<br/>blocked §8.6"]
    A4["Brute-force login<br/>limited §8.6"]
    B1["Forge upload's type<br/>blocked §8.5"]
    B2["Edit a settled record<br/>blocked §5.5"]
    B3["Read plaintext gateway key<br/>open §8.7"]

    A1 --- A
    A2 --- A
    A3 --- A
    A4 --- A
    A --- GOAL
    GOAL --- B
    B --- B1
    B --- B2
    B --- B3
```

### Table 8.3 — Residual risk register

| ID | Risk, all open | Where discussed |
|---|---|---|
| RR-1 | Gateway key columns are not encrypted | §8.7 |
| RR-2 | No retention period or erasure path for personal data; 631 real alumni records, with password hashes, sit in the baseline migration | §§7.14, 8.9 |
| RR-3 | Polls, amendment votes and committee records have no tamper proof beyond the recorded administrator; open on purpose (§2.7) | §§8.8, 8.10 |
| RR-4 | Seven of eight CI workflows name third-party actions by a tag that can be moved | §8.11 |
| RR-5 | The container image is not scanned for known vulnerabilities | §8.11 |
| RR-6 | No message limit per connection on the SignalR hubs | §8.2 |
| RR-7 | Plain-text fields have not been checked for injected script | §8.5 |
| RR-8 | The API has no idle timeout, so a captured token works until it expires | §3.8 |
