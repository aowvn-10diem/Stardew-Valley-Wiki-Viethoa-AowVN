import struct, lz4.block, sys
def r7(b,p):
    r=0;s=0
    while True:
        c=b[p];p+=1;r|=(c&0x7f)<<s;s+=7
        if not c&0x80:return r,p
def rstr(b,p):
    n,p=r7(b,p);return b[p:p+n].decode('utf8'),p+n
def load(path):
    d=open(path,'rb').read()
    assert d[:3]==b'XNB',path
    plat=chr(d[3]);ver=d[4];fl=d[5];size=struct.unpack('<I',d[6:10])[0]
    if fl&0x40:
        dsz=struct.unpack('<I',d[10:14])[0]
        body=lz4.block.decompress(d[14:size],uncompressed_size=dsz)
    elif fl&0x80: raise Exception('LZX')
    else: body=d[10:size]
    return plat,ver,fl,body
def header(body):
    n,p=r7(body,0);rd=[]
    for _ in range(n):
        s,p=rstr(body,p);v=struct.unpack('<i',body[p:p+4])[0];p+=4;rd.append((s,v))
    sh,p=r7(body,p)
    return rd,sh,p
