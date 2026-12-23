"""R7: mark original quad runs for extraction WITHOUT changing UV order."""
import json
import numpy as np
from pathlib import Path

def split(faces, out, moving):
    items=[]
    ids=np.full(len(faces),-1,dtype=np.int32)
    def record(source,name,start,count,pos,kind,size,mass,rotation=0,orient=1):
        idx=[i for i,q in enumerate(faces) if q[0]==source]
        group=idx[start:start+count]
        assert len(group)==count and (ids[group]<0).all()
        ids[group]=len(items)
        items.append(dict(source=source,name='R7_'+name,first=start,count=count,
                          c=list(pos),kind=kind,size=size,mass=mass,angle=rotation,sign=orient))
    for bed in range(1,5):
        source='Bed%d/Study'%bed
        seed=bed-1
        side=1 if bed<=2 else -1
        end=1 if bed in (1,4) else -1
        def add(name,start,count,xyz,kind,size,mass,angle=0):
            x,y,z=xyz
            center=[side*(1.86-x), y, 3.47+end*(z-2.11)]
            record(source,str(bed)+'_'+name,start,count,center,kind,size,mass,
                   np.degrees(-side*end*angle),end)
        # Extract outside book only; other spines and lamps are fixed.
        h=.177+.019*seed
        add('Reader',0,24,(.147,1.265+h/2,.595),'box',[.152,h,.038],.27)
        ptr=(5+seed)*24
        if seed%2==0:
            add('Aloe',ptr,112,(.20,1.265+.055*.82,1.58),'plant',[.10988,.0902,.10988],.245)
            add('Archive',ptr+112,18,(.16,1.336,1.20),'box',[.20,.14,.255],.55)
        else:
            add('Archive',ptr+96,12,(.154,1.34,1.54),'box',[.226,.15,.32],.66)
        if bed==1:
            add('Mug',496,120,(.43,.8305,.78),'mug',[.092,.113,.092],.235)
        if bed==4:
            add('Aloe',546,112,(.40,.775+.055*.87,1.48),'plant',[.11658,.0957,.11658],.33)
        if bed==2:
            add('Pencils',282,120,(.383,.833,1.56),'pens',[.096,.118,.096],.19)
        if bed!=3:
            x,z,angle,y=(.491,1.16,-.08,.789) if bed==2 else (.5,1.18,.13,.790)
            add('Notebook',{1:616,2:402,4:658}[bed],48,(x,y,z),'box',[.221,.03,.157],.23,angle)
    record('Entry/Sideboard','Entry_Aloe',48,112,[1.5,.8495,1.124],'plant',[.1474,.121,.1474],.41)
    # Studio416's room mirror stores one quad per reflected face, in original order.
    # Also include an independent geometry fingerprint to catch changed source topology.
    mirror=[]
    for i,(g,col,style,q) in enumerate(faces):
        if style==4 or g=='Entry/Mirror' or g in moving: continue
        if np.all(q[:,2]>.018) or g=='Shell':mirror.append(int(ids[i]))
    for i,item in enumerate(items):
        f=np.array([q[3] for j,q in enumerate(faces) if ids[j]==i]).reshape(-1,3)
        item['minimum']=f.min(axis=0).tolist()
        item['maximum']=f.max(axis=0).tolist()
        print(item['name'],item['count'],np.round(f.min(axis=0),4),np.round(f.max(axis=0),4),flush=True)
        assert np.max(np.abs(.5*(f.min(axis=0)+f.max(axis=0))-item['c']))<.16
    assert len(items)==17
    Path(out,'catalog416.json').write_text(json.dumps(dict(items=items,mirror=mirror)))
    return ids>=0

