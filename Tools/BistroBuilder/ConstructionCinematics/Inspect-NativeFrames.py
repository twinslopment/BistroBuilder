"""Diagnostic contact sheet: unretouched native crops, labelled outside the image."""
from pathlib import Path
from PIL import Image, ImageDraw
import sys, math
repo=Path(sys.argv[1]);code=sys.argv[2]
build=repo/'Builds/Windows/EditorV2_ConstructionEffectsQuality_20261019'
run=Path((build/'CinematicReview'/f'LATEST_{code}.txt').read_text(encoding='utf-8-sig').strip())
assert any(f'REVISION={r}' in (run/'conditions.txt').read_text() for r in (5,6))
out=build/'FrameInspection';out.mkdir(exist_ok=True)
for kind in ('muro','habitacion'):
    label=f'{code}_{kind}'
    frames=sorted((run/'frames'/label).glob('*.jpg'))
    sheet=Image.new('RGB',(8*248,math.ceil(len(frames)/8)*232),'#ede7dc')
    draw=ImageDraw.Draw(sheet)
    for i,path in enumerate(frames):
        with Image.open(path) as source:
            crop=source.crop((590,105,1580,935))
            crop.thumbnail((248,208),Image.Resampling.LANCZOS)
            x=i%8*248;y=i//8*232
            sheet.paste(crop,(x,y))
            draw.text((x+5,y+210),f'{label} / frame {i:03}',fill='#34281e')
    sheet.save(out/f'{label}_all_frames.jpg',quality=95)
    print(out/f'{label}_all_frames.jpg')
