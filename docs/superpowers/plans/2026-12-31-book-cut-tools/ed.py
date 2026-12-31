import io
B='C:/Users/HabiburRahmanShalin/workstation/shaleen/shalin/GHC/Application/GHCAA/docs/book/'
def rep(path,*pairs):
    p=path if ':' in path else B+path
    t=open(p,'rb').read().decode('utf8'); crlf='\r\n' in t
    t=t.replace('\r\n','\n'); bad=0
    for o,n in pairs:
        c=t.count(o)
        if c!=1: print('COUNT',c,path,repr(o[:90])); bad+=1; continue
        t=t.replace(o,n)
    if bad: print('NOT WRITTEN',path); return
    if crlf: t=t.replace('\n','\r\n')
    open(p,'wb').write(t.encode('utf8')); print('ok',path,len(pairs))
def sec(path,start,end,new):
    """Replace from the line starting `start` up to the line starting `end`."""
    p=B+path; t=open(p,'rb').read().decode('utf8'); assert '\r\n' not in t
    a=t.index('\n'+start)+1; b=t.index('\n'+end,a)+1
    old=t[a:b]; t=t[:a]+new.strip('\n')+'\n\n'+t[b:]
    open(p,'wb').write(t.encode('utf8')); print('sec',start,len(old.split()),'->',len(new.split()))
