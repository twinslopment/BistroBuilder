// Rasterize the exact approved paths at their final pixel dimensions. No baked halo.
const fs=require('fs'),path=require('path'),crypto=require('crypto'),sharp=require('sharp');
const root=path.resolve(__dirname,'../..'),output=path.join(root,'Assets/Resources/BistroBuilder/UI/TopbarV21/Native');
fs.mkdirSync(output,{recursive:true});
const html=fs.readFileSync(path.join(root,'DesignReferences/TopBar/V21_V30/index.html'),'utf8');
(async()=>{
 for(const [,name,svg] of html.matchAll(/data-section="([^"]+)"[^>]*><span class="icon-stage">(<svg[\s\S]*?<\/svg>)/g)){
  const body=svg.replace(/^<svg[^>]*>/,'').replace(/<\/svg>$/,'');
  for(const size of [33,38]){
   const file=path.join(output,name.normalize('NFD').replace(/[\u0300-\u036f]/g,'')+'_'+size+'.png');
   const data=`<svg xmlns="http://www.w3.org/2000/svg" width="${size+4}" height="${size+4}"><svg x="2" y="2" width="${size}" height="${size}" viewBox="0 0 64 64" color="#ededee" fill="none" stroke="currentColor" stroke-width="2.15" stroke-linecap="round" stroke-linejoin="round">${body}</svg></svg>`;
   await sharp(Buffer.from(data)).png().toFile(file);
   fs.writeFileSync(file+'.meta',`fileFormatVersion: 2\nguid: ${crypto.createHash('md5').update('BistroBuilder.V21.Native.'+path.basename(file)).digest('hex')}\nTextureImporter:\n  serializedVersion: 13\n  mipmaps:\n    enableMipMap: 0\n  textureType: 8\n  spriteMode: 1\n  spritePixelsToUnits: 100\n  spriteMeshType: 1\n  alphaIsTransparency: 1\n  npotScale: 0\n`);
  }
 }
 console.log('Generated 20 pixel-sized sprites from the ten approved SVGs.');
})().catch(e=>{console.error(e);process.exit(1)});
