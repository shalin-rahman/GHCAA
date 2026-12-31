import sys,fitz
from PIL import Image
pdf,out,a,b,cols,z=sys.argv[1],sys.argv[2],int(sys.argv[3]),int(sys.argv[4]),int(sys.argv[5]),float(sys.argv[6])
d=fitz.open(pdf); ims=[]
for i in range(a-1,min(b,len(d))):
    p=d[i].get_pixmap(matrix=fitz.Matrix(z,z)); ims.append(Image.frombytes('RGB',(p.width,p.height),p.samples))
w,h=max(i.width for i in ims)+8,max(i.height for i in ims)+8
rows=-(-len(ims)//cols); s=Image.new('RGB',(w*cols,h*rows),(90,90,90))
for k,i in enumerate(ims): s.paste(i,(k%cols*w+4,k//cols*h+4))
s.save(out); print(s.size)
