using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.InputSystem;

namespace DormFire.VR
{
    [RequireComponent(typeof(XROrigin), typeof(CharacterController))]
    public sealed class VRPlayer : MonoBehaviour
    {
        [System.Serializable]
        public class Controller
        {
            public Transform pose;
            public VRHand hand;
            public InputActionReference tracked;
            public InputActionReference axis;

            public bool Valid => tracked.action.IsPressed();
            public Vector2 Stick => Valid ? axis.action.ReadValue<Vector2>() : Vector2.zero;
            public void UpdateHand(Vector3 source, bool headValid)
            {
                hand.Follow(source, pose.position, pose.rotation, headValid && Valid);
            }
        }

        public InputActionReference headTracked;
        public Controller left, right;
        [SerializeField, Range(.3f, 2.5f)] float moveSpeed = 1.4f;
        [SerializeField, Range(15f, 45f)] float snapDegrees = 30f;
        CharacterController body;
        Transform head, floor;
        Vector3 previousHead;
        readonly RaycastHit[] ground = new RaycastHit[16];
        readonly System.Collections.Generic.Dictionary<Collider,bool> supports = new();
        bool trackedLastFrame, calibrated, oriented, turnReady;
        internal bool settingsOpen;
        internal bool flightActive;

        void Awake()
        {
            body = GetComponent<CharacterController>();
            // Retain the rig reference used by seating and streaming, but no solid torso.
            body.enabled = false;
            var origin = GetComponent<XROrigin>();
            head = origin.Camera.transform;
            floor = origin.CameraFloorOffsetObject.transform;
        }

        void LateUpdate()
        {
            // Is Tracked may change one update before TrackedPoseDriver applies its first pose.
            bool tracked = headTracked.action.IsPressed();
            bool valid = tracked && trackedLastFrame && !flightActive;
            trackedLastFrame = tracked;
            if (valid) Move();
            else
            {
                calibrated = false;
                turnReady = false;
            }

            var chest = transform.position + Vector3.up * Mathf.Max(.32f,(head.position.y-transform.position.y)*.69f);
            left.UpdateHand(chest, valid);
            right.UpdateHand(chest, valid);
        }

        void Move()
        {
            // Keep the capsule below the tracked head, including a nonzero room-scale start.
            // XROrigin owns the vertical offset for Floor / Device tracking.
            Vector3 planar = Vector3.ProjectOnPlane(head.localPosition, Vector3.up);
            Vector3 delta = calibrated ? planar - previousHead : Vector3.zero;
            if (!oriented)
            {
                var gaze = Vector3.ProjectOnPlane(head.localRotation * Vector3.forward, Vector3.up);
                if (gaze.sqrMagnitude > .01f)
                    transform.Rotate(0, -Vector3.SignedAngle(Vector3.forward, gaze, Vector3.up), 0);
                oriented = true;
            }
            calibrated = true;
            previousHead = planar;
            floor.localPosition = Vector3.up * floor.localPosition.y - planar;

            Vector2 turn = right.Stick;
            if (settingsOpen) turnReady = false;
            else if (Mathf.Abs(turn.x) < .3f) turnReady = true;
            if (turnReady && Mathf.Abs(turn.x) > .7f && Mathf.Abs(turn.x) > Mathf.Abs(turn.y))
            {
                transform.Rotate(0, Mathf.Sign(turn.x) * snapDegrees, 0);
                turnReady = false;
            }

            // XRI supplies an analog stick including its dead zone. Preserve its magnitude.
            Vector2 stick = settingsOpen ? Vector2.zero : Vector2.ClampMagnitude(left.Stick, 1);
            Vector3 forward = Vector3.ProjectOnPlane(head.forward, Vector3.up).normalized;
            Vector3 direction = forward * stick.y + Vector3.Cross(Vector3.up, forward) * stick.x;
            var travel = transform.TransformDirection(delta) + direction * (2f * moveSpeed * Time.deltaTime);
            if(travel.sqrMagnitude < 1e-10f) return;
            int steps = Mathf.Clamp(Mathf.CeilToInt(travel.magnitude/.11f),1,32);
            var feet = transform.position;
            for(int i=0;i<steps;i++)
            {
                var next=feet+travel/steps;
                if(!FloorAt(ref next)) break; // no walking into an unsupported drop
                feet=next;
            }
            transform.position=feet;
        }

        // The building uses named structural slabs and continuous ramps under the treads.
        // Only sample the current level. A wall, chair or bunk is never a new floor.
        bool FloorAt(ref Vector3 next)
        {
            int n=Physics.RaycastNonAlloc(next+Vector3.up*.18f,Vector3.down,ground,.39f,1,QueryTriggerInteraction.Ignore);
            float top=float.NegativeInfinity;
            for(int i=0;i<n;i++)
            {
                var hit=ground[i];
                if(hit.normal.y<.69f || hit.point.y<=top)continue;
                if(!supports.TryGetValue(hit.collider,out bool walkable))
                {
                    walkable=hit.collider.name is "Floor" or "Ground" or "Slab" or "Threshold" or "Corridor"
                        or "Wet floor" or "Landing" or "Half landing" or "Underflight" or "Link floor"
                        or "Hall" or "Ramp" or "Bridge" or "Corner"
                        or "Exit threshold" or "Porch deck" or "Porch ramp" or "Approach";
                    // Only the imported ground layer supports walking. Exclude buildings and props.
                    if (!walkable && hit.collider is MeshCollider)
                    {
                        var group = hit.collider.transform.parent;
                        walkable = group && group.name == "00 Ground" && group.parent &&
                                   group.parent.name == "NingboTech" && !hit.collider.name.StartsWith("Water ");
                    }
                    supports[hit.collider]=walkable;
                }
                if(walkable)top=hit.point.y;
            }
            if(float.IsNegativeInfinity(top))return false;
            next.y=top;
            return true;
        }
    }
}
