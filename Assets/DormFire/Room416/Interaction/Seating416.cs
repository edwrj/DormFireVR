using UnityEngine;

namespace DormFire.Room416
{
    // Keep seating within this room. The XR device pose is never overwritten.
    sealed class Seating416
    {
        readonly CharacterController body;
        readonly Transform eye, offset;
        readonly bool desktop;
        readonly Collider[] occupied=new Collider[24];
        Fitting416 seat;
        Vector3 exit, position;
        float floorOffset, height;
        Vector3 center;
        public bool Seated => seat!=null;
        public float Notice {get;private set;}

        public Seating416(CharacterController body,Transform eye,bool desktop)
        {
            this.body=body;
            this.eye=eye;
            this.desktop=desktop;
            offset=desktop?eye:eye.parent;
        }

        bool Clear(Vector3 p,Fitting416 ignore)
        {
            if(!body.enabled)return true;
            float radius=body.radius+.003f;
            int n=Physics.OverlapCapsuleNonAlloc(p+Vector3.up*(radius+.05f),
                p+Vector3.up*(1.72f-radius),radius,occupied,1,QueryTriggerInteraction.Ignore);
            for(int i=0;i<n;i++)
            {
                var c=occupied[i];
                if(c==body || (ignore!=null && c.transform.IsChildOf(ignore.root)))continue;
                return false;
            }
            return n<occupied.Length;
        }

        public void Sit(Fitting416 chair)
        {
            if(Seated || chair.held)return;
            var p=chair.root.position;
            p.y=body.transform.position.y;
            if(!Clear(p,chair)){Notice=1.25f;return;}
            seat=chair;
            exit=body.transform.position;
            height=body.height;
            center=body.center;
            floorOffset=offset.localPosition.y;
            position=p;
            if(body.enabled)foreach(var b in seat.boxes)Physics.IgnoreCollision(body,b,true);
            body.transform.position=p;
            var facing=Quaternion.LookRotation(-seat.Out);
            if(desktop)
            {
                body.transform.rotation=facing;
                body.height=1.29f;
                body.center=Vector3.up*.672f;
            }
            else
            {
                var look=Vector3.ProjectOnPlane(eye.forward,Vector3.up);
                body.transform.Rotate(0,Vector3.SignedAngle(look,-seat.Out,Vector3.up),0);
            }
            offset.localPosition+=Vector3.up*(p.y+1.19f-eye.position.y);
            Notice=2;
            Physics.SyncTransforms();
        }

        public void Update(float dt)
        {
            Notice=Mathf.Max(0,Notice-dt);
            if(!Seated)return;
            // Suppress walking while seated, but keep head tracking and looking around.
            if(body.transform.position!=position)
            {
                body.transform.position=position;
                Physics.SyncTransforms();
            }
        }

        public void Stand(bool force=false)
        {
            if(!Seated)return;
            if(!force && !Clear(exit,null))
            {
                bool found=false;
                for(int i=0;i<12;i++)
                {
                    var candidate=position+Quaternion.Euler(0,i*30,0)*seat.Out*.69f;
                    if(!Clear(candidate,null))continue;
                    exit=candidate;
                    found=true;
                    break;
                }
                if(!found){Notice=1;return;}
            }
            body.transform.position=exit;
            offset.localPosition+=Vector3.up*(floorOffset-offset.localPosition.y);
            body.height=height;
            body.center=center;
            if(body.enabled)foreach(var b in seat.boxes)Physics.IgnoreCollision(body,b,false);
            seat=null;
            Notice=0;
            Physics.SyncTransforms();
        }
    }
}
