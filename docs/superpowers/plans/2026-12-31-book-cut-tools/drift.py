import sys,glob,os
sys.path.insert(0,"docs/book/build")
import lint
c=lint.structure_counts();print(c)
ps=sorted(glob.glob("docs/book/[0-9]*.md"))+["docs/DOCUMENTATION_BOOK_OUTLINE.md"]
for p,l,m in lint.structure_totals(ps): print(os.path.basename(p),l,m)
