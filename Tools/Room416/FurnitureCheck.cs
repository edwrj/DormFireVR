// Opt-in standalone replay. Only move the player between stations, never the fixtures.
using System.Collections;
using System.IO;
using System.Linq;
using DormFire.Desktop;
using DormFire.Room416;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

[DefaultExecutionOrder(-400)]
public class FurnitureCheck : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if(!System.Environment.GetCommandLineArgs().Contains("-furnitureCheck"))return;
        Time.captureFramerate=60;
        new GameObject("Room replay").AddComponent<FurnitureCheck>();
    }

    DesktopPlayer player;
    Transform eye, room;
    Camera cam;
    Keyboard keys;
    Mouse mouse;
    int errors,checks;
    Vector2 pixels;
    bool down,space,alternate;
    float scroll;
    void Update()
    {
        if(!player)return;
        InputSystem.Update();
        InputState.Change(mouse,new MouseState{buttons=(ushort)(((!player.Captured || down)?1:0)|(alternate?2:0)),
            delta=pixels,scroll=new(0,scroll)});
        InputState.Change(keys,space?new KeyboardState(Key.Space):new KeyboardState());
        mouse.MakeCurrent();keys.MakeCurrent();
        pixels=default;scroll=0;
    }
    void Verify(bool ok,string label)
    {
        if(!ok)errors++;
        ++checks;
        Debug.Log("FIXTURE "+(ok?"PASS ":"FAIL ")+label);
    }
    void Place(float x,float z)
    {
        var body=player.GetComponent<CharacterController>();
        body.enabled=false;
        player.transform.position=room.position+new Vector3(x,0,z);
        body.enabled=true;
        Physics.SyncTransforms();
    }
    void Aim(Vector3 at)
    {
        var rot=Quaternion.LookRotation(at-eye.position).eulerAngles;
        pixels=new Vector2(Mathf.DeltaAngle(eye.eulerAngles.y,rot.y),-Mathf.DeltaAngle(eye.eulerAngles.x,rot.x))*10;
    }
    IEnumerator Wait(int n=4){while(n-->0)yield return null;}
    IEnumerator Drag(Vector3 point,float dx=0,float dy=0,int frames=42)
    {
        Aim(point);yield return Wait(4);
        down=true;yield return Wait(3);
        for(int i=0;i<12;i++){pixels=new(dx/12,dy/12);yield return null;}
        yield return Wait(frames-12);
        down=false;yield return Wait(5);
    }
    IEnumerator PressSpace()
    {
        space=true;yield return Wait(3);
        space=false;yield return Wait(6);
    }
    void Shot(string name,Vector3 position,Vector3 at,float fov)
    {
        var path=System.Environment.GetEnvironmentVariable("ROOM416_SHOTS");
        if(string.IsNullOrEmpty(path))return;
        Directory.CreateDirectory(path);
        var rt=RenderTexture.GetTemporary(1280,800,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Default,4);
        var old=RenderTexture.active;
        var temp=new GameObject("Inspector").AddComponent<Camera>();
        temp.CopyFrom(cam);
        temp.transform.SetPositionAndRotation(room.position+position,Quaternion.LookRotation(at-position));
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
        var door=room.Find("Balcony/GreenDoor");
        var bolt=door.Find("Bolt");
        var start=bolt.localPosition;
        float Angle(Transform t)=>Quaternion.Angle(t.rotation,Quaternion.identity);
        Vector3 Thumb()=>bolt.Find("Thumb").position;
        Vector3 Reverse()=>door.TransformPoint(.997f,.915f,.029f);
        Vector3 Former()=>door.TransformPoint(.994f,1.134f,-.089f);
        Place(.12f,5.84f);yield return Wait();
        yield return Drag(Former(),0,-100,24);
        Verify(Angle(door)>82,"no old handle target");
        yield return Drag(Thumb(),90,0,14);
        Verify((bolt.localPosition-start).magnitude<.001f,"cannot lock open door");
        yield return Drag(Thumb(),0,-85);
        Verify(Angle(door)>30 && Angle(door)<60,"pause on bolt "+Angle(door));
        Place(-.08f,5.23f);yield return Wait();
        yield return Drag(Thumb(),0,-215);
        Verify(Angle(door)<.05f,"shut by bolt "+Angle(door));
        Place(.19f,5.38f);yield return Wait();
        Shot("Shut",new(.07f,1.48f,4.87f),new(.08f,1.08f,6),62);
        Shot("Socket",new(.251f,1.010f,5.59f),new(.425f,.917f,6f),24);
        var socket=room.Find("Balcony/Socket");
        bool Stop(Vector3 origin,Vector3 dir,string tag,float expected) =>
            Physics.Raycast(origin,dir,out var h,.09f,1,QueryTriggerInteraction.Ignore)
            && h.collider.name==tag && Mathf.Abs(h.distance-expected)<.0004f;
        Verify(!socket.GetComponentInChildren<Renderer>() &&
            Stop(socket.position-Vector3.right*.037f,Vector3.right,"Post_Stop",.0455f),
            "open mouth and blind stop, no external keeper");
        Verify(Stop(socket.position,Vector3.down,"Post_Lower",.013f) &&
            Stop(socket.position,Vector3.up,"Post_Upper",.013f) &&
            Stop(socket.position,Vector3.back,"Post_Inside",.013f) &&
            Stop(socket.position,Vector3.forward,"Post_Outside",.013f),"four solid mortise walls");
        yield return Drag(Thumb(),85,0,16);
        var tip=door.TransformPoint(1.019f+bolt.localPosition.x-start.x,.915f,-.048f);
        Verify(Vector3.Distance(tip,socket.position)<.0003f,"tip enters jamb "+tip);
        Shot("Locked",new(.251f,1.010f,5.59f),new(.425f,.917f,6f),24);
        yield return Drag(Thumb(),0,200);
        Verify(Angle(door)<.05f,"bolt stops door");
        Place(.19f,7.38f);yield return Wait();
        yield return Drag(Reverse(),-100,0,16);
        yield return Drag(Reverse(),0,-110);
        Verify(Angle(door)<.05f && bolt.localPosition.x-start.x>.053f,"no unlocking from outside");
        Place(.19f,5.38f);yield return Wait();
        yield return Drag(Thumb(),-100,0,16);
        Verify((bolt.localPosition-start).magnitude<.001f,"retract");
        Place(.19f,7.38f);yield return Wait();
        yield return Drag(Reverse(),0,-80);
        Verify(Angle(door)>27 && Angle(door)<40,"reopen from exterior stile");
        yield return Drag(Reverse(),0,110);
        Verify(Angle(door)<.05f,"close from exterior stile");
        Place(.19f,5.38f);yield return Wait();
        yield return Drag(Thumb(),0,220);
        Verify(Angle(door)>82,"reopen by bolt "+Angle(door));
        Place(.12f,1.12f);yield return Wait();
        for(int i=1;i<=2;i++)
        {
            var t=room.Find("Entry/Switch"+i);
            yield return Drag(t.position,0,0,12);
            Verify(Shader.GetGlobalVector("_Room416Off")[i-1]>.96f,"switch off "+i);
        }
        Shot("LightsOff",new(.14f,1.45f,.63f),new(0,1.56f,4.8f),76);
        for(int i=1;i<=2;i++)yield return Drag(room.Find("Entry/Switch"+i).position,0,0,12);
        Verify(Shader.GetGlobalVector("_Room416Off").sqrMagnitude<.001f,"both on");
        Shot("LightsOn",new(.14f,1.45f,.63f),new(0,1.56f,4.8f),76);
        var cooler=room.Find("Entry/WaterCooler");
        var tray=cooler.Find("SpareCup");
        var cold=cooler.Find("ValveCold");
        var hot=cooler.Find("ValveHot");
        var blue=room.Find("Flow");var red=room.Find("FlowHot");
        Vector3 Lever(Transform t)=>t.TransformPoint(0,.008f,.056f);
        Place(.855f,1.32f);yield return Wait();
        Shot("Cooler",new(.352f,1.239f,1.55f),new(.997f,.784f,.386f),61);
        Shot("Recess",new(.697f,.884f,1.01f),new(.997f,.706f,.498f),43);
        Verify(!blue.gameObject.activeSelf && !red.gameObject.activeSelf,"valves initially closed");
        yield return Drag(Lever(cold),0,0,14);
        Verify(blue.gameObject.activeSelf && !red.gameObject.activeSelf && blue.position.y-room.position.y<.545f,"cold runs to empty tray");
        yield return Drag(Lever(hot),0,0,14);
        Verify(red.gameObject.activeSelf && blue.gameObject.activeSelf,"both taps free-flow");
        Shot("Running",new(.842f,.82f,1.05f),new(1.006f,.715f,.50f),49);
        yield return Drag(Lever(hot),0,0,14);
        Verify(!red.gameObject.activeSelf && blue.gameObject.activeSelf,"independent hot shutoff");
        Aim(tray.position);yield return Wait();
        down=true;yield return Wait(6);
        Verify(tray.GetComponent<FreeGrab416>().Held,"hold spare cup");
        Aim(room.position+new Vector3(.931f,.609f,.501f));yield return Wait(54);
        var level=tray.Find("Water level");
        Verify(level.gameObject.activeSelf && blue.gameObject.activeSelf,"dispensing "+tray.position.ToString("F4"));
        Shot("Filling",new(.716f,.85f,1.052f),new(1,.684f,.49f),40);
        yield return Wait(100);
        Verify(level.localPosition.y>.033f && blue.gameObject.activeSelf,"full and tap still running "+level.localPosition.y);
        alternate=true;yield return Wait(5);
        Verify(!blue.gameObject.activeSelf && tray.GetComponent<FreeGrab416>().Held,"RMB closes while holding cup");
        alternate=false;yield return Wait(4);
        alternate=true;yield return Wait(4);
        Verify(blue.gameObject.activeSelf && tray.GetComponent<FreeGrab416>().Held,"RMB restarts without releasing cup");
        alternate=false;yield return Wait(4);
        down=false;yield return Wait(40);
        Verify(tray.up.y>.96f && tray.position.y-room.position.y>.56f,"stable on tray "+tray.position);
        yield return Drag(Lever(cold),0,0,14);
        Verify(!blue.gameObject.activeSelf && !red.gameObject.activeSelf && level.gameObject.activeSelf,"shut off without emptying cup");
        var chair=room.Find("Bed3/Chair");
        var back=chair.Find("Back");
        Vector3 Grip()=>back.position+Vector3.up*.155f;
        Place(.065f,4.33f);yield return Wait();
        var original=chair.position;
        Aim(Grip());yield return Wait();
        down=true;yield return Wait();
        for(int i=0;i<5;i++){scroll=-120;yield return Wait(3);}
        yield return Wait(12);
        Verify(chair.position.x-original.x>.19f && chair.position.y-room.position.y>.01f,"lift chair "+chair.position);
        down=false;yield return Wait();
        Verify(chair.position.y-room.position.y<.002f,"chair on floor");
        Aim(Grip());yield return Wait();yield return PressSpace();
        Verify(eye.position.y-room.position.y<1.25f && Vector3.Distance(player.transform.position,chair.position)<.04f,"sit "+eye.position);
        Shot("Seated",eye.position-room.position,eye.position-room.position+eye.forward,70);
        yield return PressSpace();
        Verify(eye.position.y-room.position.y>1.56f,"stand");
        for(int i=1;i<=4;i++)
        {
            var bed="Bed"+i+"/";
            float facing=i<3?-1:1;
            yield return Panel(bed+"Wardrobe",facing,.07f);
            yield return Panel(bed+"Cupboard",facing,.07f);
            yield return Panel("Entry/Locker"+i,1,i<=2?.07f:-.48f);
            foreach(var key in new[]{"Upper","Lower","Drawer"})
            {
                if(i==3 && key=="Drawer")continue;
                var drawer=room.Find(bed+key);
                var rest=drawer.position;
                Place(rest.x-room.position.x+facing*.955f,rest.z-room.position.z);yield return Wait();
                var dp=new Vector3(.029f*facing,key=="Drawer"?.031f:.049f,0);
                yield return Drag(drawer.position+dp,0,-185,26);
                Verify(Mathf.Abs(drawer.position.x-rest.x)>.29f,bed+key+" extend "+drawer.position);
                yield return Drag(drawer.position+dp,0,185,26);
                Verify((drawer.position-rest).magnitude<.005f,bed+key+" return");
            }
        }
        Place(.571f,1.32f);yield return Wait();
        for(int i=1;i<=2;i++)
        {
            var panel=room.Find("Entry/Sideboard/Front"+i);
            var grip=new Vector3(-.016f,.106f,i==1?.238f:.188f);
            var shut=panel.position;
            float x=i==1?-180:180;
            yield return Drag(shut+grip,x,0,26);
            Verify(Mathf.Abs(panel.position.z-shut.z)>.36f,"sideboard "+i+" slide "+panel.position);
            if(i==2)Shot("Sideboard",new(.47f,.78f,1.27f),new(1.235f,.43f,.88f),57);
            yield return Drag(panel.position+grip,-x,0,26);
            Verify(Vector3.Distance(panel.position,shut)<.004f,"sideboard "+i+" close");
        }
        Debug.Log($"FIXTURE END checks={checks} failures={errors}");
        Application.Quit(errors);
    }
    IEnumerator Panel(string key,float facing,float height,float inset=.035f)
    {
        var t=room.Find(key);
        float span=t.Find("Panel").localPosition.z*2;
        var grip=new Vector3(.033f*facing,height,span-Mathf.Sign(span)*inset);
        var world=t.TransformPoint(grip);
        Place(world.x-room.position.x+.99f*facing,world.z-room.position.z);yield return Wait();
        yield return Drag(world,0,-230,46);
        float a=Quaternion.Angle(t.rotation,Quaternion.identity);
        Verify(a>35,key+" open "+a);
        if(key=="Entry/Locker3")Shot("Locker",new(-.26f,1.42f,1.12f),new(-1.46f,1.68f,.56f),71);
        yield return Drag(t.TransformPoint(grip),0,230,46);
        Verify(Quaternion.Angle(t.rotation,Quaternion.identity)<.05f,key+" shut");
    }
}
