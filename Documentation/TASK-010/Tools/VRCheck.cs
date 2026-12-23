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
    Vector2 move,turn;
    Vector3 head=new(.11f,1.62f,.08f);
    Vector3 left,right;
    Quaternion gaze=Quaternion.identity;
    bool leftValid=true, rightValid=true, headValid=true;
    int failed,frames,overlaps,air;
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
        Send(l,left,move,leftValid,-20);
        Send(r,right,turn,rightValid,20);
    }
    void Send(XRSimulatedController device,Vector3 pos,Vector2 axis,bool valid,float roll)
    {
        InputState.Change(device,new XRSimulatedControllerState{
            isTracked=valid,trackingState=valid?3:0,devicePosition=pos,
            deviceRotation=Quaternion.Euler(12,0,roll),primary2DAxis=axis});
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
        while(n-->0)
        {
            yield return null;
            frames++;
            if(!body.isGrounded) air++;
            if(Inside(L)||Inside(R)) overlaps++;
        }
    }
    bool Inside(VRHand hand)=>hand.GetComponent<SphereCollider>().enabled &&
        Physics.CheckSphere(hand.transform.position,.075f,1,QueryTriggerInteraction.Ignore);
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
        Check(!FindFirstObjectByType<DesktopPlayer>() && Camera.allCamerasCount==1 && p.GetComponent<PXR_Manager>() &&
            Vector3.Distance(P,new(1.65f,0,3.4f))<.01f && Vector3.Distance(cam.transform.position,P+Vector3.up*1.62f)<.01f,"spawn");
        Check(p.left.Valid && p.right.Valid && L.GetComponentsInChildren<Renderer>().Length==6 &&
            R.GetComponentsInChildren<Renderer>().Length==6 && L.transform.position.x>R.transform.position.x &&
            Quaternion.Angle(R.transform.rotation,offset.rotation*Quaternion.Euler(12,0,20))<1,"hands and rotation");
        gaze=Quaternion.Euler(18,10,0);
        yield return Wait();
        Check(Quaternion.Angle(cam.transform.localRotation,gaze)<1,"head look");
        Shot("Hands");
        gaze=Quaternion.identity;
        head.x+=.1f; Rest();
        yield return Wait();
        Check(Mathf.Abs(P.x-1.55f)<.01f,"room scale");
        head.x-=.1f; Rest();
        yield return Wait();
        var before=P;
        right=Local(.92f,1.2f,3.4f);
        yield return Wait();
        Check(R.Blocked && R.transform.position.x>1.274f && R.transform.position.x<1.29f &&
            Vector3.Distance(P,before)<.001f,"ladder no body impulse");
        gaze=Quaternion.Euler(36,70,0);
        yield return Wait();
        Shot("Ladder");
        rightValid=false;
        yield return Wait();
        Check(!R.GetComponent<SphereCollider>().enabled && R.GetComponentsInChildren<Renderer>().Length==0,"loss");
        rightValid=true;
        yield return Wait();
        Check(R.Blocked && R.transform.position.x>1.274f,"reacquire");
        Rest(); gaze=Quaternion.identity;
        yield return Wait();
        Check(!R.Blocked,"release");
        turn=Vector2.right;
        yield return Wait(18);
        Check(Mathf.Abs(Mathf.DeltaAngle(p.transform.eulerAngles.y,210))<1,"one snap held");
        turn=Vector2.zero;
        yield return Wait();
        turn=Vector2.left;
        yield return Wait();
        turn=Vector2.zero;
        Check(Mathf.Abs(Mathf.DeltaAngle(p.transform.eulerAngles.y,180))<1,"opposite snap");
        headValid=false;
        yield return Wait();
        Check(!L.GetComponent<SphereCollider>().enabled && !R.GetComponent<SphereCollider>().enabled,"head loss");
        headValid=true;
        yield return Wait();
        move=Vector2.left;
        yield return Wait(15);
        move=Vector2.down;
        yield return Wait(176);
        move=Vector2.zero;
        yield return Wait();
        Check(P.z>7.2f && P.z<7.33f && Mathf.Abs(P.x-2)<.05f,"balcony rail");
        Shot("BalconyReturn");
        move=Vector2.up;
        yield return Wait(350);
        Check(P.z<-.3f && P.z>-.5f,"door exterior");
        move=Vector2.down;
        yield return Wait(88);
        move=Vector2.zero;
        yield return Wait();
        Check(P.z>1.55f,"back indoors");
        Place(1.65f,3.4f);
        move=Vector2.right;
        yield return Wait(35);
        move=Vector2.zero;
        Check(Mathf.Abs(P.x-1.508f)<.02f,"body ladder");

        Place(1.47f,3.82f);
        yield return Wait();
        right=Local(.5f,1.10f,3.8f);
        yield return Wait();
        right=Local(.5f,.55f,3.8f);
        yield return Wait();
        Check(R.Blocked && Mathf.Abs(R.transform.position.y-.827f)<.01f,"thin desk");
        gaze=Quaternion.Euler(49,87,0);
        yield return Wait();
        Shot("Desk");
        right=Local(.5f,1.1f,3.8f);
        yield return Wait();
        Check(!R.Blocked,"desk release");
        gaze=Quaternion.identity;
        Place(1.53f,5.27f);
        yield return Wait();
        right=Local(1.34f,1.32f,5.27f);
        yield return Wait();
        right=Local(.80f,1.32f,5.27f);
        yield return Wait();
        Check(R.Blocked && Mathf.Abs(R.transform.position.x-1.076f)<.01f && !L.Blocked,"bed post independent");
        right=Local(1.36f,1.32f,5.27f);
        yield return Wait();
        Check(!R.Blocked,"post release");
        Place(2.4f,.65f);
        yield return Wait();
        left=Local(2.65f,1.20f,.45f);
        yield return Wait();
        left=Local(2.65f,1.20f,-.35f);
        yield return Wait();
        Check(L.Blocked && Mathf.Abs(L.transform.position.z-.077f)<.01f,"left jamb");
        Place(.5f,6.92f);
        yield return Wait();
        right=Local(-.3f,1.25f,6.9f);
        yield return Wait();
        Check(R.Blocked && Mathf.Abs(R.transform.position.x-.077f)<.01f,"side wall");
        right=Local(-.15f,1.40f,7.24f);
        yield return Wait();
        Check(R.Blocked && R.transform.position.z>7.21f,"wall slide");
        move=Vector2.right;
        yield return Wait(32);
        Check(P.x>.29f && P.x<.32f,"body wall");
        Check(overlaps==0 && air==0,$"frames={frames} overlapFrames={overlaps} air={air}");
        Debug.Log("VR END failures="+failed);
        UnityEditor.EditorApplication.Exit(failed);
    }
}
#endif