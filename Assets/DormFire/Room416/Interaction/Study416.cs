using System.Collections.Generic;
using UnityEngine;

namespace DormFire.Room416
{
    // The journal stays level. Lift clear of the lip before crossing the desk,
    // and line up over a support before lowering. Distances are in room metres.
    sealed class Study416
    {
        const float Stroke = .405f, Access = .305f;
        readonly Transform frame;
        float floor => frame.position.y;
        internal List<FreeGrab416> additional;
        float Clear => floor+.915f;
        readonly Transform drawer;
        Transform book;
        readonly Vector3 shut, home;
        readonly BoxCollider front;
        BoxCollider cover;
        readonly Quaternion localSquare;
        Quaternion square => frame.rotation * localSquare;
        bool held, stored, settling, toSlot, lifted;
        public float Extension => drawer.localPosition.x-shut.x;
        public Vector3 Pull => drawer.position + frame.TransformVector(.045f,.026f,0);
        public Vector3 BookGrip => book.position + frame.TransformVector(.074f,.031f,0);
        Vector3 Slot => drawer.position + frame.TransformVector(-.147f,-.031f,0);
        public bool Moving => held || settling;
        public bool Available => !held && !settling && (!stored || Extension >= Access);
        public Cue Hint { get; private set; }

        public Study416(Transform drawer,Transform book)
        {
            this.drawer = drawer;
            frame=drawer.parent;
            shut=drawer.localPosition;
            home=frame.InverseTransformPoint(book.position);
            front=drawer.Find("Front").GetComponent<BoxCollider>();
            Rebind(book);
            localSquare=Quaternion.Inverse(Quaternion.Inverse(frame.rotation)*cover.transform.rotation);
        }

        internal void Rebind(Transform replacement)
        {
            book=replacement;
            cover=book.Find("Book").GetComponent<BoxCollider>();
        }

        internal bool Stored => stored;
        internal void Restore(bool inDrawer,bool assisted)
        {
            stored=inDrawer;
            held=settling=toSlot=lifted=false;
            if(!assisted)return;
            book.SetPositionAndRotation(stored ? Slot : frame.TransformPoint(home),
                stored ? square : frame.rotation);
            cover.enabled=true;
        }

        public void Slide(float request, CharacterController body, float dt, FreeGrab416[] loose)
        {
            // Keep the mouth clear during pickup and insertion, including simultaneous grips.
            if ((held || settling) && book.position.y < Clear-.001f &&
                Mathf.Abs(book.position.z-drawer.position.z)<.24f) return;
            float next = Mathf.MoveTowards(Extension,Mathf.Clamp(request,0,Stroke),dt*1.55f);
            var previous = drawer.position;
            if (Mathf.Abs(next-Extension)<.00001f) return;
            // The drawer in R4 is a manually swept group of five solid boxes.
            // Only transport loose items already within its moving inner volume.
            // Keep their exact offsets and spins; there is no docking or parenting.
            // Only 0° and 180° room headings are authored, so the world
            // AABB extents are unchanged in the parent frame.
            int n=loose.Length+(additional?.Count??0);
            FreeGrab416 At(int i)=>i<loose.Length?loose[i]:additional[i-loose.Length];
            for(int i=0;i<n;i++)
            {
                var prop=At(i);
                if(!prop || !prop.isActiveAndEnabled || prop.Body.isKinematic)continue;
                var b=prop.Bounds;
                var p=frame.InverseTransformVector(b.center-previous);
                var e = b.extents;
                prop.InDrawer = false;
                if (p.y-e.y>=.059f || p.y+e.y<=-.051f || Mathf.Abs(p.z)-e.z>=.144f ||
                    p.x-e.x>=.013f || p.x+e.x<=-.46f) continue;
                if (prop.Held || p.x-e.x<-.451f || p.x+e.x>-.007f ||
                    Mathf.Abs(p.z)+e.z>.125f || p.y+e.y>.062f) return;
                prop.InDrawer = true;
            }
            bool outward=next>Extension;
            drawer.localPosition=shut+Vector3.right*next;
            if(outward && Interaction416.TouchesBody(front,body))drawer.position=previous;
            var travel=drawer.position-previous;
            if(travel.sqrMagnitude>0)for(int i=0;i<n;i++)
            {
                var prop=At(i);
                if(prop && prop.isActiveAndEnabled && !prop.Body.isKinematic && prop.InDrawer)
                    prop.Body.position+=travel;
            }
            if (stored && !held && !settling) book.position = Slot;
        }

        public void Pick()
        {
            held = true;
            lifted = toSlot = false;
            cover.enabled = false;
            Hint = Cue.Aim;
        }

        public void Carry(Transform eye,Vector3 source,float dt)
        {
            // Mouse targets the desk plane. VR uses the tracked grip, independent of the swept proxy.
            Vector3 aim = source-frame.TransformVector(.078f,.06f,0);
            if (eye)
            {
                float reach = (eye.position.y-floor-.75f)/Mathf.Max(.1f,-eye.forward.y);
                aim = eye.position+eye.forward*Mathf.Min(1.5f,reach);
                aim.y = floor+.92f;
            }
            bool over = Mathf.Abs(aim.z-Slot.z)<.175f && Mathf.Abs(aim.x-Slot.x)<.24f &&
                aim.y < floor+1.1f && aim.y > floor+.56f;
            toSlot = over && Extension >= Access;
            Hint = toSlot ? Cue.Store : over ? Cue.OpenFirst :
                Vector3.Distance(aim,frame.TransformPoint(home))<.175f ? Cue.Return : Cue.Aim;
            Vector3 target = toSlot ? Slot+Vector3.up*.17f : aim;
            // Clear travel volume between the lamp, cup, chair back and upper shelf.
            target=frame.InverseTransformPoint(target);
            target.x = Mathf.Clamp(target.x,home.x-.022f,shut.x+.53f);
            target.z = Mathf.Clamp(target.z,home.z-.05f,shut.z+.12f);
            target.y = Mathf.Clamp(target.y,.915f,1.135f);
            target=frame.TransformPoint(target);
            if (!Lift(dt)) return;
            MoveClear(target,dt);
        }

        bool Lift(float dt)
        {
            if (!lifted)
            {
                book.position = Vector3.MoveTowards(book.position,
                    new Vector3(book.position.x,Clear,book.position.z),dt*1.35f);
                lifted = book.position.y >= Clear-.001f;
            }
            return lifted;
        }

        void MoveClear(Vector3 target,float dt)
        {
            book.rotation = Quaternion.RotateTowards(book.rotation,square,dt*180);
            book.position = Vector3.MoveTowards(book.position,target,dt*2.8f);
        }

        public void Drop()
        {
            held = false;
            settling = true;
            // Do not commit to an insertion from the wrong side of a partition.
            toSlot &= Extension >= Access && (book.position-Slot).sqrMagnitude < .35f*.35f;
        }

        public void Settle(float dt)
        {
            if (!settling || !Lift(dt)) return;
            // A second hand may slide the drawer away before the book is seated.
            if (book.position.y >= Clear-.001f && Extension < Access) toSlot = false;
            Vector3 goal = toSlot ? Slot : frame.TransformPoint(home);
            var above = new Vector3(goal.x,Clear,goal.z);
            if (book.position.y >= Clear-.001f && Vector3.Distance(book.position,above)>.002f)
            {
                MoveClear(above,dt);
                return;
            }
            book.rotation = Quaternion.RotateTowards(book.rotation,toSlot ? square : frame.rotation,dt*180);
            book.position = Vector3.MoveTowards(book.position,goal,dt*1.35f);
            if (book.position != goal) return;
            stored = toSlot;
            book.rotation = stored ? square : frame.rotation;
            settling = false;
            cover.enabled = true;
        }
    }
}
