"""Decode unchanged small GLB geometry missing from the native visual library.
Coordinate conversion follows the project's glTFast Jobs.cs: mirror X, invert UV Y,
and reverse triangle winding. Imported transforms must be identity for this path.
"""
from pathlib import Path
import json, os, re, struct, hashlib
import numpy as np
repo=Path(__file__).resolve().parents[2]
if os.name=='nt':repo=Path('\\\\?\\'+str(repo))
assets=repo/'Integration/ApprovedEditorV2/UnityProject/Assets'
native=assets/'Resources/BistroBuilder/Rendering/Meshes'
root=assets/'Generated/BistroBuilder/SAVIC'
sources={re.search(r'^guid: (\w+)',p.read_text(),re.M)[1]:Path(str(p)[:-5]) for p in (root/'SourceMirror').rglob('*.glb.meta')}
needed=set()
for prefab in (root/'Published').rglob('*.prefab'):
    needed.update(re.findall(r'm_SourcePrefab: \{fileID: -?\d+, guid: (\w+)',prefab.read_text(encoding='utf-8-sig')))
output=repo/'output/UIVisualMigration/2026-11-16/EditorReference/mesh-recovery/direct'
output.mkdir(parents=True,exist_ok=True)
count=0
for guid in sorted(needed.intersection(sources)):
    if any('_gltf' not in p.stem for p in native.glob(guid+'_*.asset')):continue
    source=sources[guid]
    with source.open('rb') as stream:
        magic,version,length=struct.unpack('<III',stream.read(12));assert magic==0x46546c67 and version==2
        chunks={}
        while stream.tell()<length:
            size,kind=struct.unpack('<II',stream.read(8));chunks[kind]=stream.read(size)
    gltf=json.loads(chunks[0x4e4f534a]);binary=chunks[0x004e4942]
    assert not gltf.get('extensionsRequired'), 'Compressed GLB needs its original importer'
    for node in gltf.get('nodes',[]):
        assert np.allclose(node.get('matrix',np.eye(4).flatten().tolist()),np.eye(4).flatten()), 'Non-identity mesh transform'
        assert not any(k in node for k in ['translation','rotation','scale','skin']), 'Node requires its original transform pipeline'
    assert len(gltf['meshes'])==1,'Multiple imported meshes require an explicit publication'
    def read(index):
        a=gltf['accessors'][index];assert 'sparse' not in a
        view=gltf['bufferViews'][a['bufferView']];dtype=np.dtype({5120:'i1',5121:'u1',5122:'<i2',5123:'<u2',5125:'<u4',5126:'<f4'}[a['componentType']]);width={'SCALAR':1,'VEC2':2,'VEC3':3,'VEC4':4}[a['type']]
        return np.ndarray((a['count'],width),dtype=dtype,buffer=binary,offset=view.get('byteOffset',0)+a.get('byteOffset',0),strides=(view.get('byteStride',width*dtype.itemsize),dtype.itemsize)).copy()
    vertices=[];normals=[];uv=[];submeshes=[]
    for primitive in gltf['meshes'][0]['primitives']:
        assert primitive.get('mode',4)==4
        attr=primitive['attributes'];pos=read(attr['POSITION']).astype(float);nor=read(attr['NORMAL']).astype(float) if 'NORMAL' in attr else None;tex=read(attr['TEXCOORD_0']).astype(float) if 'TEXCOORD_0' in attr else np.zeros((len(pos),2))
        pos[:,0]*=-1
        if nor is not None:nor[:,0]*=-1
        tex[:,1]=1-tex[:,1]
        indices=read(primitive['indices']).astype(int).reshape(-1,3);assert indices.min()>=0 and indices.max()<len(pos)
        indices=indices[:,[0,2,1]]+len(vertices)
        vertices.extend(dict(zip(['x','y','z'],p)) for p in pos)
        if nor is not None:normals.extend(dict(zip(['x','y','z'],p)) for p in nor)
        uv.extend(dict(zip(['x','y'],p)) for p in tex)
        submeshes.append({'triangles':indices.reshape(-1).tolist()})
    assert len(vertices)<=250000 and np.isfinite(np.array([[p['x'],p['y'],p['z']] for p in vertices])).all()
    materials=[]
    for index,material in enumerate(gltf.get('materials',[])):
        pbr=material.get('pbrMetallicRoughness',{});textures={}
        for name,info in [('baseColorTexture',pbr.get('baseColorTexture')),('metallicRoughnessTexture',pbr.get('metallicRoughnessTexture')),('normalTexture',material.get('normalTexture'))]:
            if not info:continue
            image=gltf['images'][gltf['textures'][info['index']]['source']];view=gltf['bufferViews'][image['bufferView']]
            path=assets/'Resources/BistroBuilder/Rendering/Recovered'/guid/(str(index)+'-'+name+('.jpg' if image['mimeType']=='image/jpeg' else '.png'))
            path.parent.mkdir(parents=True,exist_ok=True);content=binary[view.get('byteOffset',0):view.get('byteOffset',0)+view['byteLength']]
            if not path.exists() or path.read_bytes()!=content:path.write_bytes(content)
            textures[name]=path.relative_to(assets.parent).as_posix()
        materials.append({'baseColor':dict(zip(['r','g','b','a'],pbr.get('baseColorFactor',[1,1,1,1]))),'metallic':pbr.get('metallicFactor',1),'roughness':pbr.get('roughnessFactor',1),'textures':[{'property':k,'path':v} for k,v in textures.items()]})
    data={'key':guid+'_gltf0','vertices':vertices,'normals':normals,'uv':uv,'submeshes':submeshes,'materials':materials}
    (output/(guid+'.json')).write_text(json.dumps(data,separators=(',',':')),encoding='utf-8')
    (output/(guid+'-provenance.txt')).write_text('Original GLB SHA256: '+hashlib.sha256(source.read_bytes()).hexdigest()+'\nVertices: '+str(len(vertices))+'\nSource mesh: 0\nConversion: glTFast coordinate convention; no simplification or geometry substitution.\n',encoding='utf-8')
    count+=1
print('Missing small GLB payloads: '+str(count))
