"""Run with Blender in background, opening the original campus. Never save over it."""
import bpy,sys,math,os,struct,json
import numpy as np
from mathutils import Vector,Matrix
from pathlib import Path
w=Path(os.environ['DORM_WORK'])
out=Path(os.environ['DORM_OUT'])
s=bpy.context.scene
c=math.cos(math.radians(6));d=math.sin(math.radians(6))
R=Matrix(((-c,d,0,0),(0,0,1,0),(-d,-c,0,0),(0,0,0,1)))
T=Matrix.Translation((-1.1,-.145,-20)) @ R @ Matrix.Translation((-374.5135,-25.3375,0))
A=Matrix(((1,0,0,0),(0,0,1,0),(0,1,0,0),(0,0,0,1)))
inv=T.inverted()
def metric(name,vs,fs,ms):
    me=bpy.data.meshes.new(name)
    me.from_pydata(vs,[],fs)
    table={k:i for i,k in enumerate(dict.fromkeys(ms))}
    for k in table:me.materials.append(bpy.data.materials[k])
    me.polygons.foreach_set('material_index',np.asarray([table[k] for k in ms],'i'))
    me.update()
    return me
def rect(name,x0,x1,z0,z1,h,material):
    v=[inv@Vector((a,h,b)) for a,b in [(x0,z0),(x1,z0),(x1,z1),(x0,z1)]]
    ob=bpy.data.objects.new(name,metric(name,v,[(0,1,2,3)],[material]))
    bpy.data.collections['00 Ground'].objects.link(ob)

axis='AXIS_MODE' in os.environ
if axis:
    # Axis already contains the December 18 static shells. Keep its landscape.
    for ob in list(s.objects):
        if ob.type=='MESH' and (ob.users_collection[0].name.startswith('05 Kaiwu') or os.environ['AXIS_MODE']=='blend' and ob.name in ('路灯.208','菜鸟驿站_1019041924')):
            bpy.data.objects.remove(ob,do_unlink=True)
    for col in list(bpy.data.collections):
        if col.name.startswith('05 Kaiwu'):
            bpy.data.collections.remove(col)
else:
    for id in ('744188625','744188626'):
        old=next(o for o in s.objects if o.name.endswith(id))
        bpy.data.objects.remove(old,do_unlink=True)
    road=next(o for o in s.objects if o.name.startswith("Roads ·"))
    road.data=metric('Kaiwu · campus roads',*json.loads((w/'roads.json').read_text('utf8')))
    road.location=(0,0,0)
    station=next(o for o in s.objects if o.name.endswith('1019041924'))
    p=T@station.matrix_world.translation
    station.matrix_world=inv@Matrix.Translation((-8.4,p.y,-20))@Matrix.Diagonal((1,1,.78,1))@Matrix.Translation(-p)@T@station.matrix_world
    # Retain the street fixtures, relocating only those inside the enlarged site.
    for o in list(s.objects):
        if o.type!='MESH' or not o.data.name.startswith(('Tree ','Avenue lamps')):continue
        x,h,z=T@o.matrix_world.translation
        if -35<x<41 and -58<z<20:
            if o.data.name.startswith('Tree '):
                if x>35 and z<-10:x,z=45,-16
                elif z>10:z=max(11.4+o.dimensions.x*.53,z)
                elif z<-50:z=min(-51.5-o.dimensions.x*.53,z)
                elif x<32:x,z=49,-11
            else:
                if x<32:
                    if z<-45:x,z=23,-58.8
                    elif z<-10:x,z=33.8,-27.6
                    else:x=32.35
                elif x<36:x,z=43.6,-23
            o.location=inv@Vector((x,h,z))
    # The forecourt sits below the lobby floor and above grass, below the roadway.
    rect('Kaiwu · entrance apron',31.18,36.9,-29.65,-10.35,-.073,'Flagstones')
    rect('Kaiwu · doorstep',31.205,33.16,-25.2,-14.8,-.038,'Granite')
    rect('Kaiwu · post court',-34.6,15.3,-30.14,-9.86,-.117,'Ceramic paving')
    bpy.context.view_layer.update()
    bounds=np.array([T@station.matrix_world@v.co for v in station.data.vertices])
    print('Parcel bounds',bounds.min(0),bounds.max(0))
    assert bounds[:,2].min()>-29.8 and bounds[:,2].max()<-10.2 and bounds[:,0].max()<14.8
# Transfer the actual Blender geometry, indexing material per vertex.
# Export geometry once per mesh. A exchanges Blender Z-up with Unity Y-up.
with open(os.devnull if os.environ.get('AXIS_MODE')=='blend' else w/'site.bin','wb') as f:
    def number(i):f.write(struct.pack('<i',i))
    def string(t):
        b=t.encode('utf8');number(len(b));f.write(b)
    seen={}
    for o in s.objects:
        if o.type!='MESH':continue
        if axis and o.users_collection[0].name.startswith('05B'):continue
        me=o.data
        if me not in seen:
            key=len(seen);seen[me]=key
            number(1);string(me.name)
            me.calc_loop_triangles()
            pts=np.empty((len(me.vertices),3),'f');me.vertices.foreach_get('co',pts.ravel())
            idx=np.empty((len(me.loop_triangles),3),'i');me.loop_triangles.foreach_get('vertices',idx.ravel())
            mi=np.empty(len(idx),'i');me.loop_triangles.foreach_get('material_index',mi)
            palette=np.array([tuple(m.diffuse_color[:3])+(1. if m.name.startswith("Reflect") else 0.,) for m in me.materials])
            kinds,lookup=np.unique((idx[:,::-1].astype('int64')*256+mi[:,None]).ravel(),return_inverse=True)
            mapped=pts[kinds//256][:,[0,2,1]]
            lookup=lookup.reshape(-1,3)
            rgba=palette[kinds%256]
            # Limit physics triangle size on the kilometre-scale ground layers.
            # Bisect the longest edge, sharing the midpoint with adjacent faces.
            if o.users_collection[0].name.startswith("00"):
                points=list(mapped);colours=list(rgba);edge={};fixed=[]
                work=list(lookup)
                while work:
                    a,b,e=work.pop()
                    sides=[(a,b,e),(b,e,a),(e,a,b)]
                    lengths=[np.sum((points[i]-points[j])**2) for i,j,k in sides]
                    if max(lengths)<380**2:
                        fixed.append((a,b,e));continue
                    i,j,k=sides[int(np.argmax(lengths))]
                    pair=tuple(sorted((i,j)))
                    if pair not in edge:
                        edge[pair]=len(points)
                        points.append((points[i]+points[j])*.5)
                        colours.append(colours[i])
                    mid=edge[pair];work.extend(((i,mid,k),(mid,j,k)))
                mapped=np.asarray(points);rgba=np.asarray(colours);lookup=np.asarray(fixed)
            number(len(mapped));number(lookup.size)
            f.write(mapped.astype('<f').tobytes())
            rgba[:,:3]=np.sqrt(np.clip(rgba[:,:3],0,1))
            f.write(np.round(rgba*255).astype('uint8').tobytes())
            f.write(lookup.astype('<i').tobytes())
        number(2);number(seen[me]);string(o.name);string(o.users_collection[0].name)
        m=T@o.matrix_world@A
        assert m.determinant()>0
        f.write(np.array(m,dtype='<f').tobytes())
    number(0)
print('Site meshes',len(seen),flush=True)

if os.environ.get('AXIS_MODE')=='site':sys.exit(0)

def atlas(path):
    mat=bpy.data.materials.new('Kaiwu / '+Path(path).stem)
    if not path:
        tree=mat.node_tree
        bs=next(node for node in tree.nodes if node.type=='BSDF_PRINCIPLED')
        shade=tree.nodes.new('ShaderNodeVertexColor');shade.layer_name='Shade'
        tree.links.new(shade.outputs[0],bs.inputs['Base Color'])
        return mat
    mat.diffuse_color=(.86,.61,.37,1)
    tree=mat.node_tree; link=tree.links.new
    bs=next(node for node in tree.nodes if node.type=='BSDF_PRINCIPLED')
    col=tree.nodes.new('ShaderNodeVertexColor');col.layer_name='Shade';col.location=(-700,360)
    tex=tree.nodes.new('ShaderNodeTexImage');tex.location=(-740,-20)
    tex.image=bpy.data.images.load(str(w/path));tex.image.pack()
    mul=tree.nodes.new('ShaderNodeMixRGB');mul.blend_type='MULTIPLY';mul.inputs[0].default_value=1;mul.location=(-370,350)
    link(col.outputs[0],mul.inputs[1]);link(tex.outputs[0],mul.inputs[2])
    link(mul.outputs[0],bs.inputs['Base Color']);link(tex.outputs['Alpha'],bs.inputs['Alpha'])
    bs.inputs['Roughness'].default_value=.68
    return mat
cols={}
for k in ('20','21','Commons'):
    col=bpy.data.collections.new('05 Kaiwu · '+k);s.collection.children.link(col);cols[k]=col
with (w/'wings.bin').open('rb') as f:
    def integer():return struct.unpack('<i',f.read(4))[0]
    def text():
        n=0;shift=0
        while True:
            b=f.read(1)[0];n|=(b&127)<<shift
            if b<128:return f.read(n).decode()
            shift+=7
    lib=[];mats={}
    while True:
        kind=integer()
        if kind==0:break
        if kind==1:
            name,path=text(),text();nv,ni=integer(),integer()
            vs=np.frombuffer(f.read(nv*12),'<f').reshape(-1,3)
            info=np.frombuffer(f.read(nv*12),[('c','4u1'),('uv',('f',2))])
            tri=np.frombuffer(f.read(ni*4),'<i').reshape(-1,3)
            me=bpy.data.meshes.new(name)
            me.from_pydata(vs[:,[0,2,1]].tolist(),[],tri[:,::-1].tolist())
            uv=me.uv_layers.new(name='Labels')
            uv.data.foreach_set('uv',info['uv'][tri[:,::-1]].ravel())
            color=me.color_attributes.new(name='Shade',type='FLOAT_COLOR',domain='POINT')
            color.data.foreach_set('color',(info['c'].astype('f')/255.).ravel())
            if path not in mats:mats[path]=atlas(path)
            me.materials.append(mats[path])
            if path.endswith('WetSigns.png'):
                # The washroom shader only samples the atlas on actual signs.
                # Tile 63 is transparent in WetSigns, so give all plain surfaces
                # an opaque vertex-colour material.
                if 'Porcelain' not in mats:
                    plain=bpy.data.materials.new('Kaiwu / Porcelain')
                    tree=plain.node_tree
                    bs=next(node for node in tree.nodes if node.type=='BSDF_PRINCIPLED')
                    shade=tree.nodes.new('ShaderNodeVertexColor');shade.layer_name='Shade'
                    shade.location=(-390,290)
                    tree.links.new(shade.outputs[0],bs.inputs['Base Color'])
                    mats['Porcelain']=plain
                me.materials.append(mats['Porcelain'])
                st=info['uv'][tri[:,0]]
                me.polygons.foreach_set('material_index',np.asarray((st[:,0]>.874)&(st[:,1]<.126),'i'))
            me.update();lib.append(me)
        else:
            idx=integer();name=text()
            m=Matrix(np.frombuffer(f.read(64),'<f').reshape(4,4))
            group='Commons' if name.startswith(('Commons','NingboTech')) else name.split('/')[1][:2] if name.startswith('DormRoomAnchors') else name[4:6]
            ob=bpy.data.objects.new(name,lib[idx])
            cols[group].objects.link(ob); ob.matrix_world=inv@Matrix.Translation((0,.38 if axis else 0,0))@m@A
# Supply a baked per-corner colour in solid viewport mode for the campus too.
for me in ([] if axis else seen):
    col=me.color_attributes.new(name='Preview',type='BYTE_COLOR',domain='CORNER')
    mi=np.empty(len(me.polygons),'i');n=np.empty_like(mi)
    me.polygons.foreach_get('material_index',mi);me.polygons.foreach_get('loop_total',n)
    table=np.asarray([m.diffuse_color[:] for m in me.materials],'f')
    col.data.foreach_set('color',table[np.repeat(mi,n)].ravel())
    me.update()
bpy.context.preferences.filepaths.save_version=0
# Add an inspection camera without changing existing shots and markers.
cam=bpy.data.cameras.new('Kaiwu · courtyard');cam.lens=42;cam.clip_end=4000
ob=bpy.data.objects.new(cam.name,cam);cols['Commons'].objects.link(ob)
ob.location=inv@Vector((99,68,56))
ob.rotation_euler=(inv@Vector((0,9,-20))-ob.location).to_track_quat('-Z','Y').to_euler()
s.camera=ob
for area in bpy.context.screen.areas:
    if area.type=='VIEW_3D':
        v=area.spaces.active;v.clip_end=5000
        v.region_3d.view_location=inv@Vector((0,10,-20))
        v.region_3d.view_distance=103;v.region_3d.view_rotation=ob.rotation_euler.to_quaternion()
        v.region_3d.view_perspective='PERSP'
        v.shading.type='SOLID';v.shading.color_type='VERTEX'
        v.overlay.show_overlays=False
print('Wings',[(k,len(col.objects)) for k,col in cols.items()])
out.mkdir(exist_ok=True)
bpy.ops.wm.save_as_mainfile(filepath=str(out/'NingboTech_Dorm20-21.blend'),compress=True)



