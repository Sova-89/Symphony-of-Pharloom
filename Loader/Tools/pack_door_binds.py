"""Добавляет в symphony_room_art картинку door_binds: четыре медальона с тенью в ряд (игла, шёлк, инструменты, маски).

    python3 pack_door_binds.py <папка с v3_needle.png и остальными> <symphony_room_art> [куда выгрузить PNG]

Клетка 108 точек картинки двери (медальон 84 и поля под тень), в файле в полтора раза крупнее. Запускать после pack_room_art.py.
"""
import struct,io,sys,os
from PIL import Image,ImageDraw,ImageFilter
K=1.5;C=round(108*K);D=round(84*K)
sheet=Image.new('RGBA',(C*4,C),(0,0,0,0))
for i,n in enumerate(('needle','silk','tools','masks')):
  c=Image.new('RGBA',(C,C),(0,0,0,0));ImageDraw.Draw(c).ellipse([8*K,8*K,99*K,99*K],fill=(0,0,0,200))
  c=c.filter(ImageFilter.GaussianBlur(4*K))
  c.alpha_composite(Image.open(os.path.join(sys.argv[1],'v3_'+n+'.png')).convert('RGBA').resize((D,D),Image.LANCZOS),((C-D)//2,)*2)
  sheet.paste(c,(i*C,0))
b=open(sys.argv[2],'rb').read();assert b[:5]==b'SYMI1'
n,p=struct.unpack_from('<i',b,5)[0],9;L=[]
for _ in range(n):
  l=struct.unpack_from('<i',b,p)[0];k=b[p+4:p+4+l];p+=4+l;L.append((k,struct.unpack_from('<i',b,p)[0]));p+=4
I=[]
for k,l in L:I.append((k,b[p:p+l]));p+=l
s=io.BytesIO();sheet.save(s,'PNG');I=[x for x in I if x[0]!=b'door_binds']+[(b'door_binds',s.getvalue())]
if len(sys.argv)>3:sheet.save(sys.argv[3])
o=b'SYMI1'+struct.pack('<i',len(I))+b''.join(struct.pack('<i',len(k))+k+struct.pack('<i',len(v)) for k,v in I)+b''.join(v for _,v in I)
open(sys.argv[2],'wb').write(o);print(len(I),len(o))
