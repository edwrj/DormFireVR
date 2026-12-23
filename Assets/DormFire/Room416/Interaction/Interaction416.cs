using DormFire.Desktop;
using DormFire.VR;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR;

namespace DormFire.Room416
{
    enum Item { None, Knob, Drawer, Journal, Free, Fitting, Key }
    enum Cue { Grip, Twist, Pull, Swing, Slide, Pick, Aim, Store, Return, OpenFirst, StepBack }

    [DefaultExecutionOrder(200)]
    public sealed partial class Interaction416 : MonoBehaviour
    {
        public Transform door, knob, drawer, journal;
        public GameObject leftModel, rightModel;
        public Material hands, labels, silver;
        [Tooltip("Use R4's assisted book path instead of free physics. Set before entering Play.")]
        public bool assistedReturn;

        sealed class Grip
        {
            public VRPlayer.Controller controller;
            public InputAction select, activate;
            public Fitting416 fitting;
            public float face, yaw;
            public bool trigger, exterior, awayFromLock, triggerOnly, atSocket;
            public HandPose416 hand;
            public SphereCollider probe;
            public XRNode node;
            public Item held, near;
            public readonly FreeGrab416.Hand handAnchor = new();
            public FreeGrab416 prop;
            public Vector3 hit;
            public float depth;
            public bool pressed, waitForUp = true;
            public Vector3 start;
            public Quaternion rotation;
            public float initial, drag, twist, value;
            public Transform hint;
            public Renderer label;
            public readonly MaterialPropertyBlock uv = new();
            public bool Desktop => controller == null;
            public Vector3 Raw => controller.pose.position;
            public void Pulse(float strength)
            {
                if (!Desktop) InputDevices.GetDeviceAtXRNode(node).SendHapticImpulse(0,strength,.045f);
            }
        }

        readonly RaycastHit[] hits = new RaycastHit[12];
        Grip[] grips;
        DesktopPlayer desktop;
        CharacterController body;
        Transform eye;
        Study416 study;
        Fittings416 fittings;
        Seating416 seating;
        Dispenser416 dispenser;
        BoxCollider leaf;
        float opening, turn;
        bool unlocked, blocked, suspended, paused, captured;
        const float MaxOpen = 38, ReleaseDistance = .36f;
        MaterialPropertyBlock glow;
        static readonly int Accent = Shader.PropertyToID("_Accent");
        static readonly int Pull = Shader.PropertyToID("_Pull");
        static readonly int ContactCount = Shader.PropertyToID("_Room416ContactCount");
        static readonly int PropBases = Shader.PropertyToID("_Room416Bases");
        static readonly int PropAxes = Shader.PropertyToID("_Room416Axes");
        // Constant GPU work for a shelf full of props. The closest six in
        // view cast, including a small priority for a carried object.
        const int Limit = 6;
        readonly float[] scores = new float[Limit];
        readonly Vector4[] bases = new Vector4[Limit], axes = new Vector4[Limit];
        FreeGrab416[] casters;
        // Reuse every per-prop record. Recalculate collider footprints only on
        // motion, and rank shadow slots only if a caster or view actually moved.
        struct Presentation
        {
            public Vector3 position;
            public Quaternion rotation;
            public Vector4 footprint,axes;
            public bool present,held;
        }
        Presentation[] visual;
        Transform[] surfacePose;
        Vector3 lastEye,lastForward;
        bool submitted;
        int[] fade;
        int fadeCount;
        bool[] litLastFrame;
        float[] targetLight;
        GameObject reticle;
        static readonly int UV = Shader.PropertyToID("_MainTex_ST");
        Renderer[] surfaces;
        Transform[] reflection;
        float[] brightness;
        FreeGrab416[] loose;
        int architectureCount;
        Transform outside;
        ExteriorLock606 entry;
        bool openingCrack;
        GameObject reflectedRoom, reflectedProps;
        GameObject satin;
        Mesh satinMesh;
        Display416 display;
        Camera viewCamera;
        readonly Plane[] viewPlanes=new Plane[6];
        int lastContacts=-1;
        static readonly int Origin=Shader.PropertyToID("_Room416Origin");
        Vector3 Handle(Grip g) => g.exterior ? outside.position : knob.position + knob.forward*.031f;

        void Start()
        {
            entry=door.GetComponent<ExteriorLock606>();
            if(entry)entry.key.SetPinch(new Vector3(0,0,-.020f),new Vector3(0,0,.078f));
            outside=entry ? entry.pull : knob.Find("Outside");
            Shader.SetGlobalVector(Origin,transform.position);
            glow = new MaterialPropertyBlock();
            study = new Study416(drawer,journal);
            study.additional=travelers;
            leaf = door.Find("Leaf").GetComponent<BoxCollider>();
            var legacy = journal.GetComponent<FreeGrab416>();
            if (assistedReturn && legacy)
            {
                legacy.enabled = false;
                legacy.Body.collisionDetectionMode = CollisionDetectionMode.Discrete;
                legacy.Body.interpolation = RigidbodyInterpolation.None;
                legacy.Body.isKinematic = true;
                journal.Find("Book").gameObject.layer = 0;
            }
            casters = GetComponentsInChildren<FreeGrab416>();
            loose = System.Array.FindAll(casters, p => p.isActiveAndEnabled);
            var vr = FindFirstObjectByType<VRPlayer>();
            desktop = FindFirstObjectByType<DesktopPlayer>();
            if (vr)
            {
                body = vr.GetComponent<CharacterController>();
                grips = new[] { Bind(vr.left,true), Bind(vr.right,false) };
            }
            else if (desktop)
            {
                body = desktop.GetComponent<CharacterController>();
                grips = new[] { new Grip() };
            }
            else { enabled = false; return; }
            viewCamera = body.GetComponentInChildren<Camera>();
            eye = viewCamera.transform;
            display=gameObject.AddComponent<Display416>();
            display.Init(viewCamera,vr,desktop);
            fittings=new Fittings416(transform,body,eye);
            seating=new Seating416(body,eye,desktop);
            architectureCount = (assistedReturn ? 4 : 3)+fittings.parts.Count;
            surfaces = new Renderer[architectureCount + loose.Length];
            reflection = new Transform[surfaces.Length];
            brightness = new float[surfaces.Length];
            visual = new Presentation[casters.Length];
            surfacePose = new Transform[surfaces.Length];
            fade = new int[surfaces.Length];
            litLastFrame = new bool[surfaces.Length];
            targetLight = new float[surfaces.Length];
            surfaces[0] = door.GetComponent<Renderer>();
            surfaces[1] = knob.GetComponent<Renderer>();
            surfaces[2] = drawer.GetComponent<Renderer>();
            if (assistedReturn) surfaces[3] = journal.GetComponent<Renderer>();
            int slot=assistedReturn?4:3;
            foreach(var f in fittings.parts)
            {
                f.index=slot++;
                surfaces[f.index]=f.root.GetComponent<Renderer>();
            }
            for (int i=0; i<loose.Length; ++i)
            {
                surfaces[i+architectureCount] = loose[i].Surface;
                loose[i].VisualIndex = i+architectureCount;
            }
            var mirror = new GameObject("Moving reflections").transform;
            reflectedRoom=transform.Find("Entry/Mirror/StaticRoomReflection").gameObject;
            // A closed, frosted surface for the two cheaper profiles.
            satin=new GameObject("Frosted mirror",typeof(MeshFilter),typeof(MeshRenderer));
            var frame=reflectedRoom.transform.parent;
            satin.transform.SetParent(frame,false);
            satin.transform.localPosition=new Vector3(.838f,1.275f,.012f);
            var color=new Color32(255,255,255,9);
            satinMesh=new Mesh{
                name="Frosted mirror",
                vertices=new Vector3[]{new(-.371f,-.874f,0),new(.371f,-.874f,0),new(.371f,.874f,0),new(-.371f,.874f,0)},
                uv=new[]{Vector2.zero,Vector2.right,Vector2.one,Vector2.up},
                colors32=new[]{color,color,color,color},
                triangles=new[]{0,1,2,0,2,3}
            };
            satinMesh.RecalculateNormals();
            satin.GetComponent<MeshFilter>().sharedMesh=satinMesh;
            satin.GetComponent<MeshRenderer>().sharedMaterial=frame.GetComponent<MeshRenderer>().sharedMaterial;
            reflectedProps=mirror.gameObject;
            mirror.SetParent(transform,false);
            // The moving proxies below receive world positions in mirror space.
            mirror.position = new(0,0,2*transform.position.z+.024f);
            mirror.localScale = new(1,1,-1);
            for (int i=0; i<surfaces.Length; ++i)
            {
                surfacePose[i]=surfaces[i].transform;
                var go = new GameObject(surfaces[i].name);
                go.transform.SetParent(mirror,false);
                go.AddComponent<MeshFilter>().sharedMesh = surfaces[i].GetComponent<MeshFilter>().sharedMesh;
                go.AddComponent<MeshRenderer>().sharedMaterial = silver;
                reflection[i] = go.transform;
            }

            dispenser=new Dispenser416(transform,mirror,silver,fittings.valves);
            foreach (var prop in loose) prop.IgnorePlayer(body);
            if(entry)entry.PutIn();
            foreach (var g in grips)
            {
                var go = Marker("Contact cue");
                g.hint = go.transform;
                g.label = go.GetComponent<Renderer>();
            }
            if (desktop)
            {
                reticle = Marker("Grip point");
                reticle.transform.SetParent(eye,false);
                reticle.transform.localPosition = Vector3.forward*.22f;
                reticle.transform.localScale = new(.055f,.01375f,1);
                var dot = new MaterialPropertyBlock();
                dot.SetVector(UV,Tile(23));
                reticle.GetComponent<Renderer>().SetPropertyBlock(dot);
            }
        }

        GameObject Marker(string markerName)
        {
            var marker = GameObject.CreatePrimitive(PrimitiveType.Quad);
            marker.name = markerName;
            marker.GetComponent<Collider>().enabled = false;
            marker.transform.SetParent(transform,false);
            marker.GetComponent<Renderer>().sharedMaterial = labels;
            marker.SetActive(false);
            return marker;
        }

        bool MirrorVisible()
        {
            if(!display.Mirror)return false;
            var local=transform.InverseTransformPoint(eye.position);
            if(local.z<=.012f || local.z>=8.5f || Mathf.Abs(local.x)>=2 ||
                local.y<=0 || local.y>=3.2f)return false;
            // Test the real opening, not the much larger virtual room behind it.
            // Pad for late head updates, and keep an image seen by either eye.
            var bounds=new Bounds(transform.TransformPoint(.838f,1.275f,.012f),new Vector3(1.14f,2.14f,.4f));
            bool Intersects(Matrix4x4 vp)
            {
                GeometryUtility.CalculateFrustumPlanes(vp,viewPlanes);
                return GeometryUtility.TestPlanesAABB(viewPlanes,bounds);
            }
            bool Seen(Camera.StereoscopicEye side)=>Intersects(viewCamera.GetStereoProjectionMatrix(side)*
                viewCamera.GetStereoViewMatrix(side));
            return viewCamera.stereoEnabled ? Seen(Camera.StereoscopicEye.Left)||Seen(Camera.StereoscopicEye.Right)
                : Intersects(viewCamera.projectionMatrix*viewCamera.worldToCameraMatrix);
        }

        void UpdatePresentation()
        {
            bool visible=MirrorVisible();
            if(satin.activeSelf==display.Mirror)satin.SetActive(!display.Mirror);
            if(reflectedRoom.activeSelf!=visible)reflectedRoom.SetActive(visible);
            if(reflectedProps.activeSelf!=visible)reflectedProps.SetActive(visible);
            for(int i=0;visible && i<architectureCount;i++)
            {
                surfacePose[i].GetPositionAndRotation(out var p,out var q);
                if(reflection[i].localPosition!=p || reflection[i].localRotation!=q)
                    reflection[i].SetLocalPositionAndRotation(p,q);
            }
            var view=eye.forward;
            var eyePos=eye.position;
            int limit=display.ShadowCount;
            bool dirty=!submitted || limit!=lastContacts || (eyePos-lastEye).sqrMagnitude>.0025f ||
                        Vector3.Dot(view,lastForward)<.997f;
            for(int i=0;i<casters.Length;i++)
            {
                var prop=casters[i];
                ref var previous=ref visual[i];
                if(!prop || !prop.gameObject.activeInHierarchy)
                {
                    if(previous.present)
                    {
                        dirty=true;
                        previous.present=false;
                        if(prop && prop.VisualIndex>0)reflection[prop.VisualIndex].gameObject.SetActive(false);
                    }
                    continue;
                }
                var t=prop.transform;
                t.GetPositionAndRotation(out var p,out var q);
                if(previous.present && p==previous.position && q==previous.rotation && previous.held==prop.Held)
                    continue;
                previous.held=prop.Held;
                previous.position=p; previous.rotation=q;
                previous.present=prop.Footprint(out previous.footprint,out previous.axes);
                if(prop.VisualIndex>0)
                {
                    var mirror=reflection[prop.VisualIndex];
                    if(!mirror.gameObject.activeSelf)mirror.gameObject.SetActive(true);
                    mirror.SetLocalPositionAndRotation(p,q);
                }
                dirty=true;
            }
            if(!dirty)return;
            submitted=true;
            lastContacts=limit;
            lastEye=eyePos; lastForward=view;
            if(limit==0){Shader.SetGlobalFloat(ContactCount,0);return;}
            int count=0;
            for(int i=0;i<visual.Length;i++)
            {
                ref var current=ref visual[i];
                if(!current.present)continue;
                var delta=current.position-eyePos;
                float score=delta.sqrMagnitude + 2f*Mathf.Max(0,-Vector3.Dot(delta,view));
                var center=current.footprint; var orientation=current.axes;
                if(current.held)score-=.35f;
                int at=count;
                while(at>0 && score<scores[at-1])
                {
                    if(at<limit)
                    {
                        scores[at]=scores[at-1];
                        bases[at]=bases[at-1];
                        axes[at]=axes[at-1];
                    }
                    at--;
                }
                if(at>=limit)continue;
                scores[at]=score; bases[at]=center; axes[at]=orientation;
                count=Mathf.Min(count+1,limit);
            }
            Shader.SetGlobalVectorArray(PropBases,bases);
            Shader.SetGlobalVectorArray(PropAxes,axes);
            Shader.SetGlobalFloat(ContactCount,count);
        }

        Grip Bind(VRPlayer.Controller c, bool left)
        {
            string path = left ? "XRI Left Interaction/Select Value" : "XRI Right Interaction/Select Value";
            return new Grip {
                activate=c.tracked.action.actionMap.asset.FindAction(path.Replace("Select","Activate"),true),
                controller=c, select=c.tracked.action.actionMap.asset.FindAction(path,true),
                node=left ? XRNode.LeftHand : XRNode.RightHand,
                probe=c.hand.GetComponent<SphereCollider>(),
                hand=new HandPose416(c.hand,left,left ? leftModel : rightModel,hands)
            };
        }

        bool Owned(Item item)
        {
            foreach (var g in grips) if (g.held == item) return true;
            return false;
        }

        Vector3 Contact(Item item,Grip g) => item switch {
            Item.Key => entry.Head,
            Item.Knob => Handle(g), Item.Drawer => study.Pull, Item.Journal => study.BookGrip, _ => default
        };

        Item Candidate(Grip g)
        {
            g.prop = null;
            var sourcePoint=g.Desktop?eye.position:g.probe.transform.position;
            g.exterior=outside && Vector3.Dot(sourcePoint-door.position,door.forward)<0;
            Item best = Item.None;
            float score = 1;
            if(parked)return FindFree(g,best,score);
            if(entry && g.exterior && entry.Inserted && !Owned(Item.Knob) && !Owned(Item.Key))
            {
                Vector3 delta=entry.Head-sourcePoint;
                float d=delta.magnitude;
                float rank=g.Desktop ? Vector3.Cross(eye.forward,delta).magnitude/.073f : d/.13f;
                if(rank<1 && (g.Desktop ? d<=2.08f && Vector3.Dot(eye.forward,delta)>0 :
                    (g.Raw-entry.Head).sqrMagnitude<.23f*.23f) && Clear(sourcePoint,delta,1))
                {
                    best=Item.Key;
                    score=rank;
                }
            }
            for (Item item=Item.Knob; item<=Item.Journal; ++item)
            {
                if (Owned(item) || (item == Item.Journal && (!assistedReturn || !study.Available))) continue;
                if(item==Item.Knob && Owned(Item.Key))continue;
                var point = Contact(item,g);
                Vector3 from = g.Desktop ? eye.position : g.probe.transform.position;
                var delta = point-from;
                if (item == Item.Knob && Vector3.Dot(delta,knob.forward)*(g.exterior?-1:1)>0) continue;
                if (item == Item.Drawer && Vector3.Dot(delta,transform.right) > 0) continue;
                float dist = delta.magnitude;
                float radius = item == Item.Journal ? .145f : .107f;
                if(entry && item==Item.Knob && g.exterior)radius=.079f;
                float value;
                if (g.Desktop)
                {
                    if (dist > (item==Item.Knob && outside?2.08f:1.68f) || Vector3.Dot(eye.forward,delta) < 0) continue;
                    value = Vector3.Cross(eye.forward,delta).magnitude / radius;
                }
                else
                {
                    if ((g.Raw-point).sqrMagnitude > .23f*.23f) continue;
                    value = dist / (radius+.058f);
                }
                if (value >= score) continue;
                // The front of a closed drawer and the worktop must occlude a book.
                // The desktop capsule shares the room layer. Ignore only the player and the target.
                int count = Physics.RaycastNonAlloc(from,delta,hits,dist,1,QueryTriggerInteraction.Ignore);
                bool hidden = count == hits.Length;
                for (int i=0; i<count && !hidden; ++i)
                    hidden = hits[i].collider != body && !hits[i].transform.IsChildOf(
                        item==Item.Knob && g.exterior ? outside : surfaces[(int)item].transform);
                if (hidden) continue;
                best = item;
                score = value;
            }
            g.fitting=null;
            Vector3 source=g.Desktop?eye.position:g.probe.transform.position;
            foreach(var f in fittings.parts)
            {
                if(f.kind==Part416.Chair && seating.Seated)continue;
                if((source-f.root.position).sqrMagnitude>10 || !fittings.Available(f,source))continue;
                float side=f.Face(source);
                var point=f.Contact(side);
                Vector3 d=point-source;
                float distance=d.magnitude;
                float value;
                if(g.Desktop)
                {
                    if(distance>2.09f || Vector3.Dot(d,eye.forward)<0)continue;
                    value=Vector3.Cross(eye.forward,d).magnitude/f.Radius;
                }
                else
                {
                    if((g.Raw-point).sqrMagnitude>.23f*.23f)continue;
                    value=distance/(f.Radius+.052f);
                }
                if(value>=score)continue;
                int n=Physics.RaycastNonAlloc(source,d,hits,distance,1,QueryTriggerInteraction.Ignore);
                bool hidden=n==hits.Length;
                for(int i=0;i<n && !hidden;i++)
                    hidden=hits[i].collider!=body && !hits[i].transform.IsChildOf(f.root);
                if(hidden)continue;
                score=value;
                g.fitting=f;
                g.face=side;
                best=Item.Fitting;
            }
            return FindFree(g,best,score);
        }

        bool Clear(Vector3 from,Vector3 delta,int mask,Rigidbody target=null)
        {
            int n=Physics.RaycastNonAlloc(from,delta,hits,delta.magnitude,mask,QueryTriggerInteraction.Ignore);
            if(n==hits.Length)return false;
            for(int i=0;i<n;i++)
                if(hits[i].collider!=body && (!target || hits[i].rigidbody!=target))return false;
            return true;
        }

        Item FindFree(Grip g, Item best, float score)
        {
            if (g.Desktop)
            {
                // The initial cursor ray supplies the actual surface contact,
                // not the object's pivot. Allow a standing player to reach the floor.
                var count = Physics.RaycastNonAlloc(eye.position,eye.forward,hits,2.18f,
                    1 | Physics.IgnoreRaycastLayer,QueryTriggerInteraction.Ignore);
                float nearest = float.PositiveInfinity;
                for (int i=0; i<count; ++i)
                {
                    var hit = hits[i];
                    if (hit.collider == body || hit.distance >= nearest) continue;
                    nearest = hit.distance;
                    g.prop = hit.rigidbody ? hit.rigidbody.GetComponent<FreeGrab416>() : null;
                    g.hit = hit.point;
                }
                if (g.prop && g.prop.enabled && (!entry || !entry.IsDocked(g.prop))) return Item.Free;
                // The edge of a loose key is ~4 mm. Allow a small, occlusion-tested
                // cursor tolerance for a standing player picking it up off the floor.
                if(!parked && entry && !entry.Inserted && entry.key.isActiveAndEnabled)
                {
                    var key=entry.key;
                    Vector3 point=key.transform.TransformPoint(0,0,-.021f);
                    var delta=point-eye.position;
                    if(delta.sqrMagnitude<2.18f*2.18f && Vector3.Dot(eye.forward,delta)>0 &&
                        Vector3.Cross(eye.forward,delta).sqrMagnitude<.038f*.038f &&
                        Clear(eye.position,delta,1|Physics.IgnoreRaycastLayer,key.Body))
                    {
                        g.prop=key;
                        g.hit=key.Closest(eye.position);
                        return Item.Free;
                    }
                }
                g.prop = null;
                return best;
            }

            var from = g.probe.transform.position;
            var raw = g.Raw;
            for(int k=0;k<loose.Length+travelers.Count;k++)
            {
                var prop=k<loose.Length ? loose[k] : travelers[k-loose.Length];
                if (!prop || !prop.isActiveAndEnabled || prop.HandCount == 2) continue;
                if (entry && entry.IsDocked(prop))continue;
                if (!prop.WithinReach(raw)) continue;
                var point = prop.Closest(raw);
                if ((raw-point).sqrMagnitude > .17f*.17f) continue;
                float distance = (from-point).magnitude;
                float rank = distance/.135f;
                if (rank >= score) continue;
                // A controller can be inside a desk. Only acquire from the swept
                // proxy, with a clear path through the open drawer mouth.
                int n = Physics.RaycastNonAlloc(from,point-from,hits,distance,
                    1 | Physics.IgnoreRaycastLayer,QueryTriggerInteraction.Ignore);
                bool obstructed = n == hits.Length;
                for (int i=0; i<n && !obstructed; ++i)
                    obstructed = hits[i].collider != body && hits[i].rigidbody != prop.Body;
                if (obstructed) continue;
                score = rank;
                best = Item.Free;
                g.prop = prop;
                g.hit = point;
            }
            return best;
        }

        void Release(Grip g,bool cancel=false,Vector3 launch=default)
        {
            if (g.held == Item.Free && g.prop)
            {
                bool dock=entry && g.prop==entry.key && !cancel && launch==Vector3.zero &&
                    g.awayFromLock && entry.NearMouth();
                g.prop.Release(g.handAnchor,cancel || dock,launch);
                if(dock){entry.PutIn();g.Pulse(.24f);}
            }
            g.prop = null;
            g.triggerOnly=false;
            g.atSocket=false;
            g.handAnchor.use=0;
            if (g.held == Item.Journal) study.Drop();
            if(g.held==Item.Fitting)fittings.End(g.fitting);
            if(g.held==Item.Fitting || (g.held==Item.Knob && entry))
            {
                if(!g.Desktop && !cancel && g.probe.enabled && g.controller.hand.Blocked)
                {
                    // A moving leaf can sweep over the previous safe sphere. Reacquire
                    // from the chest so the next reach remains on the player's side.
                    Vector3 chest=body.transform.position+Vector3.up*(body.height*.65f);
                    g.controller.UpdateHand(chest,false);
                    g.controller.UpdateHand(chest,true);
                }
            }
            if (g.held == Item.Knob)
            {
                blocked = false;
                unlocked = opening > .01f;
            }
            g.held = g.near = Item.None;
        }

        void Cancel(Grip g)
        {
            Release(g,true);
            g.waitForUp = true;
            g.pressed = false;
            if (g.hint) g.hint.gameObject.SetActive(false);
        }

        void CancelAll()
        {
            if (grips != null) foreach (var g in grips) Cancel(g);
        }
        void OnApplicationFocus(bool focus) { suspended = !focus; if (!focus) CancelAll(); }
        void OnApplicationPause(bool pause) { paused = pause; if (pause) CancelAll(); }
        void OnDestroy()
        {
            dispenser?.Dispose();
            if(satinMesh)Destroy(satinMesh);
        }
        void OnDisable()
        {
            CancelAll();
            seating?.Stand(true);
            Fittings416.ResetLights();
            Shader.SetGlobalVector(Origin,Vector4.zero);
            submitted=false;
            Shader.SetGlobalFloat(ContactCount,0);
            if (reticle) reticle.SetActive(false);
        }

        internal void PrepareFlight()
        {
            CancelAll();
            openingCrack=false;
            seating.Stand(true);
        }

        void LateUpdate()
        {
            float dt = Mathf.Min(.05f,Time.deltaTime);
            bool ready = !Flying && !display.Open && !suspended && !paused && (!desktop || (desktop.Captured && captured));
            captured = desktop && desktop.Captured;
            seating.Update(dt);
            foreach (var g in grips)
            {
                if (!ready || (!g.Desktop && (!g.controller.Valid || !g.probe.enabled)))
                {
                    Cancel(g);
                    continue;
                }
                Read(g,dt);
            }
            if(entry && !parked)
            {
                // At the 90° stop the latch clears. Start a short, capsule-tested
                // opening; spring return only resets the barrel, never the leaf.
                if(openingCrack && ready)
                {
                    MoveDoor(10,dt);
                    if(blocked || opening>=9.999f)openingCrack=false;
                }
                entry.Follow(dt,Owned(Item.Key));
            }
            if(!parked)
            {
                study.Settle(dt);
                dispenser.Tick(dt);
                fittings.Lights(dt);
                UpdatePresentation();
            }
            if (reticle) reticle.SetActive(ready && (grips[0].held==Item.None || grips[0].held==Item.Free));
            if (!Owned(Item.Knob)) turn = Mathf.MoveTowards(turn,0,dt*250);
            knob.localRotation = Quaternion.AngleAxis(turn,Vector3.forward);
            if (Owned(Item.Knob) || Owned(Item.Drawer) || study.Moving || openingCrack)
                Physics.SyncTransforms();
            foreach (var g in grips)
            {
                if (!ready || (!g.Desktop && !g.probe.enabled)) continue;
                if (!g.Desktop)
                {
                    Quaternion frame = g.held == Item.Knob ? knob.rotation*Quaternion.Euler(0,g.exterior?0:180,0) :
                        transform.rotation*Quaternion.Euler(0,-90,0);
                    var contact = Contact(g.held,g);
                    if (g.held == Item.Free)
                    {
                        contact = g.prop.Point(g.handAnchor);
                        frame = g.controller.pose.rotation;
                    }
                    if(g.held==Item.Fitting)
                    {
                        contact=g.fitting.Contact(g.face);
                        frame=g.fitting.Frame;
                    }
                    if(g.held==Item.Key)
                        g.hand.Show(Item.Key,g.near,contact,entry.plug.rotation,g.value,dt,null,Part416.Bolt,1);
                    else if(g.held==Item.Knob && g.exterior && entry)
                        g.hand.Show(Item.Fitting,g.near,contact,door.rotation*Quaternion.AngleAxis(-15,Vector3.forward),
                            g.value,dt,null,Part416.Balcony);
                    else
                        g.hand.Show(g.held,g.near,contact,frame,g.value,dt,g.prop,
                            g.held==Item.Fitting?g.fitting.kind:Part416.Panel,g.handAnchor.use);
                }
                ShowCue(g);
            }
            UpdateHighlights(dt);
        }

        // A maximum of two hands can light new objects in a frame. Update
        // just their targets plus any prior targets still fading out.
        void UpdateHighlights(float dt)
        {
            foreach(var g in grips)
            {
                var item=g.held!=Item.None?g.held:g.near;
                if(item==Item.None)continue;
                int id=item==Item.Key ? entry.key.VisualIndex : item==Item.Fitting ? g.fitting.index : item==Item.Free ? (g.prop ? g.prop.VisualIndex : 0) : (int)item;
                if(id<=0)continue;
                if(!litLastFrame[id])
                {
                    fade[fadeCount++]=id;
                    litLastFrame[id]=true;
                }
                targetLight[id]=g.held==Item.None?1:.48f;
            }
            for(int k=fadeCount-1;k>=0;k--)
            {
                int i=fade[k];
                float light=targetLight[i];
                targetLight[i]=0;
                if(brightness[i]!=light || i==2 || (i>=3 && i<architectureCount && light>0))
                {
                    brightness[i]=Mathf.MoveTowards(brightness[i],light,dt*8);
                    glow.SetFloat(Accent,brightness[i]);
                    int first=assistedReturn?4:3;
                    Vector4 point=i==2?(Vector4)study.Pull:Vector4.zero;
                    if(i>=first && i<architectureCount)
                    {
                        var f=fittings.parts[i-first];
                        point=f.Contact(f.side);
                        point.w=1;
                    }
                    glow.SetVector(Pull,point);
                    if(surfaces[i])surfaces[i].SetPropertyBlock(glow);
                }
                if(light==0 && brightness[i]==0)
                {
                    litLastFrame[i]=false;
                    fade[k]=fade[--fadeCount];
                }
            }
        }

        void Read(Grip g,float dt)
        {
            var mouse = Mouse.current;
            g.value = g.Desktop ? (mouse != null && mouse.leftButton.isPressed ? 1 : 0) : g.select.ReadValue<float>();
            bool down = g.value >= (g.pressed ? .34f : .62f);
            if (g.value < .34f) g.waitForUp = false;
            g.near = g.held == Item.None ? Candidate(g) : Item.None;
            bool action=g.Desktop?Keyboard.current!=null && Keyboard.current.spaceKey.isPressed:
                g.activate.ReadValue<float>()>(g.trigger ? .36f : .65f);
            // An index-only grab owns the object until release or takeover by the grip.
            // Adding the trigger to a normal grab must not prevent releasing into the lock.
            if(down)g.triggerOnly=false;
            if(!g.Desktop && !seating.Seated && action && !g.trigger && !down && !g.waitForUp &&
                g.held==Item.None && (g.near==Item.Key || (g.near==Item.Free && g.prop.HasUse)))
                g.triggerOnly=true;
            if(g.triggerOnly && action)down=true;
            if(action && !g.trigger && !down && !g.waitForUp && g.held==Item.None)
            {
                if(seating.Seated)seating.Stand();
                else if(g.near==Item.Fitting && g.fitting.kind==Part416.Chair)seating.Sit(g.fitting);
            }
            g.trigger=action;
            if (g.held != Item.None)
            {
                if (g.held == Item.Free && (!g.prop || !g.prop.isActiveAndEnabled))
                {
                    Cancel(g);
                    return;
                }
                var at = g.held==Item.Fitting ? g.fitting.Contact(g.face) : g.held == Item.Free ? g.prop.Point(g.handAnchor) : Contact(g.held,g);
                bool away = g.Desktop ? Vector3.Distance(eye.position,at) > (g.held == Item.Free || g.held==Item.Fitting || (g.held==Item.Knob && outside) || g.held==Item.Key ? 2.58f : 1.94f) :
                    Vector3.Distance(g.Raw,at) > ReleaseDistance;
                if (away) { Cancel(g); return; }
                if (!down) Release(g);
            }
            else if (down && !g.pressed && !g.waitForUp && g.near != Item.None)
            {
                if(entry && g.near==Item.Knob && g.exterior && !unlocked)
                {
                    g.pressed=true;
                    g.Pulse(.1f);
                    return;
                }
                g.held = g.near;
                if(g.held==Item.Knob)openingCrack=false;
                g.near = Item.None;
                g.drag = g.twist = 0;
                g.initial = g.held == Item.Key ? entry.Angle : g.held == Item.Knob ? opening : study.Extension;
                if (!g.Desktop)
                {
                    g.start = g.Raw;
                    g.rotation = g.controller.pose.rotation;
                }
                if(g.held==Item.Fitting)
                {
                    g.yaw=0;
                    fittings.Begin(g.fitting,g.Desktop?eye.position:g.Raw,g.face);
                }
                if (g.held == Item.Journal) study.Pick();
                if(g.held==Item.Free)BeginFree(g,true);
                g.Pulse(.16f);
            }
            g.pressed = down;
            if (g.held == Item.None) return;
            Vector2 pixels = g.Desktop ? mouse.delta.ReadValue()*display.DragScale : default;
            g.drag -= pixels.y;
            g.twist += pixels.x;
            switch (g.held)
            {
                case Item.Fitting:
                    float wheel=0;
                    if(g.Desktop)
                    {
                        wheel=Mathf.Sign(mouse.scroll.ReadValue().y)*Mathf.Min(1,Mathf.Abs(mouse.scroll.ReadValue().y));
                        var keys=Keyboard.current;
                        if(keys!=null)g.yaw+=(keys.eKey.ReadValue()-keys.qKey.ReadValue())*dt*100;
                    }
                    else g.yaw=Mathf.DeltaAngle(g.rotation.eulerAngles.y,g.controller.pose.eulerAngles.y);
                    if(fittings.Move(g.fitting,g.Desktop,g.Desktop?eye.position:g.Raw,g.drag,g.twist,wheel,g.yaw,dt))
                        g.Pulse(.37f);
                    break;
                case Item.Key: TurnKey(g); break;
                case Item.Knob: Swing(g,dt); break;
                case Item.Drawer:
                    float slide = g.Desktop ? g.drag*.0025f : Vector3.Dot(g.Raw-g.start,transform.right)*1.15f;
                    study.Slide(g.initial+slide,body,dt,loose);
                    break;
                case Item.Free: Manipulate(g,dt); break;
                case Item.Journal:
                    study.Carry(g.Desktop ? eye : null,g.Desktop ? default : g.Raw,dt);
                    break;
            }
        }

        void BeginFree(Grip g,bool away)
        {
            g.awayFromLock=away;
            var hand=g.handAnchor;
            hand.position=g.Desktop ? g.hit : g.Raw;
            hand.rotation=g.Desktop ? Quaternion.identity : g.controller.pose.rotation;
            g.prop.Grab(hand,g.hit);
            g.depth=Mathf.Clamp(Vector3.Distance(eye.position,g.hit)-.18f,.34f,2.15f);
        }

        void TurnKey(Grip g)
        {
            float twist=g.twist;
            bool pull=g.drag>62 || (g.Desktop && Mouse.current.scroll.ReadValue().y<0);
            if(!g.Desktop)
            {
                Quaternion q=g.controller.pose.rotation*Quaternion.Inverse(g.rotation);
                twist=-Mathf.DeltaAngle(0,2*Mathf.Rad2Deg*Mathf.Atan2(
                    Vector3.Dot(new Vector3(q.x,q.y,q.z),door.forward),q.w));
                pull=Vector3.Dot(g.start-g.Raw,door.forward)>.051f;
            }
            if(pull && entry.Angle<4 && g.initial+twist<12)
            {
                entry.Remove(body);
                g.held=Item.Free;
                g.prop=entry.key;
                g.hit=entry.key.transform.TransformPoint(0,0,-.020f);
                BeginFree(g,false);
                g.Pulse(.22f);
                return;
            }
            if(entry.Turn(g.initial+twist))
            {
                unlocked=true;
                openingCrack=opening<10;
                g.Pulse(.48f);
            }
        }

        void Manipulate(Grip g,float dt)
        {
            var hand = g.handAnchor;
            if(entry && g.prop==entry.key)
            {
                if((entry.key.transform.position-entry.plug.position).sqrMagnitude>.087f*.087f)g.awayFromLock=true;
                if(!g.Desktop)
                {
                    bool aligned=g.awayFromLock && entry.NearMouth();
                    if(aligned && !g.atSocket)g.Pulse(.16f);
                    g.atSocket=aligned;
                }
                if(g.Desktop && Mouse.current.rightButton.wasPressedThisFrame && entry.Aimed(eye,body,hits))
                {
                    Release(g,true);
                    entry.PutIn();
                    g.Pulse(.24f);
                    // A single continuous press may insert and then immediately turn.
                    g.held=Item.Key;
                    g.exterior=true;
                    g.initial=g.twist=g.drag=0;
                    return;
                }
            }
            if (!g.Desktop)
            {
                hand.position = g.Raw;
                hand.rotation = g.controller.pose.rotation;
                if(g.prop.HasUse)
                {
                    bool active=g.trigger && g.prop.HandCount==1;
                    if(active && hand.use==0)g.Pulse(.13f);
                    hand.use=Mathf.MoveTowards(hand.use,active?1:0,dt*7);
                }
                return;
            }
            float wheel = Mouse.current.scroll.ReadValue().y;
            if (wheel != 0) g.depth = Mathf.Clamp(g.depth+Mathf.Sign(wheel)*.067f,.34f,2.15f);
            var target = eye.position+eye.forward*g.depth;
            if(!parked)target=dispenser.Guide(g.prop,eye,target,g.prop.Point(hand),Mouse.current.rightButton.wasPressedThisFrame);
            hand.position = Vector3.MoveTowards(hand.position,target,dt*3.8f);
            var keys = Keyboard.current;
            if (keys == null) return;
            if (keys.fKey.wasPressedThisFrame || keys.fKey.isPressed)
            {
                var direction = (eye.forward + Vector3.up*.24f).normalized;
                Release(g,false,direction*4.9f);
                return;
            }
            float rate = 112*dt;
            hand.rotation =
                Quaternion.AngleAxis(rate*(keys.eKey.ReadValue()-keys.qKey.ReadValue()),Vector3.up) *
                Quaternion.AngleAxis(rate*(keys.xKey.ReadValue()-keys.zKey.ReadValue()),eye.right) *
                Quaternion.AngleAxis(rate*(keys.vKey.ReadValue()-keys.cKey.ReadValue()),eye.forward) *
                hand.rotation;
        }

        void Swing(Grip g,float dt)
        {
            if (!unlocked)
            {
                // Extract twist around the spindle, ignoring changes to wrist pitch and yaw.
                float angle = g.twist*.52f;
                if (!g.Desktop)
                {
                    var q = g.controller.pose.rotation * Quaternion.Inverse(g.rotation);
                    angle = Mathf.DeltaAngle(0,2*Mathf.Rad2Deg*Mathf.Atan2(
                        Vector3.Dot(new Vector3(q.x,q.y,q.z),knob.forward),q.w));
                }
                turn = Mathf.MoveTowards(turn,Mathf.Clamp(angle*2,-38,38),dt*360);
                if (Mathf.Abs(turn) < 32) return;
                unlocked = true;
                g.drag = 0;
                if (!g.Desktop) g.start = g.Raw;
                g.Pulse(.48f);
            }
            float travel = g.Desktop ? g.drag*.0038f :
                Vector3.Dot(g.Raw-g.start,Quaternion.Euler(0,-g.initial,0)*Vector3.forward)*1.32f;
            float goal = Mathf.Clamp(g.initial+travel*62,0,MaxOpen);
            if(outside)
            {
                // In the campus a player can cross the threshold. Regripping from
                // either side keeps the same hinge and the same signed arc.
                float arc=g.drag*(g.exterior?-.39f:.39f);
                if(!g.Desktop)
                {
                    Vector3 Arm(Vector3 p)=>Vector3.ProjectOnPlane(p-door.position,Vector3.up);
                    arc=-Vector3.SignedAngle(Arm(g.start),Arm(g.Raw),Vector3.up);
                }
                goal=Mathf.Clamp(g.initial+arc,0,88);
                if(goal<1.5f)goal=0;
            }
            MoveDoor(goal,dt);
        }

        void MoveDoor(float goal,float dt)
        {
            float next = Mathf.MoveTowards(opening,goal,dt*105);
            blocked = false;
            // Subdivide even long frames. Never push the capsule or the camera out of the way.
            while (Mathf.Abs(next-opening) > .0001f)
            {
                float a = Mathf.MoveTowards(opening,next,1);
                door.localRotation = Quaternion.Euler(0,-a,0);
                if (TouchesBody(leaf,body))
                {
                    door.localRotation = Quaternion.Euler(0,-opening,0);
                    blocked = true;
                    break;
                }
                opening = a;
            }
        }

        internal static bool TouchesBody(BoxCollider box,CharacterController body)
        {
            if(!body.enabled)return false;
            var p = box.transform.InverseTransformPoint(body.transform.TransformPoint(body.center))-box.center;
            var half = box.size*.5f;
            float dx = Mathf.Max(0,Mathf.Abs(p.x)-half.x), dz = Mathf.Max(0,Mathf.Abs(p.z)-half.z);
            return dx*dx+dz*dz < body.radius*body.radius;
        }

        static Vector4 Tile(int row)=>new(.5f,1/24f,row>=24?.5f:0,(23-row%24)/24f);

        void ShowCue(Grip g)
        {
            var item = g.held == Item.None ? g.near : g.held;
            if(item==Item.Fitting && g.held==Item.None &&
                (g.fitting.held || (g!=grips[0] && grips[0].near==item && grips[0].fitting==g.fitting)))
                item=Item.None;
            if (g.held == Item.None && item!=Item.Fitting && (item==Item.Free ?
                g.prop.Held || (g != grips[0] && grips[0].prop == g.prop) :
                Owned(item) || (g != grips[0] && grips[0].near == item))) item = Item.None;
            if (g.held == Item.Free && !g.Desktop) item = Item.None;
            if (g.held == Item.Drawer && !g.Desktop) item = Item.None;
            g.uv.Clear();
            if(g==grips[0] && seating.Notice>0)
            {
                g.hint.gameObject.SetActive(true);
                g.hint.SetPositionAndRotation(eye.position+eye.forward*.64f-eye.up*.16f,eye.rotation);
                g.hint.localScale=new(.27f,.0675f,1);
                g.uv.SetVector(UV,Tile(seating.Seated?(g.Desktop?32:33):34));
                g.label.SetPropertyBlock(g.uv);
                return;
            }
            g.hint.gameObject.SetActive(item != Item.None);
            if (item == Item.None) return;
            var cue = item switch {
                Item.Knob => blocked ? Cue.StepBack : g.held == Item.None && !unlocked ? Cue.Grip :
                    !unlocked ? Cue.Twist : opening < .5f ? Cue.Pull : Cue.Swing,
                Item.Drawer => g.held == Item.None ? Cue.Slide : Cue.Swing,
                Item.Free => Cue.Pick,
                _ => g.held == Item.None ? Cue.Pick : study.Hint
            };
            Vector3 at = item == Item.Free ? g.hit : Contact(item,g);
            Vector3 offset = item == Item.Knob ? knob.forward*(g.exterior?-.014f:.014f)+Vector3.up*.126f :
                item == Item.Drawer ? new Vector3(.047f,.128f,0) : new Vector3(-.095f,.118f,0);
            if(item==Item.Fitting)
            {
                at=g.fitting.Contact(g.face);
                offset=eye.up*.14f-eye.forward*.055f;
                if(g.fitting.kind==Part416.Bolt)offset=-eye.up*.13f-eye.forward*.06f;
                if(!g.fitting.held)g.fitting.side=g.face;
            }
            var pos = at+offset;
            float size = Mathf.Clamp(Vector3.Distance(eye.position,pos)*.32f,.146f,.34f);
            bool exterior=entry && item==Item.Knob && g.exterior;
            if(item==Item.Key || exterior)
            {
                // Keep the nameplate on the camera side even at oblique angles,
                // neither over the bow nor buried in the slab.
                bool key=item==Item.Key;
                size=Mathf.Clamp(size,.16f,.27f);
                if(g.Desktop)pos=at+eye.up*(key?-.102f:.141f);
                else
                {
                    // The wrist covers the space below the key at full rotation.
                    // Keep the VR hint towards the leaf centre and clear of the jamb.
                    size=Mathf.Min(size,.20f);
                    pos=at-door.right*(.58f*size+.060f)+eye.up*(key?.029f:.060f);
                }
                pos+=(eye.position-at).normalized*.065f;
                float clearance=.022f+Mathf.Abs(Vector3.Dot(eye.right,door.forward))*size*.5f;
                pos-=door.forward*Mathf.Max(0,Vector3.Dot(pos-at,door.forward)+clearance);
            }
            if (item == Item.Free)
            {
                pos = g.Desktop && g.held == Item.Free ?
                    eye.position + eye.forward*.48f - eye.up*.244f :
                    at + eye.up*Mathf.Clamp(.112f*Vector3.Distance(eye.position,at),.078f,.18f);
                if (g.held == Item.Free) size = .31f;
            }
            // Keep each valve cue outside the recessed hood even at a steep eye angle.
            if(item==Item.Fitting && g.fitting.kind==Part416.Valve)
            {
                size=Mathf.Min(size,g.Desktop ? .20f : .127f);
                pos=at+eye.up*.114f;
                var towardEye=(eye.position-at).normalized;
                float face=.599f+size*.5f*Mathf.Abs(eye.right.z);
                float depth=Vector3.Dot(pos-transform.position,transform.forward);
                pos+=towardEye*Mathf.Clamp((face-depth)/Mathf.Max(.24f,Vector3.Dot(towardEye,transform.forward)),0f,.31f);
                pos+=transform.forward*Mathf.Max(0,face-Vector3.Dot(pos-transform.position,transform.forward));
            }
            g.hint.SetPositionAndRotation(pos,eye.rotation);
            g.hint.localScale = new(size,size*.25f,1);
            int row = (int)cue+(g.Desktop ? 11 : 0);
            if(item==Item.Knob && g.exterior && unlocked && !blocked && opening<.5f)
                row=g.Desktop?45:4;
            if (g.held == Item.Free) row=dispenser.Label(g.prop);
            if(item==Item.Fitting)row=fittings.Label(g.fitting,g.Desktop);
            g.uv.SetVector(UV,Tile(row));
            if(item==Item.Key)entry.SetCue(g.uv,entry.AtStop ? ExteriorLock606.Label.AtStop :
                g.Desktop ? (g.held==Item.None ? ExteriorLock606.Label.Turn : ExteriorLock606.Label.Pull) :
                g.held==Item.None ? ExteriorLock606.Label.Twist : ExteriorLock606.Label.Out);
            else if(exterior && !unlocked)
                entry.SetCue(g.uv,entry.Inserted ? ExteriorLock606.Label.Locked : ExteriorLock606.Label.Free);
            else if(exterior && !blocked && opening<16 && g.Desktop)
                entry.SetCue(g.uv,ExteriorLock606.Label.Push);
            else if(entry && g.held==Item.Free && g.prop==entry.key && g.Desktop)
                entry.SetCue(g.uv,entry.Aimed(eye,body,hits)?ExteriorLock606.Label.Insert:ExteriorLock606.Label.Carry);
            g.label.SetPropertyBlock(g.uv);
        }
    }
}

