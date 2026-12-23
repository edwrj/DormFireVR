"""Bake soft skylight occlusion and window sunlight into an atlas for static displays."""
from concurrent.futures import ThreadPoolExecutor
from embreex.rtcore_scene import EmbreeScene
from embreex.mesh_construction import TriangleMesh
from PIL import Image
from model import *
t=time.time()
out=Path(sys.argv[1])
dst=out/'Assets/DormFire/Room416'
dst.mkdir(exist_ok=True,parents=True)
density=int(sys.argv[2]) if len(sys.argv)>2 else 60
rays=int(sys.argv[3]) if len(sys.argv)>3 else 32
F=np.array([q[3] for q in faces],dtype='f')
N=np.cross(F[:,1]-F[:,0],F[:,2]-F[:,0])
N/=np.maximum(norm(N,axis=1,keepdims=True),1e-9)
# Keep movable objects out of the room's fixed contact shadows.
(out/'moving.txt').write_text('\n'.join(sorted(moving)))
# Keep the existing R4 UV allocation. FreeProps416 extracts this exact cup
# into a dynamic mesh after the room is built, so do not bake a ghost beneath it.
cup=np.array([q[0]=='Bed3/Study' for q in faces]) & (
    np.abs(F-[-1.43,.8305,4.80]) <= [.051,.060,.095]).all(axis=(1,2))
if cup.sum()!=120: raise ValueError('R4 cup mesh changed; check extraction bounds')
fixed=np.array([q[2] not in (4,5) and q[0] not in moving for q in faces])
from catalog416 import split
loose=split(faces,out,moving)
triangles=F[fixed & ~cup & ~loose][:,[0,1,2,0,2,3]].reshape(-1,3,3)
scene=EmbreeScene()
mesh=TriangleMesh(scene,triangles.copy())
side=2048
# Retain the existing atlas footprint of the long terrace panels. Trace and
# interpolate at full world size so the room meshes keep their original UVs.
layout=F.copy()
terrace=np.array([q[0]=='Balcony/Terrace' for q in faces])
layout[:,:,2]-=np.where(terrace[:,None] & (F[:,:,2]>DEPTH+1),TERRACE_EXTENSION,0)
edges=np.stack([norm(layout[:,0]-layout[:,1],axis=1),norm(layout[:,1]-layout[:,2],axis=1)])
for rate in range(density,10,-3):
    w,h=np.maximum(2,np.ceil(edges*rate).astype(int)+1)
    x=y=0
    loc=np.empty((len(F),2),int)
    row=0
    for i in np.argsort(-h):
        if x+w[i]>side:x=0;y+=row;row=0
        loc[i]=(x,y)
        x+=w[i]
        row=max(row,h[i])
    if y+row<=side:break
else:raise RuntimeError('atlas overflow')
print('faces',len(F),'pixels per metre',rate,'filled rows',y+row,flush=True)
u,v=np.array([[0,0],[1,0],[1,1],[0,1]]).T
U=(loc[:,0,None]+.5+u*(w[:,None]-1))/side
W=(loc[:,1,None]+.5+v*(h[:,None]-1))/side
packed=np.concatenate((F,np.repeat(N[:,None,:],4,axis=1),np.stack([U,W],axis=-1)),axis=2)
colors=np.array([[int(c),int(style)] for name,c,style,p in faces],np.int32)
idx=np.array([list(nodes).index(q[0]) for q in faces],np.int32)
with (out/'model.bin').open('wb') as f:
    def line(s): f.write((s+'\n').encode())
    line(str(len(nodes)))
    for name,point in nodes.items():line(' '.join([name]+list(map(str,point))))
    line(str(len(hits)))
    for name,label,p,d,angle in hits:line(' '.join([name,label.replace(' ','_')]+list(map(str,[*p,*d,angle]))))
    line(str(len(faces)))
    np.column_stack([idx,colors]).astype('<i4').tofile(f)
    packed.astype('<f4').tofile(f)
atlas=np.zeros((side,side,3),dtype='uint8')
scene.run(np.array([[0,1,3]],'f'),np.array([[0,1,0]],'f'))
def task(ids):
    sizes=w[ids]*h[ids]
    indices=np.repeat(ids,sizes)
    offsets=np.arange(len(indices))-np.repeat(sizes.cumsum()-sizes,sizes)
    uu,vv=offsets%w[indices],offsets//w[indices]
    u=(uu/(w[indices]-1)).astype('f')[:,None]
    v=(vv/(h[indices]-1)).astype('f')[:,None]
    q=F[indices]
    p=((q[:,0]*(1-u)+q[:,1]*u)*(1-v)+(q[:,3]*(1-u)+q[:,2]*u)*v)
    # The triangle caps use just one half of the rectangular UV footprint.
    mask=(((q[:,3]==q[:,0]).all(axis=1)) | ((q[:,3]==q[:,2]).all(axis=1)))
    p[mask]=(q[mask,0]+(q[mask,1]-q[mask,0])*u[mask]+(q[mask,2]-q[mask,1])*v[mask])
    # tiny inset at panel boundaries prevents wall leaks
    p+=np.clip((q.mean(axis=1)-p)*.035,-.003,.003)
    n=N[indices]
    p+=n*.0012
    ao=np.zeros(len(p),'f')
    sun=np.zeros(len(p),'f')
    sky=np.zeros(len(p),'f')
    def trace(d):return scene.run(p,d,query='DISTANCE')
    for j in range(rays):
        angle=j*2.399963
        z=1-2*(j+.5)/rays
        d=np.array([cos(angle)*sqrt(1-z*z),sin(angle)*sqrt(1-z*z),z],'f')+n
        d/=np.maximum(norm(d,axis=1,keepdims=True),.00001)
        dist=trace(d)
        ao+=1/(1+dist*5.8)
        sky+=np.maximum(0,d[:,2])*(dist>1.55)
    ns=max(4,rays//4)
    for j in range(ns):
        a=j*2.39996
        r=.031*sqrt((j+.5)/ns)
        d=np.array([-.285+r*cos(a),.50+r*sin(a),1.0],'f')
        count=(n@d>.001)
        sun+=count*(trace(np.broadcast_to(d,p.shape).copy())>12)
    xx=loc[indices,0]+uu
    yy=loc[indices,1]+vv
    atlas[yy,xx]=np.clip(np.stack((ao/rays,sun/ns,sky/rays),axis=1)*255+.5,0,255).astype('uint8')
ids=np.argsort(-(w*h))
with ThreadPoolExecutor(max_workers=6) as pool:list(pool.map(task,[ids[i::48] for i in range(48)]))
Image.fromarray(atlas[::-1]).save(dst/'Daylight.png',compress_level=2)
print('baked',time.time()-t,flush=True)

