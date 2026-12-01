// QA contact sheet: copies actual player pixels without resizing or retouching.
const fs = require('fs');
const path = require('path');
const sharp = require('sharp');
const repo = path.resolve(__dirname, '../..');
const evidence = path.join(repo, 'output/UIVisualMigration/2026-11-06');
const rois = [
  {left:6, top:0, width:52, height:98},
  {left:227, top:0, width:70, height:98},
  {left:445, top:0, width:52, height:98},
  {left:1109, top:0, width:128, height:98},
];
(async () => {
  const width = rois.reduce((sum, roi) => sum + roi.width, 0) + (rois.length+1)*8;
  const height = 236;
  const layers = [];
  for (const [index, folder] of ['HudAnimado', 'HudNitido'].entries()) {
    const file = path.join(evidence, folder, 'clima-Cloudy.png');
    const meta = await sharp(file).metadata();
    if (meta.width !== 1280 || meta.height !== 720) throw new Error(`Unexpected physical player resolution: ${file}`);
    const strip = await sharp(file).extract({left:0, top:622, width:1280, height:98}).png().toBuffer();
    let x = 8;
    const title = index ? 'Ahora · píxeles del ejecutable' : 'Antes · píxeles del ejecutable';
    const header = `<svg xmlns="http://www.w3.org/2000/svg" width="${width}" height="20"><text x="8" y="15" fill="#e7dbbe" font-family="Arial" font-size="12">${title}</text></svg>`;
    layers.push({input:Buffer.from(header),left:0,top:index*118});
    for (const roi of rois) {
      layers.push({input:await sharp(strip).extract(roi).png().toBuffer(),left:x,top:index*118+20});
      x += roi.width+8;
    }
  }
  const target=path.join(evidence,'HudNitido/iconos-antes-despues-100pct.png');
  await sharp({create:{width,height,channels:4,background:'#131514'}}).composite(layers).png().toFile(target);
  fs.writeFileSync(path.join(evidence,'HudNitido/comparison-source.json'),JSON.stringify({
    before:'../HudAnimado/clima-Cloudy.png',after:'clima-Cloudy.png',physicalResolution:[1280,720],
    interpolation:'None. Original player pixels copied 1:1; only captions and spacing are added.',rois
  },null,2)+'\n');
  console.log(target);
})().catch(error=>{console.error(error);process.exit(1)});
