"""Картинки дома Хорнет с зеркалом (HomeAnnex.cs) -> symphony_home_art (формат как у symphony_icons, читает LoadoutPack.cs).

    python3 pack_home_art.py <home.pkl> <bellart.pkl> <memart.pkl> <куда записать symphony_home_art> <папка для PNG>

home.pkl: спрайты комнаты Belltown_Room_Spare, bellart.pkl: атласы bell и bellhouse (их читают hr.py и bh.py),
memart.pkl: атласы memory, red_memory, silk, cradle.
mask: чёрная рамка дома вместе с проходом и вторым колоколом, MASK = левый край, низ, ширина, высота в клетках комнаты.
"""
import sys,io,os,math,struct,pickle
import numpy as np
from PIL import Image,ImageDraw,ImageFilter
HOME,BELL,MEM,OUT,DIR=sys.argv[1:6]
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
# --- зеркало: рама из игры (темнее, в тон дома), вместо стекла шёлковая ткань из атласов memory и cradle (memart.pkl)
MA=pickle.load(open(MEM,'rb'));G=lambda n:next(v[0] for k,v in MA.items() if k.split('/')[1]==n).convert('RGBA')
R=700;yy,xx=np.mgrid[-1:1:R*1j,-1:1:R*1j];D=np.hypot(xx,yy)
def fit(im,w,h,x,y,rot=0,flip=False):   # слой размером со стекло
  im=im.crop(im.getbbox())
  if flip:im=im.transpose(Image.FLIP_LEFT_RIGHT)
  im=im.resize((round(w*R),round(h*R)),Image.LANCZOS)
  if rot:im=im.rotate(rot,expand=True,resample=Image.BICUBIC)
  T=Image.new('RGBA',(R,R),(0,0,0,0));T.paste(im,(round(x*R-im.width/2),round(y*R-im.height/2)));return T
arr=lambda im:np.asarray(im).astype(np.float32)/255
def add(c,l,col,al):m=l[...,3:]*al*np.clip(l[...,:3].max(-1,keepdims=True)*1.15,0,1);return c*(1-m)+np.array(col)*m
WEAVE=[arr(fit(G('red_memory__0007_1_weblight'),1.7,1.7,.5,.5,r,f)) for r,f in((0,0),(75,1),(140,0))]
ARC=[arr(fit(G('silk_heart_scene'),w,h,x,y,r,f).filter(ImageFilter.GaussianBlur(3))) for w,h,x,y,r,f in((.95,.3,.12,.62,-62,0),(.95,.3,.88,.60,62,1),(.9,.26,.23,.25,-128,1),(.9,.26,.79,.24,128,0))]
def cloth(on):
  g=np.clip(1-D,0,1)[...,None];c=(np.array((.26,.05,.07))+g*np.array((.62,.32,.29))) if on else np.array((.085,.05,.058))+g*np.array((.10,.052,.058))
  for l,k in zip(WEAVE,(.5,.42,.36)):c=add(c,l,(1,.86,.82) if on else (.50,.33,.34),k*(.8 if on else .7))
  for l in ARC:c=add(c,l,(1,.86,.82) if on else (.46,.30,.31),.35)
  sh=np.clip((D-.55)/.45,0,1)[...,None]**1.6;return np.clip(c*(1-sh*.6),0,1)
def frame():   # рама в тон дома: темнее, серый ободок теплее
  a=arr(tone(B['belltown_quest_board_larger'],.98,1.0,(1,.88,.84))).copy();c=a[...,:3];l=c.mean(-1,keepdims=True);sat=c.max(-1,keepdims=True)-c.min(-1,keepdims=True)
  k=np.clip((.16-sat)/.16,0,1)*np.clip((l-.2)/.2,0,1);a[...,:3]=c*(1-k)+l*np.array((.80,.56,.50))*k;return Image.fromarray((np.clip(a,0,1)*255).astype(np.uint8))
def mirror(on):
  s=2;im=frame();im=im.resize((im.width*s,im.height*s),Image.LANCZOS);cx,cy,r=121*s,166*s,97*s;a=arr(im).copy()
  g=np.dstack([cloth(on),np.clip((.985-D)*70,0,1)]);g=arr(Image.fromarray((g*255).astype(np.uint8)).resize((2*r,2*r),Image.LANCZOS))
  m=g[...,3:]*np.clip((np.arange(cy-r,cy+r)-66*s)/3,0,1)[:,None,None];S=a[cy-r:cy+r,cx-r:cx+r];S[...,:3]=S[...,:3]*(1-m)+g[...,:3]*m;S[...,3:]=np.maximum(S[...,3:],m)
  if on:M=np.zeros(a.shape[:2]+(1,),np.float32);M[cy-r:cy+r,cx-r:cx+r]=m;a[...,3:]=M   # поверх рамы ложится только светлая ткань
  return Image.fromarray((np.clip(a,0,1)*255).astype(np.uint8))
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
