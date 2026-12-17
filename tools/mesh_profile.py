"""Usage: mesh_profile.py <bundle key as in Windows.json> <mesh node name>

Prints the mesh's extent in x and y for every 2 cm along z: where the guard is, which way the blade points."""
import sys, json, os
import numpy as np, UnityPy
from UnityPy.helpers.MeshHelper import MeshHandler
W='D:/SPT/EscapeFromTarkov_Data/StreamingAssets/Windows'
man=json.load(open(os.path.join(W,'Windows.json'),encoding='utf8'))
key=sys.argv[1]; want=sys.argv[2]
deps=[d for d in man.get(key,{}).get('Dependencies',[]) if d not in ('shaders','cubemaps')]
env=UnityPy.load(*[os.path.join(W,x) for x in [key]+deps])
for o in env.objects:
    if o.type.name!='MeshFilter': continue
    d=o.read(); go=d.m_GameObject.read()
    if go.m_Name!=want or d.m_Mesh.path_id==0: continue
    h=MeshHandler(d.m_Mesh.read()); h.process()
    v=np.array(h.m_Vertices,dtype=float).reshape(-1,3)
    for a in np.arange(v[:,2].min(), v[:,2].max(), 0.02):
        s=v[(v[:,2]>=a)&(v[:,2]<a+0.02)]
        if len(s): print(f"z {a:+.3f}..{a+0.02:+.3f}: x {s[:,0].min():+.3f}..{s[:,0].max():+.3f}  y {s[:,1].min():+.3f}..{s[:,1].max():+.3f}")
    break
