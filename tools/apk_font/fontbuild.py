import sys,struct
import os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import fontkit as K, font as F, xnb, fontgen as FG
from PIL import Image

def parse_ids(body):
    rd,sh,p=xnb.header(body);head=body[:p]
    ids=[]
    t,p=xnb.r7(body,p);ids.append(t)       # spritefont reader
    t,p=xnb.r7(body,p);ids.append(t)       # texture
    return head,ids
def get_ids(body):
    """doc type id cua cac list"""
    rd,sh,p=xnb.header(body);ids={}
    ids['sf'],p=xnb.r7(body,p);ids['tex'],p=xnb.r7(body,p)
    fmt,w,h,m=struct.unpack('<iiii',body[p:p+16]);p+=16
    sz=struct.unpack('<i',body[p:p+4])[0];p+=4+sz
    for _ in range(m-1):
        s2=struct.unpack('<i',body[p:p+4])[0];p+=4+s2
    ids['rect'],p=xnb.r7(body,p);n=struct.unpack('<i',body[p:p+4])[0];p+=4+16*n
    t,p=xnb.r7(body,p);n=struct.unpack('<i',body[p:p+4])[0];p+=4+16*n
    ids['chars'],p=xnb.r7(body,p)
    n=struct.unpack('<i',body[p:p+4])[0];p+=4
    for _ in range(n):
        c=body[p];p+=1 if c<0x80 else 2 if c<0xe0 else 3 if c<0xf0 else 4
    p+=8
    ids['kern'],p=xnb.r7(body,p)
    return ids

def pack_atlas(G,chars,W=512):
    items=sorted(chars,key=lambda c:-G[c].img.height)
    x=y=1;rowh=0;pos={}
    for c in items:
        im=G[c].img;w,h=im.size
        if x+w+1>W: x=1;y+=rowh+1;rowh=0
        pos[c]=(x,y);x+=w+1;rowh=max(rowh,h)
    H=y+rowh+1
    # lam tron len boi 4
    H=(H+3)//4*4
    atlas=Image.new('RGBA',(W,H),(0,0,0,0))
    for c,(px,py) in pos.items():
        atlas.paste(G[c].img,(px,py))
    return atlas,pos

def build_xnb(raw_body,G,f,extra_chars):
    ids=get_ids(raw_body)
    head,_=parse_ids(raw_body)
    chars=sorted(G.keys(),key=ord)
    atlas,pos=pack_atlas(G,chars)
    # RGB=0 where alpha=0 (premultiplied)
    px=atlas.load()
    for y in range(atlas.height):
        for x in range(atlas.width):
            r,g,b,a=px[x,y]
            if a==0: px[x,y]=(0,0,0,0)
    b=bytearray(head)
    b+=xnb.__dict__.get('w7',lambda n:None)(0) if False else b''
    from sdict import w7
    b+=w7(ids['sf'])+w7(ids['tex'])+struct.pack('<iiii',0,atlas.width,atlas.height,1)
    data=atlas.tobytes();b+=struct.pack('<i',len(data))+data
    def rects(L):
        o=w7(ids['rect'])+struct.pack('<i',len(L))
        for r in L:o+=struct.pack('<iiii',*r)
        return o
    glyphs=[(pos[c][0],pos[c][1],G[c].img.width,G[c].img.height) for c in chars]
    crops=[(G[c].cx,G[c].cy,G[c].cw,G[c].chh) for c in chars]
    b+=rects(glyphs)+rects(crops)
    b+=w7(ids['chars'])+struct.pack('<i',len(chars))+''.join(chars).encode('utf8')
    b+=struct.pack('<i',f['ls'])+struct.pack('<f',f['sp'])
    b+=w7(ids['kern'])+struct.pack('<i',len(chars))
    for c in chars:b+=struct.pack('<fff',*G[c].kern)
    b+=b'\x01'+f['default'].encode('utf8')
    return bytes(b),atlas

def render(G,f,text,scale=3,bg=(60,60,120,255)):
    lines=text.split('\n');ls=f['ls']
    W=0;
    def width(s):
        x=0;first=True
        for c in s:
            g=G.get(c) or G['*']
            if not first:x+=f['sp']
            first=False
            x+=g.kern[0]+g.kern[1]+g.kern[2]
        return x
    W=int(max(width(l) for l in lines))+40;H=ls*len(lines)+80
    im=Image.new('RGBA',(W,H),bg)
    for i,l in enumerate(lines):
        x=10;y=40+i*ls;first=True
        for c in l:
            g=G.get(c) or G['*']
            if not first:x+=f['sp']
            first=False
            x+=g.kern[0]
            im.alpha_composite(g.img,(int(x-g.kern[0]+g.cx),int(y+g.cy)))
            x+=g.kern[1]+g.kern[2]
    return im.resize((im.width*scale,im.height*scale),Image.NEAREST)
