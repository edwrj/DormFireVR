using UnityEngine;

namespace DormFire.Room416
{
    // A contact fit is solved once per grasp in the object's moving frame.
    // Only joint rotations change. These poses do not update the physics proxy,
    // the actual two attachment points, the tracked wrist or the SDK bind lengths.
    sealed class GripFit416
    {
        static readonly int[] First = {3,22,17,12,7};
        readonly int side;
        readonly Transform[] bones;
        readonly Quaternion[] rest, target = new Quaternion[15];
        readonly Vector3[] start = new Vector3[5], links = new Vector3[15];
        readonly Quaternion[] parents = new Quaternion[5];
        readonly Hull[] hull = new Hull[12];
        int count;
        Vector3 localPalm;
        Quaternion localRotation;
        FreeGrab416 fitted;
        bool round;
        float pinch, aperture;

        struct Hull
        {
            public Vector3 center, half;
            public Quaternion inverse;
            public float Gap2(Vector3 p)
            {
                p=inverse*(p-center);
                float a=Mathf.Max(0,Mathf.Abs(p.x)-half.x);
                float b=Mathf.Max(0,Mathf.Abs(p.y)-half.y);
                float c=Mathf.Max(0,Mathf.Abs(p.z)-half.z);
                return a*a+b*b+c*c;
            }
        }

        public GripFit416(Transform root, Transform[] joints, Quaternion[] bind, int handed)
        {
            side=handed; bones=joints; rest=bind;
            for (int d=0;d<5;d++)
            {
                int j=First[d];
                start[d]=root.InverseTransformPoint(bones[j].position);
                parents[d]=Quaternion.Inverse(root.rotation)*bones[j].parent.rotation;
                for(int k=0;k<3;k++) links[3*d+k]=bones[j+k+1].localPosition;
            }
        }

        public void Clear() => fitted=null;

        public void Resolve(FreeGrab416 prop, Vector3 hit, Quaternion wrist,
                            out Vector3 position, out Quaternion rotation)
        {
            var t=prop.transform;
            if(fitted!=prop)
            {
                fitted=prop;
                ChooseFrame(prop,hit,wrist,out position,out rotation);
                localPalm=t.InverseTransformPoint(position);
                localRotation=Quaternion.Inverse(t.rotation)*rotation;
                count=0;
                foreach(var c in prop.Shapes)
                {
                    if(!c.enabled || c.isTrigger || count==hull.Length) continue;
                    if(c is BoxCollider b)
                    {
                        hull[count++]=new Hull {
                            center=Quaternion.Inverse(rotation)*(b.transform.TransformPoint(b.center)-position),
                            half=Vector3.Scale(b.size,b.transform.lossyScale)*.5f,
                            inverse=Quaternion.Inverse(b.transform.rotation)*rotation
                        };
                    }
                    else
                    {
                        hull[count++]=new Hull {
                            center=Quaternion.Inverse(rotation)*(c.bounds.center-position),
                            half=c.bounds.extents, inverse=rotation
                        };
                    }
                }
                for(int d=0;d<5;d++) Solve(d);
            }
            position=t.TransformPoint(localPalm);
            rotation=t.rotation*localRotation;
        }

        // The narrow axis of a flat object runs across the pinch. The closest
        // edge determines the approach. Crossed barrels use a tangent wrap.
        void ChooseFrame(FreeGrab416 prop, Vector3 hit, Quaternion wrist,
                         out Vector3 position, out Quaternion rotation)
        {
            var b=prop.Shapes[0] as BoxCollider;
            round=prop.Shapes.Length>=3 && b &&
                prop.Shapes[1] is BoxCollider other && b.size.x>b.size.z && other.size.z>other.size.x;
            pinch=0;
            if(!b)
            {
                rotation=wrist*Quaternion.Euler(-10,0,side*44);
                position=hit-rotation*new Vector3(0,-.025f,.082f);
                return;
            }

            Transform frame=b.transform;
            var center=frame.TransformPoint(b.center);
            var size=Vector3.Scale(b.size,frame.lossyScale);
            var p=Quaternion.Inverse(frame.rotation)*(hit-center);
            if(round)
            {
                aperture=Mathf.InverseLerp(.071f,.09f,size.x);
                var normal=Vector3.ProjectOnPlane(hit-center,frame.up);
                if(normal.sqrMagnitude<.00008f)
                    normal=Vector3.ProjectOnPlane(-(wrist*Vector3.forward),frame.up);
                if(normal.sqrMagnitude<.00001f)normal=frame.right;
                normal.Normalize();
                // Keep palm and knuckles clear of any offset ear on a compound vessel.
                foreach(var part in prop.Shapes)
                {
                    if(!(part is BoxCollider ear))continue;
                    Vector3 offset=Vector3.ProjectOnPlane(ear.transform.TransformPoint(ear.center)-center,frame.up);
                    if(offset.sqrMagnitude<size.x*size.x*.25f)continue;
                    float angle=Vector3.SignedAngle(offset,normal,frame.up);
                    if(Mathf.Abs(angle)<59f)
                        normal=Quaternion.AngleAxis(side*59f,frame.up)*offset.normalized;
                }
                var forward=Vector3.Cross(side*frame.up,normal);
                rotation=Quaternion.LookRotation(forward,normal);
                float h=Mathf.Max(.004f,size.y*.5f-.03f);
                position=center+frame.up*Mathf.Clamp(p.y,-h,h)
                    +normal*(size.x*.5f+.0215f+.0015f*Mathf.InverseLerp(.12f,.15f,size.x))-forward*.062f;
                return;
            }

            int axis=size.x<=size.y && size.x<=size.z?0:size.y<=size.z?1:2;
            int f=(axis+1)%3, g=(axis+2)%3;
            Vector3 pref=Quaternion.Inverse(frame.rotation)*(wrist*Vector3.forward);
            float Rank(int i)=>size[i]*.5f-Mathf.Abs(p[i])-.021f*Mathf.Abs(pref[i]);
            if(Rank(g)<Rank(f))(f,g)=(g,f);
            Vector3 up=Vector3.zero, along=Vector3.zero;
            up[axis]=Mathf.Sign(p[axis]);
            along[f]=Mathf.Abs(p[f])>.008f ? -Mathf.Sign(p[f]) : Mathf.Sign(pref[f]);
            rotation=frame.rotation*Quaternion.LookRotation(along,up);
            pinch=Mathf.InverseLerp(.085f,.027f,size[axis]);
            // Keep the palm just outside the rim, even for a pick near the centre.
            Vector3 edge=Vector3.zero;
            edge[f]=-along[f]*size[f]*.5f;
            edge[axis]=up[axis]*(size[axis]*.5f+Mathf.Lerp(.040f,.022f,pinch));
            float reach=Mathf.Max(0,size[g]*.5f-.026f);
            edge[g]=Mathf.Clamp(p[g],-reach,reach);
            float depth=Mathf.Clamp(Mathf.Abs(p[f]-edge[f])-.054f,0,.012f);
            position=center+frame.rotation*(edge-along*(.067f-depth));
        }

        // Walk to the first contact before bisecting: testing only the final
        // angle would allow an entire fingertip to pass through a thin cover.
        void Solve(int d)
        {
            float lo=0;
            for(int step=1;step<=12;step++)
            {
                float hi=step/12f;
                if(!Touches(d,hi,false)){lo=hi;continue;}
                for(int k=0;k<6;k++)
                {
                    float mid=.5f*(lo+hi);
                    if(Touches(d,mid,false)) hi=mid;
                    else lo=mid;
                }
                break;
            }
            Touches(d,lo,true);
        }

        bool Touches(int digit,float curl,bool save)
        {
            int first=First[digit];
            var p=start[digit]; var q=parents[digit];
            for(int k=0;k<3;k++)
            {
                int index=3*digit+k;
                Quaternion joint=rest[first+k];
                if(digit==4)
                {
                    // Oppose the thumb on the rim, not on the knuckle side.
                    Vector3 a=k==0?new(.35f*side,-.90f,.23f):
                              k==1?new(-.10f*side,-.94f,.18f):new(-.4f*side,-.78f,.40f);
                    if(round)
                    {
                        // Open farther on wide diameters so even the starting
                        // thumb pose clears the near wall before opposition.
                        Vector3 narrow=k==0?new(.93f*side,.08f,.32f):
                            k==1?new(.61f*side,-.46f,.69f):new(-.08f*side,-.72f,.7f);
                        Vector3 wide=k==0?new(.89f*side,.48f,.4f):
                            k==1?new(.52f*side,.19f,.83f):new(-.2f*side,-.38f,.87f);
                        a=Vector3.Lerp(narrow,wide,aperture);
                    }
                    Vector3 end=round ?
                        (k==0?new(.48f*side,-.76f,.48f):k==1?new(-.12f*side,-.71f,.7f):new(-.8f*side,-.24f,.65f)) :
                        (k==0?new(.21f*side,-.86f,.44f):k==1?new(-.34f*side,-.54f,.9f):new(-.56f*side,.60f*pinch,.87f));
                    var tip=Vector3.Slerp(a.normalized,end.normalized,curl);
                    var localAim=Quaternion.Inverse(q)*tip;
                    joint=Quaternion.FromToRotation(joint*Vector3.forward,localAim)*joint;
                }
                else
                {
                    float max=k==0?77+digit*2:k==1?91:58;
                    if(!round)max*=k==0?1f:k==1?.64f:.42f;
                    float spread=k==0?side*(digit-1.4f)*5.2f:0;
                    joint*=Quaternion.Euler(max*curl,spread,0);
                }
                if(save)target[index]=joint;
                q*=joint;
                var v=q*links[index];
                if(!save)
                {
                    float radius=(digit==4?.0104f:digit==3?.0072f:.0088f)-k*.00095f;
                    if(!round)
                    {
                        if(digit==4)radius-=.0028f*(1-pinch);
                        else if(k==2)radius=Mathf.Lerp(.0019f,.0037f,pinch);
                    }
                    else if(digit==4)radius+=.0014f;
                    else if(k==2 && digit<3)radius-=.0015f;
                    // A short chain of overlapping pads follows each phalanx.
                    for(int h=1;h<=4;h++)
                    {
                        Vector3 pad=p+v*(h*.25f);
                        for(int j=0;j<count;j++)
                            if(hull[j].Gap2(pad)<radius*radius) return true;
                    }
                }
                p+=v;
            }
            return false;
        }

        public void Apply(float weight)
        {
            for(int d=0;d<5;d++)
                for(int k=0;k<3;k++)
                {
                    var bone=bones[First[d]+k];
                    bone.localRotation=Quaternion.Slerp(bone.localRotation,target[d*3+k],weight);
                }
        }
    }
}

