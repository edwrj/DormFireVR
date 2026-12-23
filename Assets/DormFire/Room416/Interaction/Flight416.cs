using System.Collections.Generic;
using DormFire.Desktop;
using DormFire.VR;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR;

namespace DormFire.Room416
{
    // The player stays at launch. Move only the lens (the tracking offset in XR).
    internal sealed class Flight416
    {
        readonly Camera camera;
        readonly Transform eye, rig;
        readonly DesktopPlayer desktop;
        readonly VRPlayer vr;
        readonly CharacterController body;
        // The tracked midpoint / desktop lens is the centre of the shell.
        internal const float Radius=.055f;
        const float Skin=.001f;
        readonly Collider[] candidates=new Collider[64];
        readonly RaycastHit[] hits=new RaycastHit[64];
        SphereCollider probe;
        readonly Dictionary<Collider,List<Vector3>> rails=new();
        Vector3 home,position,velocity;
        Quaternion orientation,attitude;
        float near,fov,pitch,yaw,bank,impact;
        AudioSource motor;
        AudioClip rotor,knock;
        internal bool Active {get; private set;}
        internal float Speed => velocity.magnitude;
        internal const int MaxKmh=60, StepKmh=5;
        internal int LimitKmh {get; private set;}=MaxKmh;
        internal bool ViewLimited {get; private set;}=true;
        float Top => LimitKmh/3.6f;
        internal bool Impact => impact>.05f;

        internal Flight416(Camera view,VRPlayer player,DesktopPlayer pc)
        {
            camera=view;
            eye=view.transform;
            vr=player;
            desktop=pc;
            body=eye.GetComponentInParent<CharacterController>();
            rig=vr?eye.parent:eye;
        }

        internal Vector2 lookScale=Vector2.one;
        internal void SetViewAngle(float angle)
        {
            fov=angle;
            camera.fieldOfView=angle;
        }

        internal void SetLimit(int kmh)
        {
            LimitKmh=Mathf.Clamp(kmh/StepKmh,1,MaxKmh/StepKmh)*StepKmh;
            velocity=Vector3.ClampMagnitude(velocity,Top);
        }

        internal void SetViewLimited(bool limited)
        {
            if(ViewLimited==limited)return;
            ViewLimited=limited;
            if(!Active || !limited)return;

            // Restore the horizon while keeping the current heading and pivot.
            // Never write the pose reported by the headset.
            var pivot=eye.position;
            var forward=(vr?rig.rotation:attitude)*Vector3.forward;
            if(forward.x*forward.x+forward.z*forward.z>.00001f)
                yaw=Mathf.Atan2(forward.x,forward.z)*Mathf.Rad2Deg;
            if(vr)
            {
                pitch=0;
                rig.rotation=Quaternion.Euler(0,yaw,0);
                rig.position+=pivot-eye.position;
            }
            else
            {
                pitch=Mathf.Clamp(-Mathf.Asin(Mathf.Clamp(forward.y,-1,1))*Mathf.Rad2Deg,-89,89);
                bank=0;
                eye.rotation=attitude=Quaternion.Euler(pitch,yaw,0);
            }
        }

        internal void Toggle()
        {
            Active=!Active;
            if(vr)vr.flightActive=Active;
            else desktop.flightActive=Active;
            velocity=default;
            bank=impact=0;
            if(!Active)
            {
                rig.SetLocalPositionAndRotation(home,orientation);
                camera.nearClipPlane=near;
                if(!vr)camera.fieldOfView=fov;
                motor.Stop();
                return;
            }
            home=rig.localPosition;
            orientation=rig.localRotation;
            near=camera.nearClipPlane;
            fov=camera.fieldOfView;
            camera.nearClipPlane=.008f;
            position=eye.position;
            pitch=Mathf.DeltaAngle(0,rig.eulerAngles.x);
            yaw=rig.eulerAngles.y;
            attitude=eye.rotation;
            if(!motor)CreateSound();
            motor.volume=.045f;
            motor.pitch=.8f;
            motor.Play();
        }

        internal void Tick(bool paused,Vector2 right)
        {
            float dt=Mathf.Min(.05f,Time.deltaTime);
            var keys=Keyboard.current;
            var mouse=Mouse.current;
            paused|=vr ? !vr.headTracked.action.IsPressed() || !vr.left.Valid || !vr.right.Valid :
                !desktop.Captured || keys==null || keys.escapeKey.isPressed;
            motor.mute=paused;
            if(paused || dt<=0)
            {
                velocity=default;
                impact=0;
                if(vr)rig.position+=position-eye.position;
                return;
            }

            Vector2 move;
            float turn;
            bool boost,brake;
            if(vr)
            {
                move=vr.left.Stick;
                var controller=UnityEngine.InputSystem.XR.XRController.rightHand;
                turn=right.x*95;
                if(ViewLimited)
                {
                    yaw+=turn*dt;
                    pitch=Mathf.Clamp(pitch-right.y*90*dt,-89,89);
                    rig.rotation=Quaternion.Euler(pitch,yaw,0);
                }
                else rig.rotation*=Quaternion.Euler(-right.y*90*dt,turn*dt,0);
                boost=Pressed(controller);
                brake=Pressed(UnityEngine.InputSystem.XR.XRController.leftHand);
            }
            else
            {
                var delta=(mouse?.delta.ReadValue()??Vector2.zero)*lookScale;
                if(ViewLimited)
                {
                    yaw+=delta.x*.1f;
                    pitch=Mathf.Clamp(pitch-delta.y*.1f,-89,89);
                    attitude=Quaternion.Euler(pitch,yaw,0);
                }
                else
                {
                    // Compose in camera space so crossing either pole never
                    // flips the mouse axes or discards the inverted attitude.
                    attitude=(attitude*Quaternion.Euler(-delta.y*.1f,delta.x*.1f,0)).normalized;
                }
                turn=delta.x*.1f/dt;
                move=new Vector2(keys.dKey.ReadValue()-keys.aKey.ReadValue(),keys.wKey.ReadValue()-keys.sKey.ReadValue());
                boost=keys.shiftKey.isPressed;
                brake=mouse?.rightButton.isPressed==true;
            }
            Quaternion facing=vr?eye.rotation:attitude;
            Vector3 thrust=facing*new Vector3(move.x,0,move.y);
            float cruise=Mathf.Min(vr?3.75f:6f,Top*.5f);
            Vector3 target=brake?Vector3.zero:Vector3.ClampMagnitude(thrust,1)*(boost?Top:cruise);
            // World-space momentum survives a change of gaze. Coast longer
            // than a powered turn, with a separate brake for tight landings.
            float response=brake?16:target.sqrMagnitude<.001f?2.6f:4.6f;
            velocity=Vector3.Lerp(velocity,target,1-Mathf.Exp(-response*dt));
            if(velocity.sqrMagnitude<.0001f)velocity=default;
            impact=Mathf.MoveTowards(impact,0,dt);
            float strike=Sweep(ref position,ref velocity,dt);
            if(strike>1.5f && impact<=0)
            {
                impact=.19f;
                float strength=Mathf.Clamp01(strike/Top);
                motor.PlayOneShot(knock,.55f+strength);
                if(vr)InputDevices.GetDeviceAtXRNode(XRNode.RightHand).SendHapticImpulse(0,strength,.055f);
            }
            rig.position+=position-eye.position;
            float speed=Speed/Top;
            float load=Mathf.Max(speed,target.magnitude/Top*.62f);
            float smooth=1-Mathf.Exp(-8*dt);
            motor.volume=.045f+.15f*load;
            motor.pitch=Mathf.Lerp(motor.pitch,.8f+1.15f*load,smooth);
            if(vr)return;
            float lean=-Mathf.Clamp(turn*.034f+move.x*5,-11,11)*Mathf.Clamp01(speed*3);
            bank=Mathf.Lerp(bank,lean,smooth);
            camera.fieldOfView=Mathf.Lerp(camera.fieldOfView,fov+17*speed,smooth);
            float kick=impact*Mathf.Sin(impact*49)*5;
            eye.rotation=attitude*Quaternion.Euler(kick,0,bank);
        }

        static bool Pressed(UnityEngine.InputSystem.XR.XRController controller)
        {
            return controller?.TryGetChildControl<UnityEngine.InputSystem.Controls.AxisControl>("trigger")?.ReadValue()>.55f;
        }

        // Walking uses solid boxes over open railings. Cache only the nearby
        // triangles of these static rails, leaving the walking colliders intact.
        static List<Vector3> RailFaces(Collider c)
        {
            if(c is not BoxCollider || c.name is not ("Guard" or "Handrail" or "Ramp guard" or "Window guard" or "Garden guard"))
                return null;
            var filter=c.transform.parent?.GetComponent<MeshFilter>();
            if(!filter || !filter.sharedMesh || !filter.sharedMesh.isReadable)return null;
            var mesh=filter.sharedMesh;
            var points=mesh.vertices;
            var indices=mesh.triangles;
            var world=filter.transform.localToWorldMatrix;
            for(int i=0;i<points.Length;i++)points[i]=world.MultiplyPoint3x4(points[i]);
            var bounds=c.bounds;
            bounds.Expand(.18f);
            var result=new List<Vector3>();
            for(int i=0;i<indices.Length;i+=3)
            {
                var a=points[indices[i]];
                var b=points[indices[i+1]];
                var d=points[indices[i+2]];
                var box=new Bounds(a,Vector3.zero);
                box.Encapsulate(b);
                box.Encapsulate(d);
                if(!box.Intersects(bounds))continue;
                result.Add(a);result.Add(b);result.Add(d);
            }
            return result.Count==0?null:result;
        }

        List<Vector3> Rail(Collider c)
        {
            if(!rails.TryGetValue(c,out var faces))rails[c]=faces=RailFaces(c);
            return faces;
        }

        // Closest point on either side, including the edges and tips of a post.
        static Vector3 Closest(Vector3 p,Vector3 a,Vector3 b,Vector3 c)
        {
            Vector3 ab=b-a,ac=c-a;
            float d1=Vector3.Dot(ab,p-a),d2=Vector3.Dot(ac,p-a);
            if(d1<=0 && d2<=0)return a;
            float d3=Vector3.Dot(ab,p-b),d4=Vector3.Dot(ac,p-b);
            if(d3>=0 && d4<=d3)return b;
            float vc=d1*d4-d3*d2;
            if(vc<=0 && d1>=0 && d3<=0)return a+ab*(d1/(d1-d3));
            float d5=Vector3.Dot(ab,p-c),d6=Vector3.Dot(ac,p-c);
            if(d6>=0 && d5<=d6)return c;
            float vb=d5*d2-d1*d6;
            if(vb<=0 && d2>=0 && d6<=0)return a+ac*(d2/(d2-d6));
            float va=d3*d6-d5*d4;
            if(va<=0 && d4>=d3 && d5>=d6)return b+(c-b)*((d4-d3)/(d4-d3+d5-d6));
            return a+(ab*vb+ac*vc)/(va+vb+vc);
        }

        // Advance to the supporting plane of each expanded triangle. A single
        // offset ray would still clip the sides of posts when flying past.
        static void SweepRail(List<Vector3> faces,Vector3 p,Vector3 dir,ref float range,ref Vector3 normal)
        {
            var path=new Bounds(p,Vector3.zero);
            path.Encapsulate(p+dir*range);
            path.Expand(2*Radius);
            for(int i=0;i<faces.Count;i+=3)
            {
                Vector3 a=faces[i],b=faces[i+1],c=faces[i+2];
                var bounds=new Bounds(a,Vector3.zero);
                bounds.Encapsulate(b);bounds.Encapsulate(c);
                if(!path.Intersects(bounds))continue;
                float t=0;
                for(int step=0;step<10 && t<=range;step++)
                {
                    var centre=p+dir*t;
                    var delta=centre-Closest(centre,a,b,c);
                    float gap=delta.magnitude;
                    if(gap<.000001f)break;
                    var axis=delta/gap;
                    float approach=-Vector3.Dot(dir,axis);
                    if(approach<.0001f)break;
                    if(gap<=Radius+.00001f)
                    {
                        range=t;
                        normal=axis;
                        break;
                    }
                    t+=(gap-Radius)/approach;
                }
            }
        }

        // A cast alone cannot resolve a launch against a wall or a door
        // streaming in around the lens. The temporary query shape is never
        // left active in the physics simulation.
        void Separate(ref Vector3 p)
        {
            for(int pass=0;pass<4;pass++)
            {
                int count=Physics.OverlapSphereNonAlloc(p,Radius,candidates,Physics.AllLayers,QueryTriggerInteraction.Ignore);
                bool moved=false;
                for(int i=0;i<count;i++)
                {
                    var c=candidates[i];
                    if(c==body)continue;
                    var faces=Rail(c);
                    if(faces!=null)
                    {
                        for(int j=0;j<faces.Count;j+=3)
                        {
                            var delta=p-Closest(p,faces[j],faces[j+1],faces[j+2]);
                            float length=delta.magnitude;
                            if(length>=Radius || length<.000001f)continue;
                            p+=delta*((Radius+Skin-length)/length);
                            moved=true;
                        }
                        continue;
                    }
                    if(!probe)
                    {
                        probe=eye.gameObject.AddComponent<SphereCollider>();
                        probe.isTrigger=true;
                        probe.radius=Radius;
                    }
                    probe.enabled=true;
                    bool overlap=Physics.ComputePenetration(probe,p,Quaternion.identity,c,
                        c.transform.position,c.transform.rotation,out var axis,out float depth);
                    probe.enabled=false;
                    if(!overlap || depth<=0)continue;
                    p+=axis*(depth+Skin);
                    moved=true;
                }
                if(!moved)break;
            }
        }

        internal float Sweep(ref Vector3 p,ref Vector3 v,float time)
        {
            Separate(ref p);
            float hardest=0;
            for(int face=0;face<4 && time>0;face++)
            {
                float speed=v.magnitude;
                if(speed<.0001f)break;
                var dir=v/speed;
                float distance=speed*time;
                float range=distance;
                Vector3 normal=default;
                int count=Physics.SphereCastNonAlloc(p,Radius,dir,hits,range,
                    Physics.AllLayers,QueryTriggerInteraction.Ignore);
                if(count==hits.Length){v=default;break;}
                for(int i=0;i<count;i++)
                {
                    var next=hits[i];
                    if(next.distance>range || next.collider==body || Rail(next.collider)!=null ||
                        Vector3.Dot(dir,next.normal)>=-.00001f)continue;
                    normal=next.normal;
                    range=next.distance;
                }
                // A gap can start inside a solid walking proxy.
                count=Physics.OverlapCapsuleNonAlloc(p,p+dir*range,Radius,candidates,
                    Physics.AllLayers,QueryTriggerInteraction.Ignore);
                if(count==candidates.Length){v=default;break;}
                for(int i=0;i<count;i++)
                {
                    var faces=Rail(candidates[i]);
                    if(faces!=null)SweepRail(faces,p,dir,ref range,ref normal);
                }
                if(normal==Vector3.zero){p+=dir*distance;break;}
                p+=dir*range+normal*Skin;
                time-=range/speed;
                // Remove only the velocity into the surface. At a second
                // wall the remaining motion follows the crease between both.
                float strike=-Vector3.Dot(v,normal);
                hardest=Mathf.Max(hardest,strike);
                v+=normal*strike;
            }
            return hardest;
        }

        void CreateSound()
        {
            const int rate=24000;
            var samples=new float[rate];
            var random=new System.Random(416);
            float wind=0;
            for(int i=0;i<rate;i++)
            {
                float t=i*(2*Mathf.PI/rate);
                wind=.88f*wind+.12f*((float)random.NextDouble()*2-1);
                samples[i]=.17f*Mathf.Sin(119*t)+.10f*Mathf.Sin(123*t)+.05f*Mathf.Sin(238*t)+wind;
            }
            rotor=AudioClip.Create("FPV rotors",rate,1,rate,false);
            rotor.SetData(samples,0);
            samples=new float[rate/7];
            for(int i=0;i<samples.Length;i++)
            {
                float t=(float)i/rate;
                samples[i]=Mathf.Exp(-38*t)*(.65f*Mathf.Sin(510*t)+.3f*((float)random.NextDouble()*2-1));
            }
            knock=AudioClip.Create("FPV contact",samples.Length,1,rate,false);
            knock.SetData(samples,0);
            motor=eye.gameObject.AddComponent<AudioSource>();
            motor.playOnAwake=false;
            motor.loop=true;
            motor.clip=rotor;
        }

        internal void Dispose()
        {
            if(probe)Object.Destroy(probe);
            if(Active && rig && camera)Toggle();
            if(motor)Object.Destroy(motor);
            if(rotor)Object.Destroy(rotor);
            if(knock)Object.Destroy(knock);
        }
    }
}
