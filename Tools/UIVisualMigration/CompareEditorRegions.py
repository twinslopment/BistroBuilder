"""Show unaltered UI regions from the reference and the real Player capture."""
from pathlib import Path
from PIL import Image, ImageDraw
repo=Path(__file__).resolve().parents[2]
output=repo/'output/UIVisualMigration/2026-11-17/EditorStyleR7'
reference=Image.open(repo/'DesignReferences/EditorEditorial/REFERENCE_20261116.png').convert('RGB')
actual=Image.open(output/'editor-referencia-propiedades-1920.png').convert('RGB').resize(reference.size,Image.Resampling.LANCZOS)
regions={'categorias':(145,230,321,718),'inspector':(1345,160,1672,800),'herramientas':(256,828,1672,941),
         'seleccion-activa':(267,839,412,928),'opciones':(1356,616,1660,756),
         'anadir':(332,437,443,479)}
for name,box in regions.items():
    a,b=reference.crop(box),actual.crop(box)
    canvas=Image.new('RGB',(a.width*2+16,a.height+25),'#30271e')
    canvas.paste(a,(0,25));canvas.paste(b,(a.width+16,25))
    draw=ImageDraw.Draw(canvas);draw.text((6,5),'REFERENCIA',fill='#f4e8d5');draw.text((a.width+22,5),'BUILD',fill='#f4e8d5')
    canvas.save(output/f'comparacion-{name}.png')
print('Reference / Player comparison regions written')
