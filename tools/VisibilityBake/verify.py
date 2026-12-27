from pathlib import Path
"""Check all visibility pages and optionally sample rays against the input polygons."""
import zlib,struct,io,math
class Table:
 def __init__(self,src):
  self.src=src
  f=io.BytesIO(src.read_bytes())
  magic,self.layout,self.count,self.width,self.step,n=struct.unpack('<iQ4i',f.read(28))
  assert magic==0x50565331
  self.stride=(self.count+7)//8
  self.y=struct.unpack('<%df'%n,f.read(4*n));assert all(l<r for l,r in zip(self.y,self.y[1:]))
  self.boxes=list(struct.iter_unpack('<6f',f.read(24*self.count)))
  self.pages=[]
  for i in range(self.width**2*(n-1)//8):
   size=struct.unpack('<i',f.read(4))[0]
   self.pages.append(f.read(size))
  assert not f.read(1)
 def page(self,offset):
  raw=zlib.decompress(self.pages[offset],-15);assert len(raw)==8*self.stride
  bits=0
  for i in range(0,len(raw),self.stride):
   bits^=int.from_bytes(raw[i:i+self.stride],'little')
   assert bits.bit_length()<=self.count
   yield bits
 def index(self,x,y,z):
  layer=next(i for i,(l,r) in enumerate(zip(self.y,self.y[1:])) if l<=y<r)
  x=math.floor(x/self.step)+self.width//2;z=math.floor(z/self.step)+self.width//2
  assert 0<=z<self.width and 0<=x<self.width
  return (layer*self.width+z)*self.width+x
 def mask(self,x,y,z):
  i=self.index(x,y,z);return list(self.page(i//8))[i%8]

def validate_rays(grid, raw, count=1024):
 import random
 table=Table(grid)
 buf=raw.read_bytes();m,n=struct.unpack_from('<ii',buf)
 assert n==table.count and len(buf)==8+125*m+28*n
 rs=random.Random(131)
 faces=[]
 for f in struct.iter_unpack('<7f?24f',buf[8:8+125*m]):
  edges=[f[j:j+6] for j in range(8,32 if f[7] else 26,6)]
  nx,ny,nz,x,y,z=f[:6]
  faces.append((nx,ny,nz,nx*x+ny*y+nz*z,edges))
 def blocked(p,q):
  a,b,c=p;v,w,u=q[0]-a,q[1]-b,q[2]-c
  for nx,ny,nz,d,edges in faces:
   det=nx*v+ny*w+nz*u
   if abs(det)<1e-8:continue
   t=(d-nx*a-ny*b-nz*c)/det
   if not 0<t<1:continue
   x,y,z=a+t*v,b+t*w,c+t*u
   for px,py,pz,ex,ey,ez in edges:
    if (x-px)*ex+(y-py)*ey+(z-pz)*ez < -.0001:break
   else:return True
  return False
 rays=0
 for cell in rs.sample(range(len(table.pages)*8),count):
  bits=list(table.page(cell//8))[cell%8]
  if not bits:continue
  # Ray between random extreme corners, checked against original polygons only.
  side=lambda:rs.choice((-1,1))
  y=cell//(table.width**2)
  x=(cell%table.width-table.width//2+.5)*table.step
  z=(cell//table.width%table.width-table.width//2+.5)*table.step
  eye=(x+side()*.5*table.step,table.y[rs.choice((y,y+1))],z+side()*.5*table.step)
  idx=rs.randrange(table.count)
  tail=bits>>idx
  if not tail:tail=bits;idx=0
  idx+=(tail&-tail).bit_length()-1
  box=table.boxes[idx];target=tuple(box[i]+side()*box[i+3] for i in range(3))
  assert blocked(eye,target),(cell,idx,eye,target)
  rays+=1
 print(f'{rays} corner rays intercepted by source polygons')

def verify(grid):
 table=Table(grid)
 bands=[[]for _ in range(len(table.y)-1)]
 for i in range(len(table.pages)):
  for k,bits in enumerate(table.page(i)):
   cell=i*8+k; y=cell//table.width**2
   x=(cell%table.width-table.width//2+.5)*table.step
   z=(cell//table.width%table.width-table.width//2+.5)*table.step
   assert table.index(x,(table.y[y]+table.y[y+1])*.5,z)==cell
   bands[y].append(bits.bit_count())
 assert len(table.pages)*8==sum(map(len,bands))
 print(f'{len(table.pages)} pages, {sum(map(len,bands))} cells, {table.count} slots, geometry {table.layout:016x}')
 for i,b in enumerate(bands):
  print(round(table.y[i],3),round(table.y[i+1],3),min(b),round(sum(b)/len(b),1),max(b))
if __name__=='__main__':
 import sys
 path=Path(sys.argv[1]) if len(sys.argv)>1 else Path(__file__).resolve().parents[2]/'Data/cells131.bin'
 verify(path)
 if len(sys.argv)>2:validate_rays(path,Path(sys.argv[2]))
