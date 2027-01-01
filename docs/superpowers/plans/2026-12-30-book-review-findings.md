# Book review findings

As of 31 December 2026, with a closing note of 2 January 2027 below. "Verified" was checked in the code or the text. "To check" was only noticed. `08:78` means
line 78 of the Chapter 8 file before any cut.

## Closed on 2 January 2027

The whole book was read once more, its findings were fixed and the file stayed at 78 pages. The lists below are kept
as the record of the earlier review, not as open work. A search on 2 January found none of the old counts or wordings
marked "Verified" below still in the chapters.

Changed by the final read:

- The Law Secretary found two misread clauses, so the book now names two outside checks, not one (§3.8, §4.9).
- The Declaration discloses AI-assisted tools and code reused from earlier projects.
- Figure 12.1 was taken again with made-up applicants.
- Appendix B names shorter tests for FR-01, FR-02 and NFR-S5. `PREFERRED` in `traceability.py` holds the choice.

Not checked: web references [54] to [68], the law passages in §8.9 against the official text, the middleware order in
Chapter 6 and the retention days.

With the owner: the supervisor's approval of the title, signatures and dates, and the department's rule on disclosing
AI tools.

## For the owner: do not edit

**Settled on 31 December 2026.** The owner asked for both the code and the book to be corrected, for the unmet
NFRs to be met where they can be, and for the built features with no FR to be stated the same way everywhere.
The table keeps what was found before that work.

These would change an argument or a finding.

| Place | The book says | What was found |
| --- | --- | --- |
| BR-07; §5.4; 03:154, 728; 06:282, 368; Figures 5.3, 5.8 | The financial ledger is append-only | `FinancialLedgerController` has PUT and DELETE, both behind step-up |
| BR-13 | A payment is checked against the amount due | `FinancialService.VerifyPaymentAsync` completes any pending payment. The amount only decides which due it matches |
| §5.4; Figures 5.3, 5.8 | Verification posts a ledger record | It posts no `FinancialRecord` |
| BR-14 | A quorum rule | No quorum code in any C# file |
| BR-06; §5.4; Table 5.2; Figure 5.5; §6.9.11 | Every status change is kept in the history | `MembershipHistory` is written only on a membership type change (`MemberService_Search.cs:416`) |
| Figure 3.4, line 03:662 | `AmendmentVote` keeps the basis of eligibility | The class has no such field (`GHCAA.Domain/Models/Constitution.cs:17`) |
| Election wording, several chapters | The platform does not run the ballot | The code has a full election engine. Places and default wording are in the handover |
| DC-15 | See card H03 | The wording is the owner's to settle |
| Table 2.1 | Total 56, also in §2.2 | The "Included" column adds up to 63 |
| NFR-R2 | A restore drill, §10.5 | 10:95 says no backup schedule or restore procedure is documented |
| Requirements | Fifty-five FRs | Mentorship, scholarships, campaigns with pledges and the document archive are built and have no FR |

## Done

| Chapter | Corrected |
| --- | --- |
| 1 | Reference to a Figure 1.3 that does not exist; scope in §1.7 now names mentorship, scholarships, campaigns and archive; Donors row in §1.10; a repeated §4.5 reference; template mapping wording |
| 2 | Shortened with no citation lost |
| 5 | Counts now 93; sixteen edits. BR-01, 02, 03, 05, 08, 09, the FR-36 gap, token times and payment queue order were checked and are right |
| 7 | Counts re-dated 31 December 2026, Table 7.1 recounted; about twenty statements corrected. The full list is `FIX` in `2026-12-31-book-cut-tools/cmp7.py` |

## To fix (list of 31 December 2026, closed above)

### Front matter

- Contributions: "53-entity schema" becomes 93.
- 436 endpoints at lines 107 and 497 becomes 440, or stays with its date.
- To check: abstract test counts (517 and 381); Ethics "Section 9.9" should be §8.9; line 60 and 504 point to
  licences in Chapter 7, but Table 7.2 has no licence column; the §4.8, §5.5, §9.4.5, §12.6 and §8.7 references.

### Chapter 3

- 03:123 points to §7.4; should be §7.8. The draft has this.
- Specs 012-020 do not name five newer election controllers. The date in the wording covers it.
- NFR-S3 says 5 a minute; production runs 10 (open in §8.6).

### Chapter 6 (read to line 330 only)

- Verified: file storage has two stores, `LocalFileStorageService` and `S3FileStorageService`, chosen by
  `FileStorage:Provider` (`DependencyInjection.cs:185`, `:204`). Fix §6.9.4, ADR-06, §6.9.5, §6.9.12, Figure 6.8.
- Verified: step-up guards 75 actions in twelve controllers. §6.6 says "one of five gated endpoints".
- Verified: 06:402 "three persistence providers" and Table 6.4 "three DbContext shims" become two.
- 06:45-46: 47 enums becomes forty-eight in the domain (47 of them in `Enums.cs`).
- 06:51-52: sixty and fifty-two become sixty-four interfaces and sixty-three service classes. Recount on the day.
- 06:65: thirty-eight controllers becomes fifty; Table 6.3 lists ten. 06:425 `CTRL[48 Controllers]` becomes 50.
- Figure 6.1: 62 service interfaces becomes 64.
- To check: `styles.scss` 3,363 lines (3,960 now) and "eighty components" (121 now) in §6.7.2; "not built" in §6.7.3;
  "only partly complete" in §6.8; "Nine non-conforming services" in §6.9.9; "Four principles" in §6.9.12 lists
  three; 06:405 names §6.9 twice; Table 6.3 routes; the §6.7.1 reference; index claims in §6.5.3; middleware
  order in Figure 6.9; ISO dates in prose; Figures 6.2-6.5 are each named only once.

### Chapter 8

- Verified: 08:135 says the officer workload is "quantified in §12.4". It is not: §12.4 has no measurement of it. Drop
  the claim and say "some minutes per payment" is an estimate. The same false pointer is at 03:742.
- Verified: 08:78 "15 actions" becomes 75 in twelve controllers.
- Verified: 08:283 "five CI workflows" becomes eight. Look at RR-4 (08:439) and RR-5 with it.
- Verified: "one database read per request" for the security stamp is out of date; it is cached for 30 seconds.
- The last paragraph of §8.8, on communication history, sits under governance integrity. Move or drop it.
- To check: "Direct OTP SMS ... not yet included". SMS sending exists (`GreenwebSmsService`).

### Chapter 9

- 09:77 points to §7.7 for cyclomatic complexity; §7.7 has none.

### Chapter 11

- §11.5.2-11.5.3: "The tree is totalled for five carried-over modules against the tree" is garbled.
- "62 service interfaces" becomes 64, unless the dated function-point sum uses it.
- "smallest reduction ... rather than the largest" is wrong: x0.70 is the largest reduction.
- 436 endpoints at lines 187 and 292. WP100 and WP101 changed the tracker counts: run `wbs.py --check`.

### Chapter 12

- 12:20, dated 30 December 2026: 436 route attributes; the tree gave 440 a day later.

### Build scripts

- `traceability.py --check` had been broken by a table renumber without anyone seeing it, and nothing runs it. It
  now reads Appendix B and fails on 19 real differences.

## Counts to quote (recount and date on the day)

30 December 2026: 93 entity sets, 81 configuration classes, 48 domain enums, 63 service classes, 50 controller files
(51 classes), 121 web component files, 1,843 backend test methods with 454 case rows, 140 web spec files (138 run,
1,240 cases), 32 end-to-end and visual files, 81 mobile test files with 450 cases.
31 December 2026: 440 endpoints, 64 service interfaces, 30 spec folders, eight CI workflows, 43 migrations after the
baseline.
