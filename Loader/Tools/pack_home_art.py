"""Картинки дома Хорнет с зеркалом (HomeAnnex.cs) -> symphony_home_art (формат как у symphony_icons, читает LoadoutPack.cs).

    python3 pack_home_art.py <home.pkl> <bellart.pkl> <куда записать symphony_home_art> <папка для PNG>

home.pkl: спрайты комнаты Belltown_Room_Spare, bellart.pkl: атласы bell и bellhouse (их читают hr.py и bh.py).
mask: чёрная рамка дома вместе с проходом и вторым колоколом, MASK = левый край, низ, ширина, высота в клетках комнаты.
"""
import sys,io,os,math,struct,pickle
import numpy as np
from PIL import Image,ImageDraw,ImageFilter
HOME,BELL,OUT,DIR=sys.argv[1:5]
L=pickle.load(open(HOME,'rb'));B={k.split('/')[1]:v[0] for k,v in pickle.load(open(BELL,'rb')).items()}
MASK=(17.0,3.4,27.4,14.6);PPU=48;I={}
def tone(im,k,g=.92,w=(1,1,1)):
  a=np.asarray(im.convert('RGBA')).astype(np.float32)/255;a=a.copy();a[...,:3]=np.clip(a[...,:3]**g*k*np.array(w),0,1);return Image.fromarray((a*255).round().astype(np.uint8))
# --- рамка
W,H=round(MASK[2]*PPU),round(MASK[3]*PPU);px=lambda x,y:((x-MASK[0])*PPU,(MASK[1]+MASK[3]-y)*PPU)
m=[i for i in L if i['name']=='Hornet_bell_interior_0000_1'][0];src=m['img'].getchannel('A')
def lay(a,cx,cy,w,h):
  T=Image.new('L',(W,H),255);a=a.resize((round(w*PPU),round(h*PPU)),Image.LANCZOS);x,y=px(cx,cy);T.paste(a,(round(x-a.width/2),round(y-a.height/2)));return np.asarray(T)
q=np.array([(m['M']@np.array([x,y,0,1]))[:2] for x,y in m['q']]);w,h=abs(q[1]-q[0])[0],abs(q[2]-q[0])[1];c=(q[1]+q[2])/2
print('house frame',c.round(2),w.round(2),h.round(2))
A=np.minimum(lay(src,*c,w,h),lay(src.transpose(Image.FLIP_LEFT_RIGHT),35.7,10.45,10.9,10.9))
ar=Image.new('L',(W,H),255);pts=[(28.6,5.62),(28.6,8.5)]+[(30.7+2.1*math.cos(t),8.5+1.1*math.sin(t)) for t in np.linspace(math.pi,0,30)]+[(32.8,5.62)]
ImageDraw.Draw(ar).polygon([px(*p) for p in pts],fill=0)
A=np.minimum(A,np.asarray(ar.filter(ImageFilter.GaussianBlur(2.2))))
o=np.zeros((H,W,4),np.uint8);o[...,3]=A;I['mask']=Image.fromarray(o)
# --- темнота в пристройке, пока Хорнет в доме: мягкий левый край
v=np.zeros((8,256,4),np.uint8);u=np.linspace(0,1,256);v[...,3]=(255*np.clip(u/.16,0,1)**1.6)[None];I['veil']=Image.fromarray(v)
# --- зеркало: рама из игры, вместо стекла шёлк
def mirror(on):
  s=2;im=tone(B['belltown_quest_board_larger'],1.2);im=im.resize((im.width*s,im.height*s),Image.LANCZOS)
  cx,cy,r=121*s,166*s,97*s;y,x=np.mgrid[0:im.height,0:im.width];d0=np.hypot(x-cx,y-cy)/r;g=np.clip(1-d0,0,1)
  mm=np.clip((.985-d0)*60,0,1)*(y>66*s)
  col=np.dstack([40+205*g**.8,18+120*g**1.3,24+112*g**1.3]) if on else np.dstack([30+44*g,21+22*g,28+29*g])
  a=np.asarray(im).astype(np.float32).copy();n=np.random.default_rng(2)
  a[...,:3]=a[...,:3]*(1-mm[...,None])+col*mm[...,None];a[...,3]=np.maximum(a[...,3],mm*255)
  if on:a[...,3]*=mm
  im=Image.fromarray(np.clip(a,0,255).astype(np.uint8));k=3;t=Image.new('L',(im.width*k,im.height*k),0);d=ImageDraw.Draw(t);f=215 if on else 95
  R=[(math.cos(t0+n.normal(0,.07)),math.sin(t0)) for t0 in np.linspace(0,2*math.pi,14)[:-1]];C=(cx+5,cy+4)
  S=lambda p:(p[0]*k,p[1]*k);rim=lambda p:(cx+p[0]*r*.98,cy+p[1]*r*.98)
  for p in R:d.line([S(C),S(rim(p))],fill=f,width=4)
  for j in range(1,8):
    e=j/7.5
    for p,q_ in zip(R,R[1:]+R[:1]):
      a0,a1=[tuple(C[z]+(rim(v_)[z]-C[z])*e for z in(0,1)) for v_ in(p,q_)];md=tuple((a0[z]+a1[z])/2*.93+C[z]*.07 for z in(0,1));d.line([S(a0),S(md),S(a1)],fill=f,width=4,joint='curve')
  t=np.asarray(t.resize(im.size,Image.LANCZOS)).astype(np.float32)*mm;s_=Image.new('RGBA',im.size,(255,232,226,0));s_.putalpha(Image.fromarray(t.astype(np.uint8)));im.alpha_composite(s_);return im
I['mirror']=mirror(False);I['mirror_on']=mirror(True)
# --- мелочи из атласа bell, которых в комнате дома нет
for k,n in(('table','furniture__0026_bell_table'),('jar_a','furniture__0019_bell_jar'),('jar_b','furniture__0011_bell_jar'),('panel','belltown_lift_back_0001_2')):I[k]=tone(B[n],1.15)
# --- снаружи: малый колокол и верёвка
b=tone(B['Belltown_0055_bell_large_03_bg'],1.25,w=(.9,.93,1));b=b.resize((b.width*2,b.height*2),Image.LANCZOS);u=np.arange(b.width)/b.width;a=np.asarray(b).astype(np.float32).copy();a[...,:3]*=np.clip(.25+u*1.1,0,1)[None,:,None];I['bell']=Image.fromarray(a.astype(np.uint8))
r=Image.new('RGBA',(16,512),(0,0,0,0));d=ImageDraw.Draw(r);d.rectangle([2,0,13,511],fill=(14,10,11,255));d.rectangle([5,0,9,511],fill=(56,42,38,255))
for y in range(0,512,16):d.line([(4,y),(12,y+8)],fill=(24,17,17,255),width=2)
I['rope']=r
# --- мягкое пятно света
y,x=np.mgrid[-1:1:128j,-1:1:128j];g=np.zeros((128,128,4),np.uint8);g[...,:3]=255;g[...,3]=(255*np.clip(1-np.hypot(x,y),0,1)**1.7).round();I['glow']=Image.fromarray(g)
P=[]
for k,im in I.items():
  s=io.BytesIO();im.save(s,'PNG',optimize=True);P.append((k.encode(),s.getvalue()));im.save(os.path.join(DIR,k+'.png'));print(k,im.size,len(P[-1][1]))
o=b'SYMI1'+struct.pack('<i',len(P))
for k,v in P:o+=struct.pack('<i',len(k))+k+struct.pack('<i',len(v))
o+=b''.join(v for _,v in P);open(OUT,'wb').write(o);print('total',len(o))
