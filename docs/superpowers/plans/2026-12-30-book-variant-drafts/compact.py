import sys,os,shutil,subprocess,re
S=os.path.dirname(os.path.abspath(__file__)); size=sys.argv[1]
root=os.path.join(S,"c"+size); docs=os.path.join(root,"docs"); book=docs+"/book"
if os.path.exists(root): shutil.rmtree(root)
shutil.copytree(os.path.join(S,"v"+size,"docs"),docs,ignore=shutil.ignore_patterns("*.pdf","*.html","*.docx","__pycache__"))
def sub(name,pairs):
    p=book+"/build/"+name; t=open(p,"rb").read()
    for o,n in pairs:
        o,n=o.encode(),n.encode(); assert o in t,(name,o); t=t.replace(o,n)
    open(p,"wb").write(t)
sub("ieee-print.css",[("margin: 18mm 17mm 20mm 17mm","margin: 15mm 15mm 17mm 15mm"),("--lead: 1.22","--lead: 1.14"),("--table: 9pt","--table: 7.5pt")])
open(book+"/build/ieee-print.css","ab").write(b"""
code, kbd, samp, pre { font-size: 0.86em; }
table code { font-size: 0.92em; }
table { line-height: 1.08; }
table tbody td { padding: 0.25mm 1.3mm; }
table thead th { padding: 0.5mm 1.3mm; }
p { margin-bottom: 0.42em; }
ul, ol { margin-bottom: 0.45em; }
li { margin-bottom: 0.1em; }
h1 { margin-bottom: 0.8em; font-size: 14pt; }
h2 { margin-top: 0.8em; margin-bottom: 0.3em; }
h3, h4 { font-size: 10.5pt; margin-top: 0.7em; margin-bottom: 0.25em; }
figure.tbl, figure.fig { margin: 0.55em 0 0.6em; }
figure.tbl > figcaption { margin-bottom: 0.25em; }
figure.fig > figcaption, figure .note { font-size: 8pt; }
figure.fig .shot img { width: 100mm; }
#tbl-3-2 th, #tbl-4-2 th, #tbl-3-2 td:nth-child(-n+3), #tbl-4-2 td:nth-child(-n+4) { overflow-wrap: normal; }
#tbl-3-2 td code, #tbl-4-2 td code { white-space: normal; overflow-wrap: anywhere; }
""")
sub("devtools.py",[("margins_mm=(18, 17, 20, 17)","margins_mm=(15, 15, 17, 15)")])
sub("build.py",[("const MAX_ENLARGE = 1.0;","const MAX_ENLARGE = 0.72;"),('"".join("<td>%s</td>" % inline(c) for c in row)','"".join(("<td style=\\"white-space:nowrap\\">%s</td>" if re.match(r"^[A-Z]{1,5}-[A-Za-z0-9]{1,4}$", c) else "<td>%s</td>") % inline(c) for c in row)')])
sub("export_docx.py",[
 ("section.top_margin = Mm(20)","section.top_margin = Mm(15)"),("section.bottom_margin = Mm(22)","section.bottom_margin = Mm(17)"),
 ("section.left_margin = Mm(18)","section.left_margin = Mm(15)"),("section.right_margin = Mm(18)","section.right_margin = Mm(15)"),
 ("line_spacing = 1.42","line_spacing = 1.0"),("space_after = Pt(6.8)","space_after = Pt(4)"),
 ("1: (15, True, False, None, Pt(21))","1: (14, True, False, Pt(0), Pt(10))"),
 ("Pt(18.4), Pt(5.75)","Pt(9), Pt(3)"),("3: (11, True, True, Pt(13.2), Pt(5.5))","3: (10.5, True, True, Pt(7), Pt(2.5))"),
 ("4: (11, False, True, Pt(11), Pt(5.5))","4: (10.5, False, True, Pt(6), Pt(2.5))"),
 ("9.0 if landscape else 6.3","7.05 if landscape else 6.85"),
 ("            add_inline(cell.paragraphs[0], text)\n","            add_inline(cell.paragraphs[0], text)\n            compact_cell(cell)\n") if b"text)\r\n" not in open(book+"/build/export_docx.py","rb").read() else
 ("            add_inline(cell.paragraphs[0], text)\r\n","            add_inline(cell.paragraphs[0], text)\r\n            compact_cell(cell)\r\n"),
 ("def add_table(document, rows):","def compact_cell(cell):\n    p = cell.paragraphs[0]\n    p.paragraph_format.space_after = Pt(0)\n    p.alignment = WD_ALIGN_PARAGRAPH.LEFT\n    for run in p.runs:\n        run.font.size = Pt(7.5)\n\n\ndef add_table(document, rows):")])

p=book+"/build/export_docx.py"; x=open(p,"rb").read().decode("utf-8"); nl="\r\n" if "\r\n" in x else "\n"; x=x.replace("\r\n","\n")
fit="""def fit_columns(table, rows, total=180.0):
    plain = [[re.sub(r"[`*]", "", c) for c in r] for r in rows]
    cols = [[r[i] for r in plain if i < len(r)] for i in range(len(table.columns))]
    low = [min(40.0, 5.5 + 1.5 * max(len(w) for c in col for w in (c.split() or [""]))) for col in cols]
    if sum(low) > total:
        low = [w * total / sum(low) for w in low]
    want = [max(l, 5.5 + 1.35 * max(len(c) for c in col)) for l, col in zip(low, cols)]
    extra = [(w - l) ** 0.7 for w, l in zip(want, low)]
    if sum(extra) == 0:
        extra = [1.0] * len(low)
    spare = total - sum(low)
    widths = [l + spare * e / sum(extra) for l, e in zip(low, extra)]
    table.autofit = False
    for column, width in zip(table.columns, widths):
        column.width = Mm(width)
    for index, row in enumerate(table.rows):
        props = row._tr.get_or_add_trPr()
        props.append(OxmlElement("w:cantSplit"))
        if index == 0:
            props.append(OxmlElement("w:tblHeader"))
        for cell, width in zip(row.cells, widths):
            cell.width = Mm(width)


def add_table(document, rows):"""
a="def add_table(document, rows):"; assert x.count(a)==1; x=x.replace(a,fit)
b="            compact_cell(cell)\n\n\nclass DocxBuilder"; assert x.count(b)==1,"tail"
x=x.replace(b,"            compact_cell(cell)\n    fit_columns(table, ([head] if head else []) + body)\n    gap = document.add_paragraph()\n    gap.paragraph_format.space_after = Pt(0)\n    gap.paragraph_format.line_spacing = Pt(5)\n\n\nclass DocxBuilder")
open(p,"wb").write(x.replace("\n",nl).encode("utf-8"))
env=dict(os.environ,PYTHONIOENCODING="utf-8")
def run(*a):
    r=subprocess.run([sys.executable]+list(a),stdin=subprocess.DEVNULL,capture_output=True,text=True,encoding="utf-8",env=env)
    print("[%s]"%size,(r.stdout+r.stderr)[-2600:],flush=True)
run(book+"/build/build.py","--pdf","--no-lint"); run(book+"/build/export_docx.py")
