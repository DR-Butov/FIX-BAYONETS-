"""Usage: rest_pose.py <knife bundle key> ...

Prints bone_mele's rest pose in the knife model's root (position, Unity quaternion xyzw): BayonetPin.cs uses it."""
import sys, os, numpy as np, UnityPy
sys.path.insert(0, os.path.dirname(__file__))
W='D:/SPT/EscapeFromTarkov_Data/StreamingAssets/Windows'
from place_bayonet import qm, loc, find  # noqa
def quat(R):
    t=np.trace(R)
    if t>0:
        s=0.5/np.sqrt(t+1); w=0.25/s; x=(R[2,1]-R[1,2])*s; y=(R[0,2]-R[2,0])*s; z=(R[1,0]-R[0,1])*s
    else:
        i=np.argmax(np.diag(R))
        if i==0:
            s=2*np.sqrt(1+R[0,0]-R[1,1]-R[2,2]); w=(R[2,1]-R[1,2])/s; x=0.25*s; y=(R[0,1]+R[1,0])/s; z=(R[0,2]+R[2,0])/s
        elif i==1:
            s=2*np.sqrt(1+R[1,1]-R[0,0]-R[2,2]); w=(R[0,2]-R[2,0])/s; x=(R[0,1]+R[1,0])/s; y=0.25*s; z=(R[1,2]+R[2,1])/s
        else:
            s=2*np.sqrt(1+R[2,2]-R[0,0]-R[1,1]); w=(R[1,0]-R[0,1])/s; x=(R[0,2]+R[2,0])/s; y=(R[1,2]+R[2,1])/s; z=0.25*s
    return np.array([x,y,z,w])
for b in sys.argv[1:]:
    env=UnityPy.load(os.path.join(W,b))
    for o in env.objects:
        if o.type.name=='Transform':
            t=o.read()
            if t.m_Father.path_id==0 and t.m_GameObject.read().m_Name.endswith('.generated') and 'simple' not in t.m_GameObject.read().m_Name:
                M=find(t,np.eye(4),'bone_mele')
                if M is not None:
                    R=M[:3,:3]; print(b.split('/')[-1], t.m_GameObject.read().m_Name, 'pos', M[:3,3].round(5).tolist(), 'quat xyzw', quat(R).round(5).tolist(), 'scale', np.linalg.norm(R,axis=0).round(4).tolist())
