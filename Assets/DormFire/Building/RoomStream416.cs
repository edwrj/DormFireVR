using System.Collections.Generic;
using UnityEngine;

namespace DormFire.Room416
{
    // The scene contains room addresses, lightweight exterior infills and
    // exactly one interactive suite. It never owns a second player/XR rig.
    [DefaultExecutionOrder(220),DisallowMultipleComponent]
    public sealed class RoomStream416 : MonoBehaviour
    {
        public Interaction416 suite;
        public Material doorSurface;
        public Transform Current => live?.anchor;
        public int PreviewCount {get;private set;}
        public int RememberedCount {get;private set;}
        const int Capacity=6;
        float Preheat=6.5f;
        internal void SetPreheat(float meters)
        {
            if(Mathf.Approximately(meters,Preheat))return;
            Preheat=meters;
            dirty=true;
        }
        static readonly int Origin=Shader.PropertyToID("_Preview416");
        static readonly int Off=Shader.PropertyToID("_PreviewOff416");
        MaterialPropertyBlock properties;

        sealed class Room
        {
            internal Transform anchor, proxy, key;
            internal Vector3 origin;
            internal float sign;
            internal bool close;
            internal RoomState416 snapshot;
            internal Picture preview;
            internal Vector3 Local(Vector3 p)
            {
                p-=origin;
                p.x*=sign;p.z*=sign;
                return p;
            }
        }
        sealed class Picture
        {
            internal Transform root;
            internal MeshRenderer[] meshes;
        }

        Room[] rooms;
        Room live;
        RoomState416 baseline;
        Transform template,pool,borrowed;
        readonly Room[] nearest=new Room[Capacity];
        readonly float[] rank=new float[Capacity];
        readonly Stack<Picture> cache=new(Capacity);
        Vector3 lastPosition, lastFacing;
        bool dirty=true;
        readonly List<Shell> shells=new();
        struct Shell
        {
            internal Renderer renderer;
            internal Bounds bounds;
            internal bool hidden;
        }
        Room sheltered;
        Vector3 lastEye;
        bool wasClosed;

        void Collect(Transform root)
        {
            foreach(var rend in root.GetComponentsInChildren<MeshRenderer>(true))
                if(!rend.forceRenderingOff)
                    shells.Add(new Shell{renderer=rend,bounds=rend.bounds});
        }

        // Project each exterior AABB against the two openings of the current
        // suite. Both banks are axis aligned (0 or 180 degrees). Use the most
        // favourable corner for each plane, with head and stereo margins.
        static bool Through(Vector3 eye,Vector3 delta,Vector3 ext,float z,float left,float right,float bottom)
        {
            float dz=z-eye.z, distance=Mathf.Abs(dz);
            float depth=delta.z*Mathf.Sign(dz);
            if(depth+ext.z<distance-.15f)return false;
            bool Inside(float offset,float slope)=>
                offset*distance+slope*depth+Mathf.Abs(slope)*ext.z>=0;
            return Inside(delta.x+ext.x,eye.x-left) && Inside(ext.x-delta.x,right-eye.x)
                && Inside(delta.y+ext.y,eye.y-bottom) && Inside(ext.y-delta.y,3.45f-eye.y);
        }

        void CullShells(Room room,Vector3 eye)
        {
            bool closed=room!=null && Mathf.Abs(suite.door.localRotation.y)<.0001f;
            if(room==sheltered && closed==wasClosed && (room==null || (lastEye-eye).sqrMagnitude<.0064f))return;
            sheltered=room;
            wasClosed=closed;
            lastEye=eye;
            for(int i=0;i<shells.Count;i++)
            {
                var s=shells[i];
                bool hide=false;
                if(room!=null)
                {
                    var d=room.Local(s.bounds.center)-eye;
                    var e=s.bounds.extents;
                    // Above the shut leaf only the transom can see the gallery.
                    hide=!Through(eye,d,e,0,-1.28f,.34f,closed?1.83f:-.22f)
                         && !Through(eye,d,e,5.85f,-2.35f,2.35f,-.22f);
                }
                if(hide==s.hidden)continue;
                if(s.renderer)s.renderer.forceRenderingOff=hide;
                s.hidden=hide;
                shells[i]=s;
            }
        }

        void OnDisable()=>CullShells(null,default);

        // Only transforms, shared mesh references and materials are copied.
        // No cloned behaviours, hand bones, input actions, or physics in previews.
        static Transform View(Transform t,Transform parent)
        {
            if(t.name=="StaticRoomReflection" || t.name=="C_Ground" || t.name=="Preview")return null;
            var filter=t.GetComponent<MeshFilter>();
            if(!filter && t.childCount==0)return null;
            var copy=new GameObject(t.name).transform;
            copy.SetParent(parent,false);
            copy.SetLocalPositionAndRotation(t.localPosition,t.localRotation);
            copy.localScale=t.localScale;
            if(filter)
            {
                copy.gameObject.AddComponent<MeshFilter>().sharedMesh=filter.sharedMesh;
                var mr=copy.gameObject.AddComponent<MeshRenderer>();
                mr.sharedMaterial=t.GetComponent<MeshRenderer>().sharedMaterial;
                mr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            foreach(Transform child in t)View(child,copy);
            return copy;
        }

        void Awake()
        {
            properties=new MaterialPropertyBlock();
            pool=new GameObject("Room views").transform;
            borrowed=new GameObject("Carried between rooms").transform;
            template=new GameObject("Unoccupied interior").transform;
            template.SetParent(pool,false);
            template.gameObject.SetActive(false);
            foreach(Transform t in suite.transform)View(t,template);
            // The threshold has its own persistent, independently posed leaf.
            template.Find("Entry/Door").gameObject.SetActive(false);

            var gate=View(suite.door,pool);
            var lock606=suite.door.GetComponent<ExteriorLock606>();
            var tab=View(lock606.key.transform,gate);
            tab.SetLocalPositionAndRotation(lock606.plug.localPosition,Quaternion.identity);
            var surface=gate.GetComponent<MeshRenderer>().sharedMaterial;
            foreach(var m in gate.GetComponentsInChildren<MeshRenderer>(true))
            {
                if(doorSurface && m.sharedMaterial==surface)m.sharedMaterial=doorSurface;
                m.lightProbeUsage=UnityEngine.Rendering.LightProbeUsage.Off;
                m.reflectionProbeUsage=UnityEngine.Rendering.ReflectionProbeUsage.Off;
            }
            var leaf=suite.door.Find("Leaf");
            var box=leaf.GetComponent<BoxCollider>();
            var shell=gate.gameObject.AddComponent<BoxCollider>();
            shell.center=suite.door.InverseTransformPoint(leaf.TransformPoint(box.center));
            shell.size=Vector3.Scale(box.size,leaf.localScale);
            var hinge=suite.transform.InverseTransformPoint(suite.door.position);
            rooms=new Room[transform.childCount];
            int index=0;
            foreach(Transform anchor in transform)
            {
                Transform proxy=Instantiate(gate,anchor.TransformPoint(hinge),anchor.rotation,pool);
                proxy.name="Door "+anchor.name;
                var r=rooms[index++]=new Room{
                    anchor=anchor,origin=anchor.position,sign=Mathf.Sign(anchor.forward.z),proxy=proxy,
                    key=proxy.Find("RoomKey606")
                };
                if(anchor.name==suite.name)
                {
                    live=r;
                    proxy.gameObject.SetActive(false);
                    anchor.gameObject.SetActive(false);
                }
                foreach(Transform child in proxy)child.gameObject.SetActive(false);
                properties.SetVector(Origin,new Vector4(r.origin.x,r.origin.y,r.origin.z,r.sign));
                foreach(var m in proxy.GetComponentsInChildren<MeshRenderer>(true))
                    m.SetPropertyBlock(properties);
            }
            gate.gameObject.SetActive(false);
            Destroy(gate.gameObject);
        }

        void Start()
        {
            // Never change leases, colliders, carried props or preview state.
            if(FindFirstObjectByType<DormFire.VR.VRPlayer>())
            {
                Collect(transform);
                // The distant proxy leaf can swing through 90 degrees. Enclose
                // its full swept volume rather than caching its starting pose.
                foreach(var room in rooms)
                {
                    var leaf=room.proxy.GetComponent<MeshRenderer>();
                    if(leaf && !leaf.forceRenderingOff)
                        shells.Add(new Shell{renderer=leaf,bounds=new Bounds(
                            room.proxy.position+Vector3.up*1.05f,new Vector3(2.4f,2.25f,2.4f))});
                }
                foreach(var root in gameObject.scene.GetRootGameObjects())
                    if(root.name is "Dorm20" or "Dorm21" or "Commons")Collect(root.transform);
            }
            baseline=new RoomState416();
            suite.CaptureRoom(baseline);
            live.snapshot=baseline.Fresh();
            RememberedCount=1;
            Refresh();
        }

        internal Transform InteriorAt(Vector3 p)
        {
            for(int i=0;i<rooms.Length;i++)
            {
                var r=rooms[i];
                var v=r.Local(p);
                if(v.y>=-.04f && v.y<3.32f && Mathf.Abs(v.x)<2.08f &&
                    v.z>=.014f && v.z<8.5f)return r.anchor;
            }
            return null;
        }
        internal bool Displayed(Transform anchor)=>!anchor.gameObject.activeSelf;
        void Update()
        {
            var p=suite.Observer.position;
            var v=suite.Look.forward;
            if(dirty || (p-lastPosition).sqrMagnitude>.0016f || Vector3.Dot(v,lastFacing)<.992f)Refresh();
            if(shells.Count>0)
            {
                var eye=live?.Local(suite.Look.position)??default;
                bool inside=eye.z>.35f && eye.z<5.48f && Mathf.Abs(eye.x)<1.84f && eye.y>.24f && eye.y<3;
                CullShells(inside?live:null,eye);
            }
            if(live!=null)
            {
                var local=live.Local(p);
                // Open doors promote the physics slightly before the threshold;
                // objects thrown through that opening must not meet a stale shell.
                suite.ConditionProps(local.z>-.12f || Mathf.Abs(suite.door.localRotation.y)>.002f);
            }
            if(suite.travelers.Count>0)suite.TickTravelers(this);
        }

        void Refresh()
        {
            if(!suite.CanRelocate){dirty=true;return;}
            dirty=false;
            var p=lastPosition=suite.Observer.position;
            var f=lastFacing=suite.Look.forward;
            Vector3 sight=Vector3.ProjectOnPlane(f,Vector3.up).normalized;
            Room next=null;
            float best=float.PositiveInfinity;
            for(int i=0;i<rooms.Length;i++)
            {
                var r=rooms[i];
                var v=r.Local(p);
                // In flight the observer is the lens, not the soles. Load the
                // solid balcony before a boosted frame can reach its railing.
                bool floor=suite.Flying ? v.y>=-.04f && v.y<3.36f : v.y>-.20f && v.y<1.1f;
                float dx=v.x+.47f;
                float d2=dx*dx+v.z*v.z;
                bool close=floor && d2<13f*13f;
                if(r.close!=close)
                {
                    r.close=close;
                    foreach(Transform t in r.proxy)t.gameObject.SetActive(close);
                    if(close && r.snapshot!=null)r.key.gameObject.SetActive(r.snapshot.inserted);
                }
                if(!floor)continue;
                if(v.z>=-.12f && v.z<(suite.Flying?9.8f:8.55f) && Mathf.Abs(v.x)<2.07f)
                {
                    next=r;
                    best=-20;
                    continue;
                }
                // Do not bind to the suite through its balcony or side wall.
                if(v.z>0 || d2>2.68f*2.68f)continue;
                float facing=Vector3.Dot(sight,new Vector3(-dx*r.sign,0,-v.z*r.sign).normalized);
                float score=d2-1.65f*facing-(r==live?.28f:0);
                if(score<best){best=score;next=r;}
            }
            if(next!=live)
            {
                if(live!=null)
                {
                    suite.ReleaseRoom(live.snapshot,borrowed);
                    live.proxy.localRotation=live.anchor.rotation*Quaternion.Euler(0,-live.snapshot.doorAngle,0);
                    live.key.gameObject.SetActive(live.close && live.snapshot.inserted);
                    live.proxy.gameObject.SetActive(true);
                    live.anchor.gameObject.SetActive(true);
                }
                live=next;
                if(next!=null)
                {
                    Retire(next);
                    next.anchor.gameObject.SetActive(false);
                    next.proxy.gameObject.SetActive(false);
                    if(next.snapshot==null){next.snapshot=baseline.Fresh();RememberedCount++;}
                    suite.LoadRoom(next.anchor,next.snapshot);
                }
                else suite.ParkRoom();
            }

            int count=0;
            foreach(var r in rooms)
            {
                if(!r.close || r==live)continue;
                var v=r.Local(p);
                if(v.z>.10f)continue;
                float score=(v.x+.47f)*(v.x+.47f)+v.z*v.z;
                if(score>Preheat*Preheat)continue;
                if(r.snapshot!=null && r.snapshot.doorAngle>.1f)score-=5;
                if(r.preview!=null)score-=.24f;
                int j=count;
                while(j>0 && score<rank[j-1])
                {
                    if(j<Capacity){nearest[j]=nearest[j-1];rank[j]=rank[j-1];}
                    j--;
                }
                if(j==Capacity)continue;
                nearest[j]=r;
                rank[j]=score;
                count=Mathf.Min(count+1,Capacity);
            }
            foreach(var r in rooms)
            {
                if(r.preview==null)continue;
                int j=0;
                while(j<count && nearest[j]!=r)j++;
                if(j==count)Retire(r);
            }
            // Prewarm a single closed room per frame. An already open doorway
            // never waits for the budget, even when arriving very quickly.
            bool spent=false;
            for(int j=0;j<count;j++)
            {
                var r=nearest[j];
                if(r.preview!=null)continue;
                bool open=r.snapshot!=null && r.snapshot.doorAngle>.1f;
                if(!open && spent){dirty=true;continue;}
                if(!open)spent=true;
                Show(r,open);
            }
        }

        void Retire(Room r)
        {
            if(r.preview==null)return;
            r.preview.root.gameObject.SetActive(false);
            r.anchor.gameObject.SetActive(true);
            cache.Push(r.preview);
            r.preview=null;
            PreviewCount--;
        }

        void Show(Room r,bool open)
        {
            if(!cache.TryPop(out var pic))
            {
                Transform visual=Instantiate(template,pool,false);
                pic=new Picture {root=visual,meshes=visual.GetComponentsInChildren<MeshRenderer>(true)};
            }
            var s=r.snapshot??baseline;
            pic.root.SetPositionAndRotation(r.origin,r.anchor.rotation);
            s.ApplyPreview(pic.root);
            if(s.inserted)pic.root.Find("RoomKey606").gameObject.SetActive(false);
            if(open)
            {
                properties.SetVector(Origin,new Vector4(r.origin.x,r.origin.y,r.origin.z,r.sign));
                properties.SetVector(Off,s.PreviewOff);
                foreach(var rend in pic.meshes)rend.SetPropertyBlock(properties);
                r.anchor.gameObject.SetActive(false);
                pic.root.gameObject.SetActive(true);
            }
            r.preview=pic;
            PreviewCount++;
        }
    }
}
