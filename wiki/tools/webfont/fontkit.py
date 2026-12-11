import sys,struct
import os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import font as F, xnb
from PIL import Image
class Glyph:
    __slots__=('ch','cw','chh','cx','cy','img','kern')
def load(rawpath):
    f=F.parse_font(open(rawpath,'rb').read())
    atlas=Image.frombytes('RGBA',(f['w'],f['h']),f['tex']) if f['fmt']==0 else F.dxt_decode(f['tex'],f['w'],f['h'],f['fmt'])
    G={}
    for i,c in enumerate(f['chars']):
        x,y,w,h=f['glyphs'][i];cx,cy,cw,ch=f['crops'][i]
        g=Glyph();g.ch=c;g.cx=cx;g.cy=cy;g.cw=cw;g.chh=ch
        g.img=atlas.crop((x,y,x+w,y+h)).copy();g.kern=list(f['kern'][i])
        G[c]=g
    return f,G
def cell(g):
    im=Image.new('RGBA',(max(g.cw,g.cx+g.img.width),max(g.chh,g.cy+g.img.height)),(0,0,0,0))
    im.paste(g.img,(g.cx,g.cy));return im
def bbox_rows(im):
    a=im.split()[3].point(lambda v:255 if v>0 else 0);return a.getbbox()
def ascii(g,mark='#'):
    im=cell(g);a=im.split()[3];out=[]
    for y in range(im.height):
        out.append(''.join(mark if a.getpixel((x,y))>0 else '.' for x in range(im.width)))
    return '\n'.join(out)
