// Opt-in Windows corridor test. Launch with -corridorProbe -batchmode -force-d3d11.
// Optional CORRIDOR_SHOTS folder. No player teleport: all movement and door actions
// use the regular keyboard/mouse input path. Ray checks run before any door opens.
using System;
using System.Collections;
using System.IO;
using System.Linq;
using DormFire.Desktop;
using DormFire.Room416;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

[DefaultExecutionOrder(-450)]
public sealed class CorridorProbe : MonoBehaviour
{
    const string WestGatePath="NingboTech/WestGate";
    const float WestGateStartZ=-19.95f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        var args=Environment.GetCommandLineArgs();
        // Review shortcuts only. Leave the default 606 and all XR spawns alone.
        if(args.Contains("-westGateStart")){
            var gate=GameObject.Find(WestGatePath);
            var spawn=FindFirstObjectByType<DesktopSpawn>();
            if(gate && spawn && spawn.enabled)
                spawn.transform.SetPositionAndRotation(gate.transform.TransformPoint(0,.04f,WestGateStartZ),gate.transform.rotation);
        }
        else if((args.Contains("-porchStart") || args.Contains("-landingStart") || args.Contains("-bridgeStart") || args.Contains("-courtStart")) &&
            GameObject.Find("Dorm21/Street steps")){
            var spawn=FindFirstObjectByType<DesktopSpawn>();
            if(spawn && spawn.enabled){
                var point=args.Contains("-porchStart")?new Vector3(40.5f,-.44f,-20):new Vector3(29.10f,11.92f,-3.06f);
                if(args.Contains("-bridgeStart"))point=new(16.56f,3.42f,-8.61f);
                if(args.Contains("-courtStart"))point=new(35.21f,-.41f,-11.49f);
                spawn.transform.SetPositionAndRotation(point,Quaternion.LookRotation(args.Contains("-bridgeStart")?Vector3.back:Vector3.left));
            }
        }
        if(!args.Contains("-corridorProbe"))return;
        Time.captureFramerate=60;
        new GameObject("Corridor checks").AddComponent<CorridorProbe>();
    }
    DesktopPlayer player;
    CharacterController body;
    Camera cam;
    Keyboard keyboard;
    Mouse mouse;
    RoomStream416 stream;
    Interaction416 rig;
    ExteriorLock606 entry;
    Transform eye,views;
    int checks,errors,visited,legs,pairs,mapped,extras;
    bool down,walking;
    Key[] flightKeys;
    bool brake;
    Vector2 pixels,pointer;
    bool menuClick;
    string shots;
    const float H=3.4f;
    float peakOffset;
    Vector3 P=>player.transform.position;
    float Open=>Quaternion.Angle(rig.door.localRotation,Quaternion.identity);
    Transform Room(int b,int f,int n)=>stream.transform.Find($"{b}_{f}F_{f*100+n:000}");
    static int Hand(int b)=>b==21?1:-1;
    static float Head(int b)=>b==21?23.48f:25.36f;
    static Vector3 Pos(int b,float x,float y,float z)=>new Vector3(x,y,b==21?z:-40-z);

    void Update()
    {
        if(!player)return;
        InputSystem.Update();
        InputState.Change(mouse,new MouseState{position=pointer,buttons=(ushort)(menuClick||!player.Captured && !rig.GetComponent<Display416>().Open||down?1:brake?2:0),delta=pixels});
        InputState.Change(keyboard,flightKeys!=null?new KeyboardState(flightKeys):walking?new KeyboardState(Key.W):new KeyboardState());
        mouse.MakeCurrent();keyboard.MakeCurrent();pixels=default;
    }
    void Check(bool ok,string label)
    {
        checks++;
        if(!ok)errors++;
        Debug.Log("HALL "+(ok?"PASS ":"FAIL ")+label+(ok?"":$" at {P:F3} in {stream.Current?.name} open={Open:F2}"));
    }
    void Finish()
    {
        Debug.Log($"HALL END checks={checks} failures={errors} pairs={pairs} mapped={mapped} extras={extras} maxOffsetMm={1000*peakOffset:F4} legs={legs} entered={visited}");
        Application.Quit(errors==0?0:1);
    }
    void Aim(Vector3 target)
    {
        var a=Quaternion.LookRotation(target-eye.position).eulerAngles;
        pixels=new Vector2(Mathf.DeltaAngle(eye.eulerAngles.y,a.y),-Mathf.DeltaAngle(eye.eulerAngles.x,a.x))*10;
    }
    IEnumerator Wait(int n=5){while(n-->0)yield return null;}
    IEnumerator Walk(Vector3 goal,string label)
    {
        if(errors>0)yield break;
        int limit=120+Mathf.CeilToInt(Vector3.Distance(goal,P)*42);
        while(limit-->0)
        {
            var dir=Vector3.ProjectOnPlane(goal-P,Vector3.up);
            if(dir.magnitude<.047f)break;
            Aim(eye.position+dir);walking=true;yield return null;
        }
        walking=false;yield return Wait(5);
        Check(Vector3.Distance(P,goal)<.115f && body.isGrounded,label);
    }
    void Shot(string name,int width=1440,int height=900)
    {
        if(string.IsNullOrWhiteSpace(shots))return;
        Directory.CreateDirectory(shots);
        var last=RenderTexture.active;
        var target=RenderTexture.GetTemporary(width,height,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Default,4);
        var tex=new Texture2D(width,height,TextureFormat.RGB24,false);
        var prev=cam.targetTexture;
        try {
            cam.targetTexture=target;cam.Render();RenderTexture.active=target;
            tex.ReadPixels(new Rect(0,0,width,height),0,0);tex.Apply();
            File.WriteAllBytes(Path.Combine(shots,name+".jpg"),tex.EncodeToJPG(94));
        } finally {
            cam.targetTexture=prev;RenderTexture.active=last;RenderTexture.ReleaseTemporary(target);Destroy(tex);
        }
    }
    IEnumerator Frame(Vector3 target,string name)
    {
        if(errors>0)yield break;
        Aim(target);yield return Wait(8);Shot(name);
    }
    BoxCollider Leaf(Transform a)
    {
        if(!a)return null;
        var t=a==stream.Current?rig.door.Find("Leaf"):views.Find("Door "+a.name);
        return t?t.GetComponent<BoxCollider>():null;
    }
    bool CenterHit(Vector3 from, BoxCollider c, Vector3 dir)
    {
        foreach(float dx in new[]{-.30f,0,.30f})
        {
            if(!Physics.Raycast(from+Vector3.right*dx,dir,out var h,2.40f,1,QueryTriggerInteraction.Ignore) || h.collider!=c)
                return false;
        }
        return true;
    }
    void Survey()
    {
        Physics.SyncTransforms();
        Check(stream.transform.childCount==320 && GameObject.Find("Commons")!=null,"320 dorm addresses plus commons");
        foreach(var b in new[]{21,20})for(int f=0;f<=6;f++)
        {
            var level=GameObject.Find("Dorm"+b).transform.Find(f+"F");
            int n0=pairs;
            foreach (int n in new[]{3,5,7,9,11,13,15,17,19})
            {
                if(f==1 && n==5){Check(!Room(b,f,n),"no 105 in bridge "+b);continue;}
                var a=Room(b,f,n);var t=Room(b,f,n+1);
                var c=Leaf(a);var d=Leaf(t);
                if(!c||!d){Check(false,$"door missing: {b}/{f}/{n}");continue;}
                var p=c.bounds.center;var q=d.bounds.center;
                var mid=(p+q)*.5f;
                float miss=Mathf.Max(Mathf.Abs(p.x-q.x),Mathf.Abs(p.y-q.y));
                peakOffset=Mathf.Max(peakOffset,miss);
                bool ok=miss<.001f && Vector3.Dot(a.forward,t.forward)<-.9999f &&
                    CenterHit(mid,c,a.forward) && CenterHit(mid,d,t.forward);
                if(!ok)Check(false,$"physical leaf pair {a.name} {t.name} {p:F4} {q:F4}");
                if(ok){pairs++;if(f==1&&n==3)extras++;else mapped++;}
            }
            Check(pairs-n0==(f==1?8:9),$"{b}/{f}F physical pair count {pairs-n0} (left/center/right corridor sightlines)");
            var gallery=level.Find("Gallery");
            var e=gallery.Find("Electrical 628 even");
            var o=gallery.Find("Electrical 628 odd");
            var s=gallery.Find("Electrical 602 even");
            var cs=level.GetComponentsInChildren<BoxCollider>(true).Where(c=>c.name=="Hydrant").OrderBy(c=>c.bounds.center.x).ToArray();
            Check(e&&o&&s&&cs.Length==3,$"{b}/{f}F electrical panels and three cabinets");
            if(!e||!o||!s||cs.Length!=3)continue;
            float z0=b==21?0:-40;
            float Z(Vector3 p)=>(p.z-z0)*Hand(b);
            Vector3 l=cs[0].bounds.center,r=cs[2].bounds.center;
            Check(Z(e.position)>1 && Z(o.position)<-1 && Z(s.position)>1 && Z(l)>1 && Z(r)>1 &&
                e.position.x<l.x && o.position.x<l.x && l.x<Leaf(Room(b,f,28)).bounds.center.x &&
                s.position.x>r.x && r.x>Leaf(Room(b,f,2)).bounds.center.x &&
                gallery.Cast<Transform>().Count(v=>v.name.StartsWith("Electrical 6"))==3 &&
                new[]{e,o,s}.All(v=>v.GetComponentInChildren<MonoBehaviour>(true)==null&&v.GetComponentInChildren<Rigidbody>(true)==null),
                $"{b}/{f}F 628 faces opposite electric panels beyond cabinet; sequence 602-cabinet-electric; static");
            bool Probe(float x,out string tag)
            {
                bool hit=Physics.Raycast(Pos(b,x,f*H+1.4f,.25f),Vector3.back*Hand(b),out var h,2.22f,1,QueryTriggerInteraction.Ignore);
                tag=hit?h.collider.name:"";
                return hit;
            }
            Check(!Probe(-29.12f,out var w) && !Probe(Head(b),out var t2) && Probe(Head(b)+4.42f,out _),
                $"{b}/{f}F both stair mouths clear; solid plain wall opposite service end");
        }
        Check(pairs==124&&mapped==122&&extras==2,$"actual leaf alignment pairs={pairs}, including 2 preserved 103/104 bays outside map");
    }

    IEnumerator Drag(Vector3 contact,float x,float y,int wait)
    {
        Aim(contact);yield return Wait(5);
        down=true;yield return Wait(3);pixels=new(x,y);
        yield return Wait(wait);down=false;yield return Wait(7);
    }
    IEnumerator Enter(Transform a)
    {
        if(errors>0)yield break;
        yield return Walk(a.TransformPoint(-.43f,0,-.98f),a.name+" approach");
        Aim(a.TransformPoint(-.08f,.96f,0));yield return Wait(10);
        Check(stream.Current==a&&entry.Inserted&&Open<.1f,a.name+" independent lock intercept");
        yield return Drag(entry.plug.position-entry.plug.forward*.02f,96,0,17);
        Check(Open>9 && Open<11 && entry.Inserted,a.name+" quarter-turn");
        yield return Drag(entry.pull.position,0,251,54);
        Check(Open>84 && entry.Angle<.1f,a.name+" bow pull, key back at rest");
        yield return Walk(a.TransformPoint(-.47f,0,.9f),a.name+" walk inside");
        yield return Walk(a.TransformPoint(.05f,0,1.33f),a.name+" floor supported");
        Check(stream.Current==a && rig.journal.gameObject.activeInHierarchy,a.name+" full interior");
        visited++;
    }
    IEnumerator Exit(Transform a)
    {
        if(errors>0)yield break;
        yield return Walk(a.TransformPoint(-.47f,0,.93f),a.name+" align");
        yield return Walk(a.TransformPoint(-.47f,0,-.93f),a.name+" leave");
    }
    IEnumerator HeadStairs(int b,int begin,int end)
    {
        int step=end>begin?1:-1;
        bool updated=GameObject.Find("Dorm"+b+"/Street steps");
        float near=updated?-3.06f:-5f,far=updated?-4.8f:-7f;
        float za=step<0?near:far,zb=step<0?far:near,x=Head(b);
        for(int i=begin;i!=end;i+=step)
        {
            if(errors!=0)yield break;
            float y=i*H,half=y+step*H*.5f;
            string tag=b+"/602 "+i+"F to "+(i+step)+"F";
            yield return Walk(Pos(b,x,y,za),tag+" landing");
            yield return Walk(Pos(b,x+5.78f,half,za),tag+" flight");
            yield return Walk(Pos(b,x+5.78f,half,zb),tag+" turn");
            yield return Walk(Pos(b,x,y+step*H,zb),tag+" reached");
            if(errors==0)legs++;
        }
    }
    IEnumerator TailStairs(int b,int begin,int end)
    {
        int step=end>begin?1:-1;
        float xa=-29.4f+step,xb=-29.4f-step;
        for(int i=begin;i!=end;i+=step)
        {
            if(errors!=0)yield break;
            float y=i*H,half=y+step*H*.5f;
            string tag=b+"/628 "+i+"F to "+(i+step)+"F";
            yield return Walk(Pos(b,xa,y,-2.88f),tag+" landing");
            yield return Walk(Pos(b,xa,half,-7.54f),tag+" flight");
            yield return Walk(Pos(b,xb,half,-7.54f),tag+" turn");
            yield return Walk(Pos(b,xb,y+step*H,-2.88f),tag+" reached");
            if(errors==0)legs++;
        }
    }
    IEnumerator WetTour(int b)
    {
        var wet=GameObject.Find("Dorm"+b).transform.Find("6F/WetRooms");
        Vector3 At(float x,float z,float y=0)=>wet.TransformPoint(x,y,z);
        IEnumerator Go(float x,float z,string name)=>Walk(At(x,z),b+" wet "+name);
        yield return Go(2.2f,.38f,"hall approach");
        yield return Frame(At(-.79f,-1.36f,1.32f),b+"-entry-side");
        yield return Go(-.79f,.3f,"opposite 624");
        yield return Frame(At(-.79f,-1.36f,1.24f),b+"-entry");
        yield return Frame(At(-.79f,-1.36f,.04f),b+"-sill");
        yield return Go(-.79f,-2.68f,"entry");
        yield return Go(0,-2.91f,"washers");
        yield return Frame(At(0,-8.9f,.96f),b+"-wash");
        yield return Go(0,-7.87f,"rear counter");
        yield return Go(0,-5.68f,"between taps");
        yield return Frame(At(0,-1.5f,.87f),b+"-laundry");
        yield return Go(0,-2.92f,"to changing area");
        yield return Go(3.69f,-2.92f,"lockers");
        yield return Frame(At(3.69f,-8.9f,.64f),b+"-shower");
        yield return Go(3.69f,-3.96f,"first curtain");
        yield return Go(4.95f,-3.96f,"inside shower");
        yield return Go(3.69f,-3.96f,"out of shower");
        yield return Go(3.69f,-8.43f,"bath window");
        yield return Go(3.69f,-6.08f,"between curtains");
        yield return Frame(At(3.69f,-1.5f,.86f),b+"-lockers");
        yield return Go(3.69f,-2.92f,"return past lockers");
        yield return Go(0,-2.92f,"return to laundry");
        yield return Go(-.79f,-2.58f,"to restroom");
        yield return Go(-3.32f,-2.58f,"stall 1");
        yield return Frame(At(-3.35f,-8.9f,.48f),b+"-wc");
        yield return Go(-3.32f,-8.42f,"restroom window");
        yield return Go(-3.32f,-2.58f,"return past urinals");
        yield return Go(-.79f,-2.58f,"exit restroom");
        yield return Go(-.79f,.30f,"back to corridor");
    }

    IEnumerator Ends(int b)
    {
        float y=6*H;
        yield return WetTour(b);
        yield return Walk(Pos(b,-25.6f,y,.30f),b+" toward high numbers");
        yield return Frame(Pos(b,-33.75f,y+1.39f,.30f),b+"-628-wide");
        yield return Walk(Pos(b,-27.62f,y,.30f),b+" END628");
        yield return Frame(Pos(b,-33.75f,y+1.41f,.30f),b+"-628");
        yield return Walk(Pos(b,-30.01f,y,.30f),b+" near double panels");
        yield return Frame(Pos(b,-33.75f,y+1.32f,.33f),b+"-628-near");
        yield return Walk(Pos(b,-29.12f,y,.30f),b+" face tail stair");
        yield return Frame(Pos(b,-29.12f,y+1.20f,-5.5f),b+"-628-stair");
        yield return Walk(Pos(b,-29.12f,y,-2.60f),b+" 628 landing");
        yield return TailStairs(b,6,5);
        yield return TailStairs(b,5,6);
        yield return Walk(Pos(b,-29.12f,y,-2.60f),b+" 628 top");
        yield return Walk(Pos(b,-29.12f,y,.30f),b+" return from 628");
        yield return Walk(Pos(b,-2.3f,y,.30f),b+" pass midline");
        yield return Frame(Pos(b,24f,y+1.38f,.30f),b+"-gallery");
        yield return Walk(Pos(b,Head(b)-2.65f,y,.30f),b+" before head");
        yield return Frame(Pos(b,Head(b)+7.16f,y+1.38f,.30f),b+"-602-wide");
        yield return Walk(Pos(b,Head(b)+.41f,y,.27f),b+" END602");
        yield return Frame(Pos(b,Head(b)+7.16f,y+1.32f,.29f),b+"-602");
        yield return Walk(Pos(b,Head(b)+1.4f,y,.40f),b+" at 602");
        yield return Frame(Pos(b,Head(b)+7.16f,y+1.38f,.32f),b+"-602-near");
        yield return Walk(Pos(b,Head(b)-1.3f,y,.97f),b+" 602 stair overlook");
        yield return Frame(Pos(b,Head(b)+1.26f,y+1.41f,-1.65f),b+"-602-stair");
        yield return Walk(Pos(b,Head(b),y,.30f),b+" align head");
    }
    IEnumerator LinkLevel(int b)
    {
        // The two new ends occupy former outdoor space. Check low-floor
        // clearance with the real walker, not just the 6F floor plan.
        foreach(bool tail in new[]{false,true})
        {
            float end=tail?-33.75f:Head(b)+7.16f;
            int inward=tail?1:-1;
            string tag=b+"-1F-"+(tail?"128":"102");
            yield return Walk(Pos(b,tail?-25.6f:Head(b)-2.65f,H,.30f),tag+" approach");
            yield return Frame(Pos(b,end,H+1.42f,.30f),tag+"-wide");
            bool clear=true;
            foreach(var height in new[]{.5f,1.43f,2.2f})
            foreach(var lane in new[]{-.5f,.3f,1.1f})
            {
                var from=Pos(b,end+inward*3.57f,H+height,lane);
                if(!Physics.Raycast(from,Vector3.left*inward,out var hit,3.72f,1,QueryTriggerInteraction.Ignore) ||
                    hit.distance<3.44f || hit.collider.name!=(height<.9f?"Sill":"Glass"))clear=false;
            }
            Check(clear,tag+" clear sightlines to both sill and glass");
            yield return Walk(Pos(b,end+inward*3.35f,H,.30f),tag+" service bay");
            yield return Frame(Pos(b,end,H+1.36f,.30f),tag+"-near");
            yield return Walk(Pos(b,end+inward*.80f,H,.30f),tag+" at window");
        }
    }
    IEnumerator CampusWalk()
    {
        // The atrium stairs turn 90 degrees on the lower landing.
        var path=new[]{
            new Vector3(16.8f,H,-14.47f),new Vector3(17.98f,H,-14.47f),
            new Vector3(25.43f,.85f,-14.47f),new Vector3(25.43f,0,-18.25f),
            new Vector3(25.43f,0,-20),new Vector3(29,0,-20),
            new Vector3(33.4f,-.46f,-20),new Vector3(38,-.46f,-20),
            new Vector3(38,-.46f,1)
        };
        for(int i=0;i<path.Length;i++){
            yield return Walk(path[i],"NingboTech outbound "+i);
            if(i==5)yield return Frame(new Vector3(55,2,-20),"Lobby-to-campus");
        }
        yield return Frame(new Vector3(29,8,-23),"Campus-return");
        for(int j=path.Length-2;j>=0;j--)yield return Walk(path[j],"NingboTech return "+j);
    }
    IEnumerator FlightChecks()
    {
        var display=rig.GetComponent<Display416>();
        var home=eye.position;
        var heading=eye.rotation;
        var feet=P;
        float fov=cam.fieldOfView,near=cam.nearClipPlane;
        foreach(string id in new[]{"display.pc.limitKmh","display.pc.viewLimited"})
        {
            int before=PlayerPrefs.GetInt(id,-1);
            Application.quitting+=()=>{
                if(before<0)PlayerPrefs.DeleteKey(id);
                else PlayerPrefs.SetInt(id,before);
                PlayerPrefs.Save();
            };
        }
        IEnumerator Tap(Key key)
        {
            flightKeys=new[]{key};yield return Wait(3);flightKeys=null;yield return Wait(3);
        }
        IEnumerator Menu()
        {
            yield return Tap(Key.F2);
            yield return Tap(Key.UpArrow);
            yield return Tap(Key.RightArrow);
        }
        yield return Menu();
        Check(display.Open && display.DroneMenu && !display.Flying,"submenu does not launch");
        yield return Tap(Key.UpArrow);yield return Tap(Key.LeftArrow);
        Check(display.Open && !display.DroneMenu,"back returns to settings");
        Shot("FlightMenu");
        yield return Tap(Key.Enter);
        yield return Tap(Key.RightArrow);
        Check(display.Open && display.Flying,"menu enables FPV");
        yield return Tap(Key.DownArrow);
        for(int i=0;i<12;i++)yield return Tap(Key.LeftArrow);
        Check(display.LimitKmh==5,"minimum speed setting");
        for(int i=0;i<12;i++)yield return Tap(Key.RightArrow);
        Check(display.LimitKmh==60,"maximum speed setting");
        yield return Tap(Key.DownArrow);
        if(!display.ViewLimited)yield return Tap(Key.RightArrow);
        yield return Tap(Key.UpArrow);
        Shot("FlightSettings");
        yield return Tap(Key.F2);
        flightKeys=new[]{Key.W,Key.LeftShift};
        yield return Wait(34);
        Shot("FlightBridge");
        yield return Wait(30);
        var previous=eye.position;
        yield return Wait(6);
        float measured=Vector3.Distance(previous,eye.position)*36;
        Check(measured>59 && measured<=60.01f,$"boost limit {measured:F2} km/h");
        var release=eye.position;
        Check(Vector3.Distance(release,home)>4 && cam.fieldOfView>fov+5 && Vector3.Distance(P,feet)<.01f,"boost and stationary pilot");
        flightKeys=null;yield return Wait(6);
        Check(Vector3.Distance(eye.position,release)>1,"coasting");
        brake=true;yield return Wait(24);
        var still=eye.position;yield return Wait(6);
        Check(Vector3.Distance(eye.position,still)<.02f,"brake");
        brake=false;
        pixels=new(0,1800);yield return Wait(3);
        Check(eye.forward.y>.99f && eye.up.y>0,"limited view stops upright");
        pixels=new(0,-890);yield return Wait(3);
        yield return Menu();
        yield return Tap(Key.DownArrow);
        for(int i=0;i<6;i++)yield return Tap(Key.LeftArrow);
        yield return Tap(Key.DownArrow);yield return Tap(Key.RightArrow);
        Check(display.LimitKmh==30 && !display.ViewLimited,"change speed and unlock pitch while flying");
        Shot("FlightFree");
        yield return Tap(Key.F2);
        Check(PlayerPrefs.GetInt("display.pc.limitKmh")==30 && PlayerPrefs.GetInt("display.pc.viewLimited")==0,"save flight settings");
        for(int i=0;i<20;i++){pixels=new(0,90);yield return null;}
        yield return Wait(4);
        Check(eye.up.y<-.999f && Vector3.Dot(eye.forward,heading*Vector3.forward)<-.999f,"upward 180 inverted");
        Shot("FlightInverted");
        var inverted=eye.rotation;
        pixels=new(150,0);yield return Wait(3);
        Check(Vector3.Dot(eye.forward,inverted*Vector3.right)>.24f,"turn right in inverted camera space");
        pixels=new(-150,0);yield return Wait(3);
        flightKeys=new[]{Key.W,Key.LeftShift};yield return Wait(66);
        previous=eye.position;yield return Wait(6);flightKeys=null;
        measured=Vector3.Dot(eye.position-previous,inverted*Vector3.forward)*36;
        Check(measured>29 && measured<=30.01f && eye.up.y<-.99f,$"inverted forward {measured:F2} km/h");
        brake=true;yield return Wait(30);brake=false;
        pixels=new(0,1800);yield return Wait(3);
        Check(Quaternion.Angle(eye.rotation,heading)<.1f,"full pitch loop");
        pixels=new(0,-1800);yield return Wait(3);
        Check(eye.up.y<-.999f,"downward 180 inverted");
        yield return Menu();
        yield return Tap(Key.DownArrow);yield return Tap(Key.DownArrow);
        previous=eye.position;
        yield return Tap(Key.LeftArrow);
        Check(display.ViewLimited && eye.up.y>.999f && Vector3.Distance(previous,eye.position)<.001f &&
            Vector3.Dot(eye.forward,inverted*Vector3.forward)>.999f,"relock upright without moving or reversing");
        yield return Tap(Key.UpArrow);yield return Tap(Key.UpArrow);
        yield return Tap(Key.LeftArrow);yield return Tap(Key.F2);
        Check(!display.Flying && Vector3.Distance(home,eye.position)<.01f && Mathf.Abs(cam.fieldOfView-fov)<.01f &&
            Mathf.Abs(cam.nearClipPlane-near)<.001f && Quaternion.Angle(eye.rotation,heading)<.1f,"flight exit restores camera");

        // Fly straight to the bridge window, keep pushing, then look down
        // the passage with the near plane parallel to the direction of travel.
        yield return Menu();yield return Tap(Key.RightArrow);yield return Tap(Key.F2);
        flightKeys=new[]{Key.W,Key.LeftShift};yield return Wait(30);
        flightKeys=null;brake=true;yield return Wait(30);brake=false;
        var window=FindObjectsByType<BoxCollider>(FindObjectsSortMode.None)
            .Where(c=>c.name=="Link glass").OrderBy(c=>c.bounds.SqrDistance(eye.position)).First();
        float sideSign=Mathf.Sign(window.bounds.center.x-eye.position.x);
        flightKeys=new[]{sideSign>0?Key.A:Key.D,Key.LeftShift};yield return Wait(60);
        flightKeys=null;yield return Wait(18);
        float clearance=Vector3.Distance(window.ClosestPoint(eye.position),eye.position);
        Check(clearance>=.055f && clearance<.058f,$"bridge held strafe gap {clearance*1000:F2} mm");
        float cornerGap=float.MaxValue;
        foreach(float x in new[]{0f,1f})foreach(float y in new[]{0f,1f})
        {
            var corner=cam.ViewportToWorldPoint(new(x,y,cam.nearClipPlane));
            cornerGap=Mathf.Min(cornerGap,sideSign*(window.bounds.center.x-corner.x)-window.bounds.extents.x);
        }
        Check(cornerGap>.025f,$"all near corners outside glass min {cornerGap*1000:F2} mm");
        Shot("WallClearance");
        yield return Menu();yield return Tap(Key.LeftArrow);yield return Tap(Key.F2);

        var flight=new Flight416(cam,null,player);
        Vector3 origin=new(0,500,0);
        var fixtures=new GameObject("Flight fixtures");
        void Wall(Vector3 offset,Vector3 size)
        {
            var wall=new GameObject("Test wall").AddComponent<BoxCollider>();
            wall.transform.SetParent(fixtures.transform);
            wall.transform.position=origin+offset;
            wall.size=size;
            Physics.SyncTransforms();
        }
        Wall(Vector3.forward*.5f,new(3,3,.002f));
        Vector3 p=origin,v=Vector3.forward*24;
        flight.Sweep(ref p,ref v,.05f);
        Check(v.magnitude<.001f && p.z<=.4441f && p.z>.441f,"2mm wall at 24 m/s with lens clearance");
        p=origin;v=new(14,0,14);
        flight.Sweep(ref p,ref v,.05f);
        Check(Mathf.Abs(v.x-14)<.001f && Mathf.Abs(v.z)<.001f && Mathf.Abs(p.x-.7f)<.001f,"oblique slide uses remaining time");
        p=origin+Vector3.forward*.40f;v=new(22,0,2);
        flight.Sweep(ref p,ref v,.05f);
        Check(v.magnitude>21.9f && p.z<=.4441f && p.z>.441f,"graze retains momentum and clearance");
        p=origin+Vector3.forward*.485f;v=default;
        flight.Sweep(ref p,ref v,.05f);
        Check(p.z<=.4441f && p.z>.441f,"recover overlap at launch while stationary");
        Wall(Vector3.right*.55f,new(.004f,3,3));
        p=origin;v=new(15,5,15);
        flight.Sweep(ref p,ref v,.05f);
        Check(Vector3.Distance(v,Vector3.up*5)<.001f && p.x<=.4931f && p.z<=.4441f,"two-face crease");
        foreach(int side in new[]{-1,1})Wall(new(side*.502f,0,-.3f),new(1,1,.1f));
        p=origin;v=Vector3.back*24;
        flight.Sweep(ref p,ref v,.05f);
        Check(p.z>-.25f && p.z<-.18f,"4mm slot blocks shell");
        foreach(int side in new[]{-1,1})Wall(new(side*.56f,-1.5f,-.3f),new(1,1,.1f));
        p=origin-Vector3.up*1.5f;v=Vector3.back*24;
        flight.Sweep(ref p,ref v,.05f);
        Check(p.z< -1.19f,"120mm slot clears 110mm shell");
        Destroy(fixtures);
        var guard=FindObjectsByType<BoxCollider>(FindObjectsSortMode.None)
            .First(c=>c.name=="Ramp guard" && Mathf.Abs(c.size.z-2.2f)<.01f);
        p=guard.transform.TransformPoint(new Vector3(-.25f,0,0));
        v=guard.transform.right*10;
        flight.Sweep(ref p,ref v,.05f);
        Check(guard.transform.InverseTransformPoint(p).x>.23f,"porch passes between railing posts");
        p=guard.transform.TransformPoint(new Vector3(-.25f,0,guard.size.z/26));
        v=guard.transform.right*10;
        flight.Sweep(ref p,ref v,.05f);
        Check(guard.transform.InverseTransformPoint(p).x<-.055f,"porch strikes railing post");
        flight.Dispose();
        Finish();
    }
    IEnumerator AxisCheck()
    {
        var display=rig.GetComponent<Display416>();
        var map=GameObject.Find("NingboTech").transform;
        Check(map.Find("AX · 01 西门与钟楼") && map.Find("N26 · 08 科研大楼"),"Axis and research building");
        var keys=new[]{"far","scenery","preheat","angle","horizontal","vertical","invert","drag","drone"};
        foreach(var field in keys){
            string id="display.pc."+field;
            int before=PlayerPrefs.GetInt(id,-1);
            Application.quitting+=()=>{
                if(before<0)PlayerPrefs.DeleteKey(id);
                else PlayerPrefs.SetInt(id,before);
                PlayerPrefs.Save();
            };
        }
        IEnumerator Tap(Key key){
            flightKeys=new[]{key};yield return Wait(3);flightKeys=null;yield return Wait(3);
        }
        IEnumerator Click(float x,float y){
            var offset=new Vector3(x,-y,0)*DisplayPanel416.PCScale(cam);
            pointer=cam.WorldToScreenPoint(eye.TransformPoint(offset+Vector3.forward*1.35f));
            yield return Wait(2);menuClick=true;yield return Wait(2);menuClick=false;yield return Wait(2);
        }
        yield return Tap(Key.F2);
        Shot("Settings");
        Check(display.Open && !player.Captured,"cursor released");
        yield return Tap(Key.UpArrow);yield return Tap(Key.UpArrow);yield return Tap(Key.UpArrow);
        yield return Tap(Key.Enter);
        yield return Click(-100,27);
        Shot("Distances");
        Check(cam.farClipPlane==800,"reset view distance");
        yield return Click(287,-177);
        Check(cam.farClipPlane==900,"mouse increases far clip");
        var items=map.GetComponentsInChildren<LODGroup>();
        var tree=items.First(g=>g.GetComponent<MeshFilter>().sharedMesh.name.StartsWith("AX 林木"));
        Check(items.Length>6000 && tree.GetComponent<Renderer>().sharedMaterial.GetTexture("_Leaves") is Texture2DArray leaf && leaf.depth==5,
            "Axis foliage textures and detail groups");
        int Count()=>items.Count(g=>g.GetComponent<Renderer>().enabled);
        int beforeCount=Count();
        yield return Click(95,-126);yield return Click(95,-126);
        Check(Count()<beforeCount,"scenery radius reduces active detail");
        yield return Click(287,-75);yield return Click(287,-24);
        Check(cam.fieldOfView==75,"change vertical field of view");
        yield return Click(-100,78);
        yield return Click(-100,129);
        yield return Click(-100,78);
        Shot("Mouse");
        yield return Click(287,-177);yield return Click(95,-126);yield return Click(220,-75);
        yield return Click(287,-24);yield return Click(287,27);
        Check(Vector2.Distance(player.lookScale,new Vector2(1.1f,-.9f))<.001f && Mathf.Abs(display.DragScale-1.1f)<.001f,"mouse axis, invert and drag");
        yield return Tap(Key.F2);
        Check(!display.Open && player.Captured,"resume control");
        Check(PlayerPrefs.GetInt("display.pc.far")==900 && PlayerPrefs.GetInt("display.pc.preheat")==70 &&
              PlayerPrefs.GetInt("display.pc.drone")==110,"persist settings");
        var start=eye.eulerAngles;
        pixels=new Vector2(20,20);yield return Wait(3);
        Check(Mathf.Abs(Mathf.DeltaAngle(start.y,eye.eulerAngles.y)-2.2f)<.02f &&
              Mathf.Abs(Mathf.DeltaAngle(start.x,eye.eulerAngles.x)-1.8f)<.02f,"scaled mouse movement");
        if(!string.IsNullOrEmpty(shots)){
            void View(Vector3 from,Vector3 to,string name){
                var save=eye.position;var rotation=eye.rotation;
                eye.SetPositionAndRotation(from,Quaternion.LookRotation(to-from));
                Shot(name);
                eye.SetPositionAndRotation(save,rotation);
            }
            var nearby=items.Where(g=>g.GetComponent<Renderer>().enabled && g.GetComponent<MeshFilter>().sharedMesh.name.StartsWith("AX 林木"))
                .OrderBy(g=>Vector3.Distance(eye.position,g.transform.position)).FirstOrDefault();
            if(nearby){
                var center=nearby.GetComponent<Renderer>().bounds.center;
                View(center+new Vector3(9,-2,5),center,"AxisTree");
            }
            View(new(75,46,15),new(0,9,-20),"DormAxis");
            View(new(88,125,-125),new(424,10,-30),"CampusAxis");
        }
        Finish();
    }
    IEnumerator WestGateCheck()
    {
        var root=GameObject.Find(WestGatePath);
        Check(root,"west gate present");
        if(!root){Finish();yield break;}
        var gate=root.transform;
        Vector3 Point(float x,float y,float z)=>gate.TransformPoint(x,y,z);
        Check(body.isGrounded && Vector3.Distance(P,Point(0,0,WestGateStartZ))<.1f &&
            !stream.Current,"start on west forecourt");
        Check(Vector3.Dot(eye.forward,gate.forward)>.999f,"look into west gate");
        Shot("Start");

        // Compare to the rectilinear panorama projection without moving the player.
        if(!string.IsNullOrWhiteSpace(shots)){
            const int width=2160,height=1000;
            const float focalPixels=623.538f;
            var position=eye.position;
            var rotation=eye.rotation;
            float fov=cam.fieldOfView;
            try {
                eye.SetPositionAndRotation(Point(0,1.2f,WestGateStartZ),gate.rotation);
                cam.aspect=(float)width/height;
                cam.fieldOfView=2*Mathf.Atan(.5f*height/focalPixels)*Mathf.Rad2Deg;
                Shot("Front",width,height);
            } finally {
                eye.SetPositionAndRotation(position,rotation);
                cam.fieldOfView=fov;
                cam.ResetAspect();
            }
        }
        yield return Walk(Point(0,0,-6),"approach school name");
        yield return Frame(Point(0,8,0),"Plaque");
        yield return Frame(Point(-14,4,0),"LeftRelief");
        yield return Walk(Point(0,0,-2),"beyond the white rail");
        yield return Walk(Point(-5.9f,0,-2),"turn into left lane");
        yield return Walk(Point(-6,0,2.6f),"pass under west gate");
        yield return Walk(Point(-5.35f,0,3.6f),"clear the lane divider");
        yield return Walk(Point(-5.35f,0,8),"reach campus side");
        yield return Frame(Point(-3.4f,3.15f,1.5f),"LookingBack");
        Finish();
    }
    IEnumerator Start()
    {
        yield return Wait(14);
        player=FindFirstObjectByType<DesktopPlayer>();
        cam=player.GetComponentInChildren<Camera>();eye=cam.transform;
        body=player.GetComponent<CharacterController>();
        stream=FindFirstObjectByType<RoomStream416>();
        rig=FindFirstObjectByType<Interaction416>();
        entry=rig.door.GetComponent<ExteriorLock606>();
        views=GameObject.Find("Room views").transform;
        shots=Environment.GetEnvironmentVariable("CORRIDOR_SHOTS");
        mouse=InputSystem.AddDevice<Mouse>(); keyboard=InputSystem.AddDevice<Keyboard>();
        InputSystem.settings=Instantiate(InputSystem.settings);
        InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
        InputSystem.settings.updateMode=InputSettings.UpdateMode.ProcessEventsManually;
        yield return Wait(12);
        rig.SendMessage("OnApplicationFocus",true);
        if(Environment.GetCommandLineArgs().Contains("-westGateStart")){
            yield return WestGateCheck();yield break;
        }
        if(Environment.GetCommandLineArgs().Contains("-axisCheck")){
            yield return AxisCheck();yield break;
        }
        if(Environment.GetCommandLineArgs().Contains("-flightCheck")){
            yield return FlightChecks();yield break;
        }
        if(Environment.GetCommandLineArgs().Contains("-bridgeStart")){
            Check(body.isGrounded && Vector3.Distance(P,new(16.56f,H,-8.61f))<.08f &&
                Vector3.Dot(eye.forward,Vector3.back)>.99f && !stream.Current,"start at bridge 21");
            Shot("BridgeStart");
            yield return Walk(new(16.71f,H,-11.55f),"between 21 windows");
            yield return Frame(new(29,4.86f,-11.54f),"Glass-to-street");
            yield return Frame(new(4,4.51f,-11.3f),"Glass-to-yard");
            yield return Walk(new(16.8f,H,-20),"cross the atrium");
            yield return Walk(new(16.8f,H,-28.4f),"between 20 windows");
            yield return Frame(new(16.59f,4.86f,-3.2f),"BridgeReturn");
            yield return Walk(new(17.27f,H,-40.3f),"opposite 20 106");
            yield return Walk(new(16.8f,H,-25.53f),"20 stairs upper");
            yield return Walk(new(25.43f,.85f,-25.53f),"20 stairs turn");
            yield return Walk(new(25.43f,0,-21.76f),"20 stairs lower");
            yield return Walk(new(25.43f,0,-20),"lobby");
            yield return Walk(new(35.62f,-.46f,-20),"lobby to campus");
            Finish();yield break;
        }
        if(Environment.GetCommandLineArgs().Contains("-courtStart")){
            Check(body.isGrounded && Vector3.Distance(P,new(35.21f,-.46f,-11.49f))<.09f &&
                Vector3.Dot(eye.forward,Vector3.left)>.99f && !stream.Current,"start at court 21");
            yield return Frame(new(18.5f,4.36f,-11.62f),"CourtStart");
            yield return Walk(new(22.1f,-.437f,-11.55f),"pass the bicycle strip");
            yield return Frame(new(17.26f,2.91f,-11.55f),"CourtDoor");
            yield return Walk(new(16.33f,-.437f,-11.55f),"under 21 span");
            yield return Frame(new(3,1.10f,-11.1f),"Court21");
            yield return Walk(new(-8,-.437f,-11.55f),"to parcel yard");
            yield return Walk(new(-8,-.437f,-28.45f),"cross parcel yard");
            yield return Walk(new(16.8f,-.437f,-28.45f),"under 20 span");
            yield return Walk(new(36.12f,-.46f,-28.45f),"exit court 20");
            yield return Frame(new(18.5f,4.15f,-28.55f),"Court20");
            yield return Walk(new(36.12f,-.46f,-20),"follow street");
            yield return Walk(new(25.43f,0,-20),"enter lobby");
            yield return Walk(new(25.43f,.85f,-14.47f),"21 stairs turn");
            yield return Walk(new(16.8f,H,-14.47f),"21 stairs upper");
            yield return Walk(new(16.33f,H,.3f),"21 opposite 106");
            Finish();yield break;
        }
        if(Environment.GetCommandLineArgs().Contains("-porchStart")){
            Check(body.isGrounded && Vector3.Distance(P,new Vector3(40.5f,-.46f,-20))<.09f &&
                Vector3.Dot(eye.forward,Vector3.left)>.99f && !stream.Current,"porch start");
            Shot("PorchStart");
            yield return Walk(new(27.45f,0,-20),"steps to atrium");
            yield return Walk(new(25.43f,0,-20),"inside atrium");
            yield return Walk(new(25.43f,0,-18.25f),"atrium stairs");
            yield return Walk(new(25.43f,.85f,-14.47f),"atrium turn");
            yield return Walk(new(16.8f,H,-14.47f),"bridge landing");
            yield return Walk(new(16.8f,H,.3f),"enter Dorm21");
            Finish();yield break;
        }
        if(Environment.GetCommandLineArgs().Contains("-landingStart")){
            Check(body.isGrounded && Vector3.Distance(P,new Vector3(29.10f,11.90f,-3.06f))<.09f &&
                Vector3.Dot(eye.forward,Vector3.left)>.99f && !stream.Current,"half landing start");
            Shot("StairStart");
            yield return Walk(new(23.48f,4*H,-3.06f),"ascend to 4F");
            yield return Walk(new(23.48f,4*H,.3f),"enter corridor");
            Finish();yield break;
        }
        if(Environment.GetCommandLineArgs().Contains("-kaiwuEntrance")){
            Check(body.isGrounded && Vector3.Distance(P,new Vector3(39,-.46f,-20))<.09f &&
                Vector3.Dot(eye.forward,Vector3.left)>.99f && !stream.Current,"campus street start");
            Shot("StreetStart");
            yield return Walk(new Vector3(27,0,-20),"outside through lobby doors");
            yield return Walk(new Vector3(25.43f,0,-18.25f),"atrium");
            yield return Walk(new Vector3(25.43f,.85f,-14.47f),"turn on stairs");
            yield return Walk(new Vector3(16.8f,H,-14.47f),"bridge landing");
            yield return Walk(new Vector3(16.8f,H,.3f),"enter Dorm21");
            Finish();yield break;
        }
        Check(GameObject.Find("NingboTech/00 Ground") && !GameObject.Find("Campus") &&
              GameObject.Find("Commons/Porch") && GameObject.Find("Dorm20/Street steps") &&
              GameObject.Find("Dorm21/Street steps"),"unified campus and entrances");
        Survey();
        if(errors!=0){Finish();yield break;}
        var A=Room(21,6,6);var B=Room(21,6,5);
        Check(stream.Current==A&&Camera.allCamerasCount==1&&Vector3.Distance(P,A.TransformPoint(.08f,0,1.22f))<.08f,"spawn 21/606");
        yield return Walk(A.TransformPoint(.06f,0,1.31f),"606 swing space");
        Aim(rig.knob.position);yield return Wait(4);
        down=true;yield return Wait(4);pixels=new(49,0);yield return Wait(11);pixels=new(0,-265);yield return Wait(58);
        down=false;yield return Wait(6);Check(Open>84,"open 606 from inside");
        yield return Walk(A.TransformPoint(-.47f,0,.93f),"606 centered inside");
        yield return Frame(B.TransformPoint(-.47f,1.35f,0),"21-606-to-605");
        yield return Exit(A);
        yield return Enter(B);
        yield return Frame(A.TransformPoint(-.47f,1.35f,0),"21-605-to-606");
        yield return Exit(B);
        yield return Walk(Pos(21,16.33f,6*H,.30f),"605 corridor");
        yield return Ends(21);
        yield return HeadStairs(21,6,0);
        yield return Walk(Pos(21,Head(21),0,.30f),"21 lower gallery");
        if(GameObject.Find("Dorm21/Street steps")){
            yield return Walk(new(33.18f,-.46f,.30f),"21 exit by end steps");
            yield return Walk(new(36.12f,-.46f,.30f),"21 street");
            yield return Walk(new(36.12f,-.46f,-20),"approach hall");
            yield return Walk(new(27.45f,0,-20),"steps to reception");
            yield return Walk(new(31.02f,0,-20),"back through glass doors");
            yield return Walk(new(31.02f,0,-17.09f),"turn to ramp");
            yield return Walk(new(36.12f,-.46f,-17.09f),"down ramp");
            yield return Walk(new(36.12f,-.46f,.30f),"return along street");
            yield return Walk(Pos(21,Head(21),0,.30f),"21 climb end steps");
        }
        yield return HeadStairs(21,0,1);
        yield return Walk(Pos(21,Head(21),H,.30f),"21 link level");
        yield return LinkLevel(21);
        yield return Walk(Pos(21,16.80f,H,.30f),"21 link approach");
        yield return Frame(Pos(21,16.80f,H+1.35f,-8.2f),"21-1F-Link");
        yield return Walk(Pos(21,16.80f,H,-10.60f),"21 connector");
        yield return Frame(Pos(21,16.80f,H+1.48f,-36),"Bridge");
        if(GameObject.Find("NingboTech"))yield return CampusWalk();
        yield return Walk(Pos(21,16.80f,H,-20),"midpoint");
        Check(!stream.Current&&stream.PreviewCount==0&&FindObjectsByType<FreeGrab416>(FindObjectsSortMode.None).Length==0&&body.isGrounded,"bridge evicts all interiors");
        yield return Walk(Pos(20,16.80f,H,-9.7f),"20 connector");
        yield return Walk(Pos(20,16.80f,H,.30f),"20 gallery");
        if(errors!=0){Finish();yield break;}
        var unit=Room(20,1,8);
        yield return Enter(unit);
        yield return Exit(unit);
        yield return Walk(Pos(20,13.07f,H,.30f),"20 turn");
        yield return LinkLevel(20);
        yield return Frame(Pos(20,16.80f,H+1.30f,-2.78f),"20-1F-Link");
        yield return Walk(Pos(20,Head(20),H,.30f),"20 head");
        yield return HeadStairs(20,1,0);
        yield return Walk(Pos(20,Head(20),0,.30f),"20 lower gallery");
        if(GameObject.Find("Dorm20/Street steps")){
            yield return Walk(Pos(20,34.39f,-.46f,.30f),"20 exit by end steps");
            yield return Walk(Pos(20,Head(20),0,.30f),"20 climb end steps");
        }
        yield return HeadStairs(20,0,6);
        yield return Walk(Pos(20,Head(20),6*H,.30f),"20 gallery top");
        yield return Ends(20);
        yield return Walk(Pos(20,17.27f,6*H,.30f),"20 opposite dorm 606");
        unit=Room(20,6,6);
        yield return Enter(unit);
        if(errors!=0){Finish();yield break;}
        yield return Walk(unit.TransformPoint(.04f,0,4.40f),"20/606 desk");
        Aim(rig.journal.position+Vector3.up*.025f);yield return Wait(7);down=true;yield return Wait(8);
        Check(stream.Current==unit && rig.journal.GetComponent<FreeGrab416>().Held,"20/606 journal pickup, entire route without teleport");
        Shot("20-606-Grab");down=false;yield return Wait(15);
        Check(legs==18&&visited==3,"all staircase ends and 3 independently opened rooms");
        Finish();
    }
}
