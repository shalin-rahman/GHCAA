import re,sys
from docx import Document
from docx.shared import Pt,Cm,RGBColor
from docx.enum.section import WD_ORIENT
from docx.oxml.ns import qn
from docx.oxml import OxmlElement
S=sys.argv[1]+"/"
def parse(f):
    out=[["Opening",[]]]; buf=[]
    def flush():
        if buf: out[-1][1].append(("p"," ".join(buf))); buf.clear()
    for l in open(S+f,encoding="utf-8").read().split("\n"):
        if re.match(r"## ",l): flush(); out.append([l[3:],[]])
        elif l.startswith("# "): flush()
        elif l.startswith("### "): flush(); out[-1][1].append(("h",l[4:]))
        elif l.startswith("|"):
            flush()
            if re.match(r"\|[-| ]+\|$",l): continue
            r=[c.strip() for c in l.strip("|").split("|")]
            if out[-1][1] and out[-1][1][-1][0]=="t": out[-1][1][-1][1].append(r)
            else: out[-1][1].append(("t",[r]))
        elif not l.strip(): flush()
        else: buf.append(l.strip())
    flush(); return out
def words(b): return sum(len(x.split()) if k!="t" else sum(len(c.split()) for r in x for c in r) for k,x in b)
old,new=parse("07-old.md"),parse("07-new.md")
assert [o[0] for o in old]==[n[0] for n in new],([o[0] for o in old],[n[0] for n in new])
CUT={
"Opening":["The remark about when listings appear."],
"7.1":["Settings that show the nullable switch in each project file (kept in 7.3).","Repeated wording on the missing ESLint set-up (kept in 7.3)."],
"7.2":["The argument for each small project's file and line count; the figures stay in Table 7.1.","The commands used to count files."],
"7.3":["Indent, encoding and quote settings of the web client."],
"7.4":["The command used to count tables.","File and line counts already in Table 7.1."],
"7.5":["The fields written in each message log row, and how a missing number, a refusal or an exception is logged."],
"7.6":["The command used to count endpoints.","The three controllers' names and duties; they are still said to follow the same shape."],
"7.7":["Line counts already in Table 7.1; the count of standalone declarations.","The public archive and scholarship pages as a cause of growth.","The link between the shared stylesheet and the style-scoping faults.","File paths, and the example caller of the real-time service."],
"7.8":["The comparison with a short-lived token as the rejected alternative."],
"7.9":["The retry when two codes collide.","That a revoked or expired code is reported as not valid, and that a failed lookup says nothing more."],
"7.10":["The list of screens that follow the active version."],
"7.11":["Library versions and purposes in the text; they are in Table 7.2.","Class and folder names of the removed MySQL support."],
"7.12":["The names of the release, backup and remote-only branches.","The second description of the workflows, already in 7.1."],
"7.13":["Line numbers, test names, the code of the transaction call and the note that the file was still being edited."],
"7.14":["Class names, and technical details of the two old seed faults (the cause and the effect stay).","The note that the name-checking script stays a warning until a build with the sample pack is proven clean.","The paragraph on file names with hyphens and underscores (see the corrections)."],
"7.15":["Sentences that repeated 7.8, 7.13 and 7.14."],
"Figures and Tables":["The list of project files that hold the full package lists."]}
FIX=[
("7.1","`sync:docs` was listed as a step of the web build.","It is not in the build script. Five steps are listed now."),
("7.1, 7.12","Four workflows.","There are eight. Four build, test or deploy."),
("7.2","Table 7.1 figures of 23 December.","Counted again on 31 December."),
("7.3, 7.15","Nullable types on in three backend layers.","On in all four."),
("7.3","Nothing was said about C# formatting.","Both backend workflows check it."),
("7.4","The migration history is a single file.","It is one baseline and 43 later migrations."),
("7.4, 7.11","SQLite for tests and local development; Dapper for some read paths.","SQLite is used by tests only. Dapper is used by the export tool only."),
("7.5","62 interfaces, 59 with a class.","64, each with a class."),
("7.5","The scholarship review query is built without a join to the applicant; the double-payment guard is the one in 7.8.","The review data leaves out the applicant's identity. The award has its own check."),
("7.5","The archive page reuses the profile packs' layout.","Nothing in the code supports this. Removed."),
("7.6","436 endpoints.","440 on 31 December."),
("7.8","The stamp check reads the database on every request, and no unit test covers it.","The stamp is held for 30 seconds, and unit tests cover the check."),
("7.8","Step-up guards 15 actions on six controllers.","75 actions in twelve controllers."),
("7.11","26 NuGet packages, 13 web and about 51 mobile dependencies.","25, 14, and 39 with 7 more for development."),
("7.13","A failed notification could leave a member saved with no one-time password.","The code shows the opposite: a slow call could make the save fail and lose the registration."),
("7.14","A file-name matching fix, with tests that check foreign keys in the packs.","The code does not contain that fix. The tests check field names and leftover placeholder paths."),
("7.14","The 631 real alumni records are in eight migrations.","They are in one, the baseline. The limitation itself stays."),
("Table 7.2","PostgreSQL provider 9.0.4 and SQLite provider 9.0.20.","11.0.0 and 11.0.1. Dapper now has a row."),
]
d=Document(); s=d.sections[0]; s.orientation=WD_ORIENT.LANDSCAPE
s.page_width,s.page_height=Cm(29.7),Cm(21)
for m in("left_margin","right_margin","top_margin","bottom_margin"): setattr(s,m,Cm(1.8))
W=26.1
n=d.styles["Normal"]; n.font.name="Calibri"; n.font.size=Pt(11); n.paragraph_format.space_after=Pt(5)
for k,z in((1,17),(2,13)):
    h=d.styles[f"Heading {k}"]; h.font.size=Pt(z); h.font.name="Calibri"; h.font.color.rgb=RGBColor(0,0,0)
    h.element.rPr.rFonts.set(qn("w:asciiTheme"),"") if False else None
def runs(p,t,size=None,bold=False):
    for part in re.split(r"(\*\*.+?\*\*)",t):
        b=part.startswith("**"); r=p.add_run(part.strip("*").replace("`","") if b else part.replace("`","")); r.bold=b or bold
        if size: r.font.size=Pt(size)
def shade(c,col):
    e=OxmlElement("w:shd"); e.set(qn("w:val"),"clear"); e.set(qn("w:fill"),col); c._tc.get_or_add_tcPr().append(e)
def head(row):
    e=OxmlElement("w:tblHeader"); e.set(qn("w:val"),"true"); row._tr.get_or_add_trPr().append(e)
def nosplit(row):
    row._tr.get_or_add_trPr().append(OxmlElement("w:cantSplit"))
def table(rows,ws,parent=d,size=11):
    t=parent.add_table(rows=0,cols=len(ws)); t.style="Table Grid"; t.autofit=False
    for i,r in enumerate(rows):
        row=t.add_row(); nosplit(row)
        for c,x,w in zip(row.cells,r,ws):
            c.width=Cm(w); p=c.paragraphs[0]; p.paragraph_format.space_after=Pt(2); runs(p,x,size,i==0)
            if i==0: shade(c,"E7E7E7")
        if i==0: head(row)
    return t
def fill(c,blocks,w):
    first=True
    for k,x in blocks:
        if k=="t":
            t=c.add_table(rows=0,cols=len(x[0])); t.style="Table Grid"; t.autofit=False
            ws=[w*.56,w*.17,w*.27] if len(x[0])==3 else [w*.32,w*.15,w*.3,w*.23]
            for i,r in enumerate(x):
                row=t.add_row(); nosplit(row)
                for cc,y,z in zip(row.cells,r,ws): cc.width=Cm(z); cc.paragraphs[0].paragraph_format.space_after=Pt(0); runs(cc.paragraphs[0],y,9.5,i==0)
            c.add_paragraph(); continue
        p=c.paragraphs[0] if first else c.add_paragraph(); first=False
        runs(p,x,None,k=="h")
ow,nw=sum(words(b)for _,b in old),sum(words(b)for _,b in new)
d.add_heading("Chapter 7: old and new text",1)
runs(d.add_paragraph(),f"The chapter goes from {ow:,} to {nw:,} words, and from 8 to 5 printed pages in Word at 11pt with 1.15 line spacing. All 15 sections and both tables stay. The full old and new text is side by side after the two lists.")
d.add_heading("What was cut",2)
rows=[("Section","Words before","Words after","Left out")]
for (t,ob),(_,nb) in zip(old,new):
    key=t if t in CUT else t.split()[0]; rows.append((t,str(words(ob)),str(words(nb))," ".join(CUT[key])))
table(rows,[7.6,2.4,2.4,W-12.4])
d.add_paragraph(); d.add_heading("What was corrected",2)
runs(d.add_paragraph(),"These statements did not match the source code on 31 December 2026, so they were changed and not only shortened.")
table([("Where","Old text said","New text says")]+FIX,[2.9,10.6,W-13.5])
d.add_page_break(); d.add_heading("Old and new text",1)
for (t,ob),(_,nb) in zip(old,new):
    d.add_heading(t,2); h=W/2
    tb=d.add_table(rows=2,cols=2); tb.style="Table Grid"; tb.autofit=False
    for c,x in zip(tb.rows[0].cells,(f"Old ({words(ob)} words)",f"New ({words(nb)} words)")):
        c.width=Cm(h); runs(c.paragraphs[0],x,None,True); c.paragraphs[0].paragraph_format.keep_with_next=True; shade(c,"E7E7E7")
    head(tb.rows[0])
    for c,b in zip(tb.rows[1].cells,(ob,nb)): c.width=Cm(h); fill(c,b,h-.6)
d.save(S+"Chapter-7-old-and-new.docx"); print(ow,nw)
