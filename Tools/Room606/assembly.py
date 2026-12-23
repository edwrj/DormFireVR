"""Blender -b --factory-startup -P assembly.py -- <unity copy> <output dir> [render]
Reconstruct the final saved room in metres. Lighting is a separate Cycles rig.
Input: Inspect606.Assembly. No dependencies beyond Blender and bundled NumPy.
"""
import sys, struct, math
from pathlib import Path
import bpy, numpy as np
from mathutils import Vector

options=sys.argv[sys.argv.index('--')+1:]
project,out=map(lambda x:Path(x).resolve(),options[:2])
out.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
sc=bpy.context.scene
sc.name='606 · Natural daylight'
sc.unit_settings.system='METRIC'
sc.render.engine='CYCLES'
sc.cycles.samples=64
sc.cycles.max_bounces=9
sc.cycles.diffuse_bounces=5
sc.cycles.use_denoising=True
sc.render.resolution_x=1600
sc.render.resolution_y=1000
sc.render.resolution_percentage=100
sc.render.image_settings.file_format='PNG'
sc.view_settings.view_transform='AgX'
sc.view_settings.exposure=-.67
sc.view_settings.look='AgX - Medium High Contrast'
sc.world=bpy.data.worlds.new('Overcast')
if not sc.world.node_tree:sc.world.use_nodes=True
bg=sc.world.node_tree.nodes.get('Background')
bg.inputs['Color'].default_value=(.78,.867,1,1)
bg.inputs['Strength'].default_value=2.2

def collection(name, parent=None):
    c=bpy.data.collections.new(name)
    (parent or sc.collection).children.link(c)
    return c

cols={k:collection(n) for k,n in [
    ('Bed1','01 · 右侧  近门'), ('Bed2','02 · 右侧  靠窗'),
    ('Bed3','03 · 左侧  靠窗'), ('Bed4','04 · 左侧  近门'),
    ('Entry','05 · 门厅'),('Balcony','06 · 阳台'),('Shell','07 · 房间与设备'),
    ('Rig','08 · 相机和光源')]}
for i in range(1,5):
    key='Bed%d'%i
    for k,t in [('Bed','床架与床品'),('Study','书架物品'),('Furniture','桌椅和储物')]:
        cols[key+k]=collection('%02d · '%i+t,cols[key])
imgs={}
for k in ['Finish','Creases']:
    im=bpy.data.images.load(str(project/'Assets/DormFire/Natural606'/(k+'.png')))
    im.colorspace_settings.name='Non-Color'
    im.pack()
    im.filepath='//Textures/'+k+'.png'
    imgs[k]=im

materials={}
names=['Solid','Ash','Tile','Terrace','Glass','Tube','Brick','Linen curtain',
       'Water','Silver','Enamel','Nickel','Ceramic','Paint','Cotton','Ticking','Flax','Foliage']
def material(key):
    if key in materials:return materials[key]
    r,g,b,st=map(int,key)
    color=(r/255,g/255,b/255,1)
    name=names[st]+'  %02x%02x%02x'%(r,g,b)
    mat=bpy.data.materials.new(name)
    if not mat.node_tree:mat.use_nodes=True
    mat.diffuse_color=color
    nt=mat.node_tree
    bs=nt.nodes.get('Principled BSDF')
    bs.location=(80,200)
    nt.nodes.get('Material Output').location=(450,200)
    inp=bs.inputs
    inp['Base Color'].default_value=color
    inp['Roughness'].default_value={1:.5,2:.38,3:.62,7:.84,10:.34,11:.29,12:.25,13:.83,17:.5}.get(st,.65)
    if st==9:
        inp['Metallic'].default_value=1
        inp['Roughness'].default_value=.03
    if st in [10,11]:inp['Metallic'].default_value=.39 if st==10 else .74
    if st==5:
        inp['Emission Color'].default_value=(1,.985,.95,1)
        inp['Emission Strength'].default_value=5.5
    if st==4:
        inp['Base Color'].default_value=(.942,.982,.99,1)
        inp['Roughness'].default_value=.048
        inp['Transmission Weight'].default_value=1.
        inp['IOR'].default_value=1.46
        path=nt.nodes.new('ShaderNodeLightPath');path.location=(-520,-370)
        tr=nt.nodes.new('ShaderNodeBsdfTransparent');tr.location=(110,-570)
        mix=nt.nodes.new('ShaderNodeMixShader');mix.location=(440,200)
        nt.nodes.get('Material Output').location=(680,200)
        nt.links.new(path.outputs['Is Shadow Ray'],mix.inputs[0])
        nt.links.new(bs.outputs[0],mix.inputs[1]);nt.links.new(tr.outputs[0],mix.inputs[2])
        nt.links.new(mix.outputs[0],nt.nodes.get('Material Output').inputs[0])
    if st in (1,2,3,7,13,14,15,16):
        cloth=st in (14,15,16)
        if cloth or st==7:
            inp['Sheen Weight'].default_value=.22
        def channel(texture,idx,y):
            tex=nt.nodes.new('ShaderNodeTexImage');tex.location=(-960,y)
            tex.image=imgs[texture]
            split=nt.nodes.new('ShaderNodeSeparateColor');split.location=(-620,y)
            nt.links.new(tex.outputs[0],split.inputs[0])
            return split.outputs[idx]
        p=channel('Finish',{1:0,7:2}.get(st,2 if cloth else 1),210)
        tone=nt.nodes.new('ShaderNodeMixRGB');tone.location=(-255,290)
        tone.blend_type='OVERLAY'
        tone.inputs[0].default_value=.33 if st==1 else .09
        tone.inputs[1].default_value=color
        nt.links.new(p,tone.inputs[2])
        nt.links.new(tone.outputs[0],inp['Base Color'])
        bump=nt.nodes.new('ShaderNodeBump');bump.location=(-235,-65)
        bump.inputs['Strength'].default_value=.38 if cloth else .18
        bump.inputs['Distance'].default_value=.012 if cloth else .0007
        nt.links.new(channel('Creases',2,-165) if cloth else p,bump.inputs['Height'])
        nt.links.new(bump.outputs[0],inp['Normal'])
    if st in [2,3]:
        # Match the tile width and offset in Natural.shader in metre space.
        world=nt.nodes.new('ShaderNodeNewGeometry');world.location=(-1170,730)
        shift=nt.nodes.new('ShaderNodeVectorMath');shift.location=(-944,730)
        shift.operation='ADD'
        tile=.535 if st==2 else .43
        shift.inputs[1].default_value=(tile/2,0,0)
        nt.links.new(world.outputs[0],shift.inputs[0])
        tiles=nt.nodes.new('ShaderNodeTexBrick');tiles.location=(-648,730)
        tiles.offset=0
        tiles.inputs['Scale'].default_value=1
        tiles.inputs['Brick Width'].default_value=tile
        tiles.inputs['Row Height'].default_value=tile
        tiles.inputs['Mortar Size'].default_value=.00185
        tiles.inputs['Mortar Smooth'].default_value=.56
        tiles.inputs['Mortar'].default_value=(.29,.29,.29,1)
        tiles.inputs['Color1'].default_value=(.926,.926,.926,1)
        tiles.inputs['Color2'].default_value=(1,1,1,1)
        nt.links.new(shift.outputs[0],tiles.inputs[0])
        mul=nt.nodes.new('ShaderNodeMixRGB');mul.location=(-270,654)
        mul.blend_type='MULTIPLY'
        mul.inputs[0].default_value=1
        nt.links.new(tone.outputs[0],mul.inputs[1])
        nt.links.new(tiles.outputs[0],mul.inputs[2])
        nt.links.new(mul.outputs[0],inp['Base Color'])
    materials[key]=mat
    return mat


def mesh_part(name,col,verts,faces,origin,unity=''):
    # Remove unused vertices per piece. Retain hard splits, UV islands and
    # custom normals. All runtime materials are brought over in linear space.
    ids,idx=np.unique(faces.ravel(),return_inverse=True)
    v=verts[ids]
    idx=idx.reshape(-1,3)
    m=bpy.data.meshes.new(name)
    p=(v['v']-origin)[:,[0,2,1]]
    m.from_pydata(p.tolist(),[],idx.tolist())
    m.update()
    assert not m.validate(verbose=True),name
    o=bpy.data.objects.new(name,m)
    col.objects.link(o)
    o.location=Vector(origin[[0,2,1]])
    o['Unity path']=unity
    colors,groups=np.unique(v['c'][idx[:,0]],axis=0,return_inverse=True)
    for c in colors:m.materials.append(material(tuple(c)))
    m.polygons.foreach_set('material_index',np.ascontiguousarray(groups,dtype='i').ravel())
    normals=v['n'][:,[0,2,1]]
    if np.all(np.linalg.norm(normals,axis=1)>.5):
        m.polygons.foreach_set('use_smooth',np.ones(len(idx),dtype=bool))
        m.normals_split_custom_set_from_vertices(normals.tolist())
    uv=m.uv_layers.new(name='Metres',do_init=False)
    uv.data.foreach_set('uv',np.ascontiguousarray(v['uv'][idx.ravel()]).ravel())
    m.update()
    return o

def subsets(k,a,t):
    if k.endswith('/Study'):
        # Separate each book by spine. All pages, lettering and boards of one
        # volume stay grouped. Shelf arrangements remain independently editable.
        i=int(k[3])
        z=2.11+(a['v'][t,2].mean(1)-3.47)*(1 if i in (1,4) else -1)
        centers=[.635+j*.04 for j in range(i+3)]
        if i in (2,4):centers+=[1.374+.031*j for j in range(5 if i==2 else 4)]
        dist=np.abs(np.array(centers)[:,None]-z)
        assert dist.min(axis=0).max()<.02
        groups=dist.argmin(axis=0)
        for j in range(len(centers)):yield 'Book %02d'%(j+1),t[groups==j]
    elif k.endswith('/Linen'):
        # Four disjoint, manifold shells. Recover connected components by topology.
        links=[[] for _ in a]
        for i,j,h in t:
            links[i]+=[j,h];links[j]+=[h,i];links[h]+=[i,j]
        ids=np.full(len(a),-1)
        groups=[]
        for i in range(len(a)):
            if ids[i]>=0:continue
            q=[i];ids[i]=len(groups)
            while q:
                u=q.pop()
                for j in links[u]:
                    if ids[j]<0:ids[j]=ids[i];q.append(j)
            mask=ids==ids[i]
            p=a['v'][mask]
            w,h,l=np.ptp(p,axis=0)
            groups.append('Fitted sheet' if l>1.6 else 'Duvet' if l>1 else 'Pillow' if w<.725 else 'Turnback')
        assert len(set(groups))==len(groups)==4,groups
        for i,s in enumerate(groups):yield s,t[ids[t[:,0]]==i]
    elif k=='Balcony/WindowWall':
        curtain=a['c'][t[:,0],3]==7
        yield 'Window wall',t[~curtain]
        for s,n in [(-1,'Left'),(1,'Right')]:
            yield 'Curtain '+n,t[curtain&(a['v'][t[:,0],0]*s>0)]
    else:yield '',t

typ=np.dtype([('v','3f'),('n','3f'),('uv','2f'),('c','4u1')])
triangles=0
count=0
room_tris=0
with (project/'assembly.bin').open('rb') as f:
    while k:=f.readline().decode().strip():
        nv,ni=struct.unpack('<ii',f.read(8))
        origin=np.fromfile(f,'f',3)
        a=np.fromfile(f,typ,nv)
        t=np.fromfile(f,'i',ni).reshape(-1,3)[:,::-1]
        assert len(t)*3==ni and np.isfinite(a['v']).all()
        count+=1
        if not k.endswith('/Glass') and k not in ['Entry/Strike606','Entry/Door/Cylinder','Entry/Door/Outside','RoomKey606']:
            room_tris+=len(t)
        base=k.split('/')[0]
        group=base if base in cols else 'Shell'
        if base.startswith('Bed'):
            label=k.split('/')[1]
            tag='Bed' if label in ['Frame','Linen'] else 'Furniture'
            if label in ['Study','Journal','Cup'] or label.endswith(('_Reader','_Mug','_Aloe','_Notebook')):tag='Study'
            group=base+tag
        done=0
        for suffix,sub in subsets(k,a,t):
            name=k if not suffix else k+' · '+suffix
            pivot=origin
            if suffix:
                xyz=a['v'][sub.ravel()]
                pivot=(xyz.min(0)+xyz.max(0))*.5
            obj=mesh_part(name,cols[group],a,sub,pivot,k)
            done+=len(sub)
        assert done==len(t)
        triangles+=done
print('ASSEMBLY',count,'Unity objects',triangles,'triangles',room_tris,'room triangles',len(bpy.data.meshes),'parts')
assert count==97

bpy.ops.mesh.primitive_cube_add(size=1,location=(.838,.009,1.275))
silver=bpy.context.object
silver.name='Entry/Mirror · silver'
silver.dimensions=(.742,.006,1.748)
silver.data.materials.append(material((241,247,251,9)))
sc.collection.objects.unlink(silver)
cols['Entry'].objects.link(silver)
bpy.ops.object.select_all(action='DESELECT')


def place(data,position,aim):
    ob=bpy.data.objects.new(data.name,data)
    cols['Rig'].objects.link(ob)
    ob.location=position
    ob.rotation_euler=(Vector(aim)-Vector(position)).to_track_quat('-Z','Y').to_euler()
    return ob
def area(name,p,target,w,h,energy,rgb):
    light=bpy.data.lights.new(name,'AREA')
    light.energy=energy
    light.shape='RECTANGLE'
    light.size=w;light.size_y=h
    light.color=rgb
    ob=place(light,p,target)
    ob.visible_transmission=False
    if name=='Window':ob.visible_glossy=False
    return ob
area('Window',(.0,6.18,1.7),(0,2,1.25),2.83,1.83,390,(.87,.933,1))
for i,y in enumerate((1.8,4.96)):
    area('Tube %d'%(i+1),(0,y,3.049),(0,y,.1),.16,1.18,27,(1,.964,.906))
area('Transom',(-.41,.09,2.32),(-.36,3,.95),.89,.39,12,(.97,.947,.9))
for frame,(label,a,b,fov) in enumerate([
 ('Entrance',(0,.47,1.53),(0,5,1.47),65),
 ('Study',(.05,4.23,1.36),(-1.52,4.49,1.12),66),
 ('Loft',(-1.22,1.82,2.62),(.72,4.14,1.41),68),
 ('Towards door',(.02,5.93,1.53),(0,.16,1.42),68),
 ('Shelf',(-.65,4.31,1.21),(-1.57,4.66,1.11),60)],1):
    data=bpy.data.cameras.new('0%d · '%frame+label)
    data.lens=36/(2*1.6*math.tan(math.radians(fov/2)))
    data.clip_start=.021;data.clip_end=65
    cam=place(data,a,b)
    sc.timeline_markers.new(label,frame=frame).camera=cam
    if frame==1:sc.camera=cam
sc.frame_start=1;sc.frame_end=5;sc.frame_set(1)
for screen in bpy.data.screens:
    for area in screen.areas:
        if area.type=='VIEW_3D':
            s=area.spaces.active
            s.clip_start=.008
            s.overlay.show_overlays=False
            s.shading.color_type='MATERIAL'
            s.shading.show_cavity=True
            s.shading.cavity_type='WORLD'
            s.shading.show_specular_highlight=True
            s.region_3d.view_perspective='CAMERA'
            s.region_3d.view_camera_zoom=13
            s.region_3d.view_distance=2.8
            s.region_3d.view_location=(0,3.25,1.5)
sc['Source']='BuildingNatural606 · 21_6F_606 · room origin (16.8, 20.4, 2.14) in Unity'
sc['Views']='1 Entrance / 2 Study / 3 Loft / 4 Entry door / 5 Shelf'
sc['Notes']='Editing model only. For in-game interaction use DormBuilding_Corridor.unity.'
sc.render.filepath='//Render/'
bpy.ops.wm.save_as_mainfile(filepath=str(out/'Natural606.blend'),compress=True)
if 'render' in options:
    pref=bpy.context.preferences.addons['cycles'].preferences
    try:
        pref.compute_device_type='OPTIX'
        pref.get_devices()
        for device in pref.devices:device.use=device.type=='OPTIX'
        if any(device.use for device in pref.devices):sc.cycles.device='GPU'
    except (TypeError,RuntimeError):pass
    sc.cycles.samples=64
    sc.render.filepath=str(out/'Cycles.png')
    bpy.ops.render.render(write_still=True)
