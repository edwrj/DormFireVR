"""Convert finished Campus batches from BuildingSurvey.Before, retaining other surfaces."""
from pathlib import Path
import struct
import numpy as np

def flush(root,meshes):
    doors=lights=edges=0
    flat=any(m=='Campus' and np.any(v['uv'][:,2]==30) for m,v,t in meshes.values())
    with (root/'flush.bin').open('wb') as out:
        for name,(mat,v,t) in meshes.items():
            if mat!='Campus':continue
            stem=Path(name).stem
            gallery=stem.endswith('_Gallery')
            if not gallery and (flat or not stem.endswith(('_Even','_Odd_Public'))):continue
            q=v.reshape(-1,4)
            p=q['p']
            mid=p.mean(1)
            size=np.ptp(p,axis=1)
            style=q['uv'][:,0,2]
            add=[]
            if gallery:
                # Each wall has a fascia and a narrow lower lip. Include the end caps.
                hand=1 if '21' in stem else -1
                edge=(abs(abs(mid[:,2]-.3*hand)-1.5)<.04)&(mid[:,1]>2.86)&(mid[:,1]<2.958)
                edge&=(abs(q['uv'][:,0,0]-.93)<.0001)
                assert edge.sum() in (0,24) and (not flat or edge.sum()==24),stem
                edges+=edge.sum()//12
            if flat:
                remove=edge
                assert (style==30).sum()==16 and np.allclose(p[style==30,:,1],2.96)
                lights+=16
            elif not gallery:
                remove=np.isin(style,[31,32]) & (abs(mid[:,2]+.33)<.022)
                count=np.count_nonzero((abs(mid[:,1]-2.955)<.006)&(abs(mid[:,2]+.32)<.0002)&(abs(size[:,0]-1.12)<.001))
                assert remove.sum()==count*36,(stem,remove.sum(),count)
                doors+=count
            else:
                ceiling,=np.where((size[:,0]>60)&(abs(mid[:,1]-2.96)<.001))[0]
                y=mid[ceiling,1]
                start,_,lo=p[ceiling].min(0)
                end,_,hi=p[ceiling].max(0)
                panels=np.where((abs(size[:,0]-.57)<.001)&(abs(size[:,2]-.57)<.001)&(abs(mid[:,1]-2.891)<.001))[0]
                assert len(panels)==16
                remove=(style==32)&(abs(mid[:,1]-2.887)<.01)
                assert remove.sum()==16*24
                remove|=edge
                remove[ceiling]=True
                def tile(a,b,c,d,kind=.608,color=199):
                    assert a<b and c<d
                    face=q[ceiling].copy()
                    face['p']=[[a,y,c],[b,y,c],[b,y,d],[a,y,d]]
                    face['uv'][:,2]=kind
                    face['c'][:,:3]=color
                    add.append(face)
                for j in sorted(panels,key=lambda j:mid[j,0]):
                    assert abs(size[j-6,0]-.64)<.001 and abs(mid[j-6,1]-2.9575)<.001
                    remove[j-6:j+1]=True
                    x,_,z=mid[j]
                    a,b=x-.304,x+.304
                    c,d=z-.304,z+.304
                    tile(start,a,lo,hi)
                    tile(a,b,lo,c)
                    tile(a,b,d,hi)
                    e=.019
                    tile(a+e,b-e,c+e,d-e,30,255)
                    for rect in [(a,b,c,c+e),(a,b,d-e,d),(a,a+e,c+e,d-e),(b-e,b,c+e,d-e)]:
                        tile(*rect,32,[55,66,68])
                    start=b
                    lights+=1
                tile(start,end,lo,hi)
            keep=np.repeat(~remove,4)
            mask=keep[t]
            assert (mask.all(1)==mask.any(1)).all()
            tri=(keep.cumsum()-1)[t[mask.all(1)]]
            new=v[keep]
            if add:
                indices=len(new)+np.arange(len(add))[:,None]*4+[0,1,2,0,2,3]
                tri=np.vstack([tri,indices.reshape(-1,3)])
                new=np.concatenate([new,*add])
            tri=tri.astype('i')
            meshes[name]=(mat,new,tri)
            out.write(bytes([len(name)])+name.encode()+struct.pack('iii',len(v),len(new),tri.size))
            new.tofile(out)
            tri.tofile(out)
    print('Removed casings',doors,'flush lights',lights,'removed trims',edges,flush=True)
    assert (doors,lights)==(0 if flat else 320,224)
