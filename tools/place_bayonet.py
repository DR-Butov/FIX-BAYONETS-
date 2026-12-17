"""Bone placement for a knife prefab in a weapon slot: the numbers for offsets.json.

Run with UnityPy 1.25 and numpy, on the user's own game files (read only):
  place_bayonet.py <knife bundle> <mesh node name> <ring x,y,z in mesh space> <target x,y,z in anchor space> [weapon|mod]

"weapon": the anchor is a mod_* point (forward -Y, up +Z); "mod": a mod model's root (forward +Z, up +Y).
The ring point comes from tools/mesh_profile.py (the guard's widest slice, on its -Y side).

Mesh +Z (blade tip) goes to the anchor's forward (-Y), mesh -Y (ring side) to the anchor's up (+Z). The anchor has the
weapon's axes (as every mod_* transform does). SlotView.InsertItem puts the item root at the bone with Euler(90,0,0).
Prints the bone's local position and Unity euler angles, then checks them by rebuilding the chain."""
import sys, json, os, math
import numpy as np, UnityPy

W = 'D:/SPT/EscapeFromTarkov_Data/StreamingAssets/Windows'

def qm(q):
    x, y, z, w = q.x, q.y, q.z, q.w
    return np.array([[1-2*(y*y+z*z), 2*(x*y-z*w), 2*(x*z+y*w)], [2*(x*y+z*w), 1-2*(x*x+z*z), 2*(y*z-x*w)], [2*(x*z-y*w), 2*(y*z+x*w), 1-2*(x*x+y*y)]])
def loc(t):
    m = np.eye(4); s = t.m_LocalScale; m[:3, :3] = qm(t.m_LocalRotation) * np.array([s.x, s.y, s.z]); p = t.m_LocalPosition; m[:3, 3] = [p.x, p.y, p.z]; return m
def find(t, M, name):
    if t.m_GameObject.read().m_Name == name:
        return M
    for c in t.m_Children:
        c = c.read(); r = find(c, M @ loc(c), name)
        if r is not None:
            return r
    return None
def rx(a):
    c, s = math.cos(math.radians(a)), math.sin(math.radians(a)); return np.array([[1, 0, 0], [0, c, -s], [0, s, c]])
def ry(a):
    c, s = math.cos(math.radians(a)), math.sin(math.radians(a)); return np.array([[c, 0, s], [0, 1, 0], [-s, 0, c]])
def rz(a):
    c, s = math.cos(math.radians(a)), math.sin(math.radians(a)); return np.array([[c, -s, 0], [s, c, 0], [0, 0, 1]])
def unity_euler(R):  # Quaternion.Euler(x,y,z) = Ry * Rx * Rz
    x = math.degrees(math.asin(max(-1, min(1, -R[1, 2]))))
    y = math.degrees(math.atan2(R[0, 2], R[2, 2]))
    z = math.degrees(math.atan2(R[1, 0], R[1, 1]))
    return x, y, z
def H(R, t=(0, 0, 0)):
    m = np.eye(4); m[:3, :3] = R; m[:3, 3] = t; return m

def main():
    bundle, node = sys.argv[1], sys.argv[2]
    ring = np.array([float(v) for v in sys.argv[3].split(',')])
    target = np.array([float(v) for v in sys.argv[4].split(',')])
    env = UnityPy.load(os.path.join(W, bundle))
    K = None
    for o in env.objects:
        if o.type.name == 'Transform':
            t = o.read()
            if t.m_Father.path_id == 0 and 'simple' not in t.m_GameObject.read().m_Name:
                K = find(t, np.eye(4), node)
                if K is not None:
                    break
    frame = sys.argv[5] if len(sys.argv) > 5 else 'weapon'
    if frame == 'weapon':   # mod_* transforms: forward -Y, up +Z
        Rd = np.column_stack([(-1, 0, 0), (0, 0, -1), (0, -1, 0)]).astype(float)
    else:                   # a mod model's root: forward +Z, up +Y
        Rd = np.column_stack([(-1, 0, 0), (0, -1, 0), (0, 0, 1)]).astype(float)
    D = H(Rd, target - Rd @ ring)
    B = D @ np.linalg.inv(K) @ np.linalg.inv(H(rx(90)))
    R = B[:3, :3]
    print('orthonormal error', np.abs(R @ R.T - np.eye(3)).max().round(6))
    ex, ey, ez = unity_euler(R)
    p = B[:3, 3]
    print(f'"px": {p[0]:.4f}, "py": {p[1]:.4f}, "pz": {p[2]:.4f}, "rx": {ex:.2f}, "ry": {ey:.2f}, "rz": {ez:.2f}')
    # check: rebuild from the numbers as the plugin will
    B2 = H(ry(ey) @ rx(ex) @ rz(ez), p) @ H(rx(90)) @ K
    print('ring lands at', (B2 @ np.append(ring, 1))[:3].round(4), 'tip (0,0,0.213) at', (B2 @ np.array([0, 0, 0.213, 1]))[:3].round(4))

if __name__ == '__main__':
    main()
