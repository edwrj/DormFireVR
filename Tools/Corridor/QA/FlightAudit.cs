#if UNITY_EDITOR
using System;
using System.Linq;
using DormFire.Room416;
using DormFire.VR;
using UnityEngine;
using Unity.XR.CoreUtils;
using Object=UnityEngine.Object;

// Additional passive Play Mode checks. Lives outside Assets/DormFire and the built players.
public sealed class FlightAudit : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot() {
        if(Environment.GetCommandLineArgs().Contains("-suiteVrCheck"))
            new GameObject("FlightAudit").AddComponent<FlightAudit>();
    }
    bool started, flying, cruise;
    int count, failures;
    Vector3 launch;
    float peak;
    void Test(bool pass,string what) {
        count++;
        if(!pass) failures++;
        Debug.Log("FPVAUDIT "+(pass?"PASS ":"FAIL ")+what);
    }
    void LateUpdate() {
        if(Time.frameCount<12)return;
        var player=Object.FindFirstObjectByType<VRPlayer>();
        if(!player)return;
        var cam=player.GetComponent<XROrigin>().Camera;
        var display=Object.FindFirstObjectByType<Display416>();
        if(!display)return;
        if(!started) {
            started=true;
            Test(!display.Flying,"walk on boot");
            var test=new Flight416(cam,player,null);
            var panels=Object.FindObjectsByType<BoxCollider>(FindObjectsSortMode.None).Where(c=>c.name=="Link glass").ToArray();
            Test(panels.Length==4,"four bridge windows");
            foreach(var pane in panels) {
                foreach(int side in new[]{1,-1}) {
                    var dir=side*pane.transform.right;
                    var p=pane.bounds.center-dir*.4f;
                    var v=dir*24;
                    float stop=test.Sweep(ref p,ref v,.05f);
                    float remaining=Vector3.Dot(pane.bounds.center-p,dir);
                    float gap=remaining-pane.bounds.extents.x;
                    Test(stop>23.99f && v.sqrMagnitude<.0001f && gap>=.055f && gap<.058f,$"real glass {pane.bounds.center:F2} side={side} surfaceGap={gap:F4}");
                }
            }
            var box=new GameObject("Oblique test").AddComponent<BoxCollider>();
            box.transform.SetPositionAndRotation(new Vector3(0,400,0),Quaternion.Euler(0,37,0));
            box.size=new Vector3(6,6,.002f);
            Physics.SyncTransforms();
            foreach(int degrees in new[]{0,15,30,45,60,75,85}) {
                float theta=degrees*Mathf.Deg2Rad;
                var f=box.transform.forward;
                var t=box.transform.right;
                var p=box.transform.position-f*.06f;
                var v=24*(Mathf.Cos(theta)*f+Mathf.Sin(theta)*t);
                float impulse=test.Sweep(ref p,ref v,.05f);
                Test(Mathf.Abs(impulse-24*Mathf.Cos(theta))<.001f && Vector3.Distance(v,t*24*Mathf.Sin(theta))<.001f && Vector3.Dot(p-box.transform.position,f)<0,
                     $"24m/s incident={degrees}deg normalLoss={impulse:F3} tangent={v.magnitude:F3}");
            }
            Destroy(box.gameObject);
        }
        if(display.Flying) {
            if(!flying){flying=true;launch=cam.transform.position;}
            if(!display.Open && !cruise) {
                cruise=true;
                Test(!player.left.hand.transform.Find("Visual").gameObject.activeInHierarchy &&
                     !player.right.hand.transform.Find("Visual").gameObject.activeInHierarchy,"both hand visuals hidden");
                Test(cam.enabled && cam.nearClipPlane<.01f && cam.transform.GetComponentsInChildren<Renderer>().All(r=>!r.enabled || r.name=="Display settings"),"tracked camera, HUD only");
            }
            peak=Mathf.Max(peak,cam.transform.position.y-launch.y);
        } else if(flying) {
            Test(peak>1.15f && peak<1.75f,$"peak rise={peak:F3}m");
            Debug.Log($"FPVAUDIT END checks={count} failures={failures}");
            enabled=false;
        }
    }
}
#endif
