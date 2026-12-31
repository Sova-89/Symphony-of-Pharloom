"""Дописывает в symphony_room_art фон за дверями: door_back.png (двери 1-3), door_back4.png, door_back5.png.

    python3 pack_door_back.py <папка с картинками> <symphony_room_art>

Остальные картинки в файле не меняются. Запускать после pack_room_art.py.
"""
import struct,sys,os
K=('door_back','door_back4','door_back5')
b=open(sys.argv[2],'rb').read();assert b[:5]==b'SYMI1'
n,p=struct.unpack_from('<i',b,5)[0],9;L=[]
for _ in range(n):
  l=struct.unpack_from('<i',b,p)[0];k=b[p+4:p+4+l].decode();p+=4+l;L.append((k,struct.unpack_from('<i',b,p)[0]));p+=4
I=[]
for k,l in L:I.append((k,b[p:p+l]));p+=l
I=[x for x in I if x[0] not in K]+[(k,open(os.path.join(sys.argv[1],k+'.png'),'rb').read()) for k in K]
o=b'SYMI1'+struct.pack('<i',len(I))+b''.join(struct.pack('<i',len(k))+k.encode()+struct.pack('<i',len(v)) for k,v in I)+b''.join(v for _,v in I)
open(sys.argv[2],'wb').write(o);print([k for k,_ in I],len(o))
