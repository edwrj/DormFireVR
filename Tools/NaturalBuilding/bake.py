"""Run on BuildingSurvey.Before data. For an already finished BuildingCampusAxis or BuildingFlush
survey, run bake.py <folder> 112 --flush, then InstallFlush.Apply in the same copy.
The original conversion from Natural606 uses InstallFinish.Apply.
"""
from pathlib import Path
from concurrent.futures import ThreadPoolExecutor
import struct, sys, time
import numpy as np
from PIL import Image
from embreex.rtcore_scene import EmbreeScene
from embreex.mesh_construction import TriangleMesh
from numpy.linalg import norm
root=Path(sys.argv[1])
dt=np.dtype([('p','3f'),('uv','3f'),('c','4u1')])
meshes={}
transforms={}
with (root/'model.bin').open('rb') as f:
    def string():
        n=f.read(1)[0]
        assert n<128
        return f.read(n).decode()
    while flag:=f.read(1):
        name=string()
        mat=string()
        pose=np.fromfile(f,dtype='f',count=12).reshape(4,3)
        transforms.setdefault(name,[]).append(pose)
        if flag[0]:
            nv,nt=struct.unpack('ii',f.read(8))
            data=np.fromfile(f,dt,nv)
            inds=np.fromfile(f,'i',nt).reshape(-1,3)
            meshes[name]=(mat,data,inds)
            assert nv%4==0,(name,nv)
if len(sys.argv)==2:
    for name,(m,v,i) in meshes.items():
        print(Path(name).stem,m,len(transforms[name]),len(v),len(i))
    sys.exit()

# Add small profiles within the existing static batches. Keep the old triangles verbatim.
extra={}
def box(center,size,color,style=0):
    x,y,z=np.eye(3,dtype='f')*np.array(size,'f')
    q=np.empty((6,4),dt)
    for j,(a,b,c) in enumerate([(x,z,y),(x,y,z),(z,y,x)]):
        for k,s in enumerate([-1,1]):
            p=np.array(center)+.5*(c*s-a-b)
            q[2*j+k]['p']=[p,p+a,p+a+b,p+b]
            q[2*j+k]['uv']=[.93,.07,style]
            rgb=(np.array(list(bytes.fromhex(color)))/255)**2.2
            q[2*j+k]['c']=[*np.rint(rgb*255*([.73,1,.9,.9,.84,.84][2*j+k])),255]
    parts.append(q.ravel())

# Refit a finished survey without adding the original trim a second time.
refit='--flush' in sys.argv
if refit:
    from flush import flush
    flush(root,meshes)
portals=0
for name,(mat,data,tri) in (() if refit else meshes.items()):
    parts=[]
    stem=Path(name).stem
    pts=data['p'].reshape(-1,4,3)
    mid=pts.mean(1)
    size=np.ptp(pts,axis=1)
    if mat=='Campus':
        # Recesses surrounding the existing number plates. No trim on the door leaf.
        mouths=mid[(abs(mid[:,1]-2.955)<.006)&(abs(mid[:,2]+.32)<.0002)&(abs(size[:,0]-1.12)<.001)]
        for x,y,z in mouths:
            portals+=1
            for s in [-1,1]:
                # Powder-coated casing, including the lintel. Campus ID 31.
                box([x+s*.589,1.432,-.334],[.057,2.57,.028],'3b4249',31)
                box([x+s*.63,1.432,-.328],[.018,2.57,.016],'53595a',32)
            box([x,2.75,-.334],[1.278,.067,.028],'3b4249',31)
            box([x,2.794,-.327],[1.28,.021,.014],'53595a',32)
        if 'Gallery' in stem:
            for x,y,z in mid[(abs(size[:,0]-.57)<.001)&(abs(size[:,2]-.57)<.001)]:
                for s in [-1,1]:
                    box([x+.297*s,y-.004,z],[.024,.017,.62],'d9dad4',32)
                    box([x,y-.004,z+.297*s],[.57,.017,.024],'d9dad4',32)
    if 'Roof' in stem:
        for center,s in zip(mid,size):
            if abs(center[1]-24.30)<.002 and min(s[0],s[2])>.18 and max(s)>15:
                box(center+[0,.026,0],s+[.06,.052,.06],'85847d',32)
            if abs(center[1]-25.96)<.002 and min(s[0],s[2])>4:
                box(center+[0,.025,0],s+[.07,.05,.07],'777a76',32)
    # Slim projecting edges on the stone tread, independent of the walking ramp.
    if '_Head' in stem or 'WestStair' in stem or 'Atrium' in stem:
        for j,(p,s) in enumerate(zip(mid,size)):
            if abs(s[1]-.17)>.001 or not 1.5<max(s)<2.3 or min(s)>.001:continue
            prior=mid[j-1]
            if abs(prior[1]-p[1]-.085)>.002 or size[j-1,1]>.002:continue
            direction=p-prior
            direction[1]=0
            direction/=max(.001,norm(direction))
            box(p+direction*.005+[0,.071,0],s*[1,0,1]+abs(direction)*.022+[0,.028,0],'afa89c',33)
    if stem=='BridgeTerrace':
        # A shallow reveal, sill and four sliding panels, in front of the proxy glazing.
        for x in [-1.47,-.735,0,.735,1.47]:
            box([x,1.63,6.096],[.044,1.83,.046],'354746',32)
        for y in [.735,2.185,2.525]:
            box([0,y,6.098],[2.98,.046,.054],'354746',32)
        box([0,.692,6.138],[3.06,.046,.146],'c2bcb2')
    if mat=='BridgeFinish' and 'Atrium' in stem:
        for z in np.arange(-2.8,2.81,.08):
            box([16.992,.721,z],[.029,.686,.057],'bc9a77',31)
        box([17.024,1.056,0],[.067,.019,5.69],'645d52',32)
    if parts:
        added=np.concatenate(parts)
        assert len(added)+len(data)<65535
        extra[name]=added
        indices=(np.arange(len(data),len(added)+len(data),4)[:,None]+[0,1,2,0,2,3]).reshape(-1,3)
        meshes[name]=(mat,np.concatenate([data,added]),np.vstack([tri,indices]).astype('i'))
if not refit:
    print('Added',sum(map(len,extra.values()))//2,'triangles in',len(extra),'batches;',portals,'doorways',flush=True)

    assert portals==320
start=time.time()
scene=EmbreeScene()
geometry=[]
rects=[]
streams={}
# Two-sided faces: integrate two hemispheres, keep the more exposed one.
# Exclude hardware that moves, decals, party walls hidden behind the suite and buried slabs.
for name,(mat,v,tri) in meshes.items():
    if Path(name).stem.startswith('21_6F_606'):continue
    q=v['p'].reshape(-1,4,3)
    avg=v['uv'].reshape(-1,4,3).mean(1)
    width=norm(q[:,0]-q[:,1],axis=1)
    height=norm(q[:,0]-q[:,3],axis=1)
    label=(avg[:,0]<.874)|(avg[:,1]>.126)|(abs(avg[:,2]-28)<.1)
    if mat=='BridgeBay':
        label&=~((avg[:,0]<.125)&(avg[:,1]>.625)&(avg[:,1]<.75))
    keep=(~label)&(width>.018)&(height>.018)
    for idx,pose in enumerate(transforms[name]):
        pts=q@pose[1:]+pose[0]
        geometry.append(pts.reshape(-1,3)[tri[keep[tri[:,0]//4]]])
        if idx:continue
        streams[name]=np.zeros((len(v),2),'f')
        select=keep&(width*height>.025)&(height>.028)&(width>.028)
        select&=~((abs(q.mean(1)[:,2]-3.972)<.002)&(height>3))
        select&=~((abs(q.mean(1)[:,1]+.16)<.08)&(height>8))
        for j in np.where(select)[0]:
            scale=1
            if mat=='BridgeBay':scale=3.8
            elif width[j]*height[j]>600:scale=.36
            elif 'Gallery' in name:scale=1.2
            elif 'Atrium' in name:scale=1.65
            elif 'Stair' in name or '_Head' in name:scale=1.28
            rects.append((name,j,pts[j],width[j]*scale,height[j]*scale))
mesh=TriangleMesh(scene,np.vstack(geometry).copy())
side=4096
rects.sort(key=lambda r:-r[4])
for rate in range(28,4,-1):
    x=y=row=0
    placements=[]
    for name,j,q,ww,hh in rects:
        w=max(3,int(ww*rate+1.5));h=max(3,int(hh*rate+1.5))
        if x+w+1>side:y+=row;x=row=0
        placements.append((x,y,w,h))
        row=max(row,h+1);x+=w+1
    if y+row<=side:break
assert y+row<=side
print('Atlas:',len(rects),'panels at',rate,'texels/m;',y+row,'rows',flush=True)
atlas=np.full((side,side),194,'u1')
points=[]
ids=[]
for (name,j,q,_,_),(x,y,w,h) in zip(rects,placements):
    tex=streams[name][4*j:4*j+4]
    tex[:]=([x+.5,y+.5]+np.array([[0,0],[1,0],[1,1],[0,1]])*[w-1,h-1])/side
    vs,us=np.mgrid[0:h,0:w].reshape(2,-1)
    ids.append(((y+vs)*side+x+us).astype('i'))
    a=us[:,None].astype('f')/(w-1)
    b=vs[:,None].astype('f')/(h-1)
    pos=(q[0]*(1-a)+q[1]*a)*(1-b)+(q[3]*(1-a)+q[2]*a)*b
    pos+=np.clip((q.mean(0)-pos)*.06,-.009,.009)
    n=np.cross(q[1]-q[0],q[3]-q[0])
    n/=max(norm(n),1e-7)
    points.append(np.hstack([pos,np.broadcast_to(n,pos.shape)]))
rays=np.vstack(points)
pixels=np.concatenate(ids)
del points,ids,geometry
scene.run(rays[:1,:3].copy(),rays[:1,3:].copy())
samples=int(sys.argv[2])
print(len(pixels),'samples',samples,'directions',round(time.time()-start),'s',flush=True)
def task(i):
    chunk=slice(i,i+32768)
    p,n=np.split(rays[chunk],2,axis=1)
    near=np.zeros((len(p),2),'f')
    for j in range(samples):
        az=j*2.39996323
        y=1-2*(j+.5)/samples
        l=(1-y*y)**.5
        d=np.array([np.cos(az)*l,y,np.sin(az)*l],'f')
        for sign in [1,-1]:
            out=n*sign
            vec=d+out
            vec/=np.maximum(norm(vec,axis=1,keepdims=True),1e-6)
            dist=scene.run(p+.004*out,vec,query='DISTANCE')
            near[:,int(sign>0)]+=1.-.85/(1+dist*4.2)-.15/(1+dist*.8)+.24*(dist>12)*np.maximum(vec[:,1]+.2,0)
    value=near.max(1)/samples
    atlas.reshape(-1)[pixels[chunk]]=np.clip((value-.09)*218,0,255).astype('u1')
    if i%1048576==0:print(i,round(time.time()-start,1),flush=True)
with ThreadPoolExecutor(max_workers=8) as pool:
    list(pool.map(task,range(0,len(rays),32768)))
Image.fromarray(atlas[::-1]).save(root/'Irradiance.png')
with (root/'finish.bin').open('wb') as f:
    for name,uv in streams.items():
        length=len(extra.get(name,[]))
        f.write(bytes([len(name)])+name.encode()+struct.pack('ii',len(uv)-length,length))
        if length:extra[name].tofile(f)
        uv.tofile(f)
print('done',len(streams),round(time.time()-start,1),flush=True)
