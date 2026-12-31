"""Собирает вид скамейки и лужи из картинок красного видения и пишет symphony_room_art
(формат как у symphony_icons, читает SpaPool.cs):

    python3 pack_room_art.py <папка _red_textures> <куда записать symphony_room_art> [папка, куда выгрузить PNG]

bench: холст в пропорциях скамейки игры (329x243), низ картинки на низу холста, верх ложа на высоте сиденья.
pool: полоса воды 16 x 4,44 клетки, 64 точки на клетку; гладь воды на SURF точек ниже верхнего края.
"""
import struct,io,sys,os,glob,random
import numpy as np
from PIL import Image,ImageDraw
D=sys.argv[1]
def pic(n):return Image.open(glob.glob(os.path.join(D,n+'__*.png'))[0]).convert('RGBA')
def tint(im,c,k):
  a=np.asarray(im).astype(np.float32);l=a[...,:3].mean(-1,keepdims=True)/255
  a[...,:3]=np.clip(l*1.3*np.array(c,np.float32),0,255);a[...,3]*=k
  return Image.fromarray(a.astype(np.uint8))
def put(b,im,x,y):b.alpha_composite(im,(max(0,x),max(0,y)),(max(0,-x),max(0,-y)))
I={}
S=1.5
b=Image.new('RGBA',(round(329*S),round(243*S)),(0,0,0,0))
p=pic('Spider_interior_set_0003_dreamer_plinth');p=p.resize((round(p.width*.66*S),round(p.height*.66*S)),Image.LANCZOS)
put(b,p,(b.width-p.width)//2,b.height-p.height);I['bench']=b
W,H,SURF=1024,284,14
y=np.clip((np.arange(H)-SURF)/(H-SURF),0,1)[:,None]
w=np.zeros((H,W,4),np.float32)
w[...,:3]=(np.array((24,6,13))*(1-y)+np.array((5,1,4))*y)[:,None,:]
w[...,3]=165+(250-165)*np.minimum(1,y*1.8)
w[:SURF]=0
w=Image.fromarray(w.astype(np.uint8))
# нити шёлка: тонкие провисающие дуги под гладью, чем глубже, тем бледнее
K=3;t=Image.new('L',(W*K,H*K),0);d=ImageDraw.Draw(t);rnd=random.Random(7)
for n in range(46):
  a,z=sorted((rnd.uniform(-120,W+120),rnd.uniform(-120,W+120)))
  if z-a<110:z=a+110+rnd.uniform(0,200)
  sag=min(205,(z-a)*rnd.uniform(.16,.42));y0,y1=SURF+rnd.uniform(0,34),SURF+rnd.uniform(0,34)
  q=[((a+(z-a)*u)*K,(y0+(y1-y0)*u+sag*4*u*(1-u))*K) for u in np.linspace(0,1,60)]
  d.line(q,fill=round(rnd.uniform(70,190)),width=rnd.choice((2,3,3,5)),joint='curve')
  if n%3==0:
    u=rnd.uniform(.2,.8);x=(a+(z-a)*u)*K;yy=(y0+sag*4*u*(1-u))*K
    d.line((x,yy,x+rnd.uniform(-70,70)*K,SURF*K),fill=90,width=2)
m=np.asarray(t.resize((W,H),Image.LANCZOS)).astype(np.float32)*(1-y*.65);m[:SURF]=0
t=Image.new('RGBA',(W,H),(236,214,222,0));t.putalpha(Image.fromarray(np.clip(m,0,255).astype(np.uint8)))
w.alpha_composite(t)
d=ImageDraw.Draw(w)
for i,a in enumerate((235,170,90,40)):d.line((0,SURF+i,W,SURF+i),fill=(232,205,214,a))
e=pic('cut_webs_0000_1_floor_edge');e=tint(e.resize((190,124),Image.LANCZOS),(235,200,210),.7)
put(w,e,W-190,4);put(w,e.transpose(Image.FLIP_LEFT_RIGHT),0,4)
I['pool']=w
L=[]
for k,im in I.items():
  s=io.BytesIO();im.save(s,'PNG');L.append((k.encode(),s.getvalue()))
  if len(sys.argv)>3:im.save(os.path.join(sys.argv[3],k+'.png'))
o=b'SYMI1'+struct.pack('<i',len(L))
for k,v in L:o+=struct.pack('<i',len(k))+k+struct.pack('<i',len(v))
o+=b''.join(v for _,v in L);open(sys.argv[2],'wb').write(o);print(len(L),len(o))
