// Standalone-only QA: optical controller inputs are sent to a virtual keyboard/mouse.
// No test work or recording during ordinary play. The first route never relocates
// the player; the grid sweep stations the player in each public corridor, then
// uses the real key, handle, standing capsule and forward input to cross each sill.
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DormFire.Desktop;
using DormFire.Room416;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

[DefaultExecutionOrder(-450)]
public sealed class RoomsProbe : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (!System.Environment.GetCommandLineArgs().Contains("-roomsProbe")) return;
        Time.captureFramerate=60;
        new GameObject("Rooms probe").AddComponent<RoomsProbe>();
    }

    DesktopPlayer player;
    CharacterController body;
    Camera cam;
    Keyboard keyboard;
    Mouse mouse;
    RoomStream416 stream;
    Interaction416 rig;
    ExteriorLock606 entry;
    Transform eye, A, B, C;
    Transform Anchor(string id) => stream.transform.Find(id);
    int checks, errors, walked, probed, peak, least=999, peakActiveBodies, hiddenBays, yardWindows;
    bool down, walking, monitorHand, handLost;
    Vector2 pixels;
    float wheel;
    string shots;
    List<double> samples=new();
    Vector3 placed, journalHome;
    Vector3 P => player.transform.position;
    float Open => Quaternion.Angle(rig.door.localRotation,Quaternion.identity);
    Vector3 At(Transform room,float x,float z) => room.TransformPoint(x,0,z);
    bool AtRoom(Transform a) => stream.Current==a && (rig.transform.position-a.position).sqrMagnitude<.0001f &&
        Quaternion.Angle(rig.transform.rotation,a.rotation)<.1f;
    float Drawer(Transform a) => a.InverseTransformPoint(rig.drawer.position).x+1.215f;
    FreeGrab416[] Props() => FindObjectsByType<FreeGrab416>(FindObjectsSortMode.None);
    bool HeldBook(FreeGrab416 prop) => prop.Held && prop.name.Contains("Journal");
    bool OneBookInHand() => Props().Count(HeldBook)==1;
    int BooksAt(Vector3 pos,float radius=.25f) => Props().Count(t=>t.name.Contains("Journal") && Vector3.Distance(pos,t.transform.position)<radius);

    void InspectBook(string label, Transform source)
    {
        var center=source.TransformPoint(journalHome);
        Debug.Log("ROOMTEST JOURNAL "+label+" player="+P.ToString("F3")+" desk="+center.ToString("F3")+
            " active="+rig.journal.gameObject.activeInHierarchy+" local="+source.InverseTransformPoint(rig.journal.position).ToString("F3")+
            " count="+BooksAt(center)+" other="+string.Join("; ",Props().Where(p=>p.name.Contains("Journal")).Select(p=>p.name+p.transform.position.ToString("F3")+" held="+p.Held)));
    }

    void Update()
    {
        if(!player)return;
        InputSystem.Update();
        InputState.Change(mouse,new MouseState { buttons=(ushort)(!player.Captured||down?1:0),delta=pixels,scroll=new(0,wheel) });
        InputState.Change(keyboard,walking?new KeyboardState(Key.W):new KeyboardState());
        mouse.MakeCurrent();keyboard.MakeCurrent();pixels=default;wheel=0;
        if(monitorHand && !handLost && !OneBookInHand()) handLost=true;
        if(stream)
        {
            peak=Mathf.Max(peak,stream.PreviewCount);
            least=Mathf.Min(least,stream.PreviewCount);
        }
    }
    void Check(bool ok,string what)
    {
        checks++;
        if(!ok)errors++;
        Debug.Log("ROOMTEST "+(ok?"PASS ":"FAIL ")+what+(ok?"":$" pos={P:F3} current={stream.Current?.name} angle={Open:F1}"));
    }
    void Aim(Vector3 target)
    {
        var a=Quaternion.LookRotation(target-eye.position).eulerAngles;
        pixels=new Vector2(Mathf.DeltaAngle(eye.eulerAngles.y,a.y),-Mathf.DeltaAngle(eye.eulerAngles.x,a.x))*10;
    }
    IEnumerator Wait(int n=5){while(n-->0)yield return null;}
    IEnumerator Walk(Vector3 goal, string label)
    {
        int limit=240;
        while(limit-->0)
        {
            var dir=Vector3.ProjectOnPlane(goal-P,Vector3.up);
            if(dir.magnitude<.044f)break;
            Aim(eye.position+dir);walking=true;yield return null;
        }
        walking=false;yield return Wait(4);
        Check(Vector3.Distance(P,goal)<.105f,label);
    }
    void Station(Transform a,float x,float z)
    {
        body.enabled=false;
        player.transform.position=At(a,x,z);
        body.enabled=true;
        Physics.SyncTransforms();
        Aim(a.TransformPoint(-.09f,.95f,0));
    }
    void Shot(string name)
    {
        if(string.IsNullOrWhiteSpace(shots))return;
        Directory.CreateDirectory(shots);
        var last=RenderTexture.active;
        var target=RenderTexture.GetTemporary(1280,800,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Default,4);
        var tex=new Texture2D(1280,800,TextureFormat.RGB24,false);
        var prev=cam.targetTexture;cam.targetTexture=target;cam.Render();RenderTexture.active=target;
        tex.ReadPixels(new Rect(0,0,1280,800),0,0); tex.Apply();
        File.WriteAllBytes(Path.Combine(shots,name+".jpg"),tex.EncodeToJPG(93));
        cam.targetTexture=prev;RenderTexture.active=last;RenderTexture.ReleaseTemporary(target);Destroy(tex);
    }
    IEnumerator Drag(Vector3 contact,float x,float y,int wait)
    {
        Aim(contact); yield return Wait(5);
        down=true; yield return Wait(3);pixels=new(x,y);
        yield return Wait(wait);down=false;yield return Wait(6);
    }
    IEnumerator Enter(Transform a)
    {
        yield return Walk(At(a,-.43f,-.98f),a.name+" approach");
        Aim(a.TransformPoint(-.08f,.96f,0));yield return Wait(10);
        Check(AtRoom(a)&&entry.Inserted&&Open<.1f,a.name+" ready before sill");
        Shot(a.name+"-door");
        yield return Drag(entry.plug.position-entry.plug.forward*.02f,96,0,17);
        Check(Open>9 && Open<11 && entry.Inserted,a.name+" quarter-turn");
        yield return Drag(entry.pull.position,0,251,54);
        Check(Open>84 && entry.Angle<.1f,a.name+" bow pull opens");
        Aim(a.TransformPoint(-.35f,1.38f,3.6f));yield return Wait();Shot(a.name+"-open");
        yield return Walk(At(a,-.47f,.9f),a.name+" cross open sill");
        yield return Walk(At(a,.05f,1.33f),a.name+" interior");
        Check(AtRoom(a)&&rig.journal.gameObject.activeInHierarchy&&Drawer(a)<.01f,a.name+" independent default layout");
    }
    IEnumerator Exit(Transform a)
    {
        yield return Walk(At(a,-.47f,.93f),a.name+" align");
        yield return Walk(At(a,-.47f,-.93f),a.name+" leave");
    }
    IEnumerator Route()
    {
        Check(AtRoom(A)&&Camera.allCamerasCount==1&&Vector3.Distance(P,At(A,.08f,1.22f))<.08f,"spawn in 21/606");
        yield return Walk(At(A,.06f,1.31f),"clear interior swing");
        Aim(rig.knob.position);yield return Wait(4);
        down=true;yield return Wait(4);pixels=new(49,0);yield return Wait(11);pixels=new(0,-265);yield return Wait(58);
        down=false;yield return Wait(6);Check(Open>84,"open 606 from inside");
        yield return Exit(A);
        yield return Enter(B);
        InspectBook("608 before leaving", B);
        yield return Exit(B);
        yield return Walk(At(A,-.47f,-.92f),"606 door approach, leave 608 open");
        Aim(A.TransformPoint(-.41f,1.15f,1.07f));yield return Wait(5);
        Check(AtRoom(A)&&Open>84,"606 stayed open while in 608");
        yield return Walk(At(A,-.47f,.92f),"reenter 606");
        yield return Walk(At(A,.04f,1.45f),"606 aisle");
        yield return Walk(At(A,.045f,4.49f),"606 C desk");
        if(errors>0)yield break;
        Aim(rig.journal.position+Vector3.up*.025f);yield return Wait(7);down=true;yield return Wait(8);
        Check(OneBookInHand(),"pick red journal in 606");
        if(!OneBookInHand()){down=false;yield break;}
        for(int i=0;i<18;i++){wheel=-120;yield return null;}
        yield return Wait(8);monitorHand=true;
        yield return Walk(At(A,.03f,1.5f),"carry to entrance");
        yield return Exit(A);
        yield return Walk(At(B,-.47f,-.95f),"carry to 608");
        Aim(B.TransformPoint(-.45f,1.30f,2.7f));yield return Wait(8);
        Shot("Book-transfer");Check(OneBookInHand(),"continuous grip in gallery");
        yield return Walk(At(B,-.47f,.92f),"carry across 608 sill");
        yield return Walk(At(B,.04f,1.45f),"carry to 608 aisle");
        yield return Walk(At(B,.04f,3.22f),"carry inside 608");
        Check(AtRoom(B)&&!handLost&&OneBookInHand(),"single journal held throughout 606 to 608");
        monitorHand=false;
        Aim(B.TransformPoint(.04f,.25f,3.68f));yield return Wait(20);
        down=false;yield return Wait(126);
        var carried=Props().Where(p=>p.name.Contains("Journal")).OrderBy(p=>Vector3.Distance(p.transform.position,P)).FirstOrDefault();
        placed=carried?carried.transform.position:Vector3.zero;
        InspectBook("608 at drop",B);
        Check(carried && !carried.Held && Vector3.Distance(placed,P)<1.1f && Mathf.Abs(placed.y-B.position.y)<.12f &&
            BooksAt(B.TransformPoint(journalHome))==1,"608 has native journal and placed 606 journal "+placed.ToString("F3"));
        Aim(placed);yield return Wait(4);Shot("Book-dropped");
        yield return Walk(At(B,.04f,1.46f),"608 door while journal remains");
        yield return Exit(B);
        yield return Walk(At(B,-.47f,-1.77f),"corridor center");
        yield return Walk(At(C,-.47f,-1.91f),"opposite side 603");
        yield return Enter(C);
        yield return Walk(At(C,.12f,1.12f),"603 switch position");
        yield return Drag(rig.transform.Find("Entry/Switch1").position,0,0,15);
        Check(Shader.GetGlobalVector("_Room416Off").x>.96f,"603 opposite-side room light off");
        yield return Walk(At(C,.53f,1.16f),"603 dispenser position");
        yield return Drag(rig.transform.Find("Entry/WaterCooler/ValveCold").TransformPoint(0,.008f,.056f),0,0,15);
        Check(rig.transform.Find("Flow").gameObject.activeSelf,"603 cold tap flowing");
        yield return Walk(At(C,.04f,1.40f),"603 aisle");
        yield return Walk(At(C,.04f,4.71f),"603 opposite-side C desk");
        Aim(C.TransformPoint(-.4f,1,4.66f));yield return Wait(6);Shot("Room603");
        yield return Drag(rig.drawer.position+C.TransformVector(.045f,.026f,0),0,-190,26);
        Check(Drawer(C)>.39f&&Drawer(C)<.41f,"603 mirrored drawer moves toward aisle "+Drawer(C).ToString("F3"));
        yield return Walk(At(C,.04f,1.36f),"603 walk back");
        yield return Exit(C);
    }
    void Finish()
    {
        Debug.Log($"ROOMTEST END checks={checks} failures={errors} anchors={probed} entered={walked} minPreview={least} maxPreview={peak} peakActiveBodies={peakActiveBodies}");
        Application.Quit(errors==0?0:1);
    }
    List<Transform> Survey()
    {
        var ids=new HashSet<string>();
        var selected=new List<Transform>();
        foreach(int b in new[]{20,21}) for(int f=0;f<7;f++) foreach(int side in new[]{-1,1}) for(int i=0;i<14;i++)
        {
            if(side<0 && (i<3||i>11||f==1&&i==10))continue;
            int number=100*f+(side==1?28:25)-2*i;
            string name=$"{b}_{f}F_{number:D3}";
            var anchor=Anchor(name);
            if(!anchor){Check(false,"missing "+name);continue;}
            ids.Add(name);selected.Add(anchor);
            var sign=b==21?1:-1;
            Vector3 expected=new((i-7)*4.2f+(side<0?(b==21?3.26f:5.14f):0),f*3.4f,(b==20?-40:0)+sign*(side==1?2.14f:-1.54f));
            if(Vector3.Distance(anchor.position,expected)>.01f || Vector3.Dot(anchor.forward,Vector3.forward)*sign*side<.99f)
                Check(false,"incorrect orientation/origin "+name+" world="+anchor.position.ToString("F3"));
        }
        Check(selected.Count==320&&ids.Count==320&&stream.transform.Cast<Transform>().Count(t=>ids.Contains(t.name))==320,
            "all unique 320 authored bays match Dorm20/Dorm21 source map, excluding bridges");
        return selected;
    }
    IEnumerator SweepOne(Transform a)
    {
        bool revisit=a==A||a==B||a==C;
        Station(a,-.425f,-.951f);
        var tic=Time.realtimeSinceStartupAsDouble;
        yield return null;
        yield return null;
        samples.Add((Time.realtimeSinceStartupAsDouble-tic)*1000.0);
        yield return Wait(3);probed++;
        if(!AtRoom(a)||!entry.Inserted || Vector3.Distance(entry.key.transform.position,entry.plug.position)>.001f || !entry.key.gameObject.activeInHierarchy)
        {
            Check(false,"lease or key at "+a.name);
            yield break;
        }
        if(!revisit)
        {
            Vector3 start=a.TransformPoint(-.47f,1.22f,-.8f);
            if(Open>.1f||!Physics.Raycast(start,a.forward,out var h,1.4f,1,QueryTriggerInteraction.Ignore)||!h.transform.IsChildOf(rig.door))
            {
                Check(false,"no closed physical door "+a.name);
                yield break;
            }
            Aim(entry.plug.position-entry.plug.forward*.02f);yield return Wait(2);
            down=true;yield return Wait(2);pixels=new(98,0);yield return Wait(4);
            if(Open<9.8f || Open>10.1f || entry.Angle!=90)
            {
                Check(false,"clockwise unlock "+a.name+" key="+entry.Angle);
                down=false; yield return Wait(7);yield break;
            }
            down=false;yield return Wait(6);Aim(entry.pull.position);yield return Wait(2);
            down=true;yield return Wait(2);pixels=new(0,250);yield return Wait(18);
            down=false;yield return Wait(2);
        }
        if(!AtRoom(a)||Open<84||entry.Angle>.01f)
        {
            Check(false,"opening/return "+a.name);
            yield break;
        }
        var goal=At(a,-.47f,.97f);
        for(int step=0;step<28;step++)
        {
            var go=Vector3.ProjectOnPlane(goal-P,Vector3.up);
            if(go.magnitude<.064f)break;
            Aim(eye.position+go);walking=true;yield return null;
        }
        walking=false;yield return Wait(3);
        var props=Props();
        var active=props.Count(p=>p.isActiveAndEnabled);
        peakActiveBodies=Mathf.Max(peakActiveBodies,active);
        if(!AtRoom(a) || Vector3.Distance(P,goal)>.135f || !body.isGrounded ||
            active<21 || active>26 || !rig.isActiveAndEnabled ||
            props.Count(t=>!t.Body.isKinematic&&t.Body.detectCollisions)<20 ||
            !Physics.Raycast(a.TransformPoint(.02f,.65f,2.4f),Vector3.down,out var floor,.75f,1,QueryTriggerInteraction.Ignore) ||
            Mathf.Abs(floor.point.y-a.position.y)>.03f)
        {
            Check(false,"physically cross and activate "+a.name+" props="+active);
            yield break;
        }
        // At this point the detailed suite must own the view. The fixed
        // courtyard windows and their collision must survive the switch.
        if(a.Find("Exterior").gameObject.activeInHierarchy){
            Check(false,"exterior still visible in occupied room "+a.name);
            yield break;
        }
        hiddenBays++;
        if(a.position.y<.1f && (a.position.z+20)*a.forward.z<0){
            if(!Physics.Raycast(a.TransformPoint(0,1.72f,7.38f),a.forward,out var pane,1.1f,1,QueryTriggerInteraction.Ignore)
                || pane.collider.name!="Garden glass" || Mathf.Abs(pane.distance-.8675f)>.03f){
                Check(false,$"yard glazing in {a.name}, hit {pane.collider?.name} at {pane.distance:F3}");
                yield break;
            }
            yardWindows++;
        }
        walked++;
        if(walked%40==0)Debug.Log("ROOMTEST GRID progress="+walked+" through "+a.name);
        if(a.name=="20_0F_002" || a.name=="20_5F_503" || a.name=="21_6F_628")
        {
            Aim(a.TransformPoint(.03f,1.28f,5.4f));yield return Wait(3);
            Shot(a.name+"-interior");
        }
    }
    IEnumerator Start()
    {
        yield return Wait(14);
        player=FindFirstObjectByType<DesktopPlayer>();
        cam=player.GetComponentInChildren<Camera>();eye=cam.transform;
        body=player.GetComponent<CharacterController>();
        stream=FindFirstObjectByType<RoomStream416>();
        rig=FindFirstObjectByType<Interaction416>();
        journalHome=rig.transform.InverseTransformPoint(rig.journal.position);
        entry=rig.door.GetComponent<ExteriorLock606>();
        shots=System.Environment.GetEnvironmentVariable("ROOMS_PROBE_SHOTS");
        mouse=InputSystem.AddDevice<Mouse>();keyboard=InputSystem.AddDevice<Keyboard>();
        InputSystem.settings=Instantiate(InputSystem.settings);
        InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
        InputSystem.settings.updateMode=InputSettings.UpdateMode.ProcessEventsManually;
        yield return Wait(12);
        rig.SendMessage("OnApplicationFocus",true);
        A=Anchor("21_6F_606");B=Anchor("21_6F_608");C=Anchor("21_6F_603");
        var list=Survey();
        if(errors!=0){Finish();yield break;}
        yield return Route();
        if(errors>3){Finish();yield break;}
        bool quick=System.Environment.GetCommandLineArgs().Contains("-roomsQuick");
        if(quick)list=list.Where(t=>t==A||t==B||t==C||t.name.EndsWith("03")||t.name.EndsWith("28")||t.name=="20_0F_002").ToList();
        // Relocate only at station boundaries. Crossing is input-driven; simulated
        // frame step at 20 Hz keeps the sweep bounded. Timings are real elapsed
        // 2-frame windows across approach events, NOT FPS or script-only time.
        Time.captureFramerate=20;
        yield return Wait(4);
        foreach(var a in list)
        {
            yield return SweepOne(a);
            if(errors>7){Finish();yield break;}
        }
        Check(probed==list.Count&&walked==list.Count,$"independent corridor stations {walked}/{list.Count} entered");
        Check(hiddenBays==list.Count && yardWindows==(quick?2:18),
            $"exteriors hidden on entry={hiddenBays}, fixed glazing from occupied court rooms={yardWindows}");
        Check(peak>0&&peak<=6&&peakActiveBodies<=26,$"bounded previews and active props max={peak}/{peakActiveBodies}");
        Check(FindObjectsByType<Interaction416>(FindObjectsSortMode.None).Length==1 &&
            FindObjectsByType<CharacterController>(FindObjectsSortMode.None).Length==1 && Camera.allCamerasCount==1,
            "one player, one interaction rig, one camera after sweep");
        samples.Sort();
        Debug.Log($"ROOMTEST PROBE elapsed two-frame ms at n={samples.Count}: p50={samples[samples.Count/2]:F3} p90={samples[(int)(.9*samples.Count)]:F3} p99={samples[(int)(.99*samples.Count)]:F3} max={samples.Last():F3}");
        Time.captureFramerate=60;yield return Wait(5);
        var hall=GameObject.Find("Commons").transform;
        Station(hall,21.4f,0);yield return Wait(28);
        Check(!stream.Current&&stream.PreviewCount==0&&Props().Length==0&&body.isGrounded,
            "far in Commons: no active suite, preview, or loose prop");
        Check(stream.transform.Cast<Transform>().Count(t=>t.gameObject.activeSelf&&t.Find("Exterior"))==320,
            "all 320 exterior shells restored in Commons");
        Station(C,.04f,4.67f);yield return Wait(20);
        Check(AtRoom(C)&&Drawer(C)>.39f,"603 open drawer restored after sweep");
        Check(Shader.GetGlobalVector("_Room416Off").x>.96f&&rig.transform.Find("Flow").gameObject.activeSelf,"603 lighting and cold tap restored");
        Station(Anchor("20_6F_603"),.04f,4.67f);yield return Wait(18);
        Check(Shader.GetGlobalVector("_Room416Off").x<.01f&&!rig.transform.Find("Flow").gameObject.activeSelf,"20/603 lighting and tap independent");
        Check(AtRoom(Anchor("20_6F_603"))&&Mathf.Abs(Drawer(Anchor("20_6F_603")))<.01f,
            "other building 603 independent, drawer closed");
        Check(BooksAt(placed)==0,"distant transfer released");
        Station(A,.04f,4.67f);yield return Wait(18);
        Check(AtRoom(A)&&BooksAt(A.TransformPoint(journalHome))==0&&Open>84,"606 no duplicate at home upon return");
        Station(B,.05f,2.73f);yield return Wait(25);
        InspectBook("608 after sweep",B);
        Check(AtRoom(B)&&BooksAt(placed,.15f)==1&&BooksAt(B.TransformPoint(journalHome))==1,
            "both independent 608 books after long eviction");
        Aim(placed);yield return Wait(5);down=true;yield return Wait(14);
        Check(OneBookInHand(),"re-grab migrated journal after full sweep");
        down=false;yield return Wait(5);
        Finish();
    }
}
