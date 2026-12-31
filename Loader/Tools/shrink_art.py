"""Уменьшает файл картинок (формат SYMI1: symphony_icons, symphony_windows) на месте. Размер картинок в точках не меняется:
цвета сводятся к 256 на картинку, PNG пересжимается и остаётся RGBA. Если точное сжатие вышло не хуже, берётся оно.

    pip install pillow numpy imagequant pyoxipng
    python3 shrink_art.py <файл>
"""
import struct,io,sys
import numpy as np,imagequant,oxipng
from PIL import Image
from concurrent.futures import ProcessPoolExecutor
def read(p):
  b=open(p,'rb').read();assert b[:5]==b'SYMI1'
  n,q=struct.unpack_from('<i',b,5)[0],9;L=[];R=[]
  for _ in range(n):
    l=struct.unpack_from('<i',b,q)[0];L.append((b[q+4:q+4+l],struct.unpack_from('<i',b,q+4+l)[0]));q+=8+l
  for k,l in L:R.append((k,b[q:q+l]));q+=l
  return R
def png(im):
  s=io.BytesIO();im.save(s,'PNG')
  return oxipng.optimize_from_memory(s.getvalue(),level=5,strip=oxipng.StripChunks.safe(),bit_depth_reduction=False,color_type_reduction=False,palette_reduction=False,grayscale_reduction=False)
def shrink(d):
  im=Image.open(io.BytesIO(d)).convert('RGBA')
  few=imagequant.quantize_pil_image(im,dithering_level=0.6,max_colors=256,min_quality=0,max_quality=100).convert('RGBA')
  a,b=(np.asarray(x).astype(np.float32) for x in(im,few))
  a[...,:3]*=a[...,3:]/255;b[...,:3]*=b[...,3:]/255;seen=(a[...,3]>0)|(b[...,3]>0)
  err=float(((a-b)[seen]**2).mean()**.5) if seen.any() else 0
  exact,few=png(im),png(few)
  return min((d,0),(exact,0),(few,err),key=lambda x:len(x[0]))
if __name__=='__main__':
  R=read(sys.argv[1])
  with ProcessPoolExecutor() as p:S=list(p.map(shrink,[d for _,d in R]))
  o=b'SYMI1'+struct.pack('<i',len(R))+b''.join(struct.pack('<i',len(k))+k+struct.pack('<i',len(d)) for (k,_),(d,_) in zip(R,S))+b''.join(d for d,_ in S)
  w=max(range(len(S)),key=lambda i:S[i][1])
  print(len(R),'pictures,',sum(len(d) for _,d in R),'->',len(o),'bytes; worst colour error',round(S[w][1],2),'of 255:',R[w][0].decode())
  open(sys.argv[1],'wb').write(o)
