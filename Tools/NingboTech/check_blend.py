import bpy,os
from pathlib import Path
s=bpy.context.scene
out=Path(os.environ['DORM_WORK'])
for wing in ['20','21']:
    parts=bpy.data.collections['05 Kaiwu · '+wing].objects
    assert len(parts) in (232,239) and sum(o.name.endswith('Exterior') for o in parts)==160
    print(wing,len(parts),'mesh objects',flush=True)
assert not any(o.name.endswith(('744188625','744188626')) for o in s.objects)
assert len([i for i in bpy.data.images if i.packed_file])>=2
s.timeline_markers.clear()
s.camera=next(o for o in s.objects if o.type=='CAMERA' and o.name.startswith('Kaiwu · courtyard'))
pref=bpy.context.preferences.addons['cycles'].preferences
pref.compute_device_type='OPTIX';pref.get_devices()
for dev in pref.devices:dev.use=dev.type=='OPTIX'
s.cycles.device='GPU'
s.cycles.samples=10;s.render.resolution_x=1600;s.render.resolution_y=1000
s.render.resolution_percentage=100;s.render.filepath=str(out/'SitePhotos/Blender.png')
bpy.ops.render.render(write_still=True)

