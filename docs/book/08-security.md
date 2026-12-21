# Chapter 8 — Security, Privacy and Trust

**What this chapter owns.** The threat model, the controls that answer each threat, where each
control is enforced in the code, and the risk left over.

**What it must not repeat.** The security architecture's rationale, which is §6.6. The
implementation narrative of the security code, which is §7.8. The execution of security tests,
which is §9.8. Every control here names the threat it mitigates; a control that names no threat does
not belong in the chapter.

## 8.1 Security Objectives and Assumptions

The security work answers to NFR-S1 through NFR-S8 of §3.4. They are: ASVS level 2 conformance with every gap recorded (NFR-S1); adaptive password hashing (NFR-S2); rate limiting on authentication and API traffic (NFR-S3); database-enforced uniqueness of national identity number, mobile number and email (NFR-S4); session invalidation within one request of a credential or status change (NFR-S5); no cross-member disclosure by role or ownership (NFR-S6); validated and isolated file uploads (NFR-S7); and server-side sanitisation of member-supplied rich text (NFR-S8).
Chapter 9's security testing, §9.8, is what checks these were met; this chapter states what was
built to meet them and what was not.

Three assumptions bound the threat model and are stated here so the rest of the chapter can be read
against them rather than argued afresh in each section:

**One maintainer, one production account.** The system is operated by a single maintainer with
administrative access to the database, the file store and the deployment pipeline. There is no
separation of duties between the person who writes the code and the person who could, in principle,
alter data directly. The security posture therefore protects the system against outside attackers and
against a compromised member or officer account; it does not protect against the maintainer acting in
bad faith, which is a governance question, not a control this chapter can supply.

**The Association holds no payment-processor relationship.** No merchant account, no gateway
credential and no cardholder data touch the system in production. §8.7 gives the security reasoning
this assumption rests on.

**The platform is not the returning officer.** §2.7 sets out why the system supports governance (publishing the constitution, maintaining the voter roll, running amendment votes and member polls) without conducting a binding election with the evidentiary guarantees Bernhard et al. require of one
[24]. §8.8 restates the boundary this draws for security purposes specifically: what a poll result
here is trusted to mean, and what it is not.

## 8.2 Threat Modelling (STRIDE)

The model in Table 8.1 follows Shostack's STRIDE decomposition [23]: each row names a threat category,
the asset and entry point it applies to, and the control that answers it, with a pointer to where that
control lives in the code. The assets are member personal data (NID, date of birth, contact details,
photographs), financial records (dues, payment history, payment-proof images), governance records
(the constitution, amendment votes, member polls), and session credentials (access and refresh
tokens). The entry points are the public and authenticated HTTP API, the two SignalR hubs, the static
file server, and the two upload roots described in §8.5.

Figure 8.1 draws the same boundaries as a data-flow diagram: the browser and mobile clients outside
the trust boundary, the middleware pipeline as the checkpoint every request crosses before reaching a
controller, and the database and file store as the two stores an attacker who defeats the pipeline
would reach.  Figure 8.2 traces the same threats to a concrete
goal, an attacker after account takeover or a fraudulent payment credit, as an attack tree rather than
a data-flow diagram. The controls answering these threats are set out in §8.3 to §8.10.

Two entries in Table 8.1 are marked partial rather than closed. Repudiation of governance actions
carried out through `GovernanceService` (ending a committee member's term, recording a poll result) relies on the acting admin id being recorded on the row (§8.10's Class A discipline), not on a
cryptographic signature over the action, so a compromised admin account can repudiate less
convincingly than it could forge. Denial of service against the two SignalR hubs has no rate limit of
its own; the global rate limiter of §8.6 covers the HTTP surface, and the hubs are reachable
only to an authenticated connection, but no per-connection message-rate cap exists at the time of
writing. Both are carried into Table 8.5, the residual risk register.

## 8.3 Authentication and Session Security

Three threats against the session model are named here; §7.8 has the mechanism and the code for each.

A JWT normally stays valid until it expires, so the threat is a token that should be dead (because
the account was disabled, the password changed, or a security response demanded it) but is not,
simply because it has not yet reached its expiry. The control is `SecurityStampMiddleware`
(§7.8), which checks a rotating stamp against the database on every request and rejects the token the
moment the two disagree, so revocation does not wait on token lifetime.

A refresh token is redeemed once and replaced, but rotation alone does not tell the legitimate holder
and a thief apart if the thief redeems a copy first. The threat is that theft going undetected while
the stolen token is still used. The control, in `TokenService.RotateRefreshTokenAsync` (§7.8, ticket
82.18), treats a revoked token being presented again as the signal that a copy was stolen and revokes
every refresh token belonging to that user, not only the one presented.

A session that authenticates a user for ordinary use is not the same guarantee that the person at the
keyboard right now is still them, and an admin session left open at a shared desk is the concrete case.
The threat is a destructive or financial action carried out on someone else's authority through a
session that was never re-confirmed. The control is `RequireStepUpAttribute` (§7.8), applied to 15
actions across six controllers, which requires a re-authentication claim no older than thirty minutes
before it lets the request through.

## 8.4 Authorisation Model and the Role–Permission Matrix

Authorisation has two independent layers, and NFR-S6 is met only where both agree: a request must
carry a permitted role, and, for anything scoped to one member's own data, the caller must own the
resource it names.

**Role layer.** Three roles exist: `SuperAdmin`, `Admin` and `Member`. Three cumulative policies are built from them. `SuperAdminOnly` accepts only `SuperAdmin`, `AdminOnly` accepts `SuperAdmin` or `Admin`, and `MemberOnly` accepts all three, so an officer inherits a member's access instead of holding a separate grant that could drift. A fallback policy requires an authenticated user on any endpoint that names no policy, so an action added without `[Authorize]` is refused by default. Table 8.2 gives the roles against the capability groups they reach.

**Ownership layer.** A role check alone would let any `Member` read another member's payment history or profile, which NFR-S6 forbids. Endpoints that return or change one member's data also compare the resource's owner with the id in the caller's own token, before the response is masked (§8.9) or refused. §9.7's authorisation tests exercise this against an unentitled principal. This section states that the check exists, not that it has been measured.

**Communication history** is scoped the same way. Every logged email or SMS carries the id of the member it was sent to. The member route never takes a member id from the request. It reads the caller's id from the token and filters on it, so there is no parameter to alter to reach another member's messages. The one route that fetches logs for an arbitrary member sits under the admin policy and is unreachable with a member token. Together these meet NFR-S9.

**Design consequence.** Two roles rather than a finer-grained permission table is a deliberate choice
recorded as one of the anti-patterns considered and remediated in §6.9.19: a permission-per-feature
matrix was judged unnecessary complexity for an association run by one maintainer, at the cost that a
future need to grant a narrower administrative capability (treasurer access without member-approval
access, for instance) would currently require a new role rather than a new permission flag.

## 8.5 Input Validation, Output Sanitisation and File Uploads

NFR-S8 requires member-supplied rich text to be sanitised on the server before storage, because a client-side filter protects nothing against a request sent straight to the API. Three services run every rich-text field through one shared, statically built HTML sanitiser before it reaches the database: news article bodies, editable site content blocks, and forum posts and replies. These are the only surfaces where a member or officer supplies HTML. A single shared instance keeps the allowed-tag list from drifting between call sites.

This closes stored XSS for those three surfaces. Plain-text fields (names, addresses, messages) are not sanitised, on the reasoning that Angular escapes interpolated text by default. That reasoning has not been checked against every template, so it is recorded as a gap in Table 8.5 and not assumed closed.

Uploaded files are input too. NFR-S7 requires validation by declared type, actual content and size, storage outside the web root, and serving only through an endpoint that authorises the request. Two services divide the work.

The validation service runs four checks before a file is accepted. The file must be non-empty and under the size limit. Its declared content type must be on an allowlist for its category. Its extension must be on a matching allowlist, checked on its own, because a genuine JPEG named `x.html` would otherwise pass and be served back as `text/html` from the application's own origin. Its first bytes must match the signature for the type it claims (JPEG, PNG, WEBP, PDF, or the XLSX zip container). A file that fails any check is rejected whatever its name or header claim.

The storage service then decides where the file goes. Certificates, payment proofs and signatures go to a secure root outside the public uploads tree, because each is sensitive or forgeable. Every other type goes to the public root. At startup the service checks that the secure root does not resolve inside the web root and throws if it does, so a later configuration change cannot expose those files silently. Stored names are random GUIDs, and files are nested by member and upload type. Only photographs, gallery photographs and news images are recompressed. Certificates, payment proofs and signatures are never re-encoded, because re-encoding would alter the evidence.

## 8.6 Transport Security, Browser Policy and Rate Limiting

A security-headers middleware sets `X-Content-Type-Options: nosniff`, `X-Frame-Options: DENY`, a referrer policy and a Content-Security-Policy. The policy names the one CDN and font host it allows, not a blanket origin. `Strict-Transport-Security` is sent only over HTTPS. The middleware sits after HTTPS redirection and before the audit and rate-limit stages.

Authentication cookies are written by one shared helper. Every cookie is `HttpOnly`, `Secure` outside Development, and `SameSite=Strict`. The CSRF-token cookie is deliberately not `HttpOnly`, because Angular reads it and echoes it back as the `X-XSRF-TOKEN` header. A middleware compares the two on every state-changing request that carries an access cookie and rejects a mismatch. Safe methods are exempt.

CORS is one named policy. Allowed origins come from configuration, and the application refuses to start outside Development if the list is empty, contains `*`, holds a non-HTTPS address, or holds an entry that is more than a scheme and host. It also refuses a client URL that is not in the list. An audit class writes an activity-log row whenever the list differs from the last recorded one, because the list comes from an environment variable and the application cannot otherwise see who changed it. A `www` request is redirected to the client origin (§6.4). That redirect is not yet checked on the live site, because on 5 October 2026 the production and preprod domains did not resolve.

Rate limiting uses six fixed-window policies. Five are keyed per source IP: sign-in (10 a minute in production), token refresh (20 a minute), password reset (5 in fifteen minutes), scholarship status (10 in fifteen minutes) and credential verification (30 in fifteen minutes). Registration is one shared window of 10 requests in five minutes. A global limiter of 100 requests a minute applies to every request as well. It was once a named policy on the controller map, and ASP.NET Core resolves the last rate-limit attribute on an endpoint, so it silently replaced every narrower policy. As a global limiter it runs beside a route's own policy. The limiter sits before authentication, so a request over its limit is refused before any authorisation check. The relaxed test limits depend only on the Development environment, after an audit on 29 August 2026 found the seed-profile condition could be met outside it.

One figure does not match. NFR-S3 in §3.4 limits sign-in attempts to 5 a minute per source. The sign-in policy enforces 10 a minute in production. One of the two documents must change. The mismatch is an open item in Table 8.5, not resolved here.

## 8.7 Payment-Related Risk and the No-Gateway-Keys Posture

The system's payment model is manual by design: a member uploads proof of payment, and an officer
verifies it against the Association's own bank or mobile-money record before the payment is recorded
as received. This is the primary and only configured path in production. A gateway abstraction exists in code. `GHCAA.Domain/Enums.cs` declares a `PaymentGateway` enum that includes `Stripe`, `PayPal`, `SSLCommerz`, `BkashGateway`, `NagadGateway`, `RocketGateway`, `BankTransferGateway` and `DGePay`, alongside `Manual`. `GHCAA.Infrastructure/Gateways/` holds real adapter classes for `BkashGateway`, `NagadGateway`, `SSLCommerzGateway` and `DGePayGateway`, built on a shared `BasePaymentGateway`. `docs/PAYMENT_GATEWAY_WORKFLOW.md` explains how to wire in a new one. None of these adapters has live credentials, and none is reachable from the production system as it stands.

The security reasoning, recorded here per ADR-04 of §6.10, is that a gateway credential is itself an
asset worth protecting, and the Association currently has none to protect: it holds no merchant
account and cannot yet supply the banking relationship a gateway requires. Configuring a gateway
without one would mean routing collections through an individual's personal account instead, which is
the arrangement the manual, officer-verified path exists to end. The manual path therefore holds no
gateway secret at all, at the accepted cost (quantified in §12.4) of a permanent administrative
workload of some minutes per payment for officer verification, rather than the workload disappearing
into an unverified automated credit.

The residual risk is not in the manual path itself but in the schema that waits for the gateway path
to be switched on. `docs/archive/ARCHITECTURE_AUDIT_2026-09.md`, Finding 9, records that `PaymentConfiguration`
carries `GatewayPublicKey` and `GatewaySecretKey` as plain `[MaxLength(500)]` string columns with no
column-level encryption or protection marker. The finding's own disposition lowers its severity today (the columns are empty because no live gateway is configured) but states plainly that the schema
invites a secret to be stored in plaintext the moment the Association does obtain gateway credentials.
That item is carried into Table 8.5 rather than treated as closed, because the schema, not the current
data, is what a future integration would inherit unless it is changed first.

## 8.8 Governance Integrity

§2.7 sets the boundary this section enforces in the code: the platform supports governance and now
contains a persisted election workflow, but it does not claim that the software alone makes an
institutional election legally binding. It maintains the authoritative voter roll, publishes the
constitution and its amendment history, and runs constitutional amendment voting and non-binding
member polls. Work Package 37.1 also stores election phases, seats, officers, nominations, secret
ballots, counts and declarations. Legal form wording and institutional adoption remain under the
Election Commission's election documents.

The code matches that stated scope rather than exceeding it. `PollVote`
(`GHCAA.Domain/Models/PollVote.cs`) records a member id, a poll option id and a timestamp against each
vote, the vote is attributable to the member who cast it, not anonymous, which is appropriate for an
internal poll of sentiment but would not by itself meet the secrecy a binding ballot requires. Neither
`Poll` nor `PollVote` carries a cryptographic commitment, a hash chain, or any other tamper-evidence
mechanism over the vote record: a poll result rests on the same protection as any other Class A row
(§8.10), an authorised, audited administrative account rather than a mathematically verifiable
count. Under the single-maintainer, single-database-account assumption of §8.1, that is a real
limitation, and it is the reason §2.7 gives for keeping these features as sentiment and internal
decision-making tools rather than presenting them as a secure-election system. The election engine adds phase checks, frozen-roll eligibility, conditional one-vote updates and
serializable transaction handling. It still has no cryptographic receipt, independent tally
verification, or proof that would make the software a secure-election system on its own.

Communication history follows the same minimisation rule. Member history is filtered from the
authenticated member claim, while administrators use the protected per-member route. The log stores
the intended recipient member, channel, scope and outcome so delivery can be audited. Successful
rows do not return failure details. Direct OTP SMS remains a separate provider path and is not yet
included in member communication history.

## 8.9 Personal Data: Lawful Basis, Minimisation, Consent, Retention and Subject Rights

§3.8 records that Bangladesh's data protection statute was in draft at the time of writing, so the
system does not claim compliance with a specific law; instead it applies purpose limitation,
minimisation, default non-disclosure and stated retention as design obligations, and this section
records what that means concretely rather than leaving the claim abstract. Table 8.4 inventories the
personal-data elements held, their purpose and their retention; Figure 8.3 traces the same elements
from capture at registration through to the retention and disclosure points named below.

**Minimisation and default non-disclosure.** `Member` (`GHCAA.Domain/Models/Member.cs`, lines 41-45)
carries five independent visibility flags (`IsMobilePublic`, `IsEmailPublic`, `IsAddressPublic`,
`IsNIDPublic` and `IsFamilyPublic`) each defaulting to `false`. `MemberService_Search.cs` (lines 179-192) and `NetworkingService.cs` (lines 161-162, 203-204, 224-254, 300-303) apply these flags when a directory or networking result is built. A field is returned in full only if the owning member opted in or the caller holds a privileged role. Otherwise it is masked (`MaskPii` redacts part of the value) or replaced with the literal string `"Confidential"`, depending on the endpoint. `NetworkingService.cs` (line 52) carries a comment about an enumeration risk that was checked and avoided. A directory search that treated a public field and a masked field differently, regardless of `IsEmailPublic`, would let an unprivileged caller infer that a member's contact details exist even when they are not disclosed. So the search predicate itself, and not only the returned value, respects the visibility flag.

Work Package 37.2's scholarship review and Work Package 37.8's public credential check apply the same
default-non-disclosure rule at the query level rather than in a view. `ScholarshipService`'s
reviewer-facing projection does not join the applicant's member record, so a reviewer scoring an
application has no member name, contact detail or membership history to see, blind by construction
rather than by a field a screen happens not to render. `CredentialVerificationController.Verify`
(§7.9) is reachable by anyone with a card's QR code and no account, so its response is built from
the same minimisation discipline in the other direction: `CredentialVerificationDto` carries only
`Valid`, `MemberName`, `MembershipType`, `IssuedOn` and `Status`, with no address, contact detail or
member ID, whether the code is valid, expired, revoked or unrecognised.

**Consent.** `Member` also carries `HasAcceptedTerms`, `HasAcceptedGdpr` and `GdprAcceptedAt`. The
public registration form (`GHCAA.Web/src/app/public/register/register.html`, lines 396-413) presents
these as two required checkboxes before submission: acceptance of the Association's registration
terms, and an explicit statement of consent to processing personal information under the
"Data Privacy & GDPR" heading the form uses, a label chosen for the form's own wording rather than a
claim that GDPR itself applies to the Association. Both are recorded with a timestamp rather than only
a boolean, so a consent event has a date attached to it.

**Retention and subject rights.** No automated retention or erasure schedule exists in the codebase at
the time of writing: a member's personal data persists for as long as the `Member` row exists, subject
only to the archival (not deletion) discipline §8.10 describes for Class A entities. NFR-Po3 gives
members a right to a full export of the Association's data on demand, but no corresponding right to
erasure is implemented; deleting a Class A row is, by the same §8.10 discipline, deliberately not
offered through the interface at all, which protects financial and governance integrity at the direct
cost of a subject-erasure capability. This is recorded here as an open gap rather than an omission: a
retention policy and an erasure path for personal data that is not evidentiary (a rejected applicant's
record, for instance, which currently uses the same `IsArchived` mechanism as a settled financial
record) is entered in Table 8.5.

## 8.10 Audit Logging and Non-Repudiation

Two separate mechanisms answer this, not one. `AuditLogMiddleware` (`GHCAA.API/Middleware/AuditLogMiddleware.cs`,
lines 20-56) is a generic HTTP-level log: it records any non-GET request, and any request under
`/api/admin`, as an activity row through `IActivityService.LogActivityAsync` once the response
succeeds and the caller's user id can be read from the token. It does not know or care what kind of
data a request touched; that distinction is made separately, per entity.

`docs/ARCHITECTURE.md` (lines 118-149) sets that distinction as Class A and Class B. An entity is
Class A "if a row of it is evidence: money received or spent, a governance decision, a membership
status, or anything a member could later dispute"; currently `FinancialRecord`, `PaymentHistory`,
`MembershipDue`, `MembershipHistory`, `Member`, `User`, `ECMember`, `Constitution` and `Poll`. A Class A row is never hard-deleted. It carries `HasQueryFilter(x => !x.IsArchived)`, so an ordinary read already excludes it once archived. A caller that needs archived rows asks for them with `IgnoreQueryFilters()`. A service method that archives a Class A row takes the acting admin's id as a required argument. If the controller cannot identify the caller, it returns `Unauthorized()` and does not record the act as done by nobody. Everything else is Class B: content and
configuration that can be recreated if lost, which carries only a creation timestamp and can be hard-deleted
without the same argument for keeping it. The `IsArchived` name was chosen deliberately: three
Class A entities (`FinancialRecord`, `PaymentHistory`, `ECMember`) had used `IsDeleted` for the same
soft-delete behaviour before the naming was unified under ticket 82.30.

Non-repudiation for a Class A row therefore rests on the row itself (who archived it and when, kept
rather than erased) and audit logging rests on `AuditLogMiddleware`'s separate, undifferentiated
request log. Neither is aware of the other, and no test exercises `AuditLogMiddleware` directly; its
coverage today is incidental, through the controller tests that call the endpoints it wraps.

## 8.11 OWASP ASVS Conformance and Residual Risks

NFR-S1 commits the system to OWASP ASVS level 2 for the control families that apply to it [7], with
every non-conformance recorded rather than omitted. The edition cited throughout this dissertation is
ASVS 4.0.3, the version current when the work reported here was carried out; ASVS was revised to
5.0.0 in May 2025, after that point, and §2.8 states why a conformance claim is not carried across a
revision it was not assessed against. No formal, independently-audited ASVS assessment has been
performed on this codebase; what follows is a self-assessment mapping the controls found elsewhere in
this chapter against ASVS 4.0.3's chapter structure, level 2, recorded honestly as a mapping rather
than a certification. Table 8.3 gives the full mapping; the pattern is summarised here.

Authentication (V2) and session management (V3) are substantially met: adaptive password hashing with
a documented username-enumeration countermeasure (§7.8, the dummy-verify timing equalisation at
`AuthService.cs`, lines 88-89), rate-limited authentication endpoints (§8.6), and immediate session
invalidation on a credential or status change (§8.3) are all present. Access control (V4) is met at
the role level and, for owned resources, at the ownership level (§8.4), though not through a
fine-grained permission model. Validation, sanitisation and encoding (V5) is met for the three
rich-text surfaces identified in §8.5 and is an open question for plain-text fields, which is recorded
rather than assumed. File and resource handling (V12) is met by the validation and storage-separation
controls of §8.5. Communications security (V9) is met through the transport and header controls of
§8.6. API and web-service security (V13) is met through the rate-limiting policies of §8.6. Malicious
code (V10) and business-logic (V11) verification have not been separately assessed for this
dissertation and are recorded as not conformed rather than assumed conformed.

After that assessment, Table 8.5 lists what remains open. The largest items, in descending order of how directly they touch
an asset named in Table 8.1:

**Gateway-credential schema.** `PaymentConfiguration.GatewayPublicKey` and `GatewaySecretKey` are
plain string columns with no encryption at rest (`docs/archive/ARCHITECTURE_AUDIT_2026-09.md`, Finding 9).
Empty today because no gateway is configured (§8.7), but the schema itself is the risk, and it should
be closed before, not after, a gateway is switched on.

**No retention or erasure path for non-evidentiary personal data.** §8.9 records that a member's
personal data has no automated retention schedule and no subject-erasure right distinct from the
archival mechanism built for financial integrity. A rejected applicant's record is retained under the
same discipline as a settled financial transaction, which was not the discipline's original purpose.

**Governance records carry no tamper-evidence beyond the audit discipline of §8.10.** §8.8 records
that a poll or amendment vote result rests on an authorised administrative account, not on a
cryptographic guarantee, which is why these features are scoped as internal governance tools rather
than a secure-election system.

**Supply-chain hardening is incomplete.** `docs/archive/ARCHITECTURE_AUDIT_2026-09.md` records that only one
of five CI workflows pins its third-party actions by commit hash rather than by mutable tag (Finding
14, item 48.19), and that no automated dependency or container vulnerability scan runs in CI at all
(Finding 16, item 82.26). Neither is a control this chapter has described as present, and both remain
open.

**The rate-limit figure mismatch of §8.6** between NFR-S3's five-per-minute figure and the `Auth`
policy's actual ten-per-minute limit is an open documentation-versus-implementation disagreement, not
yet resolved in either direction.

**Denial of service against the SignalR hubs** and **repudiation of governance actions by a
compromised admin account**, both named in §8.2's Table 8.1 as partial rather than closed, remain
open for the reasons given there.

None of these six items is disqualifying on its own; together they describe a system whose
authentication, session and transport controls are comparatively mature and whose data-retention and
supply-chain controls are the areas where the next security effort should go.

## 8.12 Summary

The controls in this chapter answer specific threats against specific assets, not a generic security posture. Session revocation and refresh-token reuse detection answer a stale or stolen token (§8.3). Role-and-ownership authorisation answers cross-member disclosure (§8.4). Server-side sanitisation answers stored XSS in the three rich-text surfaces that carry it (§8.5). Validated and separated file storage answers a disguised or forged upload (§8.5). Transport and header policy answers network-level and browser-level attacks (§8.6). Rate limiting answers credential stuffing and abuse (§8.6). The payment model avoids holding a gateway credential at all by keeping manual
verification primary (§8.7), and the governance features are scoped deliberately short of a binding
election under a threat model that could not prove one honest (§8.8). Personal data is minimised and
masked by default, with explicit, timestamped consent capture (§8.9), and Class A records are
archived rather than erased so that a dispute always has a row to point to (§8.10). Measured against
ASVS 4.0.3 level 2, the system is strong on authentication, session and transport, and has recorded
rather than closed gaps in a fine-grained permission model, plain-text field sanitisation, malicious-code
and business-logic verification, and (outside the ASVS mapping itself) retention, supply-chain
hardening and the gateway-credential schema (§8.11). Chapter 9 measures the controls this
chapter describes; Chapter 12 revisits, in §12.6, whether the governance boundary was drawn in the
right place.

---

## Figures and Tables

### Figure 8.1 — Threat model data-flow diagram with trust boundaries, STRIDE-annotated

```mermaid
flowchart TB
    subgraph R1[" "]
      direction LR
      CLIENT["Web / mobile client<br/>outside trust boundary"] --> CORS["CORS check (S)"] --> TLS["HTTPS + HSTS (T/I)"] --> HDR["Security headers (T)"]
    end
    subgraph R2[" "]
      direction LR
      RL["Rate limiter (D)"] --> AUTHN["Auth + security stamp (S/E)"] --> XSRF["CSRF check (T)"] --> AUTHZ["Role + ownership check (E/I)"]
    end
    R1 --> R2 --> AUTHZ2["Role + ownership check (E/I)"]
    AUTHZ2 --> DB[("Database (R)")]
    AUTHZ2 --> SEC[("Secure upload root (I)")]
    AUTHZ2 --> PUB[("Public upload root (I)")]
    style R1 fill:none,stroke:none
    style R2 fill:none,stroke:none
```

### Figure 8.2 — Attack tree: member account takeover or fraudulent payment credit

```mermaid
flowchart LR
    GOAL["Account takeover or\nfraudulent credit"]
    A["Steal a live session"]
    B["Forge a payment record"]
    A1["Replay stale JWT<br/>blocked §8.3"]
    A2["Replay rotated refresh token<br/>blocked §8.3"]
    A3["CSRF request<br/>blocked §8.6"]
    A4["Brute-force login<br/>blocked §8.6"]
    B1["Forge upload's type<br/>blocked §8.5"]
    B2["Edit a settled record<br/>blocked §8.10"]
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

### Figure 8.3 — Personal-data classification and flow diagram, with retention points

```mermaid
flowchart TB
    REG["Registration form\nHasAcceptedTerms, HasAcceptedGdpr,\nGdprAcceptedAt captured"] --> MEMBER["Member row\nNID, DOB, contact, photo"]
    MEMBER --> VIS{"Visibility flags\nIsMobilePublic / IsEmailPublic /\nIsAddressPublic / IsNIDPublic /\nIsFamilyPublic, default false"}
    VIS -->|opted in or privileged caller| FULL["Directory / networking result:\nfull value returned"]
    VIS -->|not opted in| MASK["Directory / networking result:\nmasked or Confidential"]
    MEMBER --> ARCHIVE["Status change or removal:\nIsArchived = true (§8.10)\nno automated erasure or\nretention schedule (§8.9)"]
    MEMBER --> EXPORT["Full data export on request\n(NFR-Po3)"]
```

### Table 8.1 — STRIDE threat enumeration with mitigations and their implementation location

| STRIDE category | Threat | Asset / entry point | Mitigation | Implementation location |
|---|---|---|---|---|
| Spoofing | Stale or forged session token accepted | Session / API | Rotating security stamp checked every request | `SecurityStampMiddleware`, §8.3 |
| Spoofing | Credential stuffing against login | Authentication endpoint | Per-IP rate limit | `Auth` policy, §8.6 |
| Tampering | Cross-site request forgery on a state-changing request | Authenticated API | Double-submit cookie check | `XsrfMiddleware`, §8.6 |
| Tampering | Uploaded file's real content does not match its declared type | File upload endpoints | Extension + content-type + magic-byte check | `FileValidationService`, §8.5 |
| Tampering | Stored XSS via rich-text fields | News, site content, forum posts | Server-side HTML sanitisation | Shared `HtmlSanitizer`, §8.5 |
| Repudiation | Financial or membership record altered or deleted with no trace | Financial, membership, governance data | Archive-only deletion, admin id required | Class A discipline, §8.10 |
| Repudiation | Governance action repudiated by a compromised admin account | Poll, Constitution, ECMember | Acting-admin id recorded on the row | §8.10; **partial** — no cryptographic signature, §8.2 |
| Information disclosure | Member reads another member's contact or financial data | Directory, networking, financial endpoints | Ownership check independent of role; default-masked visibility flags | §8.4, §8.9 |
| Information disclosure | Certificate/payment-proof/signature files served through the public static-file route | Secure file store | Separate secure root, fail-loud startup guard | `LocalFileStorageService`, §8.5 |
| Denial of service | Stolen refresh token used repeatedly after theft | Refresh-token endpoint | Reuse detection revokes the token family | `TokenService.RotateRefreshTokenAsync`, §8.3 |
| Denial of service | Excess connections or messages against the SignalR hubs | Real-time hubs | Authenticated connection required | **Partial** — no per-connection rate cap, §8.2 |
| Elevation of privilege | Member-level account performs an admin-only action | Admin-scoped endpoints | Cumulative role policies, secure-by-default fallback policy | `ServiceExtensions.AddAppAuthorization`, §8.4 |

### Table 8.2 — Role × capability matrix

| Capability | SuperAdmin | Admin | Member |
|---|---|---|---|
| Sign in, manage own profile, view masked directory | Yes | Yes | Yes |
| View unmasked directory fields (subject to owning member's opt-in) | Yes | Yes | No |
| Approve membership applications, record dues and payments | Yes | Yes | No |
| Archive a Class A record (financial, membership, governance) | Yes | Yes | No |
| Create or resolve constitutional amendments, EC membership, member polls | Yes | Yes | No |
| Manage other admin accounts | Yes | No | No |
| Any endpoint carrying no explicit policy | Rejected by `FallbackPolicy` unless authenticated as any role above | | |

### Table 8.3 — OWASP ASVS conformance checklist (self-assessment, ASVS 4.0.3, level 2)

| ASVS chapter | Verdict | Evidence |
|---|---|---|
| V2 Authentication | Met | Adaptive hashing, rate-limited endpoints, timing-equalised verification (§7.8, §8.6) |
| V3 Session management | Met | Rotating security stamp, refresh-token reuse detection (§8.3) |
| V4 Access control | Met, coarse-grained | Role policies plus ownership checks; no fine-grained permission model (§8.4) |
| V5 Validation, sanitisation, encoding | Partial | Rich-text fields sanitised; plain-text field handling not independently assessed (§8.5) |
| V7 Error handling and logging | Not assessed | Outside this chapter's evidence base |
| V8 Data protection | Partial | Class A archival protects records from erasure; no encryption at rest for gateway-credential columns (§8.7, §8.10) |
| V9 Communications | Met | HTTPS enforced outside development, HSTS, security headers (§8.6) |
| V10 Malicious code | Not assessed | No dependency or container scanning in CI (`docs/archive/ARCHITECTURE_AUDIT_2026-09.md`, Finding 16) |
| V11 Business logic | Not assessed | Outside this chapter's evidence base |
| V12 Files and resources | Met | Type, extension and content validation; secure/public root separation (§8.5) |
| V13 API and web service | Met | Named rate-limit policies on every endpoint class (§8.6) |
| V14 Configuration | Partial | CORS misconfiguration fails startup; supply-chain action pinning incomplete (§8.6, §8.11) |

### Table 8.4 — Personal-data inventory: element, purpose, lawful basis, retention

| Data element | Purpose | Lawful basis (design principle, §8.9) | Retention |
|---|---|---|---|
| National identity number (NID) | Uniqueness and identity verification (NFR-S4) | Necessary for membership eligibility | Held for the life of the `Member` row; no automated erasure |
| Date of birth, gender, blood group | Membership record, emergency use | Necessary for membership eligibility | Held for the life of the `Member` row |
| Mobile number, email | Contact, sign-in, directory | Consent for directory disclosure (`IsMobilePublic`/`IsEmailPublic`); necessary for account otherwise | Held for the life of the `Member` row |
| Present/permanent address | Directory, correspondence | Consent for disclosure (`IsAddressPublic`); necessary otherwise | Held for the life of the `Member` row |
| Photograph, signature | ID card, certificate, verification | Necessary for the credential it appears on | Held for the life of the `Member` row |
| Payment-proof image | Evidence of a payment claim | Necessary for financial verification (§8.5) | Archived, never hard-deleted (§8.10) |
| Terms/GDPR consent flags and timestamp | Record of consent given | Consent, recorded at capture | Held for the life of the `Member` row |

### Table 8.5 — Residual risk register

| ID | Risk | Evidence | Status |
|---|---|---|---|
| RR-1 | `PaymentConfiguration` gateway-credential columns are plaintext with no encryption at rest | `docs/archive/ARCHITECTURE_AUDIT_2026-09.md`, Finding 9 | Open |
| RR-2 | No automated retention schedule or subject-erasure path for non-evidentiary personal data | §8.9 | Open |
| RR-3 | Governance records (`Poll`, `Constitution`, `ECMember`) carry no cryptographic tamper-evidence beyond admin-id attribution | §8.8, §8.10 | Open, scoped deliberately per §2.7 |
| RR-4 | Four of five CI workflows reference third-party actions by mutable tag, not commit hash | `docs/archive/ARCHITECTURE_AUDIT_2026-09.md`, Finding 14 | Open |
| RR-5 | No automated dependency or container vulnerability scan runs in CI | `docs/archive/ARCHITECTURE_AUDIT_2026-09.md`, Finding 16 | Open |
| RR-6 | NFR-S3 (5 requests/minute) and the `Auth` rate-limit policy (10 requests/minute in production) disagree | §3.4, §8.6 | Open |
| RR-7 | No per-connection rate limit on the two SignalR hubs | §8.2 | Open |
| RR-8 | Plain-text fields outside the three rich-text surfaces have not been independently assessed for injection risk | §8.5 | Open |
