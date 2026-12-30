#!/usr/bin/env python3
"""Sinh webfont (TTF/WOFF2) tu font bitmap cua Stardew + glyph Viet da ghep dau.
Dung: python3 -I make_webfont.py <thu_muc_chua_font.json+png> <ra_dir>
  Doc <dir>/{SmallFont,SpriteFont1}.font.json + .png (xuat tu XNB bang npm xnb).
Moi texel -> 1 o vuong trong outline (hop nhat theo hinh chu nhat). 1 em = verticalLineSpacing texel."""
import sys,os,json
sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
import fontkit as K, fontgen as FG
from PIL import Image
from fontTools.fontBuilder import FontBuilder
from fontTools.pens.ttGlyphPen import TTGlyphPen
import unicodedata

def load_json(jp,pp):
    j=json.load(open(jp))['content'];atlas=Image.open(pp).convert('RGBA');G={}
    for i,c in enumerate(j['characterMap']):
        g=K.Glyph();g.ch=c
        r=j['glyphs'][i];cr=j['cropping'][i];k=j['kerning'][i]
        g.img=atlas.crop((r['x'],r['y'],r['x']+r['width'],r['y']+r['height'])).copy()
        g.cx,g.cy,g.cw,g.chh=cr['x'],cr['y'],cr['width'],cr['height']
        g.kern=[k['x'],k['y'],k['z']];G[c]=g
    return j,G

def rects(alpha):
    """alpha: 2D list bool -> list (x0,y0,x1,y1) hop nhat theo cot giong nhau"""
    H=len(alpha);W=len(alpha[0]) if H else 0;runs=[];open_={}
    out=[]
    for y in range(H+1):
        cur={}
        if y<H:
            x=0
            while x<W:
                if alpha[y][x]:
                    s=x
                    while x<W and alpha[y][x]: x+=1
                    cur[(s,x)]=1
                else: x+=1
        for key,y0 in list(open_.items()):
            if key not in cur: out.append((key[0],y0,key[1],y)); del open_[key]
        for key in cur:
            if key not in open_: open_[key]=y
    return out

def build(name,G,j,outdir,family):
    ls=j['verticalLineSpacing'];sp=j['horizontalSpacing']
    M=FG.metrics(G)
    allch=dict(G)
    for ch in FG.vn_chars():
        if ch in allch: continue
        g=FG.compose(G,M,ch)
        if g: allch[ch]=g
    S=32  # don vi font tren 1 texel
    base=M['base']  # hang co so (texel tinh tu dinh o)
    UPM=ls*S
    top=min([g.cy for g in allch.values() if g.img.getbbox()]+[0])
    asc=(base-top)*S;desc=(ls-base)*S+S*4   # asc gom ca dau chong cao
    order=['.notdef'];cmap={};glyphs={};adv={}
    def pen_from(g):
        a=g.img.split()[3];W,H=a.size
        al=[[a.getpixel((x,y))>0 for x in range(W)] for y in range(H)]
        p=TTGlyphPen(None);A=g.kern[0]
        for (x0,y0,x1,y1) in rects(al):
            x0+=g.cx;x1+=g.cx;y0+=g.cy;y1+=g.cy  # cy co the am (dau chong cao hon dong)
            X0=(A+x0)*S;X1=(A+x1)*S+1;Yt=(base-y0)*S;Yb=(base-y1)*S-1
            p.moveTo((X0,Yb));p.lineTo((X0,Yt));p.lineTo((X1,Yt));p.lineTo((X1,Yb));p.closePath()
        return p
    empty=TTGlyphPen(None).glyph()
    glyphs['.notdef']=empty;adv['.notdef']=(10*S,0)
    n=0
    for ch,g in sorted(allch.items(),key=lambda t:ord(t[0])):
        if len(ch)!=1 or ord(ch)<32 or ord(ch) in(0x7f,): continue
        gn='uni%04X'%ord(ch);order.append(gn);cmap[ord(ch)]=gn
        glyphs[gn]=pen_from(g).glyph()
        advance=(g.kern[0]+g.kern[1]+g.kern[2]+sp)*S
        adv[gn]=(max(advance,0),0);n+=1
    # NBSP
    if 0x20 in cmap: cmap[0xA0]=cmap[0x20]
    fb=FontBuilder(UPM,isTTF=True);fb.setupGlyphOrder(order);fb.setupCharacterMap(cmap)
    fb.setupGlyf(glyphs)
    fb.setupHorizontalMetrics({k:(v[0],0) for k,v in adv.items()})
    fb.setupHorizontalHeader(ascent=asc,descent=-desc)
    fb.setupNameTable({'familyName':family,'styleName':'Regular'})
    fb.setupOS2(sTypoAscender=asc,sTypoDescender=-desc,usWinAscent=asc,usWinDescent=desc,sxHeight=int(M['base']*S-M['xt']*S) ,sCapHeight=int((base-M['ct'])*S))
    fb.setupPost(isFixedPitch=0);fb.setupHead(unitsPerEm=UPM)
    os.makedirs(outdir,exist_ok=True)
    ttf=os.path.join(outdir,name+'.ttf');fb.save(ttf)
    from fontTools.ttLib import TTFont
    f=TTFont(ttf);f.flavor='woff2';f.save(os.path.join(outdir,name+'.woff2'))
    return n,ls,M

if __name__=='__main__':
    src,out=sys.argv[1:3]
    for nm,fam in (('SpriteFont1','Stardew Pixel'),('SmallFont','Stardew Pixel Small')):
        j,G=load_json(os.path.join(src,nm+'.font.json'),os.path.join(src,nm+'.png'))
        n,ls,M=build(nm,G,j,out,fam)
        print(nm,'glyphs',n,'lineSpacing',ls,'metrics',M)
