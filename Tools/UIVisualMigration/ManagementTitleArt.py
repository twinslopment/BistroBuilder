"""Rasterize the same local Segoe Script titles used by the approved HTML.

Only title artwork is emitted; the font file is not copied/distributed.
"""
from pathlib import Path
from PIL import Image,ImageDraw,ImageFont,ImageFilter
ROOT=Path(__file__).resolve().parents[2]
DEST=ROOT/'Integration/ApprovedEditorV2/UnityProject/Assets/Resources/BistroBuilder/UI/Management'
DEST.mkdir(parents=True,exist_ok=True)
for title in ['Inventario','Proveedores','Reservas']:
    im=Image.new('RGBA',(872,268))
    size=151
    while True:
        font=ImageFont.truetype('C:/Windows/Fonts/segoesc.ttf',size)
        box=font.getbbox(title)
        if box[2]-box[0]<840:break
        size-=1
    x=(872-(box[2]-box[0]))/2-box[0];y=(268-(box[3]-box[1]))/2-box[1]
    shadow=Image.new('RGBA',im.size)
    ImageDraw.Draw(shadow).text((x+2,y+6),title,font=font,fill=(0,0,0,140))
    im.alpha_composite(shadow.filter(ImageFilter.GaussianBlur(3)))
    ImageDraw.Draw(im).text((x,y),title,font=font,fill=(248,237,205,255))
    im.save(DEST/(title.lower()+'-title.png'))
print('Prepared the three approved script titles.')
