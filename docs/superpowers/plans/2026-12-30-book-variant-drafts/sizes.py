import sys,collections
try:
    import fitz
except ImportError:
    print("no fitz"); sys.exit()
d=fitz.open(sys.argv[1]);c=collections.Counter();ex={}
for i,p in enumerate(d):
    for b in p.get_text("dict")["blocks"]:
        for l in b.get("lines",[]):
            for s in l["spans"]:
                k=(round(s["size"],1),s["font"].split("+")[-1]);c[k]+=len(s["text"]);ex.setdefault(k,(i+1,s["text"][:50]))
for k,n in c.most_common(22):print(k,n,ascii(ex[k]))
