using System.Collections.Generic;
using UnityEngine;

namespace DormFire.Room416
{
    sealed class Dispenser416
    {
        sealed class Cup
        {
            public Transform root, surface, mirror;
            public float size, level;
            public bool filling;
        }
        // The first three slots belong to the live suite. A cup carried
        // across a threshold keeps its level and remains usable at any tap.
        const int NativeCups=3;
        readonly List<Cup> cups=new(NativeCups);
        readonly Transform room, mirror;
        readonly Material silver;
        readonly Transform[] streams=new Transform[2], reflected=new Transform[2];
        readonly Transform[] impacts=new Transform[2], impactMirrors=new Transform[2];
        Vector3 Tap(int i)=>valves[i].root.position-Vector3.up*.065f;
        readonly Mesh water;
        readonly Material clear;
        public Dispenser416(Transform room,Transform mirror,Material silver,Fitting416[] handles)
        {
            this.room=room;
            this.mirror=mirror;
            this.silver=silver;
            valves=handles;
            // A single shared, faceted cylinder for the two streams and each meniscus.
            const int n=16;
            var verts=new Vector3[n*2+2];
            var indices=new int[n*12];
            var tint=new Color32[verts.Length];
            for(int i=0;i<n;i++)
            {
                float a=i*2*Mathf.PI/n;
                Vector3 d=new(Mathf.Sin(a),0,Mathf.Cos(a));
                verts[i]=d;
                verts[i+n]=d+Vector3.up;
                int j=(i+1)%n;
                int[] face={i,j,j+n,i,j+n,i+n,n*2+1,i+n,j+n,n*2,j,i};
                face.CopyTo(indices,i*12);
            }
            verts[n*2+1]=Vector3.up;
            for(int i=0;i<tint.Length;i++)tint[i]=new Color32(35,164,222,8);
            water=new Mesh{name="Water",vertices=verts,triangles=indices,colors32=tint};
            water.RecalculateNormals();
            var solid=room.Find("Entry/WaterCooler").GetComponent<Renderer>().sharedMaterial;
            clear=new Material(solid){name="Water 416",renderQueue=3000};
            clear.SetInt("_Src",(int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            clear.SetInt("_Dst",(int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            clear.SetInt("_Write",0);
            var paths=new[]{"Bed3/Cup","Bed1/R7_1_Mug","Entry/WaterCooler/SpareCup"};
            for(int i=0;i<NativeCups;i++)cups.Add(NewCup(room.Find(paths[i]),i==1?1:.76f));
            for(int i=0;i<valves.Length;i++)
            {
                string name=i==0?"Flow":"FlowHot";
                streams[i]=Make(name,room,clear);
                reflected[i]=Make(name,mirror,silver);
                impacts[i]=Make(name+" impact",room,clear);
                impactMirrors[i]=Make(name+" impact",mirror,silver);
            }
        }

        Transform Make(string name,Transform parent,Material mat)
        {
            var t=new GameObject(name).transform;
            t.SetParent(parent,false);
            t.gameObject.AddComponent<MeshFilter>().sharedMesh=water;
            var r=t.gameObject.AddComponent<MeshRenderer>();
            r.sharedMaterial=mat;
            r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            t.gameObject.SetActive(false);
            return t;
        }

        Cup NewCup(Transform root,float size)
        {
            // A replacement can be cloned either from the inert template or
            // the running object. Never leave two menisci in one cup.
            var surface=root.Find("Water level");
            if(!surface)surface=Make("Water level",root,clear);
            return new Cup{root=root,size=size,surface=surface,mirror=Make("Water level",mirror,silver)};
        }

        internal Vector3 Levels=>new(cups[0].level,cups[1].level,cups[2].level);

        internal void Restore(Vector3 levels)
        {
            aimCup=null;
            for(int i=0;i<NativeCups;i++)cups[i].level=levels[i];
            Tick(0);
        }

        internal void Swap(Transform from, Transform to)
        {
            for(int i=0;i<NativeCups;i++)
            {
                var source=cups[i];
                if(source.root!=from)continue;
                if(aimCup==source)aimCup=null;
                for(int j=NativeCups;j<cups.Count;j++)
                {
                    if(cups[j].root!=to)continue;
                    // A visitor returned to its original slot. The caller
                    // retires the placeholder body (and its child surface).
                    Object.Destroy(source.mirror.gameObject);
                    cups[i]=cups[j];
                    cups.RemoveAt(j);
                    return;
                }
                cups.Add(source);
                cups[i]=NewCup(to,source.size);
                return;
            }
        }

        public void Dispose(){Object.Destroy(water); Object.Destroy(clear);}
        static void Display(Transform real,Transform image,bool active)
        {
            if(real.gameObject.activeSelf!=active)real.gameObject.SetActive(active);
            if(image.gameObject.activeSelf!=active)image.gameObject.SetActive(active);
            if(!active)return;
            image.SetLocalPositionAndRotation(real.position,real.rotation);
            image.localScale=real.localScale;
        }

        float Tray=>room.position.y+.534f;
        readonly Fitting416[] valves;
        Cup aimCup;

        // Only within the stream's small aiming cone, help the single mouse control
        // cup depth. Both controller hands and dropped cups stay entirely physical.
        public Vector3 Guide(FreeGrab416 prop,Transform eye,Vector3 target,Vector3 hit,bool alternate)
        {
            aimCup=null;
            foreach(var cup in cups)
            {
                if(cup.root!=prop.transform || cup.root.up.y<.93f)continue;
                for(int i=0;i<valves.Length;i++)
                {
                    var ray=Tap(i)-Vector3.up*.093f-eye.position;
                    if(ray.sqrMagnitude>3.8f || Vector3.Dot(ray,eye.forward)<0 ||
                        Vector3.Cross(ray,eye.forward).sqrMagnitude>.0031f)continue;
                    aimCup=cup;
                    if(alternate)valves[i].on=!valves[i].on;
                    var at=Tap(i);
                    at.y=Tray+.0565f*cup.size+.008f;
                    return at+hit-cup.root.position;
                }
            }
            return target;
        }

        public int Label(FreeGrab416 prop)
        {
            foreach(var cup in cups)
                if(cup.root==prop.transform)
                    return cup.filling?37:cup.level>=.995f?38:cup==aimCup?36:22;
            return 22;
        }

        // Intersect the vertical jet with the actual plane and inside radius of
        // a cup rim, not its bounding box. A book or inverted cup can block it.
        Cup Receiver(Vector3 nozzle,out float bottom)
        {
            bottom=Tray+.001f;
            var ray=new Ray(nozzle,Vector3.down);
            Transform obstacle=null;
            if(Physics.Raycast(ray,out var hit,nozzle.y-bottom,1|Physics.IgnoreRaycastLayer,
                QueryTriggerInteraction.Ignore))
            {
                obstacle=hit.transform;
                bottom=hit.point.y;
            }
            foreach(var cup in cups)
            {
                var t=cup.root;
                if(!t || !t.gameObject.activeInHierarchy || t.up.y<.79f)continue;
                var rim=t.position+t.up*(.0565f*cup.size);
                float drop=Vector3.Dot(nozzle-rim,t.up)/t.up.y;
                if(drop<0 || drop>nozzle.y-Tray)continue;
                var at=ray.GetPoint(drop);
                if(obstacle && obstacle!=t && bottom>at.y+.001f)continue;
                float inside=.041f*cup.size;
                if((at-rim).sqrMagnitude>inside*inside)continue;
                bottom=t.position.y+cup.size*(-.047f+.095f*cup.level);
                return cup;
            }
            return null;
        }

        public void Tick(float dt)
        {
            foreach(var cup in cups)cup.filling=false;
            for(int i=0;i<valves.Length;i++)
            {
                var valve=valves[i];
                var nozzle=Tap(i);
                var jet=streams[i];
                var drop=impacts[i];
                // Tap once to latch open, again to close. Filling, removing or
                // spilling a cup does not actuate the lever or stop the water.
                float next=Mathf.MoveTowards(valve.travel,valve.on?1:0,dt*8);
                if(next!=valve.travel)
                {
                    valve.travel=next;
                    valve.root.localRotation=Quaternion.Euler(32*next,0,0);
                }
                if(valve.on)
                {
                    var cup=Receiver(nozzle,out float bottom);
                    if(cup!=null)
                    {
                        cup.level=Mathf.Min(1,cup.level+dt*.52f);
                        cup.filling=cup.level<.995f;
                    }
                    bottom=Mathf.Clamp(bottom,Tray,nozzle.y-.0005f);
                    float width=(.0032f+.00021f*Mathf.Sin(Time.time*26+i))*Mathf.Lerp(.5f,1,next);
                    jet.position=new(nozzle.x,bottom,nozzle.z);
                    jet.localScale=new(width,nozzle.y-bottom,width);
                    drop.position=jet.position;
                    float ripple=width*(1.65f+.48f*Mathf.Sin(Time.time*38+i));
                    drop.localScale=new(ripple,.0018f,ripple);
                }
                Display(jet,reflected[i],valve.on);
                Display(drop,impactMirrors[i],valve.on);
            }
            foreach(var cup in cups)
            {
                var t=cup.root;
                if(!t || !t.gameObject.activeInHierarchy)
                {
                    if(cup.mirror.gameObject.activeSelf)cup.mirror.gameObject.SetActive(false);
                    continue;
                }
                float up=t.up.y;
                float s=cup.size;
                // Tilt drains the contents once the lower rim drops below the surface.
                float capacity=up<=.05f?0:Mathf.Clamp01(1.06f-.44f*Mathf.Sqrt(Mathf.Max(0,1-up*up))/up);
                if(cup.level>capacity)cup.level=Mathf.MoveTowards(cup.level,capacity,dt*1.85f);
                if(cup.level>.001f)
                {
                    var level=cup.surface;
                    level.localPosition=Vector3.up*s*(-.049f+.095f*cup.level);
                    float radius=s*(.0403f+.0028f*cup.level);
                    level.localScale=new(radius,.0025f,radius);
                }
                Display(cup.surface,cup.mirror,cup.level>.001f);
            }
        }
    }
}
