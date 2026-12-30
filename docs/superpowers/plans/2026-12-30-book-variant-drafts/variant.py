import sys,os,shutil,subprocess,re
S=os.path.dirname(os.path.abspath(__file__)); size=sys.argv[1]
root=os.path.join(S,"v"+size); docs=os.path.join(root,"docs"); book=os.path.join(docs,"book")
if not os.path.exists(book):
    shutil.copytree("docs/book",book,ignore=shutil.ignore_patterns("*.pdf","*.html","*.docx","__pycache__","_to_delete","sample_book"))
    shutil.copy("docs/DOCUMENTATION_BOOK_OUTLINE.md",docs)
def sub(path,pairs):
    b=open(path,"rb").read()
    for o,n in pairs:
        assert b.count(o)==1,(o,b.count(o)); b=b.replace(o,n)
    open(path,"wb").write(b)
z=size.encode()
sub(book+"/build/ieee-print.css",[(b"--body: 11.5pt",b"--body: "+z+b"pt"),(b"  font-size: 11.5pt;\r\n  break-inside",b"  font-size: "+z+b"pt;\r\n  break-inside")])
open(book+"/build/ieee-print.css","ab").write(b"\r\n#tbl-3-2 td, #tbl-3-2 th, #tbl-4-2 td, #tbl-4-2 th { overflow-wrap: anywhere; }\r\n")
sub(book+"/build/export_docx.py",[(b"normal.font.size = Pt(11.5)",b"normal.font.size = Pt("+z+b")"),(b"quote.font.size = Pt(11.5)",b"quote.font.size = Pt("+z+b")")])
env=dict(os.environ,PYTHONIOENCODING="utf-8")
def run(*a):
    r=subprocess.run([sys.executable]+list(a),stdin=subprocess.DEVNULL,capture_output=True,text=True,encoding="utf-8",env=env)
    print("[%s]"%size,(r.stdout+r.stderr)[-2600:],flush=True)
run(book+"/build/build.py","--pdf","--no-lint")
run(book+"/build/export_docx.py")
