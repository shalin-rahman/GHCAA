# Chapter 3 draft text, ready to apply

For `docs/book/03-requirements.md`, which is not edited yet. Lines starting `CHECK` or `KEEP` are notes, not
book text. The steps are in `2026-12-31-book-cut-handover.md`, "Next: finish Chapter 3".

Line map of the unedited chapter: intro 1; 3.1 16; 3.2 29; 3.3 70; 3.3.1 82; 3.3.2 110; 3.3.3 126; 3.3.4 142;
3.3.5 164; 3.3.6 189; 3.3.7 209; 3.3.8 221; 3.3.9 237; 3.4 251; 3.5 358; 3.6 379; 3.7 407; 3.8 444; 3.9 495;
3.10 518; Figures and Tables 536; Figures 3.1 538, 3.2 583, 3.3 603, 3.4 626, 3.5 666; Tables 3.1 702, 3.2 711,
3.3 736, 3.4 747, 3.5 760.

Citations that must survive: [6], [13], [19], [20], [30], [35], [37], [38], [59], [62].
KEEP: [30] is cited once, at `03-requirements.md:699`, in the caption note under Figure 3.5 (the utility tree). It
stays as long as that note stays.

## Introduction

This chapter follows the structure of ISO/IEC/IEEE 29148 [19]. Requirements are stated in the "shall" form,
each with an identifier, a source and a priority, and each traceable through design to test. The full tables
are in Appendix A and the traceability matrix is in Appendix B; the chapter explains what they contain and
why. Quality requirements are classified by ISO/IEC 25010 characteristic [6] and cross-referenced to FURPS+
[20].

A substantial part of the requirement set is not open to negotiation, because the Association's constitution
and election documents dictate it. Those rules carry DC identifiers and are collected in §3.7, on domain
constraints. Where a stakeholder's wish conflicted with a clause, the clause won; §3.2 records three
conflicts.

CHECK: only the termination conflict was with a clause. Word the last sentence so it does not say all three were.

## 3.1

Requirements came from four sources: the Association's governing documents, interviews with office holders and
members, observation of current practice, and the survey of existing products in §2.9. The Source column of
Appendix A names one of the four for every requirement. The value R marks the few that arrived as dated
requests after elicitation had closed. How each source was worked and who took part are part of the method in
§4.6, and the ethical position is in §4.8.

## 3.2

Analysis produced three conflicts.

**Directory openness against member privacy.** Officers wanted a browsable directory with contact details.
Several members objected to their mobile number being visible to several hundred people they do not all know.
The directory therefore masks personal fields by default and each member chooses which to disclose (FR-03,
FR-05; the masking is described in §8.9, on personal data). Officers keep unmasked access for administration,
and that access is logged.

**Automatic termination for non-payment against Article X.** An officer asked for membership to end
automatically once dues had been outstanding for a set period, and I first accepted it. Article X requires a
procedure with notice and a right of appeal, and Article III Section E gives fifteen working days to appeal.
The requirement was reduced: the system computes standing, flags arrears and raises the work item, and an
officer changes the status with a reason (FR-24, DC-07). It is the clearest case of the position argued in
§2.7, on what a machine may decide.

**A payment gateway against the Association's position.** A gateway would have removed the verification work.
The Association holds no merchant account and cannot yet supply the documents a gateway asks for, and the
interim route, an individual's personal account, is the arrangement the project exists to end. The manual
path, with uploaded proof and officer verification, is therefore primary, and the gateway abstraction is in
place but not configured. §8.7 gives the reasoning and the cost to officers.

Requirements that arrived as solutions were rewritten as needs: "a Facebook login button" became FR-10, which
asks for a lighter credential burden at first contact and admits other means. Features that were never going to
be built were classed as out of scope, not deferred.

## 3.3

The catalogue holds fifty-five functional requirements in nine areas. Appendix A gives each in full with its
source and priority; the sections below record only what a table row cannot. Priorities are MoSCoW: M must, S
should, C could. Sources are D for document analysis, with the clause cited, I for interview, O for
observation, C for competitor analysis and R for a dated stakeholder request.

Figures 3.3 and 3.4 draw the analysis-level domain model behind them, in two halves because one diagram of
seventeen classes prints too small to read.

## 3.3.1

An application cannot be submitted until thirteen particulars are present: full name, email address, mobile
number, date of birth, gender, national identity number, father's name, mother's name, permanent address, blood
group, photograph, at least one college academic record and at least one professional record. The membership
number, `GHC-[Year]-[Serial]`, is allocated at approval and then serves as the login identifier and the identity
on the card and receipts. Allocating it earlier would put a number on a card the Association had not authorised.

FR-55 renames the `IsGHC` flag to `IsOrgProfile`, because a college-specific name is wrong once a second
institution uses the platform. No stored value or rule changes; FR-04 still governs which record is required.

## 3.3.2

FR-11 requires a change of role, a password reset or a change of membership status to take effect without
waiting for the token to expire; otherwise a terminated member keeps the rights of an active one for a time.
The mechanism is in §7.8, on security implementation, and the threat in §8.3, on authentication and session
security.

## 3.3.3

FR-53 treats a member's album as content until an officer has approved it, as FR-27 does for news. Like FR-54 in
§3.3.9, it came as a dated request after elicitation had closed.

## 3.3.4

The ledger is append-only by requirement: FR-25 forbids amendment so that the treasurer can answer a challenge
about an old figure, which the paper ledger did not allow. Members pay by bKash, Nagad, bank transfer or cash,
always outside the platform. The platform holds the member's claim, the evidence and the officer's
verification, and no payment credential of any kind (§8.7, on payment security).

CHECK: the code does not keep the ledger append-only (findings file, Chapter 5, item 1). "By requirement" is true;
do not add that the platform meets it.

## 3.3.5

A notice is an official act of the Association under Article IV; a news item is content. FR-27 therefore refuses
a member's notice at submission, and does not rely on a hidden button. FR-29a and FR-29b give members their own
outbound communication history, with queued, sent, failed and unavailable states. That a member sees only their
own rows is NFR-S9, implemented as §8.4 describes, on authorisation.

## 3.3.6

Election wording: keep as it is in the chapter.

The relationship between FR-36, FR-37 and FR-39 is the substance of this project's answer to RQ3. The system
decides eligibility, which is a question of fact traceable to Article III Section B and to the standing
computation of FR-24, and it records the count. It does not declare adoption, and it does not touch the ballot
for office at all. The reasoning is in §2.7, the mechanism in §5.5, and the defence in §8.8.

## 3.3.7

FR-41 to FR-47 let officers run the platform without a developer: fees, payment instructions, page text and the
theme are configuration, administrative acts are recorded, and a deleted record is archived and stays
recoverable.

## 3.3.8

FR-49 exists because members present the card at venues where mobile data is unreliable, which was observed.
FR-52, that a dropped connection must not clear a form, answers the most common complaint about the interim tools
the Association had tried.

## 3.3.9

FR-54, on approval of job postings, came from the same dated request as FR-53, of 26 August 2026. The request and
its date survive but not the discussion behind it, so both are marked R. Both were specified from the request
and then implemented.

## 3.4

Appendix A groups the thirty-seven non-functional requirements by ISO/IEC 25010:2011 characteristic [6], with the
FURPS+ category beside each [20]. Every entry has a measurable acceptance criterion; entries that could not be
given one were rejected. The 2023 edition [59] renames usability as interaction capability and portability as
flexibility and adds safety. I kept the 2011 names because the identifiers are used throughout the book.

Eleven quality-attribute scenarios restate the most important of them in the six-part form of Bass, Clements and
Kazman: source, stimulus, artefact, environment, response and response measure [13]. Figure 3.5 places them in a
utility tree and §6.10 uses them to verify the design. QAS-08 makes the audit trail of a rule a quality
attribute, because that separates this platform from the configured alternatives assessed in §2.10.

## 3.5

Figure 3.1 is the system-level use-case model and Appendix A.12 gives four of the highest-value use cases in
full. The actor hierarchy in Figure 3.2 is the model the authorisation policy implements. Guest is
unauthenticated; Member is an authenticated member in any tier; Voting Member is the subset admitted by DC-03; EC
Member holds a position under Article IV; Admin and SuperAdmin hold administrative and configuration rights. An
EC Member's system access comes from an assigned role and not from the position, so a committee position can be
recorded without granting access (§5.3).

Delivery used user stories in Cohn's form [35], each citing its requirement and carrying given-when-then
acceptance criteria.

KEEP word for word: the paragraph starting "**Definition of done**, applied uniformly and reported against in
§11.10" and ending "rather than later."

## 3.6

Counts are over FR-01 to FR-55.

KEEP: the MoSCoW table (38, 10, 7, 8).

Anything the constitution mandates was Must without discussion.

KEEP word for word: "The Won't set comprises ... Each is recorded with its reason in §1.7 or §13.2."

Real-time messaging (FR-31) fell from Should to Could, because members already have messaging channels.
Gamification was excluded, since the engagement literature of §2.3 gives it no support.

Gotel and Finkelstein show that the hard part of tracing is knowing where a requirement came from [37]. Here the
source is often a clause, so a reviewer can follow Article III Section B to DC-03, FR-36, the rule in §5.5, the
guard and the named test. Appendix B prints an extract of the matrix, from requirement to constraint, use case,
design element, artefact and test. A script fills its Test column from the requirement tags on the backend tests
and reports any row that no longer agrees. The other columns are kept by hand, and requirements with no tagged
test show as gaps. §9.4.5 names the test for each domain constraint, and §12.2 reports the requirements not
traced to a passing test.

CHECK: §12.2, §13.2 and Chapter 9 must agree with this paragraph.

## 3.7

KEEP nearly whole: the intro, the five classes, the DC table (lines 423-440), "The classes answer RQ3 in §12.6",
and the paragraph after the table word for word (election wording).

CHECK: DC-01 says "Enforced by FR-46, §7.7". It is probably §7.14, on profile packs.

## 3.8

Table 3.1 gives the six kinds of feasibility assessed. All were judged feasible. The operational verdict carries a
reservation, because the manual payment path depends on officers having the time, and no measurement of that time
has been made. Bangladesh's data protection statute was in draft at the time of writing,
so I claim no compliance with it and record the principles applied in §8.9.

The requirements were then validated four ways.

**Constitutional cross-check.** Every DC entry was checked back against its clause, and every article forward for
software consequences. The forward pass found FR-27, on who may issue a notice, and DC-11, on leaving Advisory
members out of the quorum.

**Formal technical review**, in Fagan's sense [38]: one session on 3 July 2026, module by module, with an officer of
the Association as domain reviewer. Most findings concern the implementation and are reported in Chapter 11.
Appendix A.13 gives the five that concern the specification. None was an error of fact; four were places where the
specification was silent. Three changed it: automatic termination was reduced (§3.2), the membership number moved
from application to approval, and the directory default changed from disclose to withhold.

**Testability audit.** Each non-functional requirement was read against the measurement that would falsify it. Four
failed and were restated or removed.

**Prototype validation.** Members tried the registration wizard and the payment declaration early. The staged save
in FR-01 and the failure messages of FR-52 come from that.

One finding stays open. Both clients enforce a ten-minute idle timeout and the API enforces none, so a captured
token is valid until it expires. Closing it needs server-side session state, which the stateless token design of
§8.3 avoids, so NFR-S5 is worded around credential change.

Residual risks: the sample is small and purposive and so reflects the officers more than the members, no election
has yet run under the new constitution, and the volumes behind NFR-P1 and NFR-P5 are estimates.

CHECKED 31 December: §12.4 holds no measurement of officer time and says no performance or usability run was held.
Chapter 13 does not mention officer time either; only `08-security.md:136` does ("some minutes per payment", an
estimate). The sentences in §3.2 and §3.8 above were reworded to match. The old chapter makes the
same false claim at `03-requirements.md:742` ("quantified rather than assumed", in the feasibility table that stays)
and promises results in §12.4 at `:62` and `:288` (NFR-U2, also in Appendix A). Correct those too. The missing API idle timeout was confirmed on 31 December 2026.

## 3.9

A finer specification sits beside the catalogue, written with GitHub's Spec Kit [62]: a feature starts as a written
spec, is clarified, planned and implemented, and the spec stays as the statement the code is checked against. Five
engineering principles govern it: preserve the product contract, trace shared behaviour across all clients, keep
boundaries clear, treat security and privacy as requirements, and verify with repository checks.

There were thirty spec folders on 31 December 2026. Nine of them, 012 to 020, are as-built domain specs that placed
each of the 50 API controllers in the code on 26 September 2026 in exactly one spec (Appendix A.14). Each holds user
stories, "shall" requirements numbered locally from FR-001, an evidence table and a list of requirements with no
test. The local numbers are not the FR-01 to FR-55 of §3.3.

Spec Kit was adopted late, on 21 September 2026, after most of the platform existed, so the domain specs were
written from the code. They record what the platform does and are not evidence that a specification drove its
construction. They did find seven defects, fixed and tested on 26 September 2026, among them a race that let a
duplicate vote surface as a server error. They also recorded a gap that is still open: the FluentValidation validators are registered but
never run on a request.

NOTE: the old text said "seven were fixed" and then "one is still open". The new wording keeps the open one out of
the seven. No list of the seven was found in the tracker or specs by a quick search.

## 3.10

The specification holds fifty-five functional requirements, thirty-seven non-functional requirements across the
eight ISO/IEC 25010 characteristics, sixteen domain constraints and eleven quality-attribute scenarios.
Thirty-eight functional requirements are Must, many because the constitution mandates them. Three stakeholder
conflicts were resolved against the convenient option and in favour of the constitution or the member. Nine as-built
specs restate the platform as 312 smaller requirements, written after the code. The line drawn between what software
decides and what a person must decide, visible in DC-04, DC-07 and DC-15, is this chapter's main contribution to RQ3,
and Chapter 5 turns it into modelled rules.

## Figure texts

- Figure 3.4 closing text (lines 650-665): "data dictionary of Table 6.2" becomes Appendix C once that exists. It
  gives `AmendmentVote` an `eligibilityBasis` (line 662). The built class (`GHCAA.Domain/Models/Constitution.cs:17`)
  has only ConstitutionId, MemberId, IsFor, Comments and VotedAt. Say the analysis model asks for it and the built
  class does not store it, and list it for the owner.
- Figure 3.5 text: "the architectural evaluation of §6.9 examines" becomes §6.10.
