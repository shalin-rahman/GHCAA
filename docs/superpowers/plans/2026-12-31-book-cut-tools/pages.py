import re,glob,os
try:
    import fitz
except ImportError:
    fitz=None
for n in ("","-9.5pt","-10.5pt"):
    f=f"GHCAA-Documentation-Book{n}.pdf"
    if fitz:
        d=fitz.open(f); toc=[(t,p) for l,t,p in d.get_toc() if l==1]
        starts=[]
        for i,pg in enumerate(d):
            for b in pg.get_text("dict")["blocks"]:
                for l in b.get("lines",[]):
                    t="".join(s["text"] for s in l["spans"]).strip()
                    if re.match(r"(Chapter \d+\b|CHAPTER \d+\b|References$|REFERENCES$)",t) and l["spans"][0]["size"]>10.4: starts.append((t[:30],i+1))
        print(n or "main",len(d),"pages",d[0].rect,"\n toc",toc[:22],"\n",starts[:40])
    else:
        from pypdf import PdfReader
        r=PdfReader(f); print(n or "main",len(r.pages),[(o.title,r.get_destination_page_number(o)+1) for o in r.outline if not isinstance(o,list)])
tot=0
for f in sorted(glob.glob("[0-9]*.md")):
    t=open(f,encoding="utf-8").read(); mer=t.count("```mermaid"); body=re.sub(r"```.*?```","",t,flags=re.S)
    tab=sum(1 for l in body.splitlines() if l.startswith("|")); prose=len(" ".join(l for l in body.splitlines() if not l.startswith("|")).split())
    tw=len(" ".join(l for l in body.splitlines() if l.startswith("|")).split()); tot+=prose+tw
    print(f"{f:32} prose {prose:6} table words {tw:5} diagrams {mer}")
print("words",tot)
