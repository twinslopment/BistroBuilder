// Evidence only: native player pixels, copied without resizing or retouching.
const fs=require('fs'),path=require('path'),sharp=require('sharp');
const root=path.resolve(__dirname,'../..'),base=path.join(root,'output/UIVisualMigration/2026-11-06');
(async()=>{
 const shots=[
  {folder:'BarraIdentidad',top:98,bottom:98,title:'Antes · superior 98 px / inferior 98 px'},
  {folder:'BarrasGrafito',top:76,bottom:80,title:'Ahora · superior 76 px / inferior 80 px'}
 ];
 const layers=[];let y=0;
 for(const shot of shots){
  const file=path.join(base,shot.folder,'hud-normal-1280.png'),meta=await sharp(file).metadata();
  if(meta.width!==1280||meta.height!==720)throw new Error('Unexpected native capture dimensions: '+file);
  const title=Buffer.from(`<svg xmlns="http://www.w3.org/2000/svg" width="1280" height="24"><text x="12" y="17" fill="#e9dfc9" font-family="Arial" font-size="13">${shot.title}</text></svg>`);
  layers.push({input:title,left:0,top:y});y+=24;
  layers.push({input:await sharp(file).extract({left:0,top:0,width:1280,height:shot.top}).png().toBuffer(),left:0,top:y});y+=shot.top+6;
  layers.push({input:await sharp(file).extract({left:0,top:720-shot.bottom,width:1280,height:shot.bottom}).png().toBuffer(),left:0,top:y});y+=shot.bottom+14;
 }
 const output=path.join(base,'BarrasGrafito/barras-antes-despues-1280.png');
 await sharp({create:{width:1280,height:y,channels:4,background:'#383731'}}).composite(layers).png().toFile(output);
 fs.writeFileSync(path.join(base,'BarrasGrafito/comparison-source.json'),JSON.stringify({physicalResolution:[1280,720],sources:shots,interpolation:'None. Exact player pixels; only titles and spacing are added.'},null,2)+'\n');
 console.log(output);
})().catch(error=>{console.error(error);process.exit(1)});
