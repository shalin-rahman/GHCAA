import re,io
P='docs/book/03-requirements.md'
L=open(P,encoding='utf8').read().split('\n')
def sect(start,end):
    a=next(i for i,l in enumerate(L) if l.startswith(start)); b=next(i for i,l in enumerate(L) if i>a and l.startswith(end)); return L[a+1:b]
def tab(ls): return [l for l in ls if l.startswith('|')]
out=['# Appendix A — Requirement Tables','',
"This appendix holds the requirements that Chapter 3 specifies. The Source and Pri columns use the",
"codes of §3.3, on the requirements specification: D document analysis, I interview, O observation, C competitor analysis and R a",
"dated request, then M must, S should and C could.",'']
for n in range(1,10):
    end='### 3.3.%d'%(n+1) if n<9 else '## 3.4'
    h=next(l for l in L if l.startswith('### 3.3.%d '%n)).split(' ',2)[2]
    t=tab(sect('### 3.3.%d '%n,end))
    ids=[r.split('|')[1].strip() for r in t[2:]]; print(n,h,ids)
    out+=['## A.%d %s'%(n,h),'']+t+['']
s=sect('## 3.4','## 3.5'); q=next(i for i,l in enumerate(s) if l.startswith('| ID | NFR |'))
out+=['## A.10 Non-Functional Requirements','','The groups are the characteristics of ISO/IEC 25010:2011 [6], with the FURPS+ category in brackets [20].','']
nf=[]
for l in s[:q]:
    if l.startswith('|'): nf.append(l)
    elif re.match(r'\*\*.+\*\* \*\(',l): nf+=['',l,'']
n_=[r.split('|')[1].strip() for r in nf if r.startswith('| NFR')]; print(len(n_),n_)
out+=nf[1:]+['','## A.11 Quality-Attribute Scenarios','','Each scenario has the six parts of Bass, Clements and Kazman [13].','']+tab(s[q:])+['']
def cap(n,e): return tab(sect('### Table 3.%d '%n,e))
out+=['## A.12 Use-Case Descriptions','','These are the four highest-value cases of Figure 3.1.','']+cap(1,'### Table 3.2')+['']
out+=['## A.13 Specification Defects Found by the Formal Technical Review','','The log identifiers are those of the review described in §3.8, on requirements validation.','']+cap(4,'### Table 3.5')+['']
t=[l for l in L[next(i for i,l in enumerate(L) if l.startswith('### Table 3.5 ')):] if l.startswith('|')]
out+=['## A.14 As-Built Domain Specifications','','The counts were taken on 26 September 2026.','']+t+['']
out+=['# Appendix B — Traceability Matrix','',
"The rows are a representative extract. The first five columns are the author's reading of each",
"requirement and are kept by hand. The Test column is generated from the requirement tags on the tests,",
"and the book build fails when the two disagree.",'']+cap(2,'### Table 3.3')+['']
x='\n'.join(out); print(x.count('Table 3.4'),len(x.split()))
x=x.replace('Table 3.4','Appendix B')
io.open('docs/book/99-appendices.md','w',encoding='utf8',newline='\n').write(x)
for l in x.split('\n'):
    m=re.findall(r'(?:§|Table |Figure )[\d.]+',l)
    if m: print(l[:12],m)
