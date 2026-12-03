"""Линейные слои Natural Earth (границы) -> бинарный формат: int nv, float2[nv] (lon, mercY), int ni, int[ni] (пары)."""
import json, math, struct, sys

def merc(lat):
    lat = max(-85.0, min(85.0, lat))
    return math.degrees(math.log(math.tan(math.pi / 4 + math.radians(lat) / 2)))

V, I = [], []
for f in json.load(open(sys.argv[1]))['features']:
    g = f['geometry']
    lines = g['coordinates'] if g['type'] == 'MultiLineString' else [g['coordinates']]
    for line in lines:
        base = len(V)
        V += [(lon, merc(lat)) for lon, lat in line]
        for k in range(len(line) - 1):
            I += [base + k, base + k + 1]
with open(sys.argv[2], 'wb') as o:
    o.write(struct.pack('<i', len(V))); o.write(b''.join(struct.pack('<ff', x, y) for x, y in V))
    o.write(struct.pack('<i', len(I))); o.write(struct.pack('<%di' % len(I), *I))
print(len(V), len(I) // 2)
