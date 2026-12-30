import struct, lz4.block, sys, os
import os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import xnb
def w7(n):
    o=bytearray()
    while True:
        c=n&0x7f;n>>=7
        if n:o.append(c|0x80)
        else:o.append(c);return bytes(o)
def wstr(s):
    b=s.encode('utf8');return w7(len(b))+b
def parse(path):
    """returns (header_bytes_after_decompress, kind, entries[list of (key,val)]) ; kind in 'sd','id','list'"""
    pl,ver,fl,body=xnb.load(path)
    rd,sh,p=xnb.header(body)
    head=body[:p]
    n=rd[0][0]
    out=[]
    if 'DictionaryReader' in n:
        intkey=n.split('[[')[1].startswith('System.Int32')
        # reader indices: StringReader index
        sidx=[i for i,(r,v) in enumerate(rd) if r.startswith('Microsoft.Xna.Framework.Content.StringReader')]
        sidx=sidx[0]+1
        tid,p=xnb.r7(body,p); assert tid==1
        cnt=struct.unpack('<i',body[p:p+4])[0];p+=4
        for _ in range(cnt):
            if intkey:
                k=struct.unpack('<i',body[p:p+4])[0];p+=4
            else:
                t,p=xnb.r7(body,p);assert t==sidx; k,p=xnb.rstr(body,p)
            t,p=xnb.r7(body,p);assert t==sidx,(path,t); v,p=xnb.rstr(body,p)
            out.append((k,v))
        kind='id' if intkey else 'sd'
    else:
        sidx=[i for i,(r,v) in enumerate(rd) if r.startswith('Microsoft.Xna.Framework.Content.StringReader')][0]+1
        tid,p=xnb.r7(body,p); assert tid==1
        cnt=struct.unpack('<i',body[p:p+4])[0];p+=4
        for _ in range(cnt):
            t,p=xnb.r7(body,p);assert t==sidx;v,p=xnb.rstr(body,p);out.append((None,v))
        kind='list'
    assert p==len(body)-0 or body[p:]==b'\x00'*0, (path,p,len(body))
    return head,kind,sidx,out,(pl,ver,fl)
def build(head,kind,sidx,entries):
    b=bytearray(head)
    b+=w7(1)+struct.pack('<i',len(entries))
    for k,v in entries:
        if kind=='id': b+=struct.pack('<i',int(k))
        elif kind=='sd': b+=w7(sidx)+wstr(k)
        b+=w7(sidx)+wstr(v)
    return bytes(b)
def pack(body,plat='a',ver=5):
    comp=lz4.block.compress(body,mode='high_compression',store_size=False)
    size=14+len(comp)
    return b'XNB'+plat.encode()+bytes([ver,0x40])+struct.pack('<II',size,len(body))+comp
