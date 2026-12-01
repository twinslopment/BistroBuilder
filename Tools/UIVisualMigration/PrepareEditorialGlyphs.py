"""Preserve the supplied category silhouettes as scalable signed distance fields."""
from pathlib import Path
import hashlib, json
import numpy as np
from PIL import Image
repo=Path(__file__).resolve().parents[2]
source=repo/'DesignReferences/EditorEditorial/REFERENCE_20261116.png'
output=repo/'Integration/ApprovedEditorV2/UnityProject/Assets/Resources/BistroBuilder/UI/EditorEditorial/Glyphs'
output.mkdir(parents=True,exist_ok=True)
reference=Image.open(source).convert('RGB')
def edt_line(f):
    n=len(f);v=np.zeros(n,dtype=np.int32);z=np.empty(n+1);d=np.empty(n);k=0;z[0]=-1e20;z[1]=1e20
    for q in range(1,n):
        s=((f[q]+q*q)-(f[v[k]]+v[k]*v[k]))/(2*q-2*v[k])
        while s<=z[k]:
            k-=1;s=((f[q]+q*q)-(f[v[k]]+v[k]*v[k]))/(2*q-2*v[k])
        k+=1;v[k]=q;z[k]=s;z[k+1]=1e20
    k=0
    for q in range(n):
        while z[k+1]<q:k+=1
        d[q]=(q-v[k])**2+f[v[k]]
    return d
def distance(seeds):
    f=np.where(seeds,0.,1e9)
    for y in range(f.shape[0]):f[y,:]=edt_line(f[y,:])
    for x in range(f.shape[1]):f[:,x]=edt_line(f[:,x])
    return np.sqrt(f)
boxes=[]
for index in range(9):
    x=round(174.5-index*3.6);y=242+index*51;box=(x,y,x+35,y+35);boxes.append(box)
    pixels=np.asarray(reference.crop(box),dtype=np.float64);luma=pixels@np.array([.2126,.7152,.0722])
    if index==0:
        background=np.percentile(luma,30);alpha=(luma-background)/(230-background)
    else:
        background=np.percentile(luma,90);alpha=(background-luma)/(background-35)
    matte=Image.fromarray(np.uint8(np.clip(alpha,0,1)*255)).resize((280,280),Image.Resampling.LANCZOS)
    ink=np.asarray(matte)>127
    if not 20<np.count_nonzero(ink)<ink.size*.55:raise RuntimeError('Invalid reference glyph extraction: '+str(index))
    signed=distance(~ink)-distance(ink)
    encoded=np.uint8(np.clip(.5+signed/64,0,1)*255)
    image=Image.fromarray(np.stack([encoded,encoded,encoded,np.full_like(encoded,255)],axis=2))
    path=output/f'Category{index}.png';image.save(path)
toolbar={
 'EditSelect':(319,849,359,889),'EditBuild':(440,849,480,889),
 'EditWalls':(551,849,591,889),'EditSurfaces':(665,849,705,889),
 'EditMove':(822,849,862,889),'EditRotate':(918,849,958,889),
 'EditDuplicate':(1018,849,1058,889),'EditDelete':(1122,849,1162,889),
 'EditGrid':(1296,849,1336,889),'EditSnap':(1415,849,1455,889),
 'EditViews':(1534,859,1574,899)}
for name,box in toolbar.items():
    pixels=np.asarray(reference.crop(box),dtype=float);luma=pixels@np.array([.2126,.7152,.0722]);background=np.percentile(luma,90)
    alpha=np.clip((background-luma)/(background-35),0,1)
    matte=Image.fromarray(np.uint8(alpha*255)).resize((320,320),Image.Resampling.LANCZOS);ink=np.asarray(matte)>127
    assert 20<np.count_nonzero(ink)<ink.size*.55,name
    signed=distance(~ink)-distance(ink);encoded=np.uint8(np.clip(.5+signed/64,0,1)*255)
    Image.fromarray(np.stack([encoded,encoded,encoded,np.full_like(encoded,255)],axis=2)).save(output/(name+'.png'))
(output/'provenance.json').write_text(json.dumps({'sourceSha256':hashlib.sha256(source.read_bytes()).hexdigest(),'referenceSize':reference.size,'boxes':boxes,'toolbarBoxes':toolbar,'encoding':'linear signed distance, contour 0.5, spread 32 texels, 8 texels/reference pixel'},indent=2),encoding='utf-8')
print('Nine categories and eleven toolbar silhouettes published as distance fields')
