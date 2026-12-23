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
    float gl,gr,twist,leftTwist,trigger,leftTrigger;
    Quaternion aimLeft=Quaternion.identity,aimRight=Quaternion.identity;
    Vector3 head=new(.11f,1.62f,.08f);
    Vector3 left,right;
    Quaternion gaze=Quaternion.identity;
    bool leftValid=true, rightValid=true, headValid=true;
    Vector2 stick,menuStick;
    bool bButton;
    int failed;
    Vector3 P=>p.transform.position;
    VRHand L=>p.left.hand;
    VRHand R=>p.right.hand;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Setup()
    {
        if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-suiteVrCheck")<0) return;
        foreach(string name in new[]{"preset","shadow","mirror","detail","scale","fps","limitKmh","viewLimited"})
        {
            string id="display.vr."+name;
            int previous=PlayerPrefs.GetInt(id,-1);
            PlayerPrefs.DeleteKey(id);
            UnityEditor.EditorApplication.quitting+=()=>{
                if(previous<0)PlayerPrefs.DeleteKey(id);
                else PlayerPrefs.SetInt(id,previous);
                PlayerPrefs.Save();
            };
        }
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
        if(Time.frameCount>15000){Debug.LogError("SUITEVR TIMEOUT");UnityEditor.EditorApplication.Exit(92);return;}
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
            buttons=(ushort)(device==r && bButton?1<<(int)ControllerButton.SecondaryButton:0),
            primary2DAxis=device==l?stick:menuStick,trigger=device==l?leftTrigger:trigger,grip=device==l?gl:gr,
            deviceRotation=(device==l?aimLeft:aimRight)*Quaternion.Euler(0,0,device==l?leftTwist:twist)});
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
            // Full stick is 2.8 m/s.
            for(int j=0;j<250;j++)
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
        Check(!body.enabled,"no solid torso");
        var display=rig.GetComponent<Display416>();
        var reflection=rig.transform.Find("Entry/Mirror/StaticRoomReflection").gameObject;
        var exterior=FindFirstObjectByType<RoomStream416>().GetComponentsInChildren<MeshRenderer>(true);
        Check(exterior.Count(m=>m.forceRenderingOff)>50,"exterior shells culled inside "+exterior.Count(m=>m.forceRenderingOff));
        var savedRotation=p.transform.rotation;
        var savedPosition=P;
        void Geometry(string label)
        {
            var planes=GeometryUtility.CalculateFrustumPlanes(cam);
            var all=FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)
                .Where(m=>m.enabled && GeometryUtility.TestPlanesAABB(planes,m.bounds)).ToArray();
            int Triangles(MeshRenderer m)=>(int)m.GetComponent<MeshFilter>().sharedMesh.GetIndexCount(0)/3;
            var shown=all.Where(m=>!m.forceRenderingOff).ToArray();
            Debug.Log($"DISPLAY candidate meshes {label} {all.Length}->{shown.Length} triangles {all.Sum(Triangles)}->{shown.Sum(Triangles)}");
        }
        Geometry("door");
        var desk=rig.GetComponentsInChildren<BoxCollider>().Where(c=>c.name=="Worktop")
             .OrderBy(c=>Vector3.Distance(cam.transform.position,c.bounds.center)).First();
        gaze=Quaternion.Inverse(p.transform.rotation)*Quaternion.LookRotation(desk.bounds.center-cam.transform.position);
        yield return Wait(8);
        Geometry("desk");
        Shot("Desk");
        gaze=Quaternion.identity;
        yield return Wait(52);
        IEnumerator Toggle()
        {
            bButton=true;yield return Wait(3);bButton=false;yield return Wait(3);
        }
        IEnumerator Tap(Vector2 axis)
        {
            menuStick=axis;yield return Wait(3);menuStick=default;yield return Wait(3);
        }
        yield return Toggle();
        Check(display.Open && !reflection.activeSelf && display.ShadowCount==2 &&
              Shader.IsKeywordEnabled("DF_ROOM_FAST"),"B opens balanced profile");
        Shot("Display");
        stick=Vector2.up;
        yield return Tap(Vector2.right);
        stick=default;
        Check(display.Mirror && reflection.activeSelf && display.ShadowCount==6 &&
              !Shader.IsKeywordEnabled("DF_ROOM_FAST"),"high enables real reflection");
        Shot("High");
        gaze=Quaternion.Euler(0,180,0);yield return Wait(5);
        Check(!reflection.activeSelf,"mirror culled while facing away");
        gaze=Quaternion.identity;yield return Wait(5);
        Check(reflection.activeSelf,"mirror restores on turn");
        yield return Tap(Vector2.right);
        Check(display.ShadowCount==0 && Shader.IsKeywordEnabled("DF_CONTACT_OFF") &&
              !reflection.activeSelf,"smooth disables contact loop and reflection");
        yield return Tap(Vector2.right);
        yield return Tap(Vector2.down);yield return Tap(Vector2.down);yield return Tap(Vector2.right);
        Check(display.Mirror && display.ShadowCount==2 && reflection.activeSelf,"custom reflection");
        yield return Tap(Vector2.left);
        yield return Tap(Vector2.up);
        yield return Tap(Vector2.right);
        yield return Tap(Vector2.left);
        yield return Tap(Vector2.up);
        yield return Tap(Vector2.up);
        yield return Tap(Vector2.up);
        yield return Tap(Vector2.right);
        yield return Toggle();
        yield return Wait(62);
        Check(cam.transform.Find("Display settings").gameObject.activeSelf && PlayerPrefs.GetInt("display.vr.fps")==1,"counter outside menu");
        Shot("Counter");
        yield return Toggle();
        yield return Tap(Vector2.up);
        yield return Tap(Vector2.up);
        yield return Tap(Vector2.left);
        yield return Toggle();
        Check(!display.Open && !display.Mirror && PlayerPrefs.GetInt("display.vr.shadow")==1 &&
              Quaternion.Angle(savedRotation,p.transform.rotation)<.01f && Vector3.Distance(savedPosition,P)<.01f,
              "B saves without snap or walking");
        Shot("Balanced");
        var flightHome=cam.transform.position;
        var flightHeading=cam.transform.rotation;
        yield return Toggle();
        yield return Tap(Vector2.up);
        yield return Tap(Vector2.right);
        Check(display.DroneMenu && !display.Flying && display.LimitKmh==60 && display.ViewLimited,"drone submenu defaults");
        yield return Tap(Vector2.right);
        Check(display.Flying && !L.GetComponent<Collider>().enabled && !R.GetComponent<Collider>().enabled,"flight hides hands");
        yield return Tap(Vector2.down);
        yield return Tap(Vector2.left);
        Check(display.LimitKmh==55,"VR speed step");
        yield return Tap(Vector2.right);yield return Tap(Vector2.right);
        Check(display.LimitKmh==60,"VR speed ceiling");
        Shot("FlightSettings");
        yield return Toggle();
        menuStick=Vector2.up;
        yield return Wait(58);
        menuStick=default;
        Check(cam.transform.forward.y>.99f && Vector3.Distance(cam.transform.position,flightHome)<.001f &&
            Vector3.Distance(savedPosition,P)<.01f,"right stick pitches without lift");
        trigger=1;
        stick=Vector2.up;
        yield return Wait(18);
        trigger=0;stick=default;
        menuStick=Vector2.down;
        yield return Wait(58);
        menuStick=default;
        Check(cam.transform.position.y>flightHome.y+1.15f && cam.transform.position.y<room.y+3.36f &&
            FindFirstObjectByType<RoomStream416>().Current?.name=="21_6F_606","boost stops at ceiling, suite remains loaded");
        yield return Toggle();
        yield return Tap(Vector2.up);
        yield return Tap(Vector2.right);
        yield return Tap(Vector2.down);yield return Tap(Vector2.down);
        yield return Tap(Vector2.right);
        yield return Toggle();
        Check(!display.ViewLimited && PlayerPrefs.GetInt("display.vr.viewLimited")==0,"VR free pitch preference");
        var pivot=cam.transform.position;
        menuStick=Vector2.up;
        yield return Wait(120);
        menuStick=default;yield return Wait(4);
        Check(cam.transform.up.y<-.999f && Vector3.Distance(cam.transform.position,pivot)<.001f &&
            Vector3.Distance(savedPosition,P)<.01f,"VR right stick pitches 180 without grip or lift");
        Shot("FlightInverted");
        yield return Toggle();yield return Tap(Vector2.up);yield return Tap(Vector2.right);
        yield return Tap(Vector2.down);yield return Tap(Vector2.down);yield return Tap(Vector2.left);
        Check(display.ViewLimited && cam.transform.up.y>.999f && Vector3.Distance(cam.transform.position,pivot)<.001f,
            "VR relock levels view at fixed eye");
        yield return Tap(Vector2.down);
        yield return Tap(Vector2.right);
        Check(!display.DroneMenu && display.Open && display.Flying,"VR return to parent menu");
        yield return Tap(Vector2.right);
        yield return Tap(Vector2.left);
        yield return Toggle();
        Check(!display.Flying && Vector3.Distance(flightHome,cam.transform.position)<.01f && R.GetComponent<Collider>().enabled &&
            Quaternion.Angle(cam.transform.rotation,flightHeading)<.1f,"flight returns to launch");
        var wall=new GameObject("VR hand pressure test").AddComponent<BoxCollider>();
        wall.size=new Vector3(1.3f,2,.04f);
        wall.transform.position=P+new Vector3(0,1,-.65f);
        Physics.SyncTransforms();
        float Gap(VRHand h)
        {
            var skin=h.GetComponentInChildren<SkinnedMeshRenderer>();
            var mesh=new Mesh();
            skin.BakeMesh(mesh);
            float z=mesh.vertices.Min(v=>skin.transform.TransformPoint(v).z);
            Destroy(mesh);
            return z-wall.bounds.max.z;
        }
        for(int j=0;j<18;j++)
        {
            left.z+=.02f;right.z+=.02f;
            yield return null;
        }
        yield return Wait(5);
        float lGap=Gap(L),rGap=Gap(R);
        Check(lGap>-.003f && rGap>-.003f && lGap<.018f && rGap<.018f,$"skin wall clearances L={lGap:F4} R={rGap:F4}");
        gr=gl=1;yield return Wait(20);
        Check(Gap(L)>-.003f && Gap(R)>-.003f,$"closed fists L={Gap(L):F4} R={Gap(R):F4}");
        gl=gr=0;Rest();yield return Wait(10);
        stick=Vector2.up;yield return Wait(18);stick=Vector2.zero;yield return Wait(3);
        Check(P.z<wall.bounds.min.z,"passes wall without capsule");
        Destroy(wall.gameObject);
        yield return Walk(.08f,1.22f);
        var origin=P;
        stick=Vector2.down;yield return Wait(12);
        stick=Vector2.zero;yield return Wait(3);
        float full=Vector3.Distance(P,origin);
        origin=P;
        stick=Vector2.up*.5f;yield return Wait(12);
        stick=Vector2.zero;yield return Wait(3);
        float half=Vector3.Distance(P,origin);
        Check(Mathf.Abs(full-.56f)<.05f && half>.10f && half<full*.7f,$"analog fast={full:F3} slow={half:F3}");
        yield return Walk(.08f,1.22f);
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
            stick=i>63?new Vector2(0,-.41f):Vector2.zero;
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
        void Pinch(VRPlayer.Controller controller,string label)
        {
            var bones=controller.hand.GetComponentInChildren<SkinnedMeshRenderer>().bones;
            var pinch=(bones[6].position+bones[10].position)*.5f;
            float gap=Vector3.Distance(bones[6].position,bones[10].position);
            float error=Vector3.Distance(pinch,key.transform.TransformPoint(0,0,-.02f));
            float axis=Vector3.Dot(controller.pose.forward,key.transform.forward);
            Check(error<.009f && axis>.98f && gap<.031f && gap>.009f,
                $"{label} pinch error={error:F4} axis={axis:F3} gap={gap:F4}");
        }
        aimRight=Quaternion.Inverse(offset.rotation)*entry.plug.rotation;
        trigger=1;yield return Wait(32);Pinch(p.right,"right");
        Shot("Pinch");
        trigger=0;yield return Wait(24);
        Check(key.Held && key.HandCount==1,"released index still carrying");
        aimRight=Quaternion.identity;yield return Wait(24);
        gr=0;yield return Wait(65);
        Check(!key.Held && !entry.Inserted,"release key on landing");
        right=offset.InverseTransformPoint(key.transform.position+Vector3.up*.047f);
        aimRight=Quaternion.Inverse(offset.rotation)*entry.plug.rotation;
        yield return Wait(12);
        trigger=1;yield return Wait(12);
        for(int j=0;j<40;j++)
        {
            right=Vector3.MoveTowards(right,KeyAt(.36f),.025f);
            yield return null;
        }
        yield return Wait(18);
        Check(key.Held && key.HandCount==1,"index-only pickup from floor");
        if(key.Held)Pinch(p.right,"floor pickup");
        gr=1;yield return Wait(4);
        trigger=0;yield return Wait(15);
        Check(key.Held,"grip takes ownership from index");
        aimRight=Quaternion.identity;yield return Wait(24);
        left=offset.InverseTransformPoint(key.transform.position+new Vector3(-.03f,.01f,-.02f));yield return Wait(11);
        gl=1;yield return Wait(10);
        Check(key.HandCount==2,"two normal key contacts");
        gr=0;yield return Wait(8);
        Check(key.HandCount==1 && !entry.Inserted && key.Held,"right to left handoff");
        right=head+new Vector3(.24f,-.26f,.34f); yield return Wait(5);
        aimLeft=Quaternion.Inverse(offset.rotation)*entry.plug.rotation;
        leftTrigger=1;yield return Wait(32);Pinch(p.left,"left");
        // Only the simulated controller moves; no edits to the prop or the lock.
        var destination=entry.plug.position-rig.door.forward*.037f;
        for(int j=0;j<55;j++)
        {
            left+=offset.InverseTransformVector(Vector3.ClampMagnitude(destination-key.transform.position,.007f)*.64f);
            yield return null;
        }
        yield return Wait(6);
        Debug.Log($"SUITEVR slot key={key.transform.position:F3} target={destination:F3} forward={key.transform.forward:F3}");
        gl=0;yield return Wait(10);leftTrigger=0;aimLeft=Quaternion.identity;
        Check(InLock() && entry.Angle<.1f && Open()<.1f,"left hand releases blade into socket");
        Rest();yield return Wait(8);
        left=KeyAt();yield return Wait(11);leftTrigger=1;yield return Wait(9);
        for(int j=0;j<=90;j+=3){leftTwist=j;yield return null;}
        yield return Wait(15);
        Check(InLock() && entry.Angle>89.99f && rig.door.InverseTransformDirection(key.transform.up).x>.999f &&
            Mathf.Abs(Open()-10)<.1f,"clockwise 90 from left wrist opens the door: "+entry.Angle+" / "+Open());
        Shot("XR-Key");
        leftTrigger=0;leftTwist=0;yield return Wait(20);
        Check(InLock() && entry.Angle==0 && Open()>9.9f,"barrel springs back without reclosing");
        Rest();gaze=Quaternion.identity;yield return Wait(8);
        yield return Walk(-.46f,-.31f);
        right=PullAt(Open());yield return Wait(10);gr=1;yield return Wait(10);
        for(int j=10;j<=87;j++){right=PullAt(j);yield return null;}
        yield return Wait(10);
        Check(Open()>82 && InLock(),"push by fixed pull: "+Open());
        gr=0;Rest();yield return Wait(10);
        yield return Walk(-.47f,1.32f);
        // The XR rig, its tracked devices and hands stay in the corridor, not
        // parented to the unit being loaded. Cross to 608 on the left stick.
        var stream=FindFirstObjectByType<RoomStream416>();
        var oldL=L;var oldR=R;var oldCam=cam;
        yield return Walk(-.47f,-.95f);
        Check(exterior.All(m=>!m.forceRenderingOff),"exterior shells restored outside");
        yield return Walk(-4.67f,-.95f);
        yield return Walk(-4.32f,-.575f);
        Check(stream.Current && stream.Current.name=="21_6F_608" && InLock() && Open()<.1f,"neighbor 608 independently locked");
        Check(oldL==L && oldR==R && oldCam==p.GetComponent<XROrigin>().Camera &&
            FindObjectsByType<Interaction416>(FindObjectsSortMode.None).Length==1,"same hands and camera; no duplicate rig");
        hinge=rig.door.position;
        gaze=Quaternion.Euler(35,180,0);
        left=KeyAt();yield return Wait(11);gl=1;yield return Wait(9);
        for(int j=0;j<=90;j+=3){leftTwist=j;yield return null;}
        yield return Wait(15);
        Check(InLock() && entry.Angle>89.99f && Mathf.Abs(Open()-10)<.1f,
            "608 left wrist opens the door: "+entry.Angle+" / "+Open());
        Shot("XR-608");
        gl=0;leftTwist=0;yield return Wait(20);
        Rest();gaze=Quaternion.identity;yield return Wait(8);
        yield return Walk(-4.66f,-.31f);
        right=PullAt(Open());yield return Wait(10);gr=1;yield return Wait(10);
        for(int j=10;j<=87;j++){right=PullAt(j);yield return null;}
        yield return Wait(10);
        Check(Open()>82 && InLock(),"608 right hand pushes the leaf: "+Open());
        gr=0;Rest();yield return Wait(10);
        yield return Walk(-4.67f,1.32f);
        Check(stream.Current && stream.Current.name=="21_6F_608" && key.Body.isKinematic && !rig.journal.GetComponent<FreeGrab416>().Body.isKinematic,
            "608 interior physics active on entry");
        yield return Walk(-4.67f,-.95f);
        yield return Walk(-.47f,-.95f);
        yield return Walk(-.47f,1.32f);
        Check(stream.Current && stream.Current.name=="21_6F_606" && Open()>82 && InLock(),
            "606 retained its own open door and seated key");
        if(FindFirstObjectByType<RoomStream416>() && UnityEngine.SceneManagement.SceneManager.GetActiveScene().name=="DormBuilding_Corridor")
        {
            IEnumerator Leg(float x,float z,float y)
            {
                for(int i=0;i<250;i++)
                {
                    var d=new Vector2(x-P.x,z-P.z);
                    if(d.magnitude<.042f)break;
                    stick=-d.normalized;
                    yield return null;
                }
                stick=Vector2.zero;
                yield return Wait(4);
                Check(Vector3.Distance(P,new Vector3(x,y,z))<.10f,$"waypoint {x} {y} {z}");
            }
            yield return Leg(16.33f,.3f,20.4f);
            // Require the current layout on Corridor so stale copies fail the replay.
            var wet=GameObject.Find("Dorm21").transform.Find("6F/WetRooms");
            Check(wet && wet.Find("Showers") && wet.Find("Laundry") && wet.Find("Restroom"),
                "photo wet rooms present opposite 624");
            if(wet && wet.Find("Showers"))
            {
                IEnumerator Waypoint(float x,float z){
                    Vector3 w=wet.TransformPoint(x,0,z);
                    yield return Leg(w.x,w.z,w.y);
                }
                for(int i=1;i<=8;i++)yield return Leg(16.33f-4.2f*i,.3f,20.4f);
                yield return Waypoint(-.79f,.3f);
                yield return Waypoint(-.79f,-2.9f);
                yield return Waypoint(0,-2.9f);
                Shot("WetLaundry");
                yield return Waypoint(0,-7.77f);
                yield return Waypoint(0,-2.91f);
                yield return Waypoint(3.69f,-2.91f);
                yield return Waypoint(3.69f,-3.96f);
                Shot("WetShowers");
                yield return Waypoint(4.93f,-3.96f);
                yield return Waypoint(3.69f,-3.96f);
                yield return Waypoint(3.69f,-8.35f);
                yield return Waypoint(3.69f,-2.91f);
                yield return Waypoint(0,-2.91f);
                yield return Waypoint(-.79f,-2.56f);
                yield return Waypoint(-3.3f,-2.56f);
                Shot("WetRestroom");
                yield return Waypoint(-3.3f,-8.32f);
                yield return Waypoint(-3.3f,-2.56f);
                yield return Waypoint(-.79f,-2.56f);
                yield return Waypoint(-.79f,.3f);
                for(int i=8;i>=0;i--)yield return Leg(16.33f-4.2f*i,.3f,20.4f);
            }
            yield return Leg(23.48f,.3f,20.4f);
            bool entryStairs=GameObject.Find("Dorm21/Street steps");
            float lowerRun=entryStairs?-3.06f:-5f,upperRun=entryStairs?-4.8f:-7f;
            yield return Leg(23.48f,lowerRun,20.4f);
            yield return Leg(29.26f,lowerRun,18.7f);
            yield return Leg(29.26f,upperRun,18.7f);
            yield return Leg(23.48f,upperRun,17);
            yield return Leg(29.26f,upperRun,18.7f);
            yield return Leg(29.26f,lowerRun,18.7f);
            yield return Leg(23.48f,lowerRun,20.4f);
            if (GameObject.Find("NingboTech"))
            {
                // Repeat the public route with the tracked rig's floor sampler.
                for(int floor=6;floor>0;floor--)
                {
                    yield return Leg(23.48f,lowerRun,floor*3.4f);
                    yield return Leg(29.26f,lowerRun,(floor-.5f)*3.4f);
                    yield return Leg(29.26f,upperRun,(floor-.5f)*3.4f);
                    yield return Leg(23.48f,upperRun,(floor-1)*3.4f);
                }
                yield return Leg(23.48f,.3f,0);
                yield return Leg(33.18f,.3f,-.46f);
                yield return Leg(36.12f,.3f,-.46f);
                yield return Leg(36.12f,-7,-.46f);
                yield return Leg(36.12f,-14,-.46f);
                yield return Leg(36.12f,-20,-.46f);
                yield return Leg(27.45f,-20,0);
                yield return Leg(31.02f,-20,0);
                yield return Leg(31.02f,-17.09f,0);
                yield return Leg(36.12f,-17.09f,-.46f);
                if(GameObject.Find("Commons/Court paving")){
                    // The two alleys, open court, lobby stairs, the real span
                    // at both ends and the offset landing into the galleries.
                    yield return Leg(36.12f,-11.55f,-.46f);
                    for(int i=0;i<=5;i++)yield return Leg(32-8*i,-11.55f,-.437f);
                    yield return Leg(-8,-20,-.437f);
                    yield return Leg(-8,-28.45f,-.437f);
                    for(int i=0;i<=4;i++)yield return Leg(8*i,-28.45f,-.437f);
                    yield return Leg(36.12f,-28.45f,-.46f);
                    yield return Leg(36.12f,-20,-.46f);
                    yield return Leg(28,-20,0);
                    yield return Leg(25.43f,-20,0);
                    yield return Leg(25.43f,-14.47f,.85f);
                    yield return Leg(16.80f,-14.47f,3.4f);
                    yield return Leg(16.80f,-8,3.4f);
                    yield return Leg(16.33f,.30f,3.4f);
                    for(int i=1;i<=5;i++)yield return Leg(16.80f,-8*i,3.4f);
                    yield return Leg(17.27f,-40.3f,3.4f);
                    yield return Leg(16.80f,-32,3.4f);
                    yield return Leg(16.80f,-25.53f,3.4f);
                    yield return Leg(25.43f,-25.53f,.85f);
                    yield return Leg(25.43f,-20,0);
                }
            }
        }
        Debug.Log("SUITEVR END failures="+failed);
        UnityEditor.EditorApplication.Exit(failed);
    }
}
#endif
