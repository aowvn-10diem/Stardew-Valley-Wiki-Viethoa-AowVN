"""Sinh glyph tieng Viet cho SpriteFont pixel cua Stardew (SmallFont, SpriteFont1) bang cach ghep dau lên chu cai co san."""
import sys,struct,unicodedata
import os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import fontkit as K, font as F, xnb
from PIL import Image

MARKS={ # mau dau theo don vi pixel-grid (u x u texel)
 'acute':['.#','#.'], 'grave':['#.','.#'], 'circ':['.#.','#.#'], 'breve':['#.#','.#.'],
 'tilde':['.##.#','#.##.'], 'hook':['.##','..#','.#.']}
TONES={'́':'acute','̀':'grave','̉':'hook','̃':'tilde','̣':'dot'}
MODS={'̂':'circ','̆':'breve','̛':'horn'}

def metrics(G):
    u=None
    a=K.cell(G['l']).split()[3];row=[a.getpixel((x,a.height//2)) for x in range(a.width)];u=sum(1 for p in row if p>0)
    xt=K.bbox_rows(K.cell(G['o']))[1];base=K.bbox_rows(K.cell(G['o']))[3];ct=K.bbox_rows(K.cell(G['A']))[1]
    return dict(u=u,xt=xt,base=base,ct=ct)

def draw_mark(canvas,shape,left,bottom,u):
    h=len(shape);w=len(shape[0]);top=bottom-h*u
    for r,line in enumerate(shape):
        for c,ch in enumerate(line):
            if ch=='#':
                for dy in range(u):
                    for dx in range(u):
                        x=left+c*u+dx;y=top+r*u+dy
                        if 0<=x<canvas.width and 0<=y<canvas.height: canvas.putpixel((x,y),(255,255,255,255))
    return top

def compose(G,M,ch):
    """tra ve Glyph moi cho ky tu ch (da to hop) hoac None"""
    u=M['u'];d=unicodedata.normalize('NFD',ch)
    base=d[0];marks=d[1:]
    special=None
    if ch in 'đĐ':
        if ch=='Đ':
            g=G['Ð'];ng=K.Glyph();ng.ch=ch;ng.cw,ng.chh,ng.cx,ng.cy=g.cw,g.chh,g.cx,g.cy;ng.img=g.img.copy();ng.kern=list(g.kern);return ng
        base='d';special='dbar'
    if ch=='ı': base='i';special='dotless'
    if base not in G: return None
    g=G[base];cl=K.cell(g)
    PAD=8*u;W0=cl.width;canvas=Image.new('RGBA',(W0+4*u,cl.height+2*PAD),(0,0,0,0));canvas.paste(cl,(0,PAD))
    xt=M['xt']+PAD;ct=M['ct']+PAD;baseln=M['base']+PAD
    lower=base.islower()
    bb=K.bbox_rows(canvas);x0,y0,x1,y1=bb
    if base in 'iI' or special=='dotless': pass
    # i -> bo cham neu co dau khac (tru dot-below)
    tones=[TONES[m] for m in marks if m in TONES];mods=[MODS[m] for m in marks if m in MODS]
    drop_dot = (base=='i') and (special=='dotless' or any(t in('acute','grave','hook','tilde') for t in tones) or 'circ' in mods)
    if drop_dot:
        for y in range(0,xt):
            for x in range(canvas.width): canvas.putpixel((x,y),(0,0,0,0))
        bb=K.bbox_rows(canvas);x0,y0,x1,y1=bb
    top=(xt if lower else ct)
    if base=='i' and not drop_dot: top=K.bbox_rows(canvas)[1]
    cw_extra=0
    if special=='dbar':
        # thanh ngang cat than d: hang tren cua x-height
        col_top=[x for x in range(canvas.width) if canvas.getpixel((x,top+u))[3]>0]
        sr=max(col_top)
        for y in range(xt-2*u,xt-u):
            for x in range(max(0,sr+1-4*u),min(canvas.width,sr+1+u)): canvas.putpixel((x,y),(255,255,255,255))
        # neu trung than d thi van ok
    cx=(x0+x1)/2.0
    cur=top-u  # day cua dau thanh 1 (gap 1u)
    if 'horn' in mods:
        # moc (horn) gan vao vai tren ben phai: 1 o noi o dinh than + 1 o nho len cheo phai
        W=lambda x,y:[canvas.putpixel((xx,yy),(255,255,255,255)) for yy in range(y,y+u) for xx in range(x,x+u)]
        W(x1-u,top);W(x1,top);W(x1,top-u)
        x1=x1+u;cw_extra=u;cur=top-2*u
    def left_for(shape,shift=0):
        w=len(shape[0])*u;return int(round((cx-w/2.0)/u))*u+shift*u
    for m in mods:
        if m in('circ','breve'):
            s=MARKS[m];cur=draw_mark(canvas,s,left_for(s),cur,u)
    for t in tones:
        if t in('acute','grave','hook','tilde'):
            s=MARKS[t];sh=0
            if mods and mods[0] in('circ','breve'):
                sh={'acute':1,'grave':-1}.get(t,0)
            draw_mark(canvas,s,left_for(s,sh),cur,u)
        elif t=='dot':
            bot=K.bbox_rows(canvas)[3]; bot=max(bot,baseln)
            dl=int(round((cx-u/2.0)/u))*u
            for y in range(bot+u,bot+2*u):
                for x in range(dl,dl+u): canvas.putpixel((x,y),(255,255,255,255))
    bb=K.bbox_rows(canvas)
    ng=K.Glyph();ng.ch=ch
    ng.img=canvas.crop(bb);ng.cx=bb[0];ng.cy=bb[1]-PAD
    ng.cw=g.cw+cw_extra;ng.chh=g.chh
    k=list(g.kern);k[1]+=cw_extra;ng.kern=k
    if special=='dotless': ng.kern=list(g.kern)
    return ng

def vn_chars():
    out=[]
    for base in 'aAeEiIoOuUyY':
        for mod in ['','̂','̆','̛']:
            for tone in ['','́','̀','̉','̃','̣']:
                s=unicodedata.normalize('NFC',base+mod+tone)
                if len(s)==1: out.append(s)
    out+=['đ','Đ','ı','ő','ş']
    return sorted(set(out))
