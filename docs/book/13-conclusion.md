# Chapter 13 — Conclusion

## 13.1 Summary of the Work and its Contributions

This project set out to give one alumni association a platform that follows its own constitution.
The requirements were taken from the governing documents and from the office holders. The design
keeps the rules behind one API that a web client and a mobile client share. The system
was built, tested at three of its four planned levels and deployed to a shared test environment. Section 12.6 answers the research questions.

The work offers three things. The first is the system itself, which holds the Association's roll, dues
and constitution in one place. The second is the five-class scheme of Section 3.7, domain constraints, which
separates the nine rules software can decide from the seven that need a person. The third is a plain
record of what a single maintainer could and could not do, including the five evaluation commitments reduced
or not run (§4.5, the evaluation strategy).

## 13.2 Practical Implications for Similar Institutions

An association doing the same should start with its constitution, not with software.
Sorting the rules into what a program can decide and what an office must decide costs little and
shows early where the hard parts are. It should also count the person before the hosting. The large cost is someone who can maintain the code (§12.9, on threats to validity). An institution without
one would be better served by a general product and a paper election.

One recommendation is for this Association. It should add a written line on research use to its registration form.
The tick box there records consent to processing for membership, and Section 4.8, on research ethics, found no
written consent to being studied.

## 13.3 Lessons Learned

On the technical side, the choices that paid off were the dull ones: one deployment, one database
and rules kept in the service layer. The choices that cost time were those that tied the system to
a single instance, as Section 10.1, deployment architecture, environments and containers, describes.
On method, writing the rules catalogue before the code found faults that tests written from the same
misunderstanding would have missed. Reviews and tests found different kinds of fault, and I needed both. I also
promised more evaluation than one person could deliver, as Section 4.5, the evaluation strategy, says.
On the organisational side, office holders change every term. A system that depends on what one
office holder remembers will fail at the next election.

## 13.4 Future Work

### 13.4.1 Near-term functional roadmap

The nearest open items finish workflows that already exist and do not add new ones.

### 13.4.2 Technical debt and reengineering priorities

Four debts stand out, in the order I would pay them. A daily scheduled backup of the database comes
first, before members use the system, because without it one failure can lose the Association's records. Alerting comes second.
Scanning the Dart code, the container image and the running system comes third, because only the other parts are scanned today (§10.2.2, security in the pipeline). Moving the caches out of the process comes last, because one instance is enough here.

### 13.4.3 Research directions opened by this work

Two questions follow. The first is whether the five-class scheme holds for another
institution's constitution, which needs a second case. The second is what the missing evaluations
would show: a real load test, an independent security audit and a usability study with a control
condition would each test a claim this dissertation could only state.

## 13.5 Concluding Remarks

A constitution is a set of promises about who may decide what. Software can keep some of them
better than paper can, and others not at all. Most of the work here was in finding out which was which.
