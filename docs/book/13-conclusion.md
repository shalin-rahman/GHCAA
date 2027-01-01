# Chapter 13 — Conclusion

## 13.1 Summary of the Work and its Contributions

This project set out to give one alumni association a platform that follows its own constitution.
The requirements were taken from the governing documents and from the office holders. The design
keeps the rules behind one API that a web client and a mobile client share. The system
was built, tested at three of its four planned levels and deployed to a shared test environment. Section 12.6 answers the research questions.

Section 1.9 claims three contributions. The first is the method for encoding a constitution, whose five-class
scheme (§3.7) separates the nine rules software can decide from the seven that need a person. The second is the
account of a platform run without gateway credentials (§8.7). The third is the requirements of an association
with one maintainer and no licence budget, with the architecture that answers them (Chapter 6). The work also
records the five evaluation commitments that were reduced or not run (§4.5).

## 13.2 Practical Implications for Similar Institutions

An association doing the same should start with its constitution, not with software.
Sorting the rules into what a program can decide and what an office must decide costs little and
shows early where the hard parts are. It should also count the person before the hosting. The large cost is someone who can maintain the code (§12.9). An institution without
one would be better served by a general product and a paper election.

One recommendation is for this Association. It should add a written line on research use to its registration form.
The tick box there records consent to processing for membership, and Section 4.8 found no
written consent to being studied.

## 13.3 Lessons Learned

On the technical side, the choices that paid off were the dull ones: one deployment, one database
and rules kept in the service layer. The choices that cost time were those that tied the system to
a single instance, as Section 10.1 describes.
On method, checking the code against a written rules catalogue found faults that tests written from the same
misunderstanding would have missed. Reviews and tests found different kinds of fault, and I needed both. I also
promised more evaluation than one person could deliver.
On the organisational side, office holders change every term. A system that depends on what one
office holder remembers will fail at the next election.

## 13.4 Future Work

The nearest open items finish existing workflows: opening an amendment proposal, its vote count and the
quorum work through the API and still need a screen (§12.2).

Four debts stand out, in the order I would pay them. A daily scheduled backup of the database comes
first, before members use the system, because without it one failure can lose the Association's records. Alerting comes second.
Scanning the Dart code, the container image and the running system comes third (§10.2.2). Moving the caches out of the process comes last, because one instance is enough here.

Two questions follow. The first is whether the five-class scheme holds for another
institution's constitution, which needs a second case. The second is what the missing evaluations
would show: a real load test, an independent security audit and a usability study with a control
condition.

## 13.5 Concluding Remarks

A constitution is a set of promises about who may decide what. Software can keep some of them
better than paper can, and others not at all. Most of the work here was in finding out which was which.
