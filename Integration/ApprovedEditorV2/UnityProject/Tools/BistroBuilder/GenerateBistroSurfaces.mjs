// Author tileable metre-scale albedo, tangent normals and a ceramic smoothness mask.
import fs from 'node:fs';
import path from 'node:path';
import { deflateSync } from 'node:zlib';

const [destination, selectedFinish] = process.argv.slice(2);
if (!destination) throw new Error('Usage: node GenerateBistroSurfaces.mjs <output-directory> [finish-name]');
const catalogue = [
  [
    "floor",
    "herringbone",
    2.8284271247461903
  ],
  [
    "floor",
    "encaustic",
    1.6
  ],
  [
    "floor",
    "terrazzo",
    2.4
  ],
  [
    "floor",
    "terracotta",
    1.8
  ],
  [
    "floor",
    "limestone",
    1.8
  ],
  [
    "wall",
    "lime_panels",
    2.4
  ],
  [
    "wall",
    "green_glaze",
    2.4
  ],
  [
    "wall",
    "fluted_walnut",
    2.4
  ],
  [
    "wall",
    "exposed_brick",
    1.68
  ],
  [
    "wall",
    "limewash",
    2.4
  ],
  [
    "wall",
    "olive_stucco",
    2.4
  ],
  ["floor", "bistro_checker", 2.4],
  ["floor", "limestone_oat", 1.8],
  ["wall", "sage_panels", 2.4]
];
if (selectedFinish && !catalogue.some(([, name]) => name === selectedFinish)) {
    throw new Error('Unsupported finish ' + selectedFinish);
}
fs.mkdirSync(destination, { recursive: true });

const mod = (v, d) => ((v % d) + d) % d;
const clamp = (x, min = 0, max = 1) => Math.min(Math.max(x,min),max);
const mix = (a,b,t) => a+(b-a)*t;
const smooth = (a,b,x) => {const t=clamp((x-a)/(b-a));return t*t*(3-2*t);};
function hash(x, y, seed) {
    let a = Math.imul(x ^ seed, 0x7feb352d) ^ Math.imul(y, 0x846ca68b);
    a = Math.imul(a ^ (a >>> 16), 0x45d9f3b);
    return ((a ^ (a >>> 16)) >>> 0) / 4294967296;
}
function noise(u,v,nx,ny,seed) {
    const x=u*nx,y=v*ny,i=Math.floor(x),j=Math.floor(y);
    const a=mod(i,nx),b=mod(j,ny),c=(a+1)%nx,d=(b+1)%ny;
    const t=smooth(0,1,x-i),s=smooth(0,1,y-j);
    return 2*mix(mix(hash(a,b,seed),hash(c,b,seed),t),
                 mix(hash(a,d,seed),hash(c,d,seed),t),s)-1;
}
const material = (rgb, height, smoothness = .27) => [rgb[0],rgb[1],rgb[2],height,smoothness];
const tint = (rgb, amount) => [rgb[0]+amount,rgb[1]+amount,rgb[2]+amount];
const blend = (a,b,t) => a.map((v,i)=>mix(v,b[i],t));
function courses(x,y,sx,sy,width,rows,shift,joint,bevel,seed) {
    const row=Math.floor(y/sy),col=Math.floor((x+mod(row,2)*shift)/sx);
    const a=mod(x+mod(row,2)*shift,sx),b=mod(y,sy);
    const distance=Math.min(a,sx-a,b,sy-b);
    const edge=smooth(joint*.35,joint*.35+bevel,distance);
    return {a,b,edge,variation:hash(mod(col,width),mod(row,rows),seed)-.5};
}
function oak(x,y,u,v) {
    const side=5, step=.1, a=(x+y)/(step*Math.SQRT2), b=(y-x)/(step*Math.SQRT2);
    const i=Math.floor(a), j=Math.floor(b), direction=mod(i-j,2*side);
    const horizontal=direction<side, start=horizontal?i-direction:j-mod(j-i-1,2*side);
    const along=horizontal?a-start:b-start, across=horizontal?b-j:a-i;
    const wood=hash(mod(start,20),mod(horizontal?j:i,20),horizontal?79:149);
    const warp=.19*Math.sin(along*1.7+wood*13)+.09*Math.sin(along*3.1+across*4);
    const wave=across*12+Math.sin(across*19+wood*19)*.17+warp;
    const rings=Math.pow(.5+.5*Math.sin(2*Math.PI*wave),5);
    const pores=noise(across,along/side,117,6,45+Math.floor(wood*57));
    const individual=8*(wood-.5)+9*noise(across,along/side,13,3,179)-8*rings+8*pores;
    const distance=step*Math.min(along,side-along,across,1-across);
    const edge=smooth(.001,.0035,distance);
    return material(blend([80,53,35],tint([174,130,86],individual),edge),.0025*edge+.00019*pores,.36);
}
function flecks(u,v,count,seed) {
    const scaledX = u*count, scaledY=v*count;
    const i=Math.floor(scaledX),j=Math.floor(scaledY),a=mod(i,count),b=mod(j,count);
    const dx=scaledX-i-(.29+.42*hash(a,b,seed));
    const dy=scaledY-j-(.29+.42*hash(a,b,seed+1));
    const turn=hash(a,b,seed+2)*6.283;
    const rx=dx*Math.cos(turn)-dy*Math.sin(turn),ry=dx*Math.sin(turn)+dy*Math.cos(turn);
    const radius=.07+.17*hash(a,b,seed+4);
    const d=Math.max(Math.abs(rx)*.8,Math.abs(ry)*1.13,Math.abs(rx+ry)*.76,Math.abs(rx-ry)*.67);
    const opacity=1-smooth(radius*.85,radius+.025,d);
    return [opacity,hash(a,b,seed+3)];
}
function gypsum(u,v,cloud,grain) {
    const broad=noise(u+.007*cloud,v-.014*cloud,16,30,801);
    return 13*cloud+8*broad+4*grain;
}
function sample(name,x,y,u,v,seed) {
    const cloud=.62*noise(u,v,7,9,seed)+.38*noise(u,v,24,36,seed+1);
    const grain=.65*noise(u,v,92,155,seed+2)+.35*noise(u,v,289,411,seed+3);
    const grit=hash(Math.floor(u*1024),Math.floor(v*2048),seed+63)-.5;
    const finish=tint([204,187,160],gypsum(u,v,cloud,grain));
    switch(name) {
        case 'herringbone': return oak(x,y,u,v);
        case 'encaustic': {
            const c=courses(x,y,.2,.2,8,8,0,.0027,.0015,seed);
            const sx=Math.abs((c.a/.2-.5)*2),sy=Math.abs((c.b/.2-.5)*2);
            const angle=Math.atan2(sy,sx),radius=Math.hypot(sx,sy);
            const point=.39+.29*Math.pow(.5+.5*Math.cos(angle*8),1.8);
            const star=1-smooth(point-.013,point+.009,radius);
            const triangle=smooth(.99,1.015,sx+sy)*.47;
            const tone=12*c.variation+9*cloud+4*grain+3*grit;
            const field=blend(tint([216,201,173],tone),tint([78,72,65],tone),Math.max(star,triangle));
            return material(blend([151,137,118],field,c.edge),.0014*c.edge+.00022*grain,.27);
        }
        case 'bistro_checker': {
            const tileSize = .4;
            const tile = courses(x,y,tileSize,tileSize,6,6,0,.005,.0025,seed);
            const isLight = (Math.floor(x/tileSize)+Math.floor(y/tileSize))%2===0;
            const clay = isLight ? [211,201,181] : [76,72,65];
            const tileTone = 13*tile.variation+12*cloud+7*grain+3*grit;
            const grout = tint([128,121,107],9*grain+6*grit);
            return material(blend(grout,tint(clay,tileTone),tile.edge),.0014*tile.edge+.00014*grain,.16);
        }
        case 'terrazzo': {
            const [small,s]=flecks(u,v,238,seed+90),[large,l]=flecks(u,v,112,seed+22);
            const chip=t=>t<.22?[77,62,52]:t<.54?[153,104,64]:t<.82?[225,209,187]:[189,152,119];
            const base=tint([204,182,154],12*cloud+7*grain+4*grit);
            const fleck=blend(blend(base,chip(s),small*.83),chip(l),large*.92);
            const line=1-smooth(.0025,.004,Math.min(x,2.4-x,y,2.4-y));
            return material(blend(fleck,[134,104,70],line),.00020*grain+.00008*large,.51);
        }
        case 'terracotta': {
            const c=courses(x,y,.3,.15,6,12,.15,.005,.004,seed);
            const tile=tint([165,99,66],42*c.variation+12*cloud+8*grain+4*grit);
            return material(blend(tint([153,127,99],8*grain),tile,c.edge),.0042*c.edge+.00052*grain,.26);
        }
        case 'limestone':
        case 'limestone_oat': {
            const c=courses(x,y,.9,.6,2,4,.45,.003,.003,seed);
            const strata=noise(u+.12*cloud,v+.045*cloud,13,42,seed+5);
            if (name==='limestone_oat') {
                const stone=tint([190,168,139],18*c.variation+15*cloud+8*strata+7*grain+3*grit);
                return material(blend([154,135,109],stone,c.edge),.0025*c.edge+.00044*grain,.18);
            }
            const stone=tint([202,184,158],12*c.variation+19*cloud+9*strata+7*grain+4*grit);
            return material(blend([155,143,125],stone,c.edge),.0028*c.edge+.00048*grain,.36);
        }
        case 'lime_panels':
        case 'sage_panels': {
            const reliefGap=Math.min(mod(x,.6),.6-mod(x,.6),Math.abs(y-.18),Math.abs(y-.79));
            const inset=smooth(.030,.042,reliefGap)*smooth(.18,.20,y)*(1-smooth(.77,.79,y));
            const cap=smooth(.85,.859,y)*(1-smooth(.91,.926,y));
            const baseboard=1-smooth(.105,.127,y);
            const panel=1-smooth(.919,.928,y);
            if (name==='sage_panels') {
                const ivory=tint([218,205,182],.65*gypsum(u,v,cloud,grain));
                const sage=tint([113,123,98],7*cloud+3*grain-17*inset+7*cap+7*baseboard);
                return material(blend(ivory,sage,panel),.00042*grain+(.012-.007*inset+.012*cap+.006*baseboard)*panel,.21);
            }
            const panels=tint([176,149,118],8*cloud+4*grain-14*inset+6*cap+6*baseboard);
            return material(blend(finish,panels,panel),.00048*grain+(.012-.007*inset+.012*cap+.006*baseboard)*panel,.32);
        }
        case 'green_glaze': {
            const c=courses(x,y,.15,.075,16,80,.075,.0027,.004,seed);
            const band=1-smooth(.900,.906,y);
            const bevel=Math.sin(Math.PI*c.a/.15)*Math.sin(Math.PI*c.b/.075);
            const green=[39+11*c.variation+5*cloud+2*grain,61+30*c.variation+8*cloud+4*grain,43+17*c.variation+5*cloud+2*grain];
            const tile=blend([122,112,91],green,c.edge);
            return material(blend(finish,tile,band),.00036*grain+(.005*c.edge+.0008*bevel)*band,mix(.25,.33+.5*c.edge,band));
        }
        case 'fluted_walnut': {
            const cap=smooth(.87,.884,y)*(1-smooth(.91,.923,y)), band=1-smooth(.922,.930,y);
            const base=1-smooth(.075,.085,y), flutes=(.5+.5*Math.cos(x/.04*2*Math.PI))**1.25;
            const vertical=noise(u,v,156,12,seed+17);
            const lower=tint([104,65,41],10*cloud+8*vertical+4*grain-18*flutes+21*cap+9*base);
            return material(blend(tint([183,139,112],gypsum(u,v,cloud,grain)),lower,band),.00038*grain+(.009-.004*flutes+.011*cap+.005*base)*band,.42);
        }
        case 'exposed_brick': {
            const c=courses(x,y,.24,.075,7,80,.12,.008,.004,seed);
            const brick=tint([159,87,59],40*c.variation+13*cloud+12*grain+8*grit);
            const mortar=tint([171,152,127],10*cloud+9*grain+5*grit);
            return material(blend(mortar,brick,c.edge),.006*c.edge+.00082*grain,.23);
        }
        case 'limewash': {
            const c=courses(x,y,.24,.15,10,40,.12,.004,.0025,seed);
            const band=1-smooth(.12,.128,y);
            const base=blend([147,123,101],tint([153,91,60],29*c.variation+11*cloud+6*grain),c.edge);
            return material(blend(tint([215,200,178],gypsum(u,v,cloud,grain)),base,band),.00062*grain+(.003+.003*c.edge)*band,.22);
        }
        case 'olive_stucco': {
            const band=1-smooth(.126,.133,y);
            const seam=Math.min(mod(x,1.2),1.2-mod(x,1.2));
            const line=(1-smooth(.001,.004,seam))*(1-band);
            const reveal=1-smooth(.003,.010,Math.abs(y-.142));
            const lime=tint([195,176,146],19*cloud+8*grain);
            const olive=tint([108,108,76],gypsum(u,v,cloud,grain)-24*line-23*reveal);
            return material(blend(olive,lime,band),.00065*grain+.008*band-.0035*line-.003*reveal,.30);
        }
        default: throw new Error('Unsupported finish '+name);
    }
}
const crcTable=Uint32Array.from({length:256},(_,i)=>{
    for(let b=0;b<8;b++)i=i&1?(i>>>1)^0xedb88320:i>>>1;
    return i>>>0;
});
function chunk(type,data) {
    const name=Buffer.from(type); let crc=0xffffffff;
    for(const bytes of [name,data])for(const value of bytes)crc=(crc>>>8)^crcTable[(crc^value)&255];
    const length=Buffer.alloc(4), tail=Buffer.alloc(4);
    length.writeUInt32BE(data.length); tail.writeUInt32BE((crc^0xffffffff)>>>0);
    return Buffer.concat([length,name,data,tail]);
}
function png(filename,w,h,channels,data) {
    const header=Buffer.alloc(13);header.writeUInt32BE(w);header.writeUInt32BE(h,4);
    header[8]=8;header[9]=channels===4?6:2;
    const stride=w*channels;
    const scan=Buffer.alloc((stride+1)*h);
    for(let y=0;y<h;y++) {
        const input=(h-1-y)*stride,output=y*(stride+1);
        scan[output]=1;
        for(let x=0;x<stride;x++)scan[output+x+1]=data[input+x]-(x>=channels?data[input+x-channels]:0);
    }
    fs.writeFileSync(filename,Buffer.concat([Buffer.from([137,80,78,71,13,10,26,10]),chunk('IHDR',header),chunk('IDAT',deflateSync(scan,{level:6})),chunk('IEND',Buffer.alloc(0))]));
}
const pix=(x)=>Math.round(clamp(x,0,255));
const byte=(x)=>pix(x*255);
for(const [index,[role,name,span]] of catalogue.entries()){
    if(selectedFinish && name!==selectedFinish) continue;
    if(!name||!span)throw new Error('Invalid texture specification');
    const w=1024,h=role==='wall'?2048:1024,depth=role==='wall'?6:(name==='limestone' || name==='limestone_oat')?2.4:span;
    const base=Buffer.alloc(w*h*3),normal=Buffer.alloc(w*h*3),height=new Float32Array(w*h);
    const mask=name==='green_glaze'?Buffer.alloc(w*h*4):null,seed=701+index*127;
    for(let y=0;y<h;y++)for(let x=0;x<w;x++){
        const u=(x+.5)/w,v=(y+.5)/h,i=y*w+x;
        const [r,g,b,e,s]=sample(name,u*span,v*depth,u,v,seed);
        base[i*3]=pix(r);base[i*3+1]=pix(g);base[i*3+2]=pix(b);height[i]=e;
        if(mask)mask[i*4+3]=byte(s);
    }
    for(let y=0;y<h;y++)for(let x=0;x<w;x++){
        const i=y*w+x;
        const a=(height[y*w+(x+1)%w]-height[y*w+(x+w-1)%w])*.5*w/span;
        const top=role==='wall'?Math.min(y+1,h-1):(y+1)%h,bottom=role==='wall'?Math.max(y-1,0):(y+h-1)%h;
        const b=(height[top*w+x]-height[bottom*w+x])*.5*h/depth;
        const norm=Math.hypot(a,b,1);
        normal[i*3]=byte(.5-.5*a/norm);normal[i*3+1]=byte(.5-.5*b/norm);normal[i*3+2]=byte(.5+.5/norm);
    }
    const prefix=path.join(destination,'finish_'+role+'_'+name);
    png(prefix+'.png',w,h,3,base);png(prefix+'_normal.png',w,h,3,normal);
    if(mask)png(prefix+'_smoothness.png',w,h,4,mask);

    if(role==='wall'){
        const size=256, swatch=Buffer.alloc(size*size*3);
        for(let y=0;y<size;y++)for(let x=0;x<size;x++){
            const mx=(x+.5)/size*1.35,my=(y+.5)/size*1.45;
            const [r,g,b]=sample(name,mx,my,mx/span,my/depth,seed),i=(y*size+x)*3;
            swatch[i]=pix(r);swatch[i+1]=pix(g);swatch[i+2]=pix(b);
        }
        png(prefix+'_swatch.png',size,size,3,swatch);
    }
    console.log(role,name,w+'x'+h);
}

