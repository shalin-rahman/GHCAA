import re
for n in ("01-introduction","02-literature-review","03-requirements","04-methodology","05-system-analysis","06-architecture","07-implementation","08-security","11-project-management"):
    t=open(n+".md",encoding="utf-8").read(); parts=re.split(r"(?m)^## (.+)$",t); print("#",n)
    for h,b in zip(parts[1::2],parts[2::2]):
        d=b.count("```mermaid"); b=re.sub(r"```.*?```","",b,flags=re.S); print(f"  {len(b.split()):5}w {d}d {h[:75]}")
