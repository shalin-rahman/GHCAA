# Viva checklist

Likely questions, short answers taken from the book, and the demo steps. Section numbers point to the
book as built on 2027-01-02. If the book changes, check the numbers here again.

## Before the day

- [ ] Rehearse all three demos on the machine that will be used. The FR-35 and FR-37 steps below were
      run on the local stack on 2027-01-01 and gave the results shown.
- [ ] Check the network. Step-up codes go out by real email.
- [ ] Start the stack with `.\GHCAA.Tools\run-app.ps1`. Web is `http://localhost:4200`, the API is
      `http://localhost:5087`, and Swagger is at `/swagger` in Development only. Use this HTTP address:
      the HTTPS one on port 7214 fails on a machine that does not trust the development certificate.
- [ ] Prepare the election the day before: `scripts\run-election-walkthrough.bat setup`.
- [ ] Keep the walkthrough report from the rehearsal open as a fallback if the network fails.
- [ ] Use local test data only, never the shared test environment.
- [ ] Bring the printed book, the requirements list and any permission letter from the Association.

## Demo A: the research contribution

Talk from the book. No software is needed.

1. State the problem: a constitution mixes rules a program can decide with rules only people can decide.
2. Show the five classes: Deterministic, State, Evidence, Procedural and Authority.
3. Follow one rule from the text to the code and its test. DC-13, amendments, works well because Demo B
   shows it running: the code enforces the circulation time, but only reports the two-thirds count.
4. Give the result: code can decide nine of the sixteen constraints, and seven need people
   (§12.6, where the research questions are answered).

## Demo B: the working system

| Part | How to show it |
| --- | --- |
| Membership | `scripts\run-workflow-walkthrough.bat membership slow` |
| Finance | In the browser: a payment moves from declared to verified and a receipt is issued |
| Election | `scripts\run-election-walkthrough.bat resume slow`, polling to results |
| Governance | FR-35 and FR-37 through the API, as below |

Say this before the governance part: "Members can read and vote on an amendment in both clients. Proposing
one, and reading the tally and quorum, have no screens. I will show those through the API."

### Sign in through Swagger

Run `POST /api/auth/login` with an administrator's `username` and `password`. It sets the session cookies,
so GET calls then work. There is no Authorize button.

Swagger alone cannot send the FR-35 request. With a cookie session, a POST also needs an `X-XSRF-TOKEN`
header, and Swagger has no field for it. The answer is 403, "CSRF token missing or invalid."
If asked, that is the cross-site request protection working. Send the POST from Windows PowerShell 5.1
(`powershell.exe`) instead.

### FR-35: propose an amendment

This shows a refusal, so nothing is saved. Voting opens 7 days after circulation, and the rule asks for 14.

```powershell
$api = 'http://localhost:5087'
$c = Get-Credential
$login = @{ username = $c.UserName; password = $c.GetNetworkCredential().Password } | ConvertTo-Json
$token = (Invoke-RestMethod "$api/api/auth/login" -Method Post -ContentType 'application/json' -Body $login).token

$today = (Get-Date).Date
$body = @{
  version        = 'demo-1'
  content        = 'Demo text'
  changeSummary  = 'Demo of the circulation rule'
  route          = 'ExecutiveCommittee'
  circulatedOn   = $today.ToString('yyyy-MM-dd')
  votingOpensOn  = $today.AddDays(7).ToString('yyyy-MM-dd')
  votingClosesOn = $today.AddDays(21).ToString('yyyy-MM-dd')
} | ConvertTo-Json

try {
  Invoke-RestMethod "$api/api/admin/governance/amendments" -Method Post -ContentType 'application/json' `
    -Headers @{ Authorization = "Bearer $token" } -Body $body
} catch {
  $r = $_.Exception.Response
  $s = $r.GetResponseStream(); $s.Position = 0
  "$([int]$r.StatusCode) " + (New-Object IO.StreamReader $s).ReadToEnd()
}
```

Expected: 409, "Voting can open 14 days after the circulation date at the earliest."

An accepted request saves an inactive constitution version in the local database. To show one, change `7` to
`14` and choose a version name that is not in use, or the answer is 409, "already exists". Note the `id` in the
response, because the tally needs it. Do this in rehearsal so that Demo B has a proposal to count. The
proposal saved on 2027-01-01 was deleted afterwards.

### FR-37: tally and quorum

These are GET calls, so Swagger is enough.

1. `GET /api/admin/governance/amendments/{id}/tally` with the id of a saved proposal. It returns votes for and
   against, eligible voters, whether two thirds was met and whether voting has closed.
2. `GET /api/admin/governance/periods` to find a committee period id.
3. `GET /api/admin/governance/periods/{id}/quorum`. The quorum is half of the elected members, rounded up.
   Advisors are listed but not counted.

Point to make: `twoThirdsMet` is a count, not a decision. The general meeting adopts the amendment.

## Demo C: technical assurance

1. Architecture: the project references enforce the dependency rule, so breaking it is a compile error (§6.2).
2. Ledger: a declared payment is kept apart from a verified one, and a deleted record stays with the name of
   the person who deleted it (DC-14, §9.4.3).
3. Tests: run the quorum and amendment rules live, then show the last full result:
   `dotnet test GHCAA.Tests/GHCAA.Tests.csproj --filter "TestCategory=DC-11|TestCategory=DC-13"`. On 2027-01-01 the backend had
   2,548 passed and 1 skipped, the web client 1,326 passed and the mobile app 473 passed.
4. Security: show the refused POST from Demo B, then Table 8.2.
5. Limits: open §12.10 and name them before the examiners do.

## Likely questions

### Contribution and method

**What is new here?**
Three things (§1.9 and §13.1, on contributions): a way to encode a constitution using five classes of
constraint, a platform that takes payments without holding gateway credentials (§8.7), and requirements with
an architecture that one maintainer can run with no budget. I claim no novelty for the engineering itself.

**Is this research, or a software project?**
It is Design Science Research. The artefact is built to answer four research questions, and §12.6 answers
them with the evidence and its limits.

**Does the method apply to other associations?**
The method transfers. The cost figure does not (§13.2). It has been tried on one constitution only.

**Did you review the ethics?**
There was no formal ethics review. Permission and consent were verbal and were not documented (§4.8, on
ethics). Participants are named by office only.

**You built it and you judged it. Who else checked the work?**
Two outside checks were made (§4.9, on the limits of the method). An officer of the Association went
through the modules with me in the formal technical review on 3 July 2026. The Law Secretary read the
requirements against the constitution and found two clauses I had read wrongly (§3.8, on requirements
validation). Every other judgement is mine, and the book says so.

**How much of this is AI or older code?**
The Declaration discloses both. I wrote the platform as sole maintainer, with AI-assisted tools and with
code reused from my earlier projects. The effort estimate takes off 14% for reuse, which was measured, and
30% for tooling, which is my judgement (§11.5, on effort). Tool use was not logged, so I give no share of the code.

**Did Spec Kit specifications drive the build?**
No. I adopted Spec Kit on 21 September 2026, after most of the platform existed. The domain specs describe the
code and found seven defects, all fixed (§3.9).

### Governance and elections

**Is this a secure e-voting system?**
No, and the book does not claim it. The platform runs the ballot steps the Election Commission directs. The
Commission keeps authority over the conduct and the result.

**Why not let the software adopt an amendment that reaches two thirds?**
Adoption belongs to the general meeting. The software reports the count and stops there.

**Can one administrator misuse the system?**
Purging election data always needs two people. For other sensitive election actions it depends on a setting,
and a SuperAdmin can act alone if another setting allows it. That is a limit, not a guarantee.

**Every Must requirement has a tagged test. Does that prove the system works?**
No. All 38 have a tagged test (§12.2), which shows the rule was exercised. It does not show that the system
is effective in real use. Only eight of the sixteen constitutional constraints have a tagged test.

### Technology and security

**Why not microservices?**
Independent deployment and scaling do not help one maintainer with one small container (§6.2).

**Do your tests run on PostgreSQL?**
Not in the pipeline. Backend tests use the in-memory provider and SQLite, so a query can pass there and fail
on PostgreSQL. This is a stated threat to validity (§9.4.2 and §12.9).

**Was there an independent security audit?**
No, and no penetration test. I assessed the system myself against OWASP ASVS 4.0.3. Of the fourteen
chapters in Table 8.2, six are met, three are partial and five were not assessed.

**Does it comply with data protection law?**
I do not claim that. §8.9 compares the design with the law and names the gaps. The time of consent is stored
but not the version of the wording, and there is no way to erase a member's data. The law passages rest on
secondary sources.

**Can the data be recovered?**
A restore drill on 31 December 2026 restored 95 tables and 7,811 rows in 1.9 seconds on a local machine
(§10.5). No daily backup is scheduled yet.

**What would you fix first?**
The daily backup. The other three debts are alerting, scanning the Dart code, the container and the running
system, and moving caches out of the process (§13.4). Outside that list, FluentValidation validators never
run, so the platform relies on DataAnnotations (§3.9).

### Evaluation that was not done

Give the reason in one sentence, then say what the book claims instead. Do not offer an estimate.

| Missing | Answer |
| --- | --- |
| Performance | The attempt on 21 December 2026 was stopped by the host's bot challenge (status 429), so no response time was recorded and none is claimed (§9.9) |
| Usability (SUS) | No session was held, so there is no score. An axe-core scan on 22 December 2026 covered 15 public pages, found faults on 4, and found none after the fixes. That checks accessibility, not usability (§9.10) |
| User acceptance | No session was held with the Association, so acceptance is not claimed (§9.11) |

**Then how do you know it is useful?**
I do not know that yet. The evidence shows the rules can be encoded and tested. Usefulness to members needs
the sessions above, which §13.4 lists as future work.

## After the demo

- [ ] Run `scripts\clean-election-test-data.bat` to remove election test data and restore the accounts.
- [ ] An accepted FR-35 proposal stays in the local database, because no route deletes one. It is inactive and
      does not show in the public history. Use a new version name next time.
- [ ] Stop the stack with `.\GHCAA.Tools\stop-app.ps1`.
