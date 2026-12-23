"""Rebuild only the road surface in NingboTech's metric frame."""
import json, math, sys
from pathlib import Path
root=Path(sys.argv[1])
sys.path.insert(0,str(root/'src'))
import kit,sitework
data=json.loads((root/'research/geo/campus_aligned.json').read_text('utf8'))
u=math.cos(math.radians(6))
v=math.sin(math.radians(6))
def adjust(pt):
    X,Y=pt
    x=-1.1-u*(X-374.5135)+v*(Y-25.3375)
    z=-20-v*(X-374.5135)-u*(Y-25.3375)
    # Widen the site at Xuefu Road and bend the service loop out
    # around the longer stair ends, retaining shared road junctions.
    dx=dz=0
    if -40<x<-35 and -90<z<80: dx=-3.55
    if 20<x<50 and -72<z<26:
        dx=6.2*min(1,max(0,(49-x)/10))*min(1,(26-z)/15)
        if z<-48 and x<34: dz=-5 if z>-56 else 0
    return [X-u*dx-v*dz,Y+v*dx-u*dz]
for item in data['roads']:
    item['pts']=[adjust(p) for p in item['pts']]
sitework.build(data)
r=next(o for o in kit.OBJECTS if o.name.startswith('Roads'))
Path('roads.json').write_text(json.dumps([r.v,r.f,r.m]),encoding='utf8')

