#if UNITY_EDITOR
using System.Collections;
using System.IO;
using DormFire.Desktop;
using DormFire.VR;
using Unity.XR.CoreUtils;
using Unity.XR.PXR;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation;

[DefaultExecutionOrder(-900)]
public class VRCheck : MonoBehaviour
{
    XRSimulatedHMD hmd;
    XRSimulatedController l, r;
    VRPlayer p;
    CharacterController body;
    Camera cam;
    Transform offset;
    float gl,gr,twist;
    Vector3 head=new(.11f,1.62f,.08f);
    Vector3 left,right;
    Quaternion gaze=Quaternion.identity;
    bool leftValid=true, rightValid=true, headValid=true;
    int failed;
    Vector3 P=>p.transform.position;
    VRHand L=>p.left.hand;
    VRHand R=>p.right.hand;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Setup()
    {
        if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-vrCheck")<0) return;
        Time.captureFramerate=60;
        var spawn=FindFirstObjectByType<VRSpawn>(FindObjectsInactive.Include);
        spawn.simulateInEditor=true;
        Debug.Log("VR setup");
    }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Run()
    {
        if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-vrCheck")<0) return;
        Debug.Log("VR running");
        new GameObject("Simulator").AddComponent<VRCheck>();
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
        InputSystem.Update();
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
            grip=device==l?gl:gr,deviceRotation=Quaternion.Euler(0,0,device==l?0:twist)});
    }
    void Check(bool ok,string label)
    {
        if(!ok) failed++;
        Debug.Log($"VR {(ok?"PASS":"FAIL")} {label} body={P:F3} hands={L.transform.position:F3}/{R.transform.position:F3}");
    }
    void Shot(string name)
    {
        var rt=RenderTexture.GetTemporary(1280,720,24);
        var prev=RenderTexture.active;
        cam.targetTexture=rt;
        cam.Render();
        RenderTexture.active=rt;
        var tex=new Texture2D(1280,720,TextureFormat.RGB24,false);
        tex.ReadPixels(new Rect(0,0,1280,720),0,0);
        tex.Apply();
        File.WriteAllBytes(name+".png",tex.EncodeToPNG());
        Destroy(tex);
        cam.targetTexture=null;
        RenderTexture.active=prev;
        RenderTexture.ReleaseTemporary(rt);
    }
    IEnumerator Wait(int n=3)
    {
        while(n-->0) yield return null;
    }
    Vector3 Local(float x,float y,float z)=>offset.InverseTransformPoint(new Vector3(x,y,z));
    void Place(float x,float z)
    {
        body.enabled=false;
        p.transform.SetPositionAndRotation(new Vector3(x,0,z),Quaternion.Euler(0,180,0));
        body.enabled=true;
        Physics.SyncTransforms();
        Rest();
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
        Place(-.12f,.72f);
        head.y=1.32f;
        gaze=Quaternion.Euler(32,-6,0);
        left=Local(.17f,1.03f,.34f);
        right=Local(-.052f,.943f,.228f);
        yield return Wait(18);
        Shot("Near");
        gr=1;yield return Wait(15);
        Shot("Hold");
        right.z-=.08f;
        yield return Wait(10);
        Check(Quaternion.Angle(rig.door.rotation,Quaternion.identity)<.01f,"locked");
        twist=24; yield return Wait(14);
        Check(Quaternion.Angle(rig.knob.localRotation,Quaternion.identity)>30,"twist");
        Shot("Unlock");
        for(int k=0;k<20;k++){right.z-=.0121f;yield return null;}
        yield return Wait(24);
        gaze=Quaternion.Euler(45,-3,0);yield return Wait(4);
        Shot("Open");
        float angle=Quaternion.Angle(rig.door.rotation,Quaternion.identity);
        Check(angle>16 && angle<22,"pull "+angle);
        gr=0; twist=0; yield return Wait(18);
        Check(Quaternion.Angle(rig.knob.localRotation,Quaternion.identity)<1 && Mathf.Abs(Quaternion.Angle(rig.door.rotation,Quaternion.identity)-angle)<.1f,"released");
        left=Local(-.09f,.943f,.54f);
        right=Local(-.3f,1,.61f);yield return Wait(15);
        gl=1;yield return Wait(12); Shot("Left");
        for(int k=0;k<25;k++){left.z+=.0116f;yield return null;} yield return Wait(22);
        Check(Quaternion.Angle(rig.door.rotation,Quaternion.identity)<.5f,"left regrab and close");
        gl=0; yield return Wait(15);
        // Same target, two grips. Only the first can turn the lock.
        gaze=Quaternion.Euler(32,-6,0);Place(-.085f,.51f); right=Local(-.05f,.943f,.202f);left=Local(-.08f,.94f,.2f);
        yield return Wait(14);
        gl=1; yield return Wait(10); gr=1; twist=30; yield return Wait(12);
        Check(Quaternion.Angle(rig.knob.localRotation,Quaternion.identity)<.5f,"exclusive");
        gl=0;gr=0;twist=0;yield return Wait(14);
        gr=1;yield return Wait(10); twist=-27;yield return Wait(12);
        var fixedBody=P;
        for(int k=0;k<23;k++){right.z-=.01f;yield return null;}
        yield return Wait(6);
        angle=Quaternion.Angle(rig.door.rotation,Quaternion.identity);
        Check(angle>5 && angle<15 && Vector3.Distance(fixedBody,P)<.002f,"body stop "+angle);
        rightValid=false;yield return Wait(15);
        Check(!R.GetComponent<SphereCollider>().enabled && Quaternion.Angle(rig.knob.localRotation,Quaternion.identity)<.1f,"lost tracking");
        rightValid=true;gr=0;twist=0;
        Place(-.47f,4.68f); p.transform.rotation=Quaternion.Euler(0,-90,0);
        gaze=Quaternion.Euler(36,0,0);
        head.y=1.244f;
        right=Local(-1.03f,.71f,4.86f); left=Local(-1.296f,.91f,4.37f);
        yield return Wait(28);
        Shot("Study");
        float shut=rig.drawer.position.x;
        gr=1; yield return Wait(10);
        for(int k=0;k<33;k++){right.z-=.011f; yield return null;}
        yield return Wait(8);
        Check(rig.drawer.position.x-shut>.345f,"drawer open "+rig.drawer.position.x);
        Shot("Slide");
        gl=1; yield return Wait(14);
        Check(rig.journal.position.y>.805f,"lift "+rig.journal.position);
        for(int k=0;k<32;k++){left.z-=.013f; left.x+=.015f; left.y+=.001f;yield return null;}
        yield return Wait(12);
        gaze=Quaternion.Euler(41,0,0);yield return Wait(3);
        Shot("Both");
        gl=0;yield return Wait(38);
        Check(rig.journal.position.y<.66f,"insert "+rig.journal.position);
        Shot("Stored");
        for(int k=0;k<35;k++){right.z+=.011f;yield return null;}
        yield return Wait(12);
        Check(rig.journal.position.x< -1.34f && Mathf.Abs(rig.drawer.position.x-shut)<.002f,"stored shut");
        for(int k=0;k<36;k++){right.z-=.011f;yield return null;}
        yield return Wait(12);
        Check(rig.journal.position.x> -1.07f && rig.journal.position.y<.66f,"stored re-open");
        gr=0; right=Local(-.71f,.93f,5.1f);left=Local(-.94f,.781f,4.86f);yield return Wait(18);
        Shot("Retrieve");
        gl=1; yield return Wait(16);
        Check(rig.journal.position.y>.78f,"retrieve");
        for(int k=0;k<35;k++){left.z+=.01f; left.x-=.014f; left.y+=.005f;yield return null;}
        yield return Wait(5);
        gl=0;yield return Wait(38);
        Check(Vector3.Distance(rig.journal.position,new(-1.367f,.775f,4.37f))<.005f,"desk return "+rig.journal.position);

        // Interrupt a pull and keep squeezing through focus recovery.
        right=Local(-.743f,.706f,4.862f);
        yield return Wait(15);
        gr=1;yield return Wait(8);
        for(int k=0;k<12;k++){right.z+=.012f;yield return null;}
        var partial=rig.drawer.position;
        Check(partial.x>shut+.1f && partial.x<shut+.32f,"partial slide");
        rig.SendMessage("OnApplicationFocus",false);
        right.z+=.09f;
        yield return Wait(8);
        rig.SendMessage("OnApplicationFocus",true);
        yield return Wait(8);
        right.z-=.08f;
        yield return Wait(8);
        Check(rig.drawer.position==partial,"focus loss requires fresh press");
        gr=0; yield return Wait(6);
        right=offset.InverseTransformPoint(partial+new Vector3(.109f,.026f,0));
        yield return Wait(12);
        gr=1;yield return Wait(8);
        right=Local(-.48f,1.14f,4.55f);
        yield return Wait(8);
        right=offset.InverseTransformPoint(partial+new Vector3(.179f,.026f,0));
        yield return Wait(8);
        Check(rig.drawer.position==partial,"overreach releases");
        gr=0; yield return Wait(8);
        right=offset.InverseTransformPoint(partial+new Vector3(.105f,.026f,0));
        yield return Wait(9); gr=1; yield return Wait(9);
        for(int k=0;k<23;k++){right.z+=.012f;yield return null;}
        yield return Wait(6);
        Check(Mathf.Abs(rig.drawer.position.x-shut)<.002f,"fresh regrab");
        gr=0; yield return Wait(8);
        right=Local(shut-.12f,.678f,4.862f);
        yield return Wait(10);
        Check(R.Blocked && R.transform.position.x>shut+.074f && p.right.pose.position.x<shut,"hand blocked by front");

        Debug.Log("VR END failures="+failed);
        UnityEditor.EditorApplication.Exit(failed);
    }
}
#endif
