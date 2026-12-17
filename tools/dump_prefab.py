"""Usage: dump_prefab.py <bundle path> <max depth> [name filters, comma separated]

Prints a bundle prefab's transform tree: name, local position, local rotation (as euler xyz deg), and position in root space."""
import sys, math
import numpy as np
import UnityPy

def qm(q):
    x,y,z,w=q.x,q.y,q.z,q.w
    return np.array([[1-2*(y*y+z*z),2*(x*y-z*w),2*(x*z+y*w)],[2*(x*y+z*w),1-2*(x*x+z*z),2*(y*z-x*w)],[2*(x*z-y*w),2*(y*z+x*w),1-2*(x*x+y*y)]])
def loc(t):
    m=np.eye(4); s=t.m_LocalScale; m[:3,:3]=qm(t.m_LocalRotation)*np.array([s.x,s.y,s.z]); p=t.m_LocalPosition; m[:3,3]=[p.x,p.y,p.z]; return m

def walk(t, M, depth, maxd, filt):
    name=t.m_GameObject.read().m_Name
    p=M[:3,3]
    if depth<=maxd or any(f in name.lower() for f in filt):
        # axes of this transform in root space
        ax=M[:3,:3]
        print(f"{'  '*min(depth,12)}{name}  world=({p[0]:.3f},{p[1]:.3f},{p[2]:.3f})  X=({ax[0,0]:.2f},{ax[1,0]:.2f},{ax[2,0]:.2f}) Y=({ax[0,1]:.2f},{ax[1,1]:.2f},{ax[2,1]:.2f}) Z=({ax[0,2]:.2f},{ax[1,2]:.2f},{ax[2,2]:.2f})")
    for c in t.m_Children:
        c=c.read(); walk(c, M@loc(c), depth+1, maxd, filt)

env=UnityPy.load(sys.argv[1])
maxd=int(sys.argv[2]); filt=sys.argv[3].split(',') if len(sys.argv)>3 else []
for o in env.objects:
    if o.type.name=='Transform':
        t=o.read()
        if t.m_Father.path_id==0:
            print('ROOT', t.m_GameObject.read().m_Name)
            walk(t, np.eye(4), 0, maxd, filt)
