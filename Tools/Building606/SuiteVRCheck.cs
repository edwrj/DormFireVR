#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Linq;
using DormFire.Room416;
using DormFire.Desktop;
using DormFire.VR;
using Unity.XR.CoreUtils;
using Unity.XR.PXR;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation;

[DefaultExecutionOrder(-900)]
public class SuiteVRCheck : MonoBehaviour
{
    XRSimulatedHMD hmd;
    XRSimulatedController l, r;
    VRPlayer p;
    CharacterController body;
    Camera cam;
    Transform offset;
    float gl,gr,twist,leftTwist,trigger;
    Vector3 head=new(.11f,1.62f,.08f);
    Vector3 left,right;
    Quaternion gaze=Quaternion.identity;
    bool leftValid=true, rightValid=true, headValid=true;
    Vector2 stick;
    int failed;
    Vector3 P=>p.transform.position;
    VRHand L=>p.left.hand;
    VRHand R=>p.right.hand;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Setup()
    {
        if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-suiteVrCheck")<0) return;
        Time.captureFramerate=60;
        var spawn=FindFirstObjectByType<VRSpawn>(FindObjectsInactive.Include);
        spawn.simulateInEditor=true;
        Debug.Log("VR setup");
    }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Run()
    {
        if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-suiteVrCheck")<0) return;
        Debug.Log("VR running");
        new GameObject("Simulator").AddComponent<SuiteVRCheck>();
    }

    void Awake()
    {
        Debug.Log("VR Awake");
        InputSystem.settings=Instantiate(InputSystem.settings);
        InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
        InputSystem.settings.updateMode=InputSettings.UpdateMode.ProcessEventsManually;
        InputSystem.RegisterLayout<XRSimulatedHMD>();
        InputSystem.RegisterLayout<XRSimulatedController>();
        hmd=InputSystem.AddDevice<XRSimulatedHMD>();
        l=InputSystem.AddDevice<XRSimulatedController>();
        r=InputSystem.AddDevice<XRSimulatedController>();
        InputSystem.SetDeviceUsage(l,CommonUsages.LeftHand);
        InputSystem.SetDeviceUsage(r,CommonUsages.RightHand);
        Rest();
    }

    void Rest()
    {
        left=head+new Vector3(-.19f,-.24f,.44f);
        right=head+new Vector3(.19f,-.24f,.44f);
    }
    void Update()
    {
        if(Time.frameCount>3500){Debug.LogError("SUITEVR TIMEOUT");UnityEditor.EditorApplication.Exit(92);return;} InputSystem.Update();
        InputState.Change(hmd,new XRSimulatedHMDState{
            isTracked=headValid,trackingState=headValid?3:0,centerEyePosition=head,devicePosition=head,
            centerEyeRotation=gaze,deviceRotation=gaze});
        Send(l,left,leftValid);
        Send(r,right,rightValid);
    }
    void Send(XRSimulatedController device,Vector3 pos,bool valid)
    {
        InputState.Change(device,new XRSimulatedControllerState{
            isTracked=valid,trackingState=valid?3:0,devicePosition=pos,
            primary2DAxis=device==l?stick:Vector2.zero,trigger=device==l?0:trigger,grip=device==l?gl:gr,deviceRotation=Quaternion.Euler(0,0,device==l?leftTwist:twist)});
    }
    void Check(bool ok,string label)
    {
        if(!ok) failed++;
        Debug.Log($"SUITEVR {(ok?"PASS":"FAIL")} {label} body={P:F3} hands={L.transform.position:F3}/{R.transform.position:F3}");
    }
    void Shot(string name)
    {
        var dest=System.Environment.GetEnvironmentVariable("ROOM416_SHOTS");
        if(string.IsNullOrEmpty(dest))return;
        Directory.CreateDirectory(dest);
        var rt=RenderTexture.GetTemporary(1280,720,24);
        var prev=RenderTexture.active;
        cam.targetTexture=rt;
        cam.Render();
        RenderTexture.active=rt;
        var tex=new Texture2D(1280,720,TextureFormat.RGB24,false);
        tex.ReadPixels(new Rect(0,0,1280,720),0,0);
        tex.Apply();
        File.WriteAllBytes(Path.Combine(dest,name+".png"),tex.EncodeToPNG());
        Destroy(tex);
        cam.targetTexture=null;
        RenderTexture.active=prev;
        RenderTexture.ReleaseTemporary(rt);
    }
    IEnumerator Wait(int n=3)
    {
        while(n-->0) yield return null;
    }
    IEnumerator Start()
    {
        Debug.Log("VR Start");
        yield return null;
        p=FindFirstObjectByType<VRPlayer>();
        if(!p){Debug.LogError("VR missing");UnityEditor.EditorApplication.Exit(90);yield break;}
        body=p.GetComponent<CharacterController>();
        cam=p.GetComponent<XROrigin>().Camera;
        offset=cam.transform.parent;
        yield return Wait(8);
        Debug.Log($"VR hmd={hmd.isTracked.ReadValue()} center={hmd.centerEyePosition.ReadValue()} enabled={p.headTracked.action.enabled} count={p.headTracked.action.controls.Count} pressed={p.headTracked.action.IsPressed()} left={l.isTracked.ReadValue()} axis={p.left.axis.action.controls.Count} pose={p.left.pose.localPosition}");
        Debug.Log($"VR {Application.unityVersion} play={Application.isPlaying} camera={cam.transform.position:F3} mode={p.GetComponent<XROrigin>().RequestedTrackingOriginMode}");
        var rig=FindFirstObjectByType<DormFire.Room416.Interaction416>();
        rig.SendMessage("OnApplicationFocus",true);
        rig.SendMessage("OnApplicationPause",false);
        Check(p.left.Valid && p.right.Valid && L.GetComponentsInChildren<SkinnedMeshRenderer>().Length==1 && R.GetComponentsInChildren<SkinnedMeshRenderer>().Length==1,"both skins");

        var room=rig.transform.position;
        IEnumerator Walk(float x,float z)
        {
            Vector3 goal=room+new Vector3(x,0,z);
            for(int j=0;j<170;j++)
            {
                var d=goal-P;
                if(d.magnitude<.04f)break;
                stick=new Vector2(-d.x,-d.z).normalized;
                yield return null;
            }
            stick=Vector2.zero; yield return Wait(6);
            Check(Vector3.Distance(P,goal)<.09f,"walk "+goal);
        }
        Check(Vector3.Distance(P,room+new Vector3(.08f,0,1.22f))<.03f,"spawn at 606");
        head.y=1.39f;gaze=Quaternion.Euler(26,0,0);
        yield return Walk(.35f,.69f);
        var hinge=rig.door.position;
        Vector3 Aim(float degrees)=>offset.InverseTransformPoint(hinge+Quaternion.Euler(0,-degrees,0)*new Vector3(.926f,.943f,.154f));
        right=Aim(0); yield return Wait(20);
        gr=1;yield return Wait(12);
        twist=27;yield return Wait(12);
        Check(Quaternion.Angle(rig.knob.localRotation,Quaternion.identity)>30,"unlock");
        for(int j=0;j<=85;j++){right=Aim(j);yield return null;}
        yield return Wait(10);
        Check(Quaternion.Angle(rig.door.rotation,Quaternion.identity)>80,"pull into room");
        gr=0;twist=0;gaze=Quaternion.identity;Rest();yield return Wait(16);
        yield return Walk(.01f,1.45f);
        yield return Walk(-.47f,1.45f);
        yield return Walk(-.47f,-1.38f);
        Check(P.z<1.49f,"enter sixth-floor gallery");
        var entry=rig.door.GetComponent<ExteriorLock606>();
        var key=entry.key;
        float Open()=>Quaternion.Angle(rig.door.rotation,Quaternion.identity);
        Vector3 PullAt(float deg)=>offset.InverseTransformPoint(hinge+Quaternion.Euler(0,-deg,0)*new Vector3(.903f,1.048f,-.134f));
        Vector3 KeyAt(float back=.081f)=>offset.InverseTransformPoint(entry.plug.position-rig.door.forward*back);
        bool InLock()=>entry.Inserted && !key.Held && key.Body.isKinematic &&
            Vector3.Distance(key.transform.position,entry.plug.position)<.0002f;
        yield return Walk(-.434f,-.10f);
        gaze=Quaternion.Euler(31,180,0);
        right=PullAt(Open()); yield return Wait(9);
        gr=1; yield return Wait(9);
        for(int i=85;i>=0;i--)
        {
            stick=i>63?new Vector2(0,-.68f):Vector2.zero;
            right=PullAt(i);yield return null;
        }
        yield return Wait(10);gr=0;yield return Wait(10);
        Check(Open()<.1f && InLock(),"close with outside pull, key follows: "+Open());
        gaze=Quaternion.identity;Rest();
        yield return Walk(-.12f,-.575f);
        gaze=Quaternion.Euler(35,180,0);
        right=KeyAt();yield return Wait(11);gr=1;yield return Wait(10);
        twist=-94;yield return Wait(16);
        Check(entry.Angle==0 && Open()<.1f,"counterclockwise does not unlock");
        twist=69;yield return Wait(20);
        Check(entry.Angle>65 && entry.Angle<72 && Open()<.1f,"partial rotation "+entry.Angle);
        gr=0;twist=0;yield return Wait(20);
        Check(entry.Angle==0 && InLock() && Open()<.1f,"partial rotation springs back");
        right=KeyAt();yield return Wait(7);gr=1;yield return Wait(7);
        twist=48;yield return Wait(5);rightValid=false;yield return Wait(18);
        Check(entry.Angle==0 && InLock() && Open()<.1f,"tracking loss releases a partial turn");
        gr=0;twist=0;rightValid=true;yield return Wait(12);
        gr=1;yield return Wait(7);
        for(int j=0;j<26;j++){right=KeyAt(.081f+.007f*j);yield return null;}
        yield return Wait(6);
        Check(!entry.Inserted && key.Held && key.HandCount==1 && !key.Body.isKinematic && key.Body.detectCollisions,
            "physical extraction to right hand "+key.transform.position.ToString("F3"));
        left=offset.InverseTransformPoint(key.transform.position+new Vector3(-.03f,.01f,-.02f));yield return Wait(11);
        gl=1;yield return Wait(10);
        Check(key.HandCount==2,"two normal key contacts");
        gr=0;yield return Wait(8);
        Check(key.HandCount==1 && !entry.Inserted && key.Held,"right to left handoff");
        right=head+new Vector3(.24f,-.26f,.34f); yield return Wait(5);
        // Only the simulated controller moves; no edits to the prop or the lock.
        var destination=entry.plug.position-rig.door.forward*.037f;
        for(int j=0;j<30;j++)
        {
            left+=offset.InverseTransformVector(Vector3.ClampMagnitude(destination-key.transform.position,.007f)*.64f);
            yield return null;
        }
        yield return Wait(6);
        Debug.Log($"SUITEVR slot key={key.transform.position:F3} target={destination:F3} forward={key.transform.forward:F3}");
        gl=0;yield return Wait(10);
        Check(InLock() && entry.Angle<.1f && Open()<.1f,"left hand releases blade into socket");
        Rest();yield return Wait(8);
        left=KeyAt();yield return Wait(11);gl=1;yield return Wait(9);
        for(int j=0;j<=90;j+=3){leftTwist=j;yield return null;}
        yield return Wait(15);
        Check(InLock() && entry.Angle>89.99f && rig.door.InverseTransformDirection(key.transform.up).x>.999f &&
            Mathf.Abs(Open()-10)<.1f,"clockwise 90 from left wrist opens the door: "+entry.Angle+" / "+Open());
        Shot("XR-Key");
        gl=0;leftTwist=0;yield return Wait(20);
        Check(InLock() && entry.Angle==0 && Open()>9.9f,"barrel springs back without reclosing");
        Rest();gaze=Quaternion.identity;yield return Wait(8);
        yield return Walk(-.46f,-.31f);
        right=PullAt(Open());yield return Wait(10);gr=1;yield return Wait(10);
        for(int j=10;j<=87;j++){right=PullAt(j);yield return null;}
        yield return Wait(10);
        Check(Open()>82 && InLock(),"push by fixed pull: "+Open());
        gr=0;Rest();yield return Wait(10);
        yield return Walk(-.47f,1.32f);
        Debug.Log("SUITEVR END failures="+failed);
        UnityEditor.EditorApplication.Exit(failed);
    }
}
#endif
