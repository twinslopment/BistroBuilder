// Reproduce the approved SVG artwork without redrawing paths or modifying the logo.
// Run with NODE_PATH pointing to the installed sharp package directory.
const fs = require('fs');
const path = require('path');
const crypto = require('crypto');
const sharp = require('sharp');
const root = path.resolve(__dirname, '../..');
const source = path.join(root, 'Temp/TopbarV21Integration/Source');
const approved = path.join(source, 'DesignReferences/TopBar/V21_V30');
const target = path.join(root, 'Assets/Resources/BistroBuilder/UI/TopbarV21');
const slug = s => s.normalize('NFD').replace(/[\u0300-\u036f]/g, '');
function meta(file) {
  const guid = crypto.createHash('md5').update('BistroBuilder.V21.' + path.relative(root,file)).digest('hex');
  fs.writeFileSync(file+'.meta', `fileFormatVersion: 2\nguid: ${guid}\nTextureImporter:\n  serializedVersion: 13\n  mipmaps:\n    enableMipMap: 0\n  isReadable: 0\n  textureFormat: 1\n  maxTextureSize: 2048\n  textureSettings:\n    serializedVersion: 2\n    filterMode: 1\n    aniso: 1\n    mipBias: 0\n    wrapU: 1\n    wrapV: 1\n    wrapW: 1\n  npotScale: 0\n  textureCompression: 0\n  alphaIsTransparency: 1\n  textureType: 8\n  spriteMode: 1\n  spritePixelsToUnits: 100\n  spritePivot: {x: 0.5, y: 0.5}\n  spriteMeshType: 1\n  sRGBTexture: 1\n`);
}
async function png(name, svg) {
  // CSS composites these translucent layers in sRGB. Precompose the material
  // over the satin bar so a Linear-color Unity project does not brighten it.
  if(name==='Selected') svg=svg.replace('<defs>','<defs><linearGradient id="cssBase" x2="0" y2="1"><stop stop-color="#15181b"/><stop offset=".19" stop-color="#0a0c0e"/><stop offset=".65" stop-color="#060709"/><stop offset="1" stop-color="#0b0e11"/></linearGradient>')
    .replace('</defs>','</defs><rect x=".5" y=".5" width="127" height="99" rx="9" fill="url(#cssBase)"/>');
  const file = path.join(target,name+'.png');
  await sharp(Buffer.from(svg)).png().toFile(file); meta(file);
}
(async()=>{
  fs.mkdirSync(target,{recursive:true});
  fs.cpSync(approved, path.join(root,'DesignReferences/TopBar/V21_V30'),{recursive:true});
  const logo=path.join(target,'Logo.png');
  fs.copyFileSync(path.join(approved,'assets/Logotipo_Bistro_Builder_Original.png'),logo); meta(logo);
  const html=fs.readFileSync(path.join(approved,'index.html'),'utf8');
  const icons=[...html.matchAll(/data-section="([^"]+)"[^>]*><span class="icon-stage">(<svg[\s\S]*?<\/svg>)/g)];
  if(icons.length!==10) throw Error('Expected the ten original SVG icons');
  for(const [,name,svg] of icons){
    const paths=svg.replace(/^<svg[^>]*>/,'').replace(/<\/svg>$/,'');
    fs.writeFileSync(path.join(target,slug(name)+'.svg.txt'),svg);
    await png(slug(name),`<svg xmlns="http://www.w3.org/2000/svg" width="432" height="432" viewBox="-4 -4 72 72"><defs><filter id="glow" x="-30%" y="-30%" width="160%" height="160%"><feDropShadow dx="0" dy="0" stdDeviation="1.6" flood-color="#f5f7f5" flood-opacity=".47"/></filter></defs><g color="#ededee" fill="none" stroke="currentColor" stroke-width="2.15" stroke-linecap="round" stroke-linejoin="round" filter="url(#glow)">${paths}</g></svg>`);
  }
  await png('Bar',`<svg xmlns="http://www.w3.org/2000/svg" width="8" height="216"><defs><linearGradient id="b" x2="0" y2="1"><stop stop-color="#171a1d"/><stop offset=".19" stop-color="#0a0c0e"/><stop offset=".65" stop-color="#060709"/><stop offset="1" stop-color="#0b0e11"/></linearGradient><linearGradient id="s" x2="0" y2="1"><stop stop-color="white" stop-opacity=".063"/><stop offset="1" stop-color="white" stop-opacity="0"/></linearGradient></defs><path fill="url(#b)" d="M0 0h8v216H0z"/><path fill="url(#s)" d="M0 0h8v36H0z"/><path stroke="#f7f8f9" stroke-opacity=".34" d="M0 1h8"/><path stroke="#7b838c" stroke-width="2" d="M0 215h8"/></svg>`);
  await png('Selected',`<svg xmlns="http://www.w3.org/2000/svg" width="512" height="400" viewBox="0 0 128 100"><defs><linearGradient id="l" x2="0" y2="1"><stop stop-color="#ffffff" stop-opacity=".188"/><stop offset=".84" stop-color="#f2f9ff" stop-opacity=".031"/></linearGradient><radialGradient id="r" cx=".5" cy="0" r=".68"><stop stop-color="#e6eef1" stop-opacity=".176"/><stop offset="1" stop-color="#e6eef1" stop-opacity="0"/></radialGradient></defs><rect x=".5" y=".5" width="127" height="99" rx="9" fill="url(#l)"/><rect x=".5" y=".5" width="127" height="99" rx="9" fill="url(#r)" stroke="#eaf8ff" stroke-opacity=".46"/></svg>`);
  await png('Underline',`<svg xmlns="http://www.w3.org/2000/svg" width="512" height="96" viewBox="0 0 128 24"><defs><filter id="g" x="-50%" y="-200%" width="200%" height="500%"><feGaussianBlur stdDeviation="3"/></filter></defs><path d="M23 12h82" stroke="#c4e9ff" stroke-width="4" opacity=".65" filter="url(#g)"/><path d="M23 12h82" stroke="#effaff" stroke-width="2" stroke-linecap="round"/></svg>`);
  console.log('Imported exact logo and '+icons.length+' original SVGs; generated CSS gradient materials.');
})().catch(e=>{console.error(e);process.exit(1)});
