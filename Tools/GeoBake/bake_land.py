import json, math, struct, sys
import numpy as np, mapbox_earcut as earcut
src, dst = sys.argv[1], sys.argv[2]
def merc(lat):
    lat = max(-85.0, min(85.0, lat))
    return math.degrees(math.log(math.tan(math.pi/4 + math.radians(lat)/2)))
V=[]; I=[]; R=[]
for f in json.load(open(src))['features']:
    g=f['geometry']; polys = g['coordinates'] if g['type']=='MultiPolygon' else [g['coordinates']]
    for poly in polys:
        base=len(V); pts=[]; ends=[]
        for ring in poly:
            ring = ring[:-1] if ring[0]==ring[-1] else ring
            R.append((len(V)+len(pts), len(ring)))
            pts += [(lon, merc(lat)) for lon,lat in ring]; ends.append(len(pts))
        tri = earcut.triangulate_float64(np.array(pts,dtype=np.float64), np.array(ends,dtype=np.uint32))
        V += pts; I += [base+int(t) for t in tri]
with open(dst,'wb') as o:
    o.write(struct.pack('<i',len(V))); o.write(b''.join(struct.pack('<ff',x,y) for x,y in V))
    o.write(struct.pack('<i',len(I))); o.write(struct.pack('<%di'%len(I),*I))
    o.write(struct.pack('<i',len(R))); o.write(b''.join(struct.pack('<ii',a,b) for a,b in R))
print(len(V), len(I)//3, len(R))
