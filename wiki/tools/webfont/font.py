import struct,sys
import os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import xnb
def parse_font(body):
    rd,sh,p=xnb.header(body)
    tid,p=xnb.r7(body,p)  # SpriteFont reader
    # texture: type id
    tid,p=xnb.r7(body,p)
    fmt,w,h,mips=struct.unpack('<iiii',body[p:p+16]);p+=16
    sz=struct.unpack('<i',body[p:p+4])[0];p+=4
    tex=body[p:p+sz];p+=sz
    for _ in range(mips-1):
        s2=struct.unpack('<i',body[p:p+4])[0];p+=4+s2
    def rects():
        nonlocal p
        t,p=xnb.r7(body,p);n=struct.unpack('<i',body[p:p+4])[0];p+=4
        L=[struct.unpack('<iiii',body[p+16*i:p+16*i+16]) for i in range(n)];p+=16*n;return L
    glyphs=rects();crops=rects()
    t,p=xnb.r7(body,p);n=struct.unpack('<i',body[p:p+4])[0];p+=4
    chars=[];
    for _ in range(n):
        # UTF8 char
        c=body[p];ln=1 if c<0x80 else 2 if c<0xe0 else 3 if c<0xf0 else 4
        chars.append(body[p:p+ln].decode('utf8'));p+=ln
    ls=struct.unpack('<i',body[p:p+4])[0];p+=4
    sp=struct.unpack('<f',body[p:p+4])[0];p+=4
    t,p=xnb.r7(body,p);n=struct.unpack('<i',body[p:p+4])[0];p+=4
    kern=[struct.unpack('<fff',body[p+12*i:p+12*i+12]) for i in range(n)];p+=12*n
    hasdef=body[p];p+=1
    dc=None
    if hasdef:
        c=body[p];ln=1 if c<0x80 else 2 if c<0xe0 else 3 if c<0xf0 else 4
        dc=body[p:p+ln].decode('utf8');p+=ln
    return dict(readers=rd,fmt=fmt,w=w,h=h,mips=mips,tex=tex,glyphs=glyphs,crops=crops,chars=chars,ls=ls,sp=sp,kern=kern,default=dc,end=p,total=len(body))

def dxt_decode(tex,w,h,fmt):
    from PIL import Image
    img=Image.new('RGBA',(w,h));px=img.load()
    bw=(w+3)//4;bh=(h+3)//4;bs=16 if fmt in(5,6) else 8;p=0
    def c565(c):
        r=(c>>11)&31;g=(c>>5)&63;b=c&31
        return ((r*255+15)//31,(g*255+31)//63,(b*255+15)//31)
    for by in range(bh):
        for bx in range(bw):
            blk=tex[p:p+bs];p+=bs
            cb=blk[bs-8:]
            c0,c1,bits=struct.unpack('<HHI',cb)
            a=c565(c0);b=c565(c1)
            if c0>c1 or fmt!=4:
                cols=[a,b,tuple((2*a[i]+b[i])//3 for i in range(3)),tuple((a[i]+2*b[i])//3 for i in range(3))]
            else:
                cols=[a,b,tuple((a[i]+b[i])//2 for i in range(3)),(0,0,0)]
            if fmt==5: alpha=struct.unpack('<Q',blk[:8])[0]
            for i in range(16):
                x=bx*4+i%4;y=by*4+i//4
                if x>=w or y>=h:continue
                col=cols[(bits>>(2*i))&3]
                if fmt==5: al=((alpha>>(4*i))&15)*17
                else: al=255
                px[x,y]=col+(al,)
    return img
