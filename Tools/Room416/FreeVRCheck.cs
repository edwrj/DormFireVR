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
public class FreeVRCheck : MonoBehaviour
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
    int failed;
    Vector3 P=>p.transform.position;
    VRHand L=>p.left.hand;
    VRHand R=>p.right.hand;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Setup()
    {
        if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-freeVrCheck")<0) return;
        Time.captureFramerate=60;
        var spawn=FindFirstObjectByType<VRSpawn>(FindObjectsInactive.Include);
        spawn.simulateInEditor=true;
        Debug.Log("VR setup");
    }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Run()
    {
        if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-freeVrCheck")<0) return;
        Debug.Log("VR running");
        new GameObject("Simulator").AddComponent<FreeVRCheck>();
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
        if(Time.frameCount>3500){Debug.LogError("FREEVR TIMEOUT");UnityEditor.EditorApplication.Exit(92);return;} InputSystem.Update();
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
            trigger=device==l?0:trigger,grip=device==l?gl:gr,deviceRotation=Quaternion.Euler(0,0,device==l?leftTwist:twist)});
    }
    void Check(bool ok,string label)
    {
        if(!ok) failed++;
        Debug.Log($"FREEVR {(ok?"PASS":"FAIL")} {label} body={P:F3} hands={L.transform.position:F3}/{R.transform.position:F3}");
    }
    void Shot(string name)
    {
        var dest=System.Environment.GetEnvironmentVariable("DFVR_R5_QA_DIR");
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
        if(System.Environment.GetCommandLineArgs().Contains("-fixtureVrCheck")){yield return Furniture(rig.transform);yield break;}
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
        right=Local(-1.03f,.71f,4.86f);
        left=Local(-1.296f,.91f,4.37f);
        yield return Wait(28);
        var all=FindObjectsByType<FreeGrab416>(FindObjectsSortMode.None);
        var journal=rig.journal.GetComponent<FreeGrab416>();
        Check(all.Length==21 && journal && all.All(prop=>prop.Body && prop.GetComponentsInChildren<Collider>().Any(c=>c.enabled&&!c.isTrigger)),"same free component and collision on twenty-one visible room props");
        if(!journal){UnityEditor.EditorApplication.Exit(91);yield break;}
        var initBook=journal.transform.position;
        var initRotation=journal.transform.rotation;
        float shut=rig.drawer.position.x;
        gr=1; yield return Wait(10);
        for(int k=0;k<34;k++){right.z-=.011f;yield return null;}
        yield return Wait(10);
        Check(rig.drawer.position.x-shut>.345f,"right hand opens R4 drawer");
        gl=1;yield return Wait(13);
        Check(journal.HandCount==1,"left grabs real red book while right holds drawer");
        left.y+=.16f;yield return Wait(16);
        Check(journal.transform.position.y>initBook.y+.055f,"book lifts with input controller");
        var top=rig.drawer.position+new Vector3(-.152f,.235f,0);
        yield return Carry(journal, top, true, 34);
        yield return Carry(journal,rig.drawer.position+new Vector3(-.15f,.084f,0),true,19);
        gl=0;yield return Wait(52);
        var slideX=rig.drawer.position.x;
        var booksIn=journal.transform.position;
        Check(journal.HandCount==0 && booksIn.y<.685f && booksIn.y>.57f && Mathf.Abs(booksIn.z-rig.drawer.position.z)<.13f,
           "free drop into actual drawer "+booksIn);
        for(int k=0;k<36;k++){right.z+=.011f;yield return null;}
        yield return Wait(17);
        Check(Mathf.Abs(rig.drawer.position.x-shut)<.012f && journal.transform.position.x<booksIn.x-.22f,
             "shut loaded drawer moves actual book with it");
        for(int k=0;k<36;k++){right.z-=.011f;yield return null;}
        yield return Wait(16);
        Check(rig.drawer.position.x-shut>.34f && journal.transform.position.x>booksIn.x-.115f && journal.transform.position.y<.685f &&
              Mathf.Abs(journal.transform.position.z-rig.drawer.position.z)<.13f,"reopen and retain book inside");
        gr=0;right=Local(-.63f,1.1f,5.08f);yield return Wait(10);
        left=Near(journal,true);yield return Wait(18);gl=1;yield return Wait(10);
        Check(journal.HandCount==1,"retrieve same book with real input");
        left.y+=.29f;yield return Wait(18);
        yield return Carry(journal,new Vector3(-.64f,1.03f,4.5f),true,28);
        Check(journal.transform.position.y>.76f && journal.transform.position.x>-.88f,"book exits drawer");
        var before=journal.transform.rotation;
        leftTwist=72;yield return Wait(24);
        Check(Quaternion.Angle(before,journal.transform.rotation)>35,"wrist rotation drives 6DoF");
        var grip=journal.GripPoint(0);
        Check(Vector3.Distance(grip,journal.transform.position)>.015f &&
              Vector3.Distance(grip,p.left.pose.position)<.14f,"world grip is off center and stays by wrist");
        right=Near(journal,false);yield return Wait(16);gr=1;yield return Wait(14);
        Check(journal.HandCount==2,"two real input hands hold one body simultaneously");
        var beforeBoth=journal.transform.rotation;
        left+=new Vector3(.0f,.097f,.014f);right+=new Vector3(.0f,-.10f,-.032f);yield return Wait(20);
        Check(Quaternion.Angle(beforeBoth,journal.transform.rotation)>7f,"two control points change orientation");
        Shot("R5_TwoHands"); var beforeExchange=journal.transform.position;
        gl=0;yield return Wait(7);
        Check(journal.HandCount==1 && Vector3.Distance(beforeExchange,journal.transform.position)<.14f,
              "left releases and right keeps ownership without teleport");
        yield return Carry(journal,new Vector3(-.37f,1.05f,4.41f),false,18);
        var dropFrom=journal.transform.position;
        gr=0; yield return Wait(48);
        Check(journal.HandCount==0 && journal.transform.position.y<dropFrom.y-.19f &&
              journal.transform.position.y>=-.015f && Vector3.Distance(initBook,journal.transform.position)>.26f,
              "gravity and collision; no automatic restoration");
        // Drop leaves the real rigidbody on a floor/support, then pick it up again.
        var bookBounds=BoundsOf(journal);
        head.y=Mathf.Clamp(bookBounds.center.y+.45f,.56f,1.42f);
        yield return Wait(10);
        right=Near(journal,false);yield return Wait(21);
        gr=1;yield return Wait(12);
        Check(journal.HandCount==1,"pick book back up after free placement");
        right.y+=.26f;yield return Wait(21);
        // A smooth fast lateral launch sampled by the controller; no direct Body velocity writes.
        var origin=journal.transform.position;
        for(int k=0;k<8;k++){right.x+=.037f;right.y+=.011f;yield return null;}
        gr=0;yield return Wait(3);
        Check(journal.HandCount==0 && new Vector2(journal.Body.linearVelocity.x,journal.Body.linearVelocity.z).magnitude>.65f,
             "release inherits throwing velocity "+journal.Body.linearVelocity);
        yield return Wait(46);
        Check(Vector3.Distance(origin,journal.transform.position)>.33f && journal.transform.position.y>-.07f,
             "thrown body travels and collides without crossing floor");

        foreach(var prop in all.Where(x=>x.name=="Cup" || x.name=="StorageBox").OrderBy(x=>x.name))
        {
            var b=BoundsOf(prop);
            var initial=b.center;
            Debug.Log("FREEVR TEST OTHER "+prop.name+" "+initial+" size "+b.size);
            // Body is relocated only to a valid accessible aisle pose, not the prop.
            float side=Mathf.Sign(initial.x);
            Place(side*.37f,initial.z-.035f);
            p.transform.rotation=Quaternion.Euler(0,side*90,0);
            head.y=Mathf.Clamp(initial.y+.48f,.92f,1.65f);
            gaze=Quaternion.Euler(25,0,0);
            gl=gr=0;leftTwist=twist=0;Rest();yield return Wait(16);
            right=Near(prop,false);yield return Wait(16);gr=1;yield return Wait(14);
            Check(prop.HandCount==1,prop.name+" reusable physical grab");
            var initialMove=prop.transform.position;
            var dir=offset.InverseTransformVector(new Vector3(-side*.24f,.08f,0));
            for(int k=0;k<18;k++){right+=dir/18;yield return null;}
            twist=58;yield return Wait(22);
            Check(Vector3.Distance(initialMove,prop.transform.position)>.09f,prop.name+" same grab path moves");

            // Use the same drawer with the two other actual props, without any prop-specific snap.
            twist=0;yield return Wait(18);
            right.y+=.18f;yield return Wait(9);
            var actualOpen=rig.drawer.position;
            var stage=new Vector3(actualOpen.x-.16f,1.03f,actualOpen.z);
            yield return Carry(prop,stage,false,34);
            yield return Carry(prop,new Vector3(stage.x,.743f,stage.z),false,27);
            gr=0;yield return Wait(43);
            var rest=BoundsOf(prop);
            bool contained=prop.HandCount==0 && rest.min.y>=.627f && rest.min.y<.681f
                && Mathf.Abs(rest.center.z-actualOpen.z)<.095f && rest.center.x<actualOpen.x-.035f
                && rest.center.x>actualOpen.x-.42f;
            Check(contained,prop.name+" free drop into shared drawer floor "+rest.center);
            if(!contained)continue;
            float beforeX=rest.center.x;
            left=Local(actualOpen.x+.100f,actualOpen.y+.027f,actualOpen.z);yield return Wait(16);
            gl=1;yield return Wait(10);
            for(int j=0;j<36;j++){left.z+=.011f;yield return null;}
            yield return Wait(13);
            Check(rig.drawer.position.x<actualOpen.x-.34f && BoundsOf(prop).center.x<beforeX-.28f,
                  prop.name+" closes inside without snap to preset");
            for(int j=0;j<36;j++){left.z-=.011f;yield return null;}
            yield return Wait(13);
            Check(rig.drawer.position.x>actualOpen.x-.04f && Mathf.Abs(BoundsOf(prop).center.x-beforeX)<.095f,
                  prop.name+" remains after reopen");
            gl=0;left=Local(-.60f,1.17f,4.82f);yield return Wait(11);
            right=Near(prop,false);yield return Wait(15);gr=1;yield return Wait(14);
            Check(prop.HandCount==1,prop.name+" retrieve from drawer");
            right.y+=.27f;yield return Wait(17);
            yield return Carry(prop,new Vector3(-.44f,.975f,4.88f),false,22);

            float liftY=prop.transform.position.y;
            rightValid=false;yield return Wait(53);
            Check(prop.HandCount==0 && prop.transform.position.y<=liftY-.025f,prop.name+" tracking loss releases without sticking");
            rightValid=true;gr=0;yield return Wait(12);
        }
        Debug.Log("FREEVR END failures="+failed);
        UnityEditor.EditorApplication.Exit(failed);
    }

    IEnumerator Furniture(Transform room)
    {
        var door=room.Find("Balcony/GreenDoor");
        var bolt=door.Find("Bolt");
        var start=bolt.localPosition;
        float Angle()=>Quaternion.Angle(door.rotation,Quaternion.identity);
        Vector3 Grip(float angle)=>door.position+Quaternion.Euler(0,-angle,0)*new Vector3(.897f,.907f,-.115f);
        Vector3 Device(Vector3 world)=>offset.InverseTransformPoint(world);
        IEnumerator Reach(Vector3 at)
        {
            right=Device(at);yield return Wait(15);
            gr=1;yield return Wait(13);
        }
        IEnumerator Release()
        {
            gr=0;yield return Wait(9);
        }
        head.y=1.43f;
        Place(-.115f,5.654f);
        p.transform.rotation=Quaternion.Euler(0,-9,0);
        gaze=Quaternion.Euler(25,0,0);
        yield return Wait(10);
        yield return Reach(Grip(82.62f));
        Shot("BoltSwingGrip");
        for(int i=1;i<=86;i++)
        {
            right=Device(Grip(Mathf.Lerp(82.62f,0,i/86f)));
            yield return null;
        }
        yield return Wait(10);
        Check(Angle()<.1f,"balcony shut by hand "+Angle());
        yield return Release();
        Place(.2f,5.49f);
        p.transform.rotation=Quaternion.identity;
        gaze=Quaternion.Euler(46,17,0);
        Rest();yield return Wait(10);
        yield return Reach(bolt.Find("Thumb").position-Vector3.forward*.037f);
        Shot("ThumbGrip");
        for(int j=0;j<12;j++){right.x+=.005f;yield return null;}
        yield return Release();
        Check(bolt.localPosition.x-start.x>.052f,"slide directly into jamb");
        yield return Reach(bolt.Find("Thumb").position-Vector3.forward*.037f);
        right.z+=.18f;yield return Wait(14);
        Check(Angle()<.1f,"cannot push when latched");
        yield return Release();
        yield return Reach(bolt.Find("Thumb").position-Vector3.forward*.037f);
        right.x-=.054f;yield return Wait(14);
        Check(bolt.localPosition.x-start.x<.002f,"slide back");
        // Without releasing the thumb, immediately push the unbolted leaf.

        for(int j=1;j<=20;j++){right=Device(Grip(j));yield return null;}
        yield return Wait(8);
        Check(Angle()>17,"push balcony "+Angle());
        rightValid=false;yield return Wait(8);
        var before=Angle();
        right=Device(Grip(28));rightValid=true;yield return Wait(10);
        Check(Mathf.Abs(before-Angle())<.01f,"loss releases balcony");
        yield return Release();
        Place(.26f,.59f);
        head.y=1.6f;
        gaze=Quaternion.identity;
        Rest();yield return Wait(12);
        yield return Reach(new(.272f,1.61f,.095f));
        Check(Shader.GetGlobalVector("_Room416Off").x>.95f,"wall switch");
        Shot("SwitchGrip");
        yield return Release();

        Place(-.46f,4.31f);
        head.y=1.27f;gaze=Quaternion.Euler(35,0,0);
        p.transform.rotation=Quaternion.Euler(0,-90,0);
        Rest();yield return Wait(16);
        var chair=room.Find("Bed3/Chair");
        var back=chair.Find("Back");
        var original=chair.position;
        yield return Reach(back.position+new Vector3(.074f,.155f,0));
        for(int j=0;j<16;j++){right.z-=.009f;yield return null;}
        yield return Release();
        Check(chair.position.x>original.x+.09f,"lift and set down "+chair.position);
        Place(.015f,4.32f);
        p.transform.rotation=Quaternion.Euler(0,-90,0);Rest();yield return Wait(12);
        right=Device(back.position+new Vector3(.074f,.155f,0));yield return Wait(12);
        trigger=1;yield return Wait(4);trigger=0;yield return Wait(10);
        Check((P-chair.position).magnitude<.04f,"sit with trigger");
        trigger=1;yield return Wait(4);trigger=0;yield return Wait(12);
        Check(P.x>-.1f,"stand with trigger");
        head.y=1.34f;
        Place(-.66f,5.08f);
        p.transform.rotation=Quaternion.Euler(0,-90,0);
        gaze=Quaternion.Euler(12,0,0);
        Rest();yield return Wait(16);
        var cabinet=room.Find("Bed3/Wardrobe");
        var localGrip=new Vector3(.093f,.07f,-.444f);
        left=Device(cabinet.TransformPoint(localGrip));yield return Wait(12);
        gl=1;yield return Wait(12);
        for(int j=0;j<34;j++)
        {
            left=Device(cabinet.position+Quaternion.Euler(0,-j,0)*localGrip);
            yield return null;
        }
        yield return Wait(6);
        Check(Quaternion.Angle(cabinet.rotation,Quaternion.identity)>28,"left wardrobe grip");
        gl=0;yield return Wait(8);

        Place(.9f,1.19f);
        head.y=1.04f;
        gaze=Quaternion.Euler(34,-9,0);
        Rest();yield return Wait(12);
        var cooler=room.Find("Entry/WaterCooler");
        var cup=cooler.Find("SpareCup").GetComponent<FreeGrab416>();
        var blue=room.Find("Flow");var red=room.Find("FlowHot");
        var cold=cooler.Find("ValveCold");var hot=cooler.Find("ValveHot");
        Vector3 Press(Transform t)=>t.TransformPoint(0,.008f,.056f)+Vector3.forward*.045f;
        yield return Reach(Press(hot));
        Check(red.gameObject.activeSelf && !blue.gameObject.activeSelf,"open hot with no cup");
        Shot("ValveGrip");
        yield return Release();
        yield return Reach(cup.transform.position+Vector3.forward*.072f);
        Check(cup.Held,"cup by dispenser");
        var level=cup.transform.Find("Water level");
        yield return Carry(cup,new(1.081f,.587f,.501f),false,18);
        yield return Wait(124);
        Check(level.gameObject.activeSelf && level.localPosition.y>.033f && red.gameObject.activeSelf,
            "fill from hot nozzle "+cup.transform.position);
        left=Device(Press(cold));yield return Wait(18);
        gl=1;yield return Wait(13);
        Check(cup.Held && red.gameObject.activeSelf && blue.gameObject.activeSelf,"left opens cold while right holds cup");
        gl=0;yield return Wait(8);
        yield return Carry(cup,new(1.05f,.801f,.94f),false,27);
        twist=115;yield return Wait(65);
        Check(!level.gameObject.activeSelf && cup.transform.up.y<0,"empty tipped cup");
        twist=0;yield return Wait(24);
        yield return Carry(cup,new(.931f,.588f,.682f),false,24);
        yield return Carry(cup,new(.931f,.587f,.501f),false,24);
        yield return Wait(134);
        Check(level.gameObject.activeSelf && level.localPosition.y>.033f,"refill cold nozzle "+cup.transform.position);
        yield return Release();
        yield return Reach(Press(hot));yield return Release();
        Check(!red.gameObject.activeSelf && blue.gameObject.activeSelf,"independent valve shutoff");
        yield return Reach(Press(cold));yield return Release();
        Check(!red.gameObject.activeSelf && !blue.gameObject.activeSelf,"both valves closed");
        Debug.Log("FURNITUREVR END failures="+failed);
        UnityEditor.EditorApplication.Exit(failed);
    }

    Bounds BoundsOf(FreeGrab416 prop)
    {
        var coll=prop.GetComponentsInChildren<Collider>().Where(c=>c.enabled&&!c.isTrigger).ToArray();
        if(coll.Length==0)return new Bounds(prop.transform.position,Vector3.one*.07f);
        var b=coll[0].bounds;
        foreach(var c in coll.Skip(1))b.Encapsulate(c.bounds);
        return b;
    }
    Vector3 Near(FreeGrab416 prop,bool isLeft)
    {
        var b=BoundsOf(prop);
        var p=b.center+new Vector3(.0f,Mathf.Max(.035f,b.extents.y+.035f),(isLeft?-.65f:.65f)*b.extents.z);
        return offset.InverseTransformPoint(p);
    }
    IEnumerator Carry(FreeGrab416 prop,Vector3 destination,bool isLeft,int frames)
    {
        var controller=isLeft?left:right;
        var diff=destination-prop.transform.position;
        var target=controller+offset.InverseTransformVector(diff);
        for(int k=1;k<=frames;k++)
        {
            var v=Vector3.Lerp(controller,target,k/(float)frames);
            if(isLeft)left=v;else right=v;
            yield return null;
        }
        yield return Wait(12);
    }
}
#endif





