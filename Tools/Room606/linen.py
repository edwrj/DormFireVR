"""Blender -b --factory-startup -P linen.py -- <work directory>
Tailored, closed cloth shells in metres. Blender Z up, room +Z towards balcony.
The .blend is the editable source. Run export() after manual sculpting.
"""
import bpy, bmesh, numpy as np, sys
from math import sin,cos,pi,exp,tanh
from pathlib import Path
from mathutils import Vector
from mathutils.noise import noise
out=Path(sys.argv[-1])
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.context.scene.unit_settings.system='METRIC'
def fabric(name,clr):
    mat=bpy.data.materials.new(name)
    mat.diffuse_color=(*[(int(clr[i:i+2],16)/255)**2.2 for i in (0,2,4)],1.)
    mat.roughness=.91
    return mat
def patch(bed,part,w,d,h,x,z,y,nu,nv,col,kind,pattern):
    side=1 if bed<3 else -1
    end=1 if bed in (1,4) else -1
    verts=[];uv=[];faces=[]
    phase=bed*1.331+kind*.73
    # Small scallops concentrated at seams, long compression folds across the foot.
    def point(u,v,t):
        a,b=2*u-1,2*v-1
        dx,dz=a*w*.5,b*d*.5

        s=sin(phase);skew=.016*s
        if kind==0:
            loft=1-.28*(abs(a)**10+abs(b)**24)
            return dx*(1-.023*abs(b)**25),dz*(1-.013*abs(a)**12),h/2*t*loft
        pillow=kind==1
        amp=.52 if pillow else 1.22
        wave=sin(11*dz+phase+dx*3.6)+.45*sin(25*dz+dx*7+phase)
        crest=dz+.13*sin(dx*4+phase)+.055*sin(10*dz+dx*4.8)
        ripples=(.016*wave+.022*sin(13*dx+dz*5-phase)+.006*cos(34*dx-8*dz+s))
        ripples+=.027*exp(-((crest+.28)/.051)**2)-.012*exp(-((crest+.21)/.039)**2)
        ripples+=.016*noise(Vector((dx*5+phase,dz*5,phase)))
        ripples+=.006*noise(Vector((dx*13+phase,dz*14,2.1)))
        # Pinched diagonal tucks from the selvage.
        for i in range(9):
            m=i*.154-.62+skew
            dist=dx*(1 if i%2 else -1)+w*.5
            gap=dz-m-dist*.56*sin(2.3*i+phase)
            ripples+=(.028*exp(-(gap/.033)**2)-.018*exp(-((gap+.043)/.027)**2))*exp(-dist*5)
        # A low ridge and a pinched crease are paired rather than evenly rippled.
        strain=dx+.105*sin(3.51*dz+phase)+.035*sin(10.5*dz-phase)
        ripples+=.029*exp(-((strain-.12)/.038)**2)-.019*exp(-((strain-.077)/.027)**2)
        loft=(max(0,1-abs(a)**(2.4 if pillow else 5))*max(0,1-abs(b)**(2.6 if pillow else 8)))**.44
        ruffle=.010*wave+.005*cos(32*dz-phase)
        dx=dx*(1-.045*abs(b)**12)+ruffle*.96+skew*b
        dz=dz*(1-.023*abs(a)**10)+.018*sin(dx*7+phase)+.008*cos(dx*22+phase)
        if pillow:
            dz+=dx*.103*s
        if kind==3:
            dz+=.031*sin(dx*5+phase)
        mid=.005*wave + (.007 if pillow else .013)*sin(dx*9+phase)
        offset=mid + t*h*.5*(.18+.82*loft) + amp*ripples*(.20+.80*loft if t>0 else .19)
        lower=mid-h*.5*(.18+.82*loft)+.19*amp*ripples
        if kind==2:
            # Let the quilt rest on the fitted sheet all the way to the edge.
            lower=min(lower,-.058+.012*(abs(a)**10+abs(b)**10))
        return dx,dz,max(lower+.014,offset) if t>0 else lower
    for t in (1,-1):
        rows=[]
        for i in range(nu+1):
            row=[]
            for j in range(nv+1):
                u,v=i/nu,j/nv
                dx,dz,dh=point(u,v,t)
                row.append(len(verts))
                verts.append((side*(1.86-x-dx),3.47+end*(z+dz-2.11),y+dh))
                uv.append(((u-.5)*w+.45,(v-.5)*d+.9))
                if i and j:faces.append((rows[-1][j-1],rows[-1][j],row[j],row[j-1]))
            rows.append(row)
    n=(nu+1)*(nv+1)
    loop=list(range(nv+1))+[i*(nv+1)+nv for i in range(1,nu+1)]+list(range(n-2,n-nv-2,-1))+[i*(nv+1) for i in range(nu-1,0,-1)]
    for a,b in zip(loop,loop[1:]+loop[:1]):faces.append((a,b,n+b,n+a))
    name='Bed%d_%s'%(bed,part)
    m=bpy.data.meshes.new(name);m.from_pydata(verts,[],faces);m.update()
    bm=bmesh.new();bm.from_mesh(m);bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
    if bm.calc_volume(signed=True)<0:bmesh.ops.reverse_faces(bm,faces=list(bm.faces))
    assert all(e.is_manifold for e in bm.edges)
    bm.to_mesh(m);bm.free()
    for f in m.polygons:f.use_smooth=True
    layer=m.uv_layers.new(name='Weave')
    for k,l in enumerate(m.loops):
        layer.data[k].uv=uv[l.vertex_index]
    m.materials.append(fabric(name,col))
    ob=bpy.data.objects.new(name,m)
    ob['swatch']=col;ob['pattern']=pattern
    bpy.context.collection.objects.link(ob)

def export():
    data={}
    count=0
    for o in bpy.context.scene.objects:
        if o.type!='MESH':continue
        m=o.data;m.calc_loop_triangles()
        assert not m.validate(verbose=True)
        assert min(t.area for t in m.loop_triangles)>1e-10
        p=np.array([v.co[:] for v in m.vertices])
        n=np.array([v.normal[:] for v in m.vertices])
        uv=np.zeros((len(p),2))
        for i,l in enumerate(m.loops):uv[l.vertex_index]=m.uv_layers.active.data[i].uv[:]
        tris=np.array([t.vertices[:] for t in m.loop_triangles])
        k=o.name+'_'+o['swatch']+'_'+str(o['pattern'])
        data[k]=np.column_stack((p[:,[0,2,1]],n[:,[0,2,1]],uv))
        data[k+'_faces']=tris[:,::-1].copy()
        count+=len(tris)
    np.savez(out/'linen.npz',**data)
    print("Linen",len(data)//2,"shells",count,"triangles")
for bed,color,style in [(1,'929fae',15),(2,'bbbab3',14),(3,'bdb4a1',16),(4,'95a295',14)]:
    patch(bed,'Fitted',.833,1.81,.092,.49,.964,1.900,10,18,'d5d2c9',0,15 if bed%2 else 14)
    patch(bed,'Pillow',.667,.379,.151,.492,.302,2.015,20,12,'dad9d2' if bed%2 else color,1,15 if bed==4 else 14)
    patch(bed,'Duvet',.784,1.273,.136,.49,1.191,2.013,28,44,color,2,style)
    patch(bed,'Turnback',.755,.264,.087,.496,.667,2.097,24,9,color if bed!=3 else 'cdc4b5',3,style)
export()
bpy.ops.wm.save_as_mainfile(filepath=str(out/'Linen.blend'),compress=True)
