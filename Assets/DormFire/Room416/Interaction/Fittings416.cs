using System.Collections.Generic;
using UnityEngine;

namespace DormFire.Room416
{
    enum Part416 { Panel, Drawer, Balcony, Bolt, Switch, Chair, Bypass, Valve }

    // Local axes keep the contact, the motion constraint and the visual hand together.
    sealed class Fitting416
    {
        public Part416 kind;
        public Transform root;
        public Vector3 home, localGrip, normal;
        public BoxCollider[] boxes;
        public int index;
        public float sign, limit, travel, initial, side, distance;
        public bool held, blocked, on=true;
        public Vector3 start, anchor;
        public Quaternion rotation;
        public Vector3 Point => root.TransformPoint(localGrip);
        public Vector3 Out => root.TransformDirection(normal);
        public Vector3 Contact(float face) => Point;
        public float Face(Vector3 p) => kind==Part416.Balcony && Vector3.Dot(p-root.position,Out)<0 ? -1 : 1;
        public Quaternion Frame => Quaternion.LookRotation(-Out*side,Vector3.up);
        public float Radius => kind switch {
            Part416.Valve=>.060f, Part416.Chair=>.21f, Part416.Switch=>.059f, Part416.Bolt=>.091f,
            Part416.Drawer=>.083f, Part416.Balcony=>.093f, _=>.108f
        };
    }

    sealed class Fittings416
    {
        public readonly List<Fitting416> parts=new();
        public readonly Fitting416[] valves = new Fitting416[2];
        readonly Fitting416 balcony, bolt, first, second;
        readonly CharacterController body;
        readonly Transform eye;
        readonly Collider[] overlaps=new Collider[32];
        static readonly int Off=Shader.PropertyToID("_Room416Off");
        // The retracted tip is 24.5 mm short of the opening.
        public bool Locked => bolt.travel>.0245f;
        enum BoltIntent { Decide, Swing, Slide }
        BoltIntent intent;
        Vector3 pivotHand;
        float pivotAngle, pivotDrag, pivotSlide, pivotTravel;
        public const float Open=82.62f;
        const float Stroke=.054f;

        public Fittings416(Transform room,CharacterController player,Transform view)
        {
            body=player;
            eye=view;
            Fitting416 Add(string path,Part416 kind,Vector3 grip,Vector3 normal,float sign=1,float limit=0)
            {
                var t=room.Find(path);
                var f=new Fitting416 {kind=kind,root=t,home=t.localPosition,localGrip=grip,normal=normal,
                    boxes=t.GetComponentsInChildren<BoxCollider>(),sign=sign,limit=limit,side=1};
                parts.Add(f);
                return f;
            }
            void Panel(string path,float facing,float height,float inset=.035f)
            {
                var t=room.Find(path);
                float span=t.Find("Panel").localPosition.z*2;
                Add(path,Part416.Panel,new(.033f*facing,height,span-Mathf.Sign(span)*inset),
                    Vector3.right*facing,Mathf.Sign(span)*facing,path.StartsWith("Entry/Locker")?82:92);
            }
            // Inside: the thumb button is the only grip. Outside: the reverse
            // face of the existing narrow stile, with no protruding hardware.
            balcony=Add("Balcony/GreenDoor",Part416.Balcony,new(.997f,.915f,.029f),Vector3.back,-1,Open);
            balcony.travel=Open;
            bolt=Add("Balcony/GreenDoor/Bolt",Part416.Bolt,new(0,-.008f,-.030f),Vector3.back,1,Stroke);
            // No snap-to-cup condition: each paddle is its own latched switch.
            for(int i=0;i<2;i++)
            {
                valves[i]=Add("Entry/WaterCooler/"+(i==0?"ValveCold":"ValveHot"),
                    Part416.Valve,new(0,.008f,.056f),Vector3.forward);
                valves[i].on=false;
            }
            first=Add("Entry/Switch1",Part416.Switch,new(0,0,.01f),Vector3.forward);
            second=Add("Entry/Switch2",Part416.Switch,new(0,0,.01f),Vector3.forward);
            for(int i=1;i<=4;i++)
            {
                string bed="Bed"+i+"/";
                int s=i<=2?-1:1;
                Panel(bed+"Wardrobe",s,.07f);
                Panel(bed+"Cupboard",s,.07f);
                Panel("Entry/Locker"+i,1,i<=2?.07f:-.48f);
                Add(bed+"Chair",Part416.Chair,new(.155f*s,.815f,0),Vector3.right*s);
                void Rail(string name,float height) =>
                    Add(bed+name,Part416.Drawer,new(.029f*s,height,0),Vector3.right*s,1,.405f);
                Rail("Lower",.0493f);
                Rail("Upper",.0484f);
                if(i!=3) Rail("Drawer",.031f);
            }
            Add("Entry/Sideboard/Front1",Part416.Bypass,new(-.016f,.106f,.238f),Vector3.left,1,.413f);
            Add("Entry/Sideboard/Front2",Part416.Bypass,new(-.016f,.106f,.188f),Vector3.left,-1,.413f);
        }

        public bool Available(Fitting416 f, Vector3 p)
        {
            if(f.held || (f==bolt && balcony.held) || (f==balcony && bolt.held)) return false;
            if(f==balcony) return Vector3.Dot(p-f.root.position,f.Out)<-.027f;
            if(f==bolt) return Vector3.Dot(p-balcony.root.position,balcony.Out)>.027f;
            if(f.kind==Part416.Chair || (f.kind==Part416.Panel && f.travel>4)) return true;
            if(f.kind==Part416.Valve)return Vector3.Dot(p-f.Point,f.root.parent.forward)>=-.025f;
            return Vector3.Dot(p-f.Point,f.Out)>-.018f;
        }

        public void Begin(Fitting416 f,Vector3 from,float side)
        {
            f.held=true;
            f.side=side;
            f.initial=f.travel;
            f.start=from;
            f.anchor=f.Contact(side);
            f.rotation=f.root.rotation;
            f.distance=Vector3.Distance(eye.position,f.anchor);
            f.blocked=false;
            if(f.kind==Part416.Switch || f.kind==Part416.Valve) f.on=!f.on;
            if(f==bolt) RebaseBolt(from,0,0);
        }

        public void End(Fitting416 f)
        {
            f.held=false;
            f.blocked=false;
            if(f==bolt) SetBolt(f.travel>=Stroke*.5f?Stroke:0);
            if(f.kind==Part416.Chair)
                f.root.localPosition=new(f.root.localPosition.x,f.home.y,f.root.localPosition.z);
            Physics.SyncTransforms();
        }

        void SetBolt(float next)
        {
            bolt.travel=next;
            bolt.root.localPosition=bolt.home+Vector3.right*next;
        }

        // Separate intentional sideways travel from the tangent of the swing.
        // On reaching a stop reset the origin, so a single grip can unlock and
        // push, or close and slide. The door cannot swing with a partial stroke.
        void RebaseBolt(Vector3 raw,float drag,float horizontal)
        {
            pivotHand=raw;
            pivotAngle=balcony.travel;
            pivotDrag=drag;
            pivotSlide=horizontal;
            pivotTravel=bolt.travel;
            intent=pivotAngle>.001f ? BoltIntent.Swing : BoltIntent.Decide;
        }

        bool MoveBolt(bool mouse,Vector3 raw,float drag,float horizontal,float dt)
        {
            Vector3 delta=raw-pivotHand;
            float slide=mouse?(horizontal-pivotSlide)*.00085f:Vector3.Dot(delta,balcony.root.right);
            float push=mouse?(pivotDrag-drag)*.00085f:Vector3.Dot(delta,balcony.root.forward);
            if(intent==BoltIntent.Decide)
            {
                if(pivotTravel>0)
                {
                    if(slide>-.004f)return false;
                    intent=BoltIntent.Slide;
                }
                else if(slide>.004f && slide>1.12f*Mathf.Abs(push))
                    intent=BoltIntent.Slide;
                else if(push>.004f)
                    intent=BoltIntent.Swing;
                else return false;
            }
            if(intent==BoltIntent.Slide)
            {
                if(balcony.travel>.001f) return false;
                float previous=bolt.travel;
                float desired=pivotTravel+slide;
                // Absorb sub-millimetre controller jitter / float remainders at
                // either stop so a continuous unlock-push is never left latched.
                if(desired<.0005f)desired=0;
                if(desired>Stroke-.0005f)desired=Stroke;
                SetBolt(Mathf.MoveTowards(previous,desired,.42f*dt));
                if(previous!=bolt.travel && (bolt.travel==0 || bolt.travel==Stroke))
                    RebaseBolt(raw,drag,horizontal);
                return false;
            }
            if(bolt.travel>0)return false;
            float arc=mouse?(pivotDrag-drag)*.43f:
                Vector3.SignedAngle(Vector3.ProjectOnPlane(pivotHand-balcony.root.position,Vector3.up),
                    Vector3.ProjectOnPlane(raw-balcony.root.position,Vector3.up),Vector3.up)*balcony.sign;
            float goal=pivotAngle+arc;
            float before=balcony.travel;
            bolt.blocked=!Sweep(balcony,goal<2.2f?0:goal,dt);
            bool endpoint=before!=balcony.travel && (balcony.travel==0 || balcony.travel==Open);
            if(endpoint)RebaseBolt(raw,drag,horizontal);
            return endpoint;
        }

        // Only test the swept panels, never pull the camera through a moving solid.
        bool Obstructed(Fitting416 f,BoxCollider box)
        {
            var t=box.transform;
            var half=box.size*.5f;
            var p=t.TransformPoint(box.center);
            // A small seam allowance at the hinges and between adjacent cabinet fronts.
            half-=Vector3.Min(half*.3f,new Vector3(.006f,.004f,.006f));
            int n=Physics.OverlapBoxNonAlloc(p,half,overlaps,t.rotation,
                1|Physics.IgnoreRaycastLayer,QueryTriggerInteraction.Ignore);
            if(n>=overlaps.Length)return true;
            for(int i=0;i<n;i++)
            {
                var c=overlaps[i];
                if(c.transform.IsChildOf(f.root)) continue;
                if(f==balcony && c.transform.parent && c.transform.parent.name=="WindowWall") continue;
                if(f.kind==Part416.Panel && c.transform.parent && c.transform.parent.name=="ShoeCabinet")continue;
                // Furniture panels can start a few mm inside their wooden frame.
                if(f.kind==Part416.Panel && !c.attachedRigidbody && c!=body &&
                    c.transform.parent && c.transform.parent.parent==f.root.parent &&
                    c.transform.parent.name=="Woodwork") continue;
                if(f.kind==Part416.Drawer && c.transform.parent &&
                    c.transform.parent.name=="Woodwork") continue;
                return true;
            }
            return false;
        }

        bool Sweep(Fitting416 f,float goal,float dt)
        {
            bool slide=f.kind==Part416.Drawer || f.kind==Part416.Bypass;
            float next=Mathf.MoveTowards(f.travel,Mathf.Clamp(goal,0,f.limit),dt*(slide?1.42f:138));
            void Set(float v)
            {
                if(slide) f.root.localPosition=f.home+(f.kind==Part416.Bypass?Vector3.forward*f.sign:f.normal)*v;
                else f.root.localRotation=Quaternion.Euler(0,v*f.sign,0);
            }
            while(Mathf.Abs(next-f.travel)>.00001f)
            {
                float step=Mathf.MoveTowards(f.travel,next,slide?.009f:1);
                Set(step);
                foreach(var box in f.boxes)
                {
                    if(box.transform.parent!=f.root)continue;
                    if(!Obstructed(f,box))continue;
                    Set(f.travel);
                    return false;
                }
                f.travel=step;
            }
            return true;
        }

        public bool Move(Fitting416 f,bool mouse,Vector3 raw,float drag,float horizontal,
                         float wheel,float yaw,float dt)
        {
            bool endpoint=false;
            bool wasBlocked=f.blocked;
            float old=f.travel;
            f.blocked=false;
            Vector3 delta=raw-f.start;
            switch(f.kind)
            {
                case Part416.Valve:
                case Part416.Switch: return false;
                case Part416.Bolt:
                    endpoint=MoveBolt(mouse,raw,drag,horizontal,dt);
                    break;
                case Part416.Bypass:
                    float offset=mouse?-horizontal*.0026f:Vector3.Dot(delta,f.root.parent.forward);
                    f.blocked=!Sweep(f,f.initial+f.sign*offset,dt);
                    break;
                case Part416.Drawer:
                    float pull=mouse?drag*.0025f:Vector3.Dot(delta,f.Out)*1.15f;
                    f.blocked=!Sweep(f,f.initial+pull,dt);
                    break;
                case Part416.Chair:
                    if(mouse)f.distance=Mathf.Clamp(f.distance+wheel*.08f,.8f,2.06f);
                    Vector3 handle=mouse?eye.position+eye.forward*f.distance:f.anchor+delta;
                    Vector3 movement=handle-f.Point;
                    float floor=f.root.parent.TransformPoint(f.home).y;
                    movement.y=floor+Mathf.Clamp(handle.y-f.anchor.y+.055f,.025f,.16f)-f.root.position.y;
                    Vector3 before=f.root.position;
                    var prior=f.root.rotation;
                    var desired=Quaternion.AngleAxis(yaw,Vector3.up)*f.rotation;
                    var target=before+Vector3.ClampMagnitude(movement,dt*2.45f);
                    var result=Quaternion.RotateTowards(prior,desired,dt*135);
                    int steps=Mathf.Max(1,Mathf.CeilToInt((target-before).magnitude/.013f));
                    for(int i=1;i<=steps;i++)
                    {
                        var p=f.root.position;var q=f.root.rotation;
                        f.root.SetPositionAndRotation(Vector3.Lerp(before,target,i/(float)steps),
                            Quaternion.Slerp(prior,result,i/(float)steps));
                        // Footprint must also fit on the floor when released.
                        var lifted=f.root.position;
                        foreach(var box in f.boxes)
                            if(Obstructed(f,box)){f.blocked=true;break;}
                        if(!f.blocked)
                        {
                            f.root.position=new(lifted.x,floor,lifted.z);
                            foreach(var box in f.boxes)
                                if(Obstructed(f,box)){f.blocked=true;break;}
                        }
                        f.root.SetPositionAndRotation(f.blocked?p:lifted,f.blocked?q:f.root.rotation);
                        if(f.blocked)break;
                    }
                    break;
                default:
                    if(f==balcony && Locked)return false;
                    Vector3 arm=f.anchor-f.root.position;
                    float arc=mouse?drag*.43f*(f==balcony?-f.side:1):
                        Vector3.SignedAngle(Vector3.ProjectOnPlane(arm,Vector3.up),
                            Vector3.ProjectOnPlane(arm+delta,Vector3.up),Vector3.up)*f.sign;
                    float goal=f.initial+arc;
                    if(goal<2.2f)goal=0;
                    f.blocked=!Sweep(f,goal,dt);
                    break;
            }
            Physics.SyncTransforms();
            return endpoint || (f.blocked&&!wasBlocked) || (old!=f.travel && (f.travel==0 || f.travel==f.limit));
        }

        internal Vector4 LightState=>new(first.travel,second.travel,0,0);
        public void Lights(float dt)
        {
            float Animate(Fitting416 f)
            {
                f.travel=Mathf.MoveTowards(f.travel,f.on?0:1,dt*7);
                f.root.localRotation=Quaternion.Euler(12-24*f.travel,0,0);
                return f.travel;
            }
            Shader.SetGlobalVector(Off,new Vector4(Animate(first),Animate(second),0,0));
        }
        public static void ResetLights()=>Shader.SetGlobalVector(Off,Vector4.zero);
        public int Label(Fitting416 f,bool mouse)
        {
            if(f==bolt)
            {
                if(f.blocked)return 35;
                if(balcony.travel>.001f)
                    return mouse ? (balcony.travel==Open ? 44 : 24) : 4;
                if(f.held && f.initial!=f.travel && (f.travel==0 || f.travel==Stroke)) return Locked?40:41;
                return Locked?26:mouse?25:27;
            }
            if(f==balcony && Locked)return f.side<0?40:28;
            if(f.blocked)return 35;
            if(f.kind==Part416.Bypass)return 43;
            if(f==balcony && mouse && f.travel==Open)return f.side>0?44:45;
            if(f==balcony && mouse && f.travel==0)return f.side>0?45:44;
            if(f.kind==Part416.Valve)return f.on?47:46;
            if(f.kind==Part416.Switch)return f.on?29:42;
            if(f.kind==Part416.Chair)return mouse?(f.held?39:30):31;
            return mouse?15:4;
        }
    }
}
