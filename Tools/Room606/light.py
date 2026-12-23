"""Build a directional daylight atlas, and a seamless, linear detail map.
Large panels use integrated texels. Fine geometry interpolates per-vertex probes.
"""
import numpy as np,struct,time
from PIL import Image
from scipy.ndimage import gaussian_filter,map_coordinates
from embreex.rtcore_scene import EmbreeScene
from embreex.mesh_construction import TriangleMesh
from concurrent.futures import ThreadPoolExecutor
from numpy.linalg import norm
from math import pi,cos,sin,sqrt

def materials(out):
    # A metre-square ash board. Warp the pore layer by the low-frequency growth bands.
    rng=np.random.default_rng(606)
    def field(h,w):
        a=gaussian_filter(rng.standard_normal((1024,1024)).astype('f'),(h,w),mode='wrap')
        return a/a.std()
    y,x=np.mgrid[:1024,:1024].astype('f')
    grain=field(52,2)*.43+field(22,.72)*.56+field(8,.24)*.36+field(98,10)*.36
    warp=field(128,74)*10+field(42,25)*1.0
    grain=map_coordinates(grain,[y,x+warp],mode='grid-wrap',order=1)
    grain+=.42*np.sin((x+warp)*2*pi/28+field(98,24)*2)
    grain-=np.maximum(0,field(8,.4)-1.25)*.68
    pores=field(1.2,1.2)*.52+field(.35,.35)*.62+field(19,19)*.28
    weave=np.sin(x*pi/2)*np.cos(y*pi/2)*1.4+.34*field(.12,8)+.32*field(10,.21)+.29*pores
    height=field(51,21)*.37+field(24,63)*.25+field(13,21)*.09
    folds=field(30,18)+field(16,27)*.47+field(6,12)*.09
    height-=np.exp(-(folds/.24)**2)*.25
    grad=np.stack([np.roll(height,-1,i)-np.roll(height,1,i) for i in [1,0]],2)
    relief=np.dstack([grad*2.3,height*.37])
    Image.fromarray(np.clip(128+relief*127,0,255).astype('uint8')).save(out/'Creases.png')
    Image.fromarray(np.clip(np.stack([grain,pores,weave],2)*46+128,0,255).astype('uint8')).save(out/'Finish.png')

def anchored(k):
    return (k in ('Shell','Shell/Lighting','LeftLadder','RightLadder','Entry/Sideboard','Entry/WaterCooler',
                  'Entry/WaterCooler/Bottle','Entry/Utilities','Entry/ShoeCabinet','Entry/Surround','Entry/Mirror',
                  'Balcony/WindowWall','Balcony/AirConditioner','Balcony/Terrace','Balcony/Condenser')
            or k.split('/')[-1] in ('Study','Woodwork','Frame','Linen'))
def finish(geo,move,project,samples):
    t=time.time()
    out=project/'Assets/DormFire/Natural606';out.mkdir(exist_ok=True)
    meshes={};rect=[];fixed=[];side=2048
    for k,parts in geo.items():
        pts=[];tris=[];nv=0
        for p,n,tri,col,style,uv,bake in parts:
            assert np.isfinite(p).all()
            size=norm(np.diff(p[:3],axis=0),axis=1)
            if bake and size.max()>.105 and size.min()>.009 and norm(p[0]+p[2]-p[1]-p[3])<.12 and anchored(k):
                rect.append((k,nv,*size))
            stream=np.empty((len(p),14),'f')
            stream[:,:3]=p;stream[:,3:6]=n;stream[:,6:8]=uv
            stream[:,8:10]=-1
            stream[:,10:]=[(col>>16)&255,(col>>8)&255,col&255,style]
            pts.append(stream);tris.append(tri+nv);nv+=len(p)
        a,b=np.vstack(pts),np.vstack(tris).astype('i')
        if anchored(k):fixed.append(a[b,:3])
        meshes[k]=(a,b)
    print(len(meshes),'parts',sum(len(x[1]) for x in meshes.values()),'triangles',len(rect),'panels',flush=True)
    for rate in range(108,24,-3):
        x=y=row=0;layout=[]
        for k,j,s,h in sorted(rect,key=lambda x:-x[3]):
            w,h=max(2,int(s*rate+1.5)),max(2,int(h*rate+1.5))
            if x+w+1>side:y+=row;x=row=0
            layout.append((k,j,x,y,w,h))
            row=max(row,h+1);x+=w+1
        if y+row<=side:break
    assert y+row<=side
    print(rate,'texels/m',y+row,'rows',flush=True)
    atlas=np.zeros((side,side,3),'uint8')
    # Scatter points into the atlas. uv1.x < 0 stores a vertex probe.
    panels=[];pixels=[]
    for k,j,x,y,w,h in layout:
        a=meshes[k][0][j:j+4]
        uv=np.array([[0,0],[1,0],[1,1],[0,1]])
        a[:,8:10]=([x+.5,y+.5]+uv*[w-1,h-1])/side
        v,u=np.mgrid[:h,:w]
        pixels.append((v.ravel()+y)*side+x+u.ravel())
        u,v=u.reshape(-1,1).astype('f')/(w-1),v.reshape(-1,1).astype('f')/(h-1)
        q=a[:,:3]
        p=(q[0]*(1-u)+q[1]*u)*(1-v)+(q[3]*(1-u)+q[2]*u)*v
        p+=np.clip((q.mean(axis=0)-p)*.053,-.003,.003)
        panels.append(np.hstack((p,np.broadcast_to(a[0,3:6],p.shape))))
    split={};start=0;probes=[]
    for k,(a,b) in meshes.items():
        sel=a[:,8]<0
        if not anchored(k):
            a[sel,8:10]=[-1.10,-1]
            continue
        split[k]=sel,slice(start,start+sel.sum());start+=sel.sum()
        probes.append(a[sel,:6])
    rays=np.vstack(probes+panels).astype('f')
    bins=np.concatenate(pixels)
    # Sample irradiance only from openings. A uniform hemisphere undersamples
    # the balcony seen from the door; integrate the window as an area emitter.
    scene=EmbreeScene()
    mesh=TriangleMesh(scene,np.vstack(fixed).copy())
    scene.run(rays[:1,:3].copy(),rays[:1,3:].copy())
    light=np.zeros((len(rays),3),'f')
    def task(i):
        ids=slice(i,i+49152)
        n=rays[ids,3:].copy()
        p=rays[ids,:3]+.0016*n
        ao,sky,air=light[ids].T
        for j in range(samples):
            a=j*2.39996323
            z=1-2*(j+.5)/samples
            t=sqrt(1-z*z)
            d=n+np.array([t*cos(a),t*sin(a),z],'f')
            d/=np.maximum(1e-6,np.sqrt((d*d).sum(1,keepdims=True)))
            dist=scene.run(p,d,query='DISTANCE')
            ao+=1/(1+dist*5.8)

            air+=np.minimum(1,dist*.72)
        light[ids]/=samples
        steps=max(24,samples//2)
        for j in range(steps):
            target=np.array([2.88*(((j+.5)*.61803399)%1-.5),.76+(j+.5)/steps*1.81,6.106],'f')
            d=target-p
            dd=(d*d).sum(1)
            dist=scene.run(p,d,query='DISTANCE')
            strength=np.maximum(0,(d*n).sum(1))*np.maximum(0,d[:,2])/(dd+.42)**2
            sky+=strength*(dist>.996)
        sky[:]=1-np.exp(-sky*(5.2/steps))
    with ThreadPoolExecutor(max_workers=7) as pool:
        list(pool.map(task,range(0,len(rays),49152)))
    atlas.reshape(-1,3)[bins]=np.clip(light[start:]*255+.5,0,255).astype('uint8')
    for k,(sel,s) in split.items():
        a=meshes[k][0]
        a[sel,8]=-1-light[s,0]
        a[sel,9]=light[s,1]+light[s,2]*.10
    Image.fromarray(atlas[::-1]).save(out/'Skylight.png',compress_level=2)
    materials(out)
    with (project/'natural.bin').open('wb') as f:
        for k,(a,b) in meshes.items():
            reflect=anchored(k) and k not in ('Entry/Mirror','Entry/Surround')
            f.write((k+'\n').encode())
            f.write(struct.pack('<ii??3f',len(a),b.size,reflect,k in move,*move.get(k,[0,0,0])))
            a.tofile(f);b.tofile(f)
    print(len(rays),'light samples',samples,'rays per point',round(time.time()-t,2),'seconds',flush=True)
