using UnityEngine;

namespace DormFire.Room416
{
    // Reuse a single set of contact patches as the leased room changes address.
    // All four transforms are in the original room frame, including in reversed rooms.
    [DefaultExecutionOrder(300)]
    public sealed class ChairShadows606 : MonoBehaviour
    {
        [SerializeField] Transform[] chairs;
        readonly Vector4[] anchors = new Vector4[4];
        readonly float[] elevation = new float[4];
        static readonly int Chairs = Shader.PropertyToID("_Seats606");
        static readonly int Lifts = Shader.PropertyToID("_SeatLift606");
        void LateUpdate()
        {
            if (!chairs[0].gameObject.activeInHierarchy) return;
            for (int i=0;i<4;i++)
            {
                var tr=chairs[i];
                int sign=i<2?-1:1;
                Vector3 p=transform.InverseTransformPoint(tr.TransformPoint(new Vector3(-sign*.044f,0,0)));
                Vector3 v=transform.InverseTransformDirection(tr.right);
                anchors[i]=new Vector4(p.x,p.z,v.x,v.z);
                elevation[i]=p.y;
            }
            Shader.SetGlobalVectorArray(Chairs,anchors);
            Shader.SetGlobalVector(Lifts,new Vector4(elevation[0],elevation[1],elevation[2],elevation[3]));
        }
    }
}
