"""Extract only decorative artwork/material from the user-supplied reference.
Interactive UI, labels, product data and controls are rendered natively.
"""
from pathlib import Path
from PIL import Image, ImageDraw, ImageFilter
import numpy as np

ROOT=Path(__file__).resolve().parents[2]
SOURCE=ROOT/'DesignReferences/EditorEditorial/REFERENCE_20261116.png'
TARGET=ROOT/'Integration/ApprovedEditorV2/UnityProject/Assets/Resources/BistroBuilder/UI/EditorEditorial'

def main():
    source=Image.open(SOURCE).convert('RGBA')
    assert source.size==(1672,941)
    TARGET.mkdir(parents=True,exist_ok=True)
    rail=source.crop((0,0,174,829));mask=Image.new('L',(696,3316))
    ImageDraw.Draw(mask).polygon([(0,0),(696,0),(396,3316),(0,3316)],fill=255)
    mask=mask.resize(rail.size,Image.Resampling.LANCZOS)
    rail.putalpha(mask);rail.save(TARGET/'BrandRail.png')
    foot=source.crop((0,812,256,941));mask=Image.new('L',(1024,516))
    ImageDraw.Draw(mask).polygon([(0,0),(1024,108),(920,516),(0,516)],fill=255)
    mask=mask.resize(foot.size,Image.Resampling.LANCZOS)
    foot.putalpha(mask);foot.save(TARGET/'ToolsBrand.png')
    # No text or controls are present in these material/crease samples.
    # Preserve the reference's real fine grain at one texel per UI unit;
    # remove broad lighting before tiling, rather than stretching 65 rows.
    sample=source.crop((178,0,620,65)).convert('RGB')
    noise=np.asarray(sample,dtype=np.float32)-np.asarray(sample.filter(ImageFilter.GaussianBlur(3)),dtype=np.float32)
    base=np.median(np.asarray(source.crop((185,188,307,201)))[:,:,:3],axis=(0,1))
    texture=np.empty((512,512,3),dtype=np.float32)
    for y in range(512):
        for x in range(512):texture[y,x]=base+noise[y%65,x%442]*.8
    Image.fromarray(np.clip(texture,0,255).astype('uint8')).convert('RGBA').save(TARGET/'PaperGrain.png')
    for name,box in [('PaperFoldTop',(178,68,632,100)),('PaperFoldBottom',(100,756,303,828)),('PaperFoldRight',(1345,780,1672,828)),('PaperFoldFooter',(256,828,1672,847))]:
        piece=source.crop(box);w,h=piece.size;yy,xx=np.mgrid[:h,:w];fade=np.minimum(np.minimum(xx,w-1-xx)/12,np.minimum(yy,h-1-yy)/min(12,h/3))
        piece.putalpha(Image.fromarray((np.clip(fade,0,1)*190).astype('uint8')));piece.save(TARGET/(name+'.png'))
    print('Reference decorative assets prepared; no game data or controls baked into panels.')

if __name__=='__main__':main()
