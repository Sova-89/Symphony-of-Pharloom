"""Собирает вид рычага у статуй Зала из картинок ткачей и пишет symphony_lever_art
(формат как у symphony_room_art, читает ReadRoomArt в SpaPool.cs):

    python3 pack_lever_art.py <папка _emblems с flower_atlas.png> <куда записать symphony_lever_art> [папка, куда выгрузить PNG]

Рычаг: рукоять ткачей с иглой качается на оси, ось спрятана в ребристом основании.
base: холст 300x380, низ на низу холста. handle и glow (та же рукоять со светящейся паутиной): ось в точке
(150, 380-HINGE) холста. 120 точек на клетку (LeverPpu и LeverHinge в StatueVariants.cs).
"""
import glob,io,os,struct,sys
import numpy as np
from PIL import Image
E=sys.argv[1];HINGE=40
CW,CH=300,380
def pic(n):
  im=Image.open(os.path.join(E,n+'.png')).convert('RGBA');return im.crop(im.getbbox())
def size(im,sx,sy=None):
  sy=sx if sy is None else sy;return im.resize((max(1,round(im.width*sx)),max(1,round(im.height*sy))),Image.LANCZOS)
def bright(im,k):
  a=np.asarray(im).astype(np.float32);a[...,:3]=np.clip(a[...,:3]*k,0,255);return Image.fromarray(a.astype(np.uint8))
def put(c,im,bottom):   # по середине холста, низ на строке bottom
  x,y=round(CW/2-im.width/2),round(bottom-im.height);c.alpha_composite(im,(max(0,x),max(0,y)),(max(0,-x),max(0,-y)))
base,handle,glow=(Image.new('RGBA',(CW,CH),(0,0,0,0)) for _ in range(3))
put(base,bright(size(pic('weaver_shrine_lever_type_020000_base'),.62,.5),1.3),CH-1)
def on_hinge(c,name,k=.92,ax=74,ay=262):   # ax, ay: ось на рисунке рукояти
  im=size(Image.open(os.path.join(E,name+'.png')).convert('RGBA'),k);x,y=round(CW/2-ax*k),round(CH-HINGE-ay*k)
  c.alpha_composite(im,(max(0,x),max(0,y)),(max(0,-x),max(0,-y)))
on_hinge(handle,'weaver_shrine_lever_shine0003');handle=bright(handle,1.15)
on_hinge(glow,'weaver_shrine_lever0001')
# мягкое пятно пыли для статуи, которая уходит в постамент
y,x=np.mgrid[-1:1:64j,-1:1:64j];a=np.clip(1-np.sqrt(x*x+y*y),0,1)**1.5
dust=np.zeros((64,64,4),np.uint8);dust[...,:3]=255;dust[...,3]=(a*255).astype(np.uint8);dust=Image.fromarray(dust)
# клумба второй Лейс: цветы из атласа Flower игры, 64 точки на клетку, низ холста = большая плита, малая на 1.33 выше
A=Image.open(os.path.join(E,'flower_atlas.png')).convert('RGBA');flowers=Image.new('RGBA',(440,260),(0,0,0,0))
B=dict(clump=(713,297,964,432),wide=(0,253,222,362),strip=(420,297,628,392),rose=(408,399,520,509),big=(233,376,400,512),bud1=(0,138,72,256),bud2=(149,149,208,250),bud3=(717,115,780,221),bud4=(283,140,335,237),small=(630,367,711,453),sm2=(776,434,858,512),sm3=(521,403,620,483))
def flower(n,x,y,k,m=0):   # x от середины статуи, y низ над большой плитой, в клетках
  p=A.crop(B[n]);p=size(p.crop(p.getbbox()),k)
  if m:p=p.transpose(Image.FLIP_LEFT_RIGHT)
  flowers.alpha_composite(p,(max(0,round(220+x*64-p.width/2)),max(0,round(260-y*64-p.height))))
t=1.33-.06
for a in [('bud1',-1.05,t,.75),('small',-.72,t,.36),('bud4',1.12,t,.62,1),('rose',-2.35,-.03,.45),('bud2',-2.8,0,.7)]:flower(*a)
L=[]
for k,im in dict(base=base,handle=handle,glow=glow,dust=dust,flowers=flowers).items():
  s=io.BytesIO();im.save(s,'PNG');L.append((('lever_'+k).encode(),s.getvalue()))
  if len(sys.argv)>3:im.save(os.path.join(sys.argv[3],'lever_'+k+'.png'))
o=b'SYMI1'+struct.pack('<i',len(L))
for k,v in L:o+=struct.pack('<i',len(k))+k+struct.pack('<i',len(v))
o+=b''.join(v for _,v in L);open(sys.argv[2],'wb').write(o);print(len(L),len(o))
