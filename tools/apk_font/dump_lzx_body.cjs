const core=require('./corep.cjs');const fs=require('fs');
const buf=fs.readFileSync(process.argv[2]);
core.bufferToXnb(buf.buffer.slice(buf.byteOffset,buf.byteOffset+buf.length)).catch(e=>{});
