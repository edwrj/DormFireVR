using UnityEngine;

namespace DormFire.VR
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(SphereCollider), typeof(Rigidbody))]
    public sealed class VRHand : MonoBehaviour
    {
        const int Architecture = 1 << 0; // Graybox solids use Default. Player and hands use Ignore Raycast.
        const float Clearance = 0.002f;
        const float MaxReach = 1.2f;

        public bool Blocked { get; private set; }

        SphereCollider probe;
        GameObject visual;
        bool hasPose;
        Vector3 lastSafe;

        void Awake()
        {
            probe = GetComponent<SphereCollider>();
            // Coarse palm sweep. The articulated hand resolves contact at the posed joints.
            probe.radius=.032f;
            probe.isTrigger = true;
            GetComponent<Rigidbody>().isKinematic = true;
            visual = transform.Find("Visual").gameObject;
            Hide();
        }

        void Hide()
        {
            probe.enabled = false;
            visual.SetActive(false);
            hasPose = false;
            Blocked = false;
        }

        // Called after locomotion. Cache world space so parent motion and snap turns also sweep.
        public void Follow(Vector3 source, Vector3 target, Quaternion rotation, bool tracked)
        {
            if (!tracked)
            {
                if (hasPose) Hide();
                return;
            }

            // Reacquire from the chest after tracking loss or when a snag is left far behind.
            // A sphere cast cannot reliably report a solid already overlapping its start.
            float radius = probe.radius;
            bool restart = !hasPose || (lastSafe - source).sqrMagnitude > MaxReach * MaxReach;
            // The torso can now walk through a partition. Recover on the new side
            // only when there is a clear reach from the chest to the controller.
            if(!restart && (target-lastSafe).sqrMagnitude>.25f*.25f &&
               !Physics.CheckCapsule(source,target,radius,Architecture,QueryTriggerInteraction.Ignore))
                restart=true;
            if (restart && Physics.CheckSphere(source, radius, Architecture, QueryTriggerInteraction.Ignore))
            {
                if(Physics.CheckSphere(target,radius,Architecture,QueryTriggerInteraction.Ignore))
                {
                    Hide();
                    return;
                }
                source=target;
            }

            Vector3 start = restart ? source : lastSafe;
            Vector3 position = Sweep(start, target, radius);
            if (Physics.CheckSphere(position, radius, Architecture, QueryTriggerInteraction.Ignore))
                position = start;

            Blocked = (target - position).sqrMagnitude > 0.000001f;
            lastSafe = position;
            transform.SetPositionAndRotation(position, rotation);
            if (!hasPose)
            {
                probe.enabled = true;
                visual.SetActive(true);
                hasPose = true;
            }
        }

        static Vector3 Sweep(Vector3 position, Vector3 target, float radius)
        {
            // One direct sweep and at most one tangent sweep. A second face stops the slide.
            for (int i = 0; i < 2; i++)
            {
                Vector3 delta = target - position;
                float distance = delta.magnitude;
                if (distance < 0.00001f) return position;
                Vector3 direction = delta / distance;
                if (!Physics.SphereCast(position, radius, direction, out RaycastHit hit,
                        distance, Architecture, QueryTriggerInteraction.Ignore))
                    return target;

                position += direction * Mathf.Max(0f, hit.distance - Clearance);
                target = position + Vector3.ProjectOnPlane(target - position, hit.normal);
            }
            return position;
        }
    }
}
