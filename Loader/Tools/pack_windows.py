"""Вырезает узоры окошек из атласа GG_UI, берёт багровые медальоны дверей, рисует кружки, свечение и панель и пишет symphony_windows
(формат как у symphony_icons, читает PickWindow.cs):

    python3 pack_windows.py <атлас GG_UI.png> <куда записать symphony_windows> <папка с v3_needle.png и остальными>

После него запустить shrink_art.py на записанный файл.
"""
import struct,io,sys,os
from PIL import Image,ImageDraw,ImageFilter,ImageEnhance
A=Image.open(sys.argv[1]).convert('RGBA')
c=lambda x,y,w,h:A.crop((x,y,x+w,y+h))
I={'top':c(27,2852,632,176),'bottom':c(1432,3801,586,111)}
n=['needle','silk','tools','masks']
# Медальоны те же, что на дверях. Включённый яркий и со свечением, выключенный тёмный. Поля разные, чтобы на экране
# круги вышли одного размера (PickMedal рисует включённый крупнее)
def medal(k,d,on):
  m=Image.open(os.path.join(sys.argv[3],'v3_'+k+'.png')).convert('RGBA').resize((d,d),Image.LANCZOS);a=m.getchannel('A')
  if not on:m=ImageEnhance.Brightness(ImageEnhance.Color(m.convert('RGB')).enhance(.7)).enhance(.52);m.putalpha(a)
  o=Image.new('RGBA',(144,144),(0,0,0,0));o.alpha_composite(m,((144-d)//2,)*2);return o
for k in n:I[k+'_on']=medal(k,124,True);I[k+'_off']=medal(k,140,False)
def dot(f):
  s=8;im=Image.new('RGBA',(32*s,32*s),f+(0,));d=ImageDraw.Draw(im);o=(20,10,12,255)
  d.ellipse((2*s,2*s,30*s,30*s),fill=f+(255,),outline=o,width=2*s);d.ellipse((9*s,9*s,23*s,23*s),outline=o,width=2*s)
  return im.resize((64,64),Image.LANCZOS)
I['dot_on']=dot((250,214,140));I['dot_off']=dot((70,62,64))
m=Image.new('L',(128,128),0);ImageDraw.Draw(m).ellipse((26,26,102,102),fill=190);m=m.filter(ImageFilter.GaussianBlur(11))
g=Image.new('RGBA',m.size,(255,190,90,0));g.putalpha(m);I['glow']=g
g=Image.new('RGBA',m.size,(255,52,44,0));g.putalpha(m);I['glow_red']=g   # под включённый медальон
m=Image.new('L',(256,256),0);ImageDraw.Draw(m).rectangle((3,3,252,252),fill=255);m=m.filter(ImageFilter.GaussianBlur(1))
g=Image.new('RGBA',m.size,(255,255,255,0));g.putalpha(m);I['panel']=g
L=[]
for k,im in I.items():
  b=io.BytesIO();im.save(b,'PNG');L.append((k.encode(),b.getvalue()))
o=b'SYMI1'+struct.pack('<i',len(L))
for k,d in L:o+=struct.pack('<i',len(k))+k+struct.pack('<i',len(d))
o+=b''.join(d for _,d in L);open(sys.argv[2],'wb').write(o);print(len(L),len(o))
