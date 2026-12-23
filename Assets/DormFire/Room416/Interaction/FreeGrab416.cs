using UnityEngine;

namespace DormFire.Room416
{
    // A grab never takes a body out of the solver. One component per independently
    // movable prop; geometry, weight and compound colliders are ordinary scene data.
    [DisallowMultipleComponent, RequireComponent(typeof(Rigidbody))]
    public sealed class FreeGrab416 : MonoBehaviour
    {
        // Optional working grip. Keep the prop dynamic and the ordinary grab frame intact.
        internal enum UsePose { None, Pinch }
        [SerializeField] UsePose usePose;
        [SerializeField] Vector3 usePoint, useOffset;
        internal bool HasUse => usePose!=UsePose.None;
        internal Vector3 WorkingPoint => transform.TransformPoint(usePoint);
        internal void SetPinch(Vector3 local,Vector3 controllerOffset)
        {
            usePose=UsePose.Pinch;
            usePoint=local;
            useOffset=controllerOffset;
        }

        internal sealed class Hand
        {
            internal float use;
            public Vector3 position, localPoint;
            public Quaternion rotation;
            Vector3 offset;
            Quaternion relative;

            public Vector3 Anchor => position + rotation * offset;
            public Quaternion Desired => rotation * relative;

            // Preserve both the original surface point and the current wrist pose.
            // Rebase when ownership changes, not while pressed against an obstacle.
            public void Rebase(Transform prop)
            {
                use=0;
                var inverse = Quaternion.Inverse(rotation);
                offset = inverse * (prop.TransformPoint(localPoint) - position);
                relative = inverse * prop.rotation;
            }
        }

        public Rigidbody Body { get; private set; }
        public int HandCount => second != null ? 2 : first != null ? 1 : 0;
        public bool Held => first != null;
        public Vector3 GripPoint(int index) => Point(index == 0 ? first : second);
        internal Vector3 Point(Hand hand) => hand == null ? transform.position : transform.TransformPoint(hand.localPoint);

        Hand first, second;
        Collider[] shapes;
        internal Collider[] Shapes => shapes;
        internal int VisualIndex { get; set; }
        float reach2;
        internal bool WithinReach(Vector3 p) => (Body.position-p).sqrMagnitude <= reach2;
        Vector3 velocity, spin, previous;
        bool sampled;
        const float MaxSpeed = 6.0f, MaxSpin = 18f;
        internal Renderer Surface { get; private set; }
        internal bool InDrawer { get; set; }

        void Awake()
        {
            Body = GetComponent<Rigidbody>();
            Surface = GetComponent<Renderer>();
            shapes = GetComponentsInChildren<Collider>();
            Body.maxAngularVelocity = MaxSpin;
            Body.maxDepenetrationVelocity = 2.5f;
            Body.solverIterations = 12;
            Body.solverVelocityIterations = 4;
            foreach (var c in shapes)
            {
                // Keep the swept VR hand on the architecture layer. These bodies are
                // still solid; grab rays explicitly include Ignore Raycast.
                c.gameObject.layer = LayerMask.NameToLayer("Ignore Raycast");
                c.contactOffset = .0015f;
                // Conservative sphere bound, including off-axis children.
                var bounds=c.bounds;
                float range=.17f+(bounds.center-Body.position).magnitude+bounds.extents.magnitude;
                reach2=Mathf.Max(reach2,range*range);
            }
        }

        internal void IgnorePlayer(CharacterController player)
        {
            if(!player.enabled)return;
            foreach (var c in shapes) Physics.IgnoreCollision(player,c);
        }

        internal Bounds Bounds
        {
            get
            {
                var bounds = shapes[0].bounds;
                for (int i=1;i<shapes.Length;i++) bounds.Encapsulate(shapes[i].bounds);
                return bounds;
            }
        }

        // A compact footprint for the room shader. Follow the actual collider
        // orientation when flat; a soft bounds footprint works during a tumble.
        internal bool Footprint(out Vector4 basePoint, out Vector4 axes)
        {
            basePoint = axes = Vector4.zero;
            if (!shapes[0].enabled || !gameObject.activeInHierarchy) return false;
            var b = Bounds;
            var half = b.extents;
            var right = Vector3.right;
            float round = .68f;
            if (shapes.Length == 1 && shapes[0] is BoxCollider box &&
                Mathf.Abs(box.transform.up.y) > .985f)
            {
                half = Vector3.Scale(box.size,box.transform.lossyScale)*.5f;
                right = box.transform.right;
                round = .22f;
            }
            basePoint = new Vector4(b.center.x,b.min.y,b.center.z,round*Mathf.Min(half.x,half.z));
            axes = new Vector4(right.x,right.z,half.x,half.z);
            return true;
        }

        internal Vector3 Closest(Vector3 from)
        {
            Vector3 closest = default;
            float best = float.PositiveInfinity;
            foreach (var shape in shapes)
            {
                Vector3 point = shape.ClosestPoint(from);
                // ClosestPoint returns the input when inside. Ray back from outside
                // to get a real point even if the user has reached through a cover.
                if ((point-from).sqrMagnitude < .000001f)
                {
                    var b = shape.bounds;
                    var normal = from - b.center;
                    if (normal.sqrMagnitude < .000001f) normal = Vector3.up;
                    normal.Normalize();
                    float distance = b.size.magnitude + .002f;
                    if (shape.Raycast(new Ray(from+normal*distance,-normal),out var hit,distance+.001f))
                        point = hit.point;
                }
                float d = (point-from).sqrMagnitude;
                if (d < best) { closest = point; best = d; }
            }
            return closest;
        }

        internal void Grab(Hand hand, Vector3 point)
        {
            hand.localPoint = transform.InverseTransformPoint(point);
            if (first == null)
            {
                first = hand;
                Body.useGravity = false;
                Body.WakeUp();
                velocity = spin = Vector3.zero;
                sampled = false;
            }
            else
            {
                first.Rebase(transform);
                second = hand;
            }
            hand.Rebase(transform);
        }

        internal void Release(Hand hand, bool cancel, Vector3 launch)
        {
            if (first == hand) first = second;
            else if (second != hand) return;
            second = null;
            if (first != null)
            {
                first.Rebase(transform);
                return;
            }
            Body.useGravity = true;
            // Velocity is sampled from actual solver displacement, not from an
            // unreachable controller position behind a wall or a tracking jump.
            Body.linearVelocity = cancel ? Vector3.zero : launch.sqrMagnitude > 0 ? launch :
                velocity.sqrMagnitude < .012f ? Vector3.zero : Vector3.ClampMagnitude(velocity,MaxSpeed);
            Body.angularVelocity = cancel || spin.sqrMagnitude < .09f ? Vector3.zero :
                Vector3.ClampMagnitude(spin,MaxSpin);
            Body.WakeUp();
        }

        void FixedUpdate()
        {
            if (!Held) return;
            float dt = Time.fixedDeltaTime;
            Vector3 com = Body.worldCenterOfMass;
            if (sampled)
            {
                float a = 1-Mathf.Exp(-32*dt);
                velocity = Vector3.Lerp(velocity,(com-previous)/dt,a);
                spin = Vector3.Lerp(spin,Body.angularVelocity,a);
            }
            previous = com;
            sampled = true;

            Vector3 anchor = first.Anchor;
            Vector3 local = first.localPoint;
            Quaternion rotation = first.Desired;
            if(second==null && HasUse && first.use>0)
            {
                float blend=Mathf.SmoothStep(0,1,first.use);
                anchor=Vector3.Lerp(anchor,first.position+first.rotation*useOffset,blend);
                local=Vector3.Lerp(local,usePoint,blend);
                rotation=Quaternion.Slerp(rotation,first.rotation,blend);
            }
            if (second != null)
            {
                // Midpoint controls translation. Aim the segment between the two
                // original contacts; the mean wrist rotation supplies its twist.
                rotation = Quaternion.Slerp(rotation,second.Desired,.5f);
                var segment = rotation * Vector3.Scale(second.localPoint-local,transform.lossyScale);
                var goal = second.Anchor-anchor;
                if (segment.sqrMagnitude > .0004f && goal.sqrMagnitude > .0004f)
                    rotation = Quaternion.FromToRotation(segment,goal)*rotation;
                anchor = (anchor+second.Anchor)*.5f;
                local = (local+second.localPoint)*.5f;
            }
            var target = anchor + rotation * Vector3.Scale(Body.centerOfMass-local,transform.lossyScale);
            float response = (1-Mathf.Exp(-56*dt))/dt;
            Body.linearVelocity = Vector3.ClampMagnitude((target-com)*response, MaxSpeed);
            var q = rotation * Quaternion.Inverse(Body.rotation);
            q.ToAngleAxis(out float degrees,out Vector3 axis);
            if (degrees > 180) degrees -= 360;
            Body.angularVelocity = Mathf.Abs(degrees)<.01f ? Vector3.zero :
                Vector3.ClampMagnitude(axis*(degrees*Mathf.Deg2Rad*response),MaxSpin);
        }
    }
}

