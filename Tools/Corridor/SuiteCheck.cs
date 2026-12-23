// Opt-in standalone replay. Walk the full route using mouse and keyboard, without warping.
using System.Collections;
using System.IO;
using System.Linq;
using DormFire.Desktop;
using DormFire.Room416;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

[DefaultExecutionOrder(-400)]
public class SuiteCheck : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if(!System.Environment.GetCommandLineArgs().Contains("-suiteCheck"))return;
        Time.captureFramerate=60;
        new GameObject("Room replay").AddComponent<SuiteCheck>();
    }

    DesktopPlayer player;
    Transform eye, room;
    Vector3 startOrigin; // Keep 606 camera shots fixed when the live room moves to 605.
    Camera cam;
    Keyboard keys;
    Mouse mouse;
    int errors,checks;
    Vector2 pixels;
    bool down,walking,alternate;
    float wheel;
    Key keyboard;
    
    void Update()
    {
        if(!player)return;
        InputSystem.Update();
        InputState.Change(mouse,new MouseState{buttons=(ushort)(((!player.Captured || down)?1:0) | (alternate?2:0)),
            delta=pixels,scroll=new(0,wheel)});
        InputState.Change(keys,walking?new KeyboardState(Key.W):keyboard!=Key.None?new KeyboardState(keyboard):new KeyboardState());
        mouse.MakeCurrent();keys.MakeCurrent();
        pixels=default; wheel=0;
    }
    void Verify(bool ok,string label)
    {
        if(!ok)errors++;
        ++checks;
        Debug.Log("SUITE "+(ok?"PASS ":"FAIL ")+label);
    }
    void Aim(Vector3 at)
    {
        var rot=Quaternion.LookRotation(at-eye.position).eulerAngles;
        pixels=new Vector2(Mathf.DeltaAngle(eye.eulerAngles.y,rot.y),-Mathf.DeltaAngle(eye.eulerAngles.x,rot.x))*10;
    }
    IEnumerator Wait(int n=4){while(n-->0)yield return null;}
    void Shot(string name,Vector3 position,Vector3 at,float fov)
    {
        var path=System.Environment.GetEnvironmentVariable("ROOM416_SHOTS");
        if(string.IsNullOrEmpty(path))return;
        Directory.CreateDirectory(path);
        var rt=RenderTexture.GetTemporary(1280,800,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Default,4);
        var old=RenderTexture.active;
        var temp=new GameObject("Inspector").AddComponent<Camera>();
        temp.CopyFrom(cam);
        temp.transform.SetPositionAndRotation(startOrigin+position,Quaternion.LookRotation(at-position));
        temp.fieldOfView=fov;
        temp.targetTexture=rt;temp.Render();RenderTexture.active=rt;
        var image=new Texture2D(1280,800,TextureFormat.RGB24,false);
        image.ReadPixels(new Rect(0,0,1280,800),0,0);image.Apply();
        File.WriteAllBytes(Path.Combine(path,name+".jpg"),image.EncodeToJPG(93));
        Destroy(image);temp.targetTexture=null;Destroy(temp.gameObject);
        RenderTexture.active=old;RenderTexture.ReleaseTemporary(rt);
    }
    IEnumerator Start()
    {
        yield return Wait(16);
        player=FindFirstObjectByType<DesktopPlayer>();
        cam=player.GetComponentInChildren<Camera>();
        eye=cam.transform;
        room=FindFirstObjectByType<Interaction416>().transform;
        mouse=InputSystem.AddDevice<Mouse>();
        keys=InputSystem.AddDevice<Keyboard>();
        InputSystem.settings=Instantiate(InputSystem.settings);
        InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
        InputSystem.settings.updateMode=InputSettings.UpdateMode.ProcessEventsManually;
        yield return Wait(14);
        room.SendMessage("OnApplicationFocus",true);

        var rig=room.GetComponent<Interaction416>();
        var display=room.GetComponent<Display416>();
        IEnumerator TypeKey(Key keyCode)
        {
            keyboard=keyCode;yield return Wait(3);
            keyboard=Key.None;yield return Wait(3);
        }
        yield return TypeKey(Key.F2);
        Verify(display.Open && display.ShadowCount==6 && display.Mirror,"F2 opens desktop display at high");
        yield return TypeKey(Key.DownArrow);
        yield return TypeKey(Key.RightArrow);
        Verify(!display.Mirror && display.ShadowCount==6,"arrows skip VR eye resolution and change reflection");
        yield return TypeKey(Key.LeftArrow);
        yield return TypeKey(Key.F2);
        Verify(!display.Open && display.Mirror,"F2 restores desktop play");
        var pos=room.position;
        startOrigin=pos;
        var door=rig.door;
        var entry=door.GetComponent<ExteriorLock606>();
        var outside=entry.pull;
        var key=entry.key;
        var initialPull=door.InverseTransformPoint(outside.position);
        var initialPlug=door.InverseTransformPoint(entry.plug.position);
        Vector3 Head()=>entry.plug.position-entry.plug.forward*.020f;
        bool Seated()=>entry.Inserted && !key.Held && key.Body.isKinematic && !key.Body.detectCollisions &&
            Vector3.Distance(key.transform.position,entry.plug.position)<.0001f &&
            Quaternion.Angle(key.transform.rotation,entry.plug.rotation)<.05f;
        Verify(Seated() && entry.Angle==0 && room.GetComponentsInChildren<FreeGrab416>().Length==22,"one key starts in barrel");
        var calls=Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render,"Draw Calls Count");
        var tris=Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render,"Triangles Count");
        float Angle()=>Quaternion.Angle(door.rotation,Quaternion.identity);
        Vector3 P()=>player.transform.position;
        IEnumerator Walk(Vector3 to,string name,bool wall=false)
        {
            int max=wall?43:350;
            for(int i=0;i<max;i++)
            {
                var dir=Vector3.ProjectOnPlane(to-P(),Vector3.up);
                if(dir.magnitude<.05f)break;
                Aim(eye.position+dir);
                walking=true;
                yield return null;
            }
            walking=false;
            yield return Wait(4);
            Verify(!wall?Vector3.Distance(P(),to)<.125f:Mathf.Abs(P().z-pos.z-.30f)<.07f,name+" "+P().ToString("F3"));
        }
        IEnumerator Swing(Transform t,float drag,bool twist)
        {
            Aim(t.position);yield return Wait(5);
            down=true;yield return Wait(5);
            if(twist)
            {
                pixels=new(49,0);yield return Wait(12);
                Verify(Quaternion.Angle(rig.knob.localRotation,Quaternion.identity)>31,"unlock "+t.name);
                Verify(Seated() && entry.Angle==0 && Vector3.Distance(door.InverseTransformPoint(outside.position),initialPull)<.0001f &&
                    Vector3.Distance(door.InverseTransformPoint(entry.plug.position),initialPlug)<.0001f &&
                    Quaternion.Angle(outside.localRotation,Quaternion.identity)<.05f,"outside does not spin with thumbturn");
            }
            for(int i=0;i<22;i++){pixels=new(0,drag/22);yield return null;}
            yield return Wait(36);
            down=false;yield return Wait(9);
        }
        IEnumerator Measure(string label,Vector3 target)
        {
            Aim(target);yield return Wait(25);
            var planes=GeometryUtility.CalculateFrustumPlanes(cam);
            var visible=FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Where(
                m=>m.enabled && !m.forceRenderingOff && GeometryUtility.TestPlanesAABB(planes,m.bounds)).ToArray();
            int candidates=visible.Sum(m=>m.GetComponent<MeshFilter>().sharedMesh.triangles.Length/3);
            long draw=0,tri=0;
            var rt=RenderTexture.GetTemporary(1280,800,24);
            cam.enabled=false;
            cam.targetTexture=rt;
            for(int j=0;j<16;j++)
            {
                // A hidden Windows player can skip the ordinary screen pass.
                cam.Render();
                yield return null;
                if(j<6)continue;
                draw=System.Math.Max(draw,calls.LastValue);
                tri=System.Math.Max(tri,tris.LastValue);
            }
            cam.targetTexture=null;cam.enabled=true;RenderTexture.ReleaseTemporary(rt);
            Debug.Log($"SUITE SAMPLE {label} calls={draw} tris={tri} frustumMeshes={visible.Length} frustumTriangles={candidates}");
        }
        Verify(Vector3.Distance(P(),pos+new Vector3(.08f,0,1.22f))<.03f && Camera.allCamerasCount==1,"spawn");
        yield return Measure("room",pos+new Vector3(0,1.42f,5));
        Shot("Room",new(.02f,1.58f,.61f),new(0,1.32f,4.9f),70);
        Shot("Entrance",new(0,1.53f,.47f),new(0,1.47f,5),65);
        Shot("Desk",new(.05f,1.36f,4.23f),new(-1.52f,1.12f,4.49f),66);
        Shot("Door",new(.02f,1.53f,5.93f),new(0,1.42f,.16f),68);
        Shot("Loft",new(-1.22f,2.62f,1.82f),new(.72f,1.41f,4.14f),68);
        Shot("Detail",new(-.65f,1.21f,4.31f),new(-1.57f,1.11f,4.66f),60);
        if (room.GetComponent<ChairShadows606>()) {
            foreach(var prop in room.GetComponentsInChildren<FreeGrab416>()) {
                var p=room.InverseTransformPoint(prop.transform.position);
                if(!prop.transform.parent.name.StartsWith("Bed"))continue;
                Verify(p.y<.7f||p.y>1.259f,prop.name+" away from desktop "+p.ToString("F3"));
            }
            var journal=room.InverseTransformPoint(rig.journal.position);
            Verify(Vector3.Distance(journal,new(-1.665f,1.266f,4.37f))<.015f,"journal rests on shelf "+journal.ToString("F3"));
        }
        Shot("Mirror",new(.04f,1.49f,1.34f),new(.78f,1.41f,0),65);
        yield return Walk(pos+new Vector3(-.47f,0,1.18f),"approach");
        yield return Walk(pos+new Vector3(-.47f,0,-.5f),"closed leaf blocks",true);
        yield return Walk(pos+new Vector3(.05f,0,1.30f),"stand clear");
        yield return Swing(rig.knob,-255,true);
        Verify(Angle()>84,"open from inside "+Angle());
        Shot("Exit",new(.04f,1.53f,1.96f),new(-.56f,1.28f,-.04f),71);
        yield return Walk(pos+new Vector3(-.47f,0,.91f),"line up");
        yield return Walk(pos+new Vector3(-.47f,0,-.53f),"walk into gallery");
        yield return Swing(outside,-260,false);
        Verify(Angle()<.05f,"close from gallery "+Angle());
        yield return Walk(new(16.33f,20.4f,.12f),"back away");
        yield return Measure("closedDoor",pos+new Vector3(-.47f,1.2f,0));
        Shot("Door606",new(-1.46f,1.58f,-2.44f),new(-.36f,1.36f,0),69);
        yield return Measure("gallery",new(5,22,.12f));
        Shot("Gallery",new(2.06f,1.61f,-2.78f),new(-3.22f,1.54f,-1.15f),72);
        yield return Walk(new(23.48f,20.4f,0),"head stairs");
        yield return Walk(new(23.48f,20.4f,-3.16f),"landing");
        bool entryStairs=GameObject.Find("Dorm21/Street steps");
        float lowerRun=entryStairs?-3.06f:-5f,upperRun=entryStairs?-4.8f:-7f;
        yield return Walk(new(23.48f,20.4f,lowerRun),"turn");
        yield return Walk(new(29.26f,18.7f,lowerRun),"half landing");
        yield return Walk(new(29.26f,18.7f,upperRun),"return flight");
        yield return Walk(new(23.48f,17,upperRun),"down to 5F");
        yield return Walk(new(29.26f,18.7f,upperRun),"climb");
        yield return Walk(new(29.26f,18.7f,lowerRun),"half turn");
        yield return Walk(new(23.48f,20.4f,lowerRun),"back on 6F");
        yield return Walk(new(23.48f,20.4f,.22f),"back in gallery");
        yield return Walk(new(16.42f,20.4f,.22f),"find 606");
        yield return Walk(new(16.46f,20.4f,1.19f),"outside handle");
        Shot("KeyIn",new(-.265f,1.173f,-.328f),new(-.058f,1.002f,-.025f),49);
        Shot("Hardware",new(.027f,1.067f,-.406f),new(-.064f,1.004f,-.025f),48);
        Verify(Seated(),"docked key followed moving leaf");
        yield return Swing(outside,260,false);
        Verify(Angle()<.05f,"pull alone cannot open a locked door");
        IEnumerator HoldKey()
        {
            Aim(Head());yield return Wait(6);
            down=true;yield return Wait(5);
        }
        IEnumerator LetGo()
        {
            down=false;yield return Wait(23);
            Verify(entry.Angle==0 && Seated() && Quaternion.Angle(entry.plug.localRotation,Quaternion.identity)<.05f,"key springs home in its barrel");
        }
        IEnumerator Unlock(bool alreadyHeld=false)
        {
            if(!alreadyHeld)yield return HoldKey();
            pixels=new(90,0);yield return Wait(20);
            var axis=door.InverseTransformDirection(key.transform.up);
            Shot("KeyTurn",new(-.14f,1.21f,-.254f),new(-.054f,.986f,.109f),37);
            Verify(Seated() && entry.Angle==90 && axis.x>.999f && Mathf.Abs(axis.y)<.002f,"clockwise 90 stop from hallway");
            Verify(Mathf.Abs(Angle()-10)<.08f,"latch opens at full turn: "+Angle());
            yield return LetGo();
            Verify(Angle()>9.95f,"spring does not close leaf");
        }
        yield return HoldKey();pixels=new(-130,0);yield return Wait(20);
        Verify(entry.Angle==0 && Angle()<.05f,"reverse turn blocked");
        yield return LetGo();
        yield return HoldKey();pixels=new(89,0);yield return Wait(18);
        Verify(entry.Angle>88 && entry.Angle<90 && Angle()<.05f,"89 degrees still closed: "+entry.Angle);
        yield return LetGo();
        yield return HoldKey();
        Shot("KeyHint",eye.position-pos,eye.position-pos+eye.forward,cam.fieldOfView);
        wheel=-120;yield return Wait(24);
        Verify(!entry.Inserted && key.Held && !key.Body.isKinematic && key.Body.detectCollisions &&
            !key.Body.useGravity && (key.transform.position-entry.plug.position).magnitude>.105f,"extract directly into a normal grip");
        Shot("EmptyLock",new(.015f,1.086f,-.331f),new(-.063f,1.001f,-.015f),49);
        var rotation=key.transform.rotation;
        keyboard=Key.E;yield return Wait(28); keyboard=Key.None;yield return Wait(5);
        Verify(Quaternion.Angle(rotation,key.transform.rotation)>30,"ordinary free rotation");
        var from=key.transform.position;
        Aim(pos+new Vector3(-.5f,.9f,-.54f));yield return Wait(27);
        Verify(key.Held && Vector3.Distance(key.transform.position,from)>.17f,"ordinary free motion");
        Vector3 close=key.transform.position-pos;
        Shot("LooseKey",close+new Vector3(-.138f,.060f,.062f),close,38);
        down=false;yield return Wait(104);
        Verify(!entry.Inserted && !key.Held && key.Body.useGravity && key.transform.position.y-pos.y<.06f &&
            key.transform.position.y>pos.y-.02f,"drop and settle on corridor floor: "+key.transform.position.ToString("F3"));
        yield return Swing(outside,240,false);
        Verify(Angle()<.05f && !entry.Inserted,"no key, no entry");
        Aim(key.transform.TransformPoint(0,0,-.020f));yield return Wait(6);
        down=true;yield return Wait(18);
        Verify(key.Held && key.HandCount==1,"regrab same key from floor");
        keyboard=Key.F;yield return Wait(2);
        keyboard=Key.None;down=false;yield return Wait(92);
        Verify(!entry.Inserted && !key.Held && key.Body.useGravity &&
            key.transform.position.y>pos.y-.02f && key.transform.position.y<pos.y+.11f,
            "throw key at floor, no tunnelling: "+key.transform.position.ToString("F3"));
        Aim(key.transform.TransformPoint(0,0,-.020f));yield return Wait(7);down=true;yield return Wait(17);
        Verify(key.Held && key.HandCount==1,"recover after F throw");
        alternate=true;yield return Wait(3);alternate=false;yield return Wait(4);
        Verify(key.Held && !entry.Inserted,"off-target secondary click cannot dock");
        Aim(entry.plug.position);yield return Wait(30);
        Debug.Log("SUITE reinsert: "+key.transform.position.ToString("F3")+" mouth "+entry.plug.position.ToString("F3"));
        alternate=true;yield return Wait(4);alternate=false;yield return Wait(4);
        Verify(Seated() && !key.Held && Angle()<.05f,"reinsert without unlocking");
        yield return Unlock(true);
        Shot("Ajar",new(-.23f,1.19f,-.38f),new(-.039f,.991f,.035f),42);
        Shot("Strike",new(-.302f,1.083f,-.176f),new(.014f,.957f,.039f),39);
        yield return Swing(outside,-120,false);
        Verify(Angle()<.05f && Seated(),"close by the silver pull");
        yield return Swing(outside,160,false);
        Verify(Angle()<.05f && Seated(),"closed door catches again");
        yield return Unlock();
        yield return Swing(outside,260,false);
        Verify(Angle()>84,"open from gallery "+Angle());
        Shot("Enter",new(-.14f,1.43f,-2.71f),new(-.43f,1.18f,1.18f),63);
        yield return Walk(pos+new Vector3(-.47f,0,.96f),"back through 606");
        yield return Walk(pos+new Vector3(.01f,0,1.43f),"inside");
        yield return Walk(pos+new Vector3(.04f,0,4.71f),"C desk");
        var pull=rig.drawer.position+new Vector3(.045f,.026f,0);
        float rest=rig.drawer.position.x;
        Aim(pull);yield return Wait();down=true;yield return Wait();pixels=new(0,-185);yield return Wait(25);
        down=false;yield return Wait();
        Verify(rig.drawer.position.x>rest+.39f,"C drawer");
        Shot("Drawer",new(-.29f,1.32f,4.26f),new(-1.36f,.82f,4.79f),57);
        yield return Walk(pos+new Vector3(.04f,0,6.85f),"balcony");
        Shot("Balcony",new(.1f,1.49f,6.56f),new(1.19f,.96f,7.88f),78);
        yield return Measure("balcony",pos+new Vector3(.12f,1.22f,8));
        yield return Walk(pos+new Vector3(0,0,4.9f),"return from balcony");
        calls.Dispose();tris.Dispose();
        Debug.Log($"SUITE END checks={checks} failures={errors}");
        Application.Quit(errors);
    }
}
