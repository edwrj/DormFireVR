"""Export packed Axis texture bytes and UV seams, in the same order as fuse.py."""
from pathlib import Path
import os,struct,bpy,numpy as np
w=Path(os.environ['DORM_WORK'])
leaves=sorted([i for i in bpy.data.images if i.name.startswith('Leaf ')],key=lambda i:i.name)
assert len(leaves)==5
with (w/'leaves.bin').open('wb') as f:
    def number(n):f.write(struct.pack('<i',n))
    number(len(leaves))
    for img in leaves:
        data=img.packed_file.data
        number(len(data));f.write(data)
    seen=set()
    for ob in bpy.context.scene.objects:
        if ob.type!='MESH' or ob.data in seen or ob.users_collection[0].name.startswith(('05 Kaiwu','05B')):continue
        me=ob.data;seen.add(me)
        ids=[1+leaves.index(bpy.data.images[m.name+'.png']) if m.name.startswith('Leaf ') else 0 for m in me.materials]
        if not any(ids):continue
        me.calc_loop_triangles()
        uv=me.uv_layers.active.data
        b=('Axis_Site_%03d'%(len(seen)-1)).encode('utf8')
        number(len(b));f.write(b)
        number(len(me.loops))
        for face in me.polygons:
            m=me.materials[face.material_index]
            for i in face.loop_indices:
                x,y,z=me.vertices[me.loops[i].vertex_index].co
                f.write(struct.pack('<9f',x,z,y,*uv[i].uv,ids[face.material_index],*m.diffuse_color[:3]))
        number(3*len(me.loop_triangles))
        f.write(np.array([t.loops[::-1] for t in me.loop_triangles],'<i').tobytes())
    number(0)
