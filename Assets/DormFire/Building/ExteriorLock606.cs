using UnityEngine;

namespace DormFire.Room416
{
    // Only the furnished building door has this component. The inside thumbturn,
    // the fixed bow pull and the key barrel are independent parts of the leaf.
    [DisallowMultipleComponent]
    public sealed class ExteriorLock606 : MonoBehaviour
    {
        public Transform pull, plug;
        public FreeGrab416 key;
        public Texture2D cues;
        public bool Inserted { get; private set; }
        public float Angle { get; private set; }
        internal Vector3 Head => plug.position-plug.forward*.020f;
        internal bool AtStop => Angle >= 90;
        internal bool IsDocked(FreeGrab416 p) => Inserted && p==key;
        static readonly int Image=Shader.PropertyToID("_MainTex");
        static readonly int Crop=Shader.PropertyToID("_MainTex_ST");
        public enum Label { Turn, Pull, Twist, Out, Locked, Insert, AtStop, Push, Carry, Free }

        internal void PutIn()
        {
            var b=key.Body;
            b.collisionDetectionMode=CollisionDetectionMode.Discrete;
            b.interpolation=RigidbodyInterpolation.None;
            b.isKinematic=true;
            b.useGravity=false;
            b.detectCollisions=false;
            Inserted=true;
            Angle=0;
            Follow(0,false);
        }

        internal void Remove(CharacterController player)
        {
            // Move the entire blade clear of the escutcheon before waking PhysX.
            Inserted=false;
            Angle=0;
            plug.localRotation=Quaternion.identity;
            var b=key.Body;
            b.position=plug.position-plug.forward*.046f;
            b.rotation=plug.rotation;
            b.isKinematic=false;
            b.detectCollisions=true;
            b.interpolation=RigidbodyInterpolation.Interpolate;
            b.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;
            key.IgnorePlayer(player);
        }

        internal bool Turn(float request)
        {
            // Positive is clockwise as seen by a person in the corridor looking
            // along local +Z. Do not use Abs or the interior knob's angle gain.
            if(AtStop)return false;
            Angle=Mathf.Clamp(request,0,90);
            if(Angle<89.999f)return false;
            Angle=90;
            return true;
        }

        internal void Follow(float dt,bool held)
        {
            if(!Inserted)return;
            if(!held)Angle=Mathf.MoveTowards(Angle,0,dt*420);
            plug.localRotation=Quaternion.AngleAxis(-Angle,Vector3.forward);
            key.transform.SetPositionAndRotation(plug.position,plug.rotation);
        }

        internal bool NearMouth()
        {
            var t=key.transform;
            return !Inserted && key.HandCount==1 &&
                Vector3.Dot(t.forward,plug.forward)>.55f &&
                Vector3.Dot(plug.position-t.position,plug.forward)>.012f &&
                (t.TransformPoint(0,0,.030f)-plug.position).sqrMagnitude<.044f*.044f;
        }

        // Aiming a tiny blade with a mouse needs some tolerance. Still require
        // the correct face, a reachable unobstructed barrel and a nearby key.
        internal bool Aimed(Transform eye,CharacterController body,RaycastHit[] hits)
        {
            var delta=plug.position-eye.position;
            if(Inserted || key.HandCount!=1 || delta.sqrMagnitude>2.08f*2.08f ||
                Vector3.Dot(plug.forward,delta)<.04f || Vector3.Dot(eye.forward,delta)<0 ||
                Vector3.Cross(eye.forward,delta).sqrMagnitude>.082f*.082f ||
                (key.transform.position-plug.position).sqrMagnitude>.55f*.55f ||
                // The plug is 11 mm proud of the slab; a flat blade may rest against it.
                Vector3.Dot(plug.position-key.transform.position,plug.forward)<-.014f) return false;
            var count=Physics.RaycastNonAlloc(eye.position,delta,hits,delta.magnitude,1,QueryTriggerInteraction.Ignore);
            if(count==hits.Length)return false;
            for(int i=0;i<count;i++)
                if(hits[i].collider!=body && !hits[i].transform.IsChildOf(pull))return false;
            return true;
        }

        internal void SetCue(MaterialPropertyBlock props,Label label)
        {
            props.SetTexture(Image,cues);
            props.SetVector(Crop,new Vector4(1,.1f,0,(9-(int)label)*.1f));
        }
    }
}
