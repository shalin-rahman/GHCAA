import re,zipfile,glob
import fitz
for f in sorted(glob.glob('docs/book/GHCAA-Documentation-Book*.*')):
    n=''
    if f.endswith('.pdf'):
        d=fitz.open(f); t=' '.join(p.get_text() for p in d); n=f'{len(d)}p'
    elif f.endswith('.docx'):
        t=re.sub(r'<[^>]+>','',re.sub(r'</w:p>',' ',zipfile.ZipFile(f).read('word/document.xml').decode()))
    else: t=re.sub(r'<[^>]+>','',open(f,encoding='utf-8').read())
    t=re.sub(r'\s+',' ',t)
    print(f,n,{k:len(re.findall(k,t,re.I)) for k in ['one hundred and one','1,306','eighty-eight work','ninety-eight work','1,304','one hundred work']}, re.findall(r'.{25}\b101\b.{20}',t)[:3])
