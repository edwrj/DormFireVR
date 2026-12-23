using DormFire.VR;
using UnityEngine;
using UnityEngine.Rendering;

namespace DormFire.Room416
{
    // PICO Hand_[LR] bind pose: +Z along fingers, -Y into palm, +/-X towards thumb.
    // Only the visual is posed. VRHand keeps its swept probe and VRPlayer keeps its tracked pose.
    sealed class HandPose416
    {
        readonly Transform root, probe;
        readonly Transform[] bones;
        readonly Quaternion[] rest;
        readonly int side;
        readonly SkinnedMeshRenderer skin;
        readonly MaterialPropertyBlock props = new();
        static readonly int[] Fingers = { 3, 22, 17, 12 };
        static readonly int Wrist = Shader.PropertyToID("_Wrist");
        float curl, contact;
        Vector3 anchor;
        Quaternion alignment;
        Item pose;
        Part416 fixture;
        readonly GripFit416 fit;
        readonly Quaternion[] pinch = new Quaternion[26];
        readonly HandVolume416 volume = new();

        public HandPose416(VRHand hand, bool left, GameObject model, Material material)
        {
            side = left ? 1 : -1;
            probe = hand.transform;
            var visual = probe.Find("Visual");
            foreach (Transform child in visual) child.gameObject.SetActive(false);
            root = Object.Instantiate(model, visual, false).transform;
            skin = root.GetComponentInChildren<SkinnedMeshRenderer>();
            skin.sharedMaterial = material;
            skin.shadowCastingMode = ShadowCastingMode.Off;
            skin.updateWhenOffscreen = true;
            bones = skin.bones;
            rest = System.Array.ConvertAll(bones, t => t.localRotation);
            fit = new GripFit416(root,bones,rest,side);
            BuildPinch();
        }

        // Solve once in bind space. The thumb and index pads straddle the bow,
        // with the remaining fingers folded clear of the blade.
        void BuildPinch()
        {
            pose=Item.Fitting;
            fixture=Part416.Bolt;
            BlendRest(1);
            bones[3].localRotation=rest[3]*Quaternion.Euler(32,-side*5,0);
            bones[4].localRotation=rest[4]*Quaternion.Euler(56,0,0);
            bones[5].localRotation=rest[5]*Quaternion.Euler(24,0,0);
            for(int i=1;i<4;i++)
            {
                int j=Fingers[i];
                bones[j].localRotation=rest[j]*Quaternion.Euler(61+i*3,side*i*2,0);
                bones[j+1].localRotation=rest[j+1]*Quaternion.Euler(82,0,0);
            }
            var goal=bones[6].position+root.right*(side*.020f);
            for(int pass=0;pass<10;pass++)
                for(int j=9;j>=7;j--)
                {
                    var b=bones[j];
                    var q=Quaternion.FromToRotation(bones[10].position-b.position,goal-b.position);
                    b.rotation=Quaternion.RotateTowards(b.rotation,q*b.rotation,14);
                }
            for(int i=0;i<bones.Length;i++)
            {
                pinch[i]=bones[i].localRotation;
                bones[i].localRotation=rest[i];
            }
            pose=Item.None;
        }

        public void Show(Item held, Item near, Vector3 target, Quaternion frame, float squeeze, float dt, FreeGrab416 prop, Part416 part,float use=0)
        {
            bool gripping = held != Item.None;
            if (gripping) {pose=held;fixture=part;}
            if(held==Item.Free)
                fit.Resolve(prop,target,frame,out anchor,out alignment);
            else if(gripping)
            {
                // Each contact is described in the object's frame, looking into the surface.
                float yaw = pose == Item.Knob ? 45 : 0;
                float roll = pose == Item.Knob ? 88 : 180;
                alignment = frame * Quaternion.Euler(0,-side*yaw,side*roll);
                Vector3 center = pose == Item.Knob ? new(0,-.045f,.076f) :
                    pose == Item.Drawer ? new(0,-.034f,.096f) :
                    new(0,-.033f,.048f);
                if(pose==Item.Fitting)
                {
                    bool vertical=fixture==Part416.Balcony;
                    bool tap=fixture==Part416.Switch || fixture==Part416.Valve;
                    bool rail=fixture==Part416.Chair || fixture==Part416.Drawer;
                    alignment=frame*Quaternion.Euler(tap?-23:0,-side*(vertical?40:tap?6:rail?0:26),
                        side*(vertical?88:tap?25:rail?180:75));
                    if(fixture==Part416.Bolt)
                        alignment=frame*Quaternion.Euler(7,-side*42,side*98);
                    center=tap?new(-side*.026f,-.016f,.159f):rail?new(0,-.036f,.104f):
                        vertical?new(0,-.037f,.083f):new(-side*.01f,-.033f,.116f);
                }
                if (pose == Item.Journal) target += new Vector3(.037f,-.016f,0);
                anchor = target - alignment * center;
            }
            if(held!=Item.Free) fit.Clear();
            contact = Mathf.MoveTowards(contact, gripping ? 1 : 0, dt * 9);
            float t = Mathf.SmoothStep(0, 1, contact);
            var free = probe.rotation * Quaternion.Euler(-10, 0, side * 62);
            Vector3 origin = probe.position - free * new Vector3(0,-.012f,.057f);
            root.SetPositionAndRotation(Vector3.Lerp(origin, anchor, t),
                Quaternion.Slerp(free, alignment, t));

            curl = Mathf.Lerp(curl, Mathf.Max(near == Item.None ? .16f : .32f, squeeze), 1-Mathf.Exp(-19*dt));
            if (pose!=Item.Free || t<1) BlendRest(t);
            if(pose==Item.Free && t>0) fit.Apply(t);
            if(use>0)
            {
                float weight=t*Mathf.SmoothStep(0,1,use);
                if(held==Item.Free)
                {
                    target=prop.WorkingPoint;
                    frame=prop.transform.rotation;
                }
                for(int i=3;i<26;i++)
                    bones[i].localRotation=Quaternion.Slerp(bones[i].localRotation,pinch[i],weight);
                root.rotation=Quaternion.Slerp(root.rotation,frame*Quaternion.Euler(-24,0,0),weight);
                root.position+=weight*(target-(bones[6].position+bones[10].position)*.5f);
            }
            if(held==Item.Fitting && t>.01f)
            {
                // Use the actual distal joints, since the SDK hands are mirrored.
                if(part==Part416.Switch || part==Part416.Valve)
                    root.position+=t*(target-frame*Vector3.forward*.003f-bones[6].position);
                if(part==Part416.Bolt || part==Part416.Panel || part==Part416.Bypass)
                {
                    // Keep the pads around the small button and the knuckles off the rod.
                    if(part==Part416.Bolt) target+=frame*new Vector3(0,-.001f,-.001f);
                    root.position+=t*(target-(bones[6].position+bones[10].position)*.5f);
                }
                anchor=root.position;
            }
            volume.Constrain(root,probe,bones,held==Item.Free?prop.Body:null);
            var n = root.forward;
            props.SetVector(Wrist,new Vector4(n.x,n.y,n.z,-Vector3.Dot(root.position,n)));
            skin.SetPropertyBlock(props);
        }

        void BlendRest(float t)
        {
            for (int i = 0; i < 4; ++i)
            {
                int joint = Fingers[i];
                float amount = Mathf.Min(1, curl*(.82f+i*.13f));
                Vector3 closed = pose == Item.Knob ? new(28+i*3,62,48) :
                    pose == Item.Free ? new(11+i*2,15+i*2,10) :
                    pose == Item.Drawer ? (i == 3 ? new(21,63,32) : new(27,73,58)) : new(9,2,0);
                if(pose==Item.Fitting)
                    closed=fixture switch {
                        Part416.Switch or Part416.Valve=>i==0?new(6,4,3):new(47,76,43),
                        Part416.Bolt=>i==0?new(42,68,31):i==1?new(34,61,43):new(41,68,46),
                        Part416.Panel=>i<2?new(22,48,33):new(41,68,46),
                        _=>new(33+i*2,70,54)
                    };
                Vector3 bend = Vector3.Lerp(new Vector3(68,85,48)*amount,closed,t);
                bones[joint].localRotation = rest[joint] * Quaternion.Euler(bend.x,side*(i-1.5f)*6*Mathf.Max(t,curl),0);
                bones[joint+1].localRotation = rest[joint+1] * Quaternion.Euler(bend.y,0,0);
                bones[joint+2].localRotation = rest[joint+2] * Quaternion.Euler(bend.z,0,0);
            }

            // Oppose the thumb separately. The SDK thumb has a 52 degree twist at its base.
            float opposition = Mathf.Lerp(.29f + .59f * curl,1,t);
            float pinch = pose == Item.Journal || (pose==Item.Fitting && (fixture==Part416.Bolt || fixture==Part416.Panel)) ? t : 0;
            Thumb(7, new Vector3(.18f*side,-.69f,.70f-.32f*pinch), opposition);
            Thumb(8, new Vector3(-.48f*side,-.68f+.24f*pinch,.55f+.24f*pinch), opposition);
            Thumb(9, new Vector3(-.94f*side,-.28f+.46f*pinch,.18f+.31f*pinch), opposition);
        }

        void Thumb(int i, Vector3 direction, float weight)
        {
            var bone = bones[i];
            bone.localRotation = rest[i];
            var rotation = Quaternion.FromToRotation(bone.forward,root.rotation * direction) * bone.rotation;
            bone.rotation = Quaternion.Slerp(bone.rotation,rotation,weight);
        }
    }

    // Kinematic contact volumes, evaluated after the visual pose. No dynamic
    // fingers fighting the grab solver or applying impulses to loose props.
    sealed class HandVolume416
    {
        static readonly int[] Start={3,22,17,12,7};
        const int Solids=1|Physics.IgnoreRaycastLayer;
        readonly RaycastHit[] hits=new RaycastHit[12];
        readonly Vector3[] last=new Vector3[23];
        readonly Vector3[] points=new Vector3[23];
        Vector3 correction;
        int sample;
        bool valid;
        Rigidbody held;

        public void Constrain(Transform root,Transform probe,Transform[] bones,Rigidbody prop)
        {
            // Palm lobes, heel and fifteen articulated finger segments.
            if(!Physics.CheckSphere(probe.position,.34f,Solids,QueryTriggerInteraction.Ignore))
            {
                valid=false;
                return;
            }
            held=prop;
            correction=default;
            sample=0;
            var heel=root.position+root.forward*.023f;
            Sweep(probe.position,heel,.022f);
            Sweep(heel,heel-root.right*.018f,.017f);
            Sweep(heel,heel+root.right*.018f,.017f);
            foreach(int i in Start)
            {
                var baseJoint=bones[i].position;
                var pad=Vector3.Lerp(root.position,baseJoint,i==7?.48f:.69f);
                Sweep(probe.position,pad,i==7?.021f:.019f);
                var a=baseJoint;
                for(int j=1;j<=3;j++)
                {
                    var b=bones[i+j].position;
                    float radius=(i==7?.011f:i==12?.008f:.010f)-.0007f*j;
                    // Terminal bones end at the skin, not at the centre of the fingertip.
                    if(j==3)b=Vector3.MoveTowards(b,a,radius*.82f);
                    Sweep(j==1?pad:a,b,radius);
                    a=b;
                }
            }
            root.position+=correction;
            for(int i=0;i<sample;i++)last[i]=points[i]+correction;
            valid=true;
        }

        void Sweep(Vector3 start,Vector3 end,float radius)
        {
            points[sample]=end;
            Vector3 previous=last[sample++];
            // Continuous tests for a fast-moving finger, plus a sweep along the
            // current bone for bends, reacquisition and slow pressure.
            float d2=(end-previous).sqrMagnitude;
            if(valid && d2>.000064f && d2<.24f*.24f)
                Limit(previous,end+correction,radius);
            Limit(start+correction,end+correction,radius);
        }

        void Limit(Vector3 start,Vector3 end,float radius)
        {
            var v=end-start;
            float length=v.magnitude;
            if(length<.0001f)return;
            var dir=v/length;
            int n=Physics.SphereCastNonAlloc(start,radius,dir,hits,length,Solids,QueryTriggerInteraction.Ignore);
            float nearest=length;
            Vector3 normal=default;
            for(int i=0;i<n;i++)
            {
                var hit=hits[i];
                if(hit.distance>=nearest || (held && hit.rigidbody==held))continue;
                nearest=hit.distance;
                normal=hit.normal;
            }
            float depth=(length-nearest)*-Vector3.Dot(dir,normal);
            if(depth>.0001f)correction=Vector3.ClampMagnitude(correction+normal*(depth+.0006f),.19f);
        }
    }
}

