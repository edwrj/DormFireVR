// Isolated standalone verification. Each -drawerPointer <prop> launch starts fresh.
// Inject real mouse and scroll events; no object transform or velocity is written.
using System.Collections;
using System.IO;
using DormFire.Desktop;
using DormFire.Room416;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

[DefaultExecutionOrder(-400)]
public sealed class DrawerPointer416 : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        var args=System.Environment.GetCommandLineArgs();
        int i=System.Array.IndexOf(args,"-drawerPointer");
        if (i<0 || i+1>=args.Length) return;
        Time.captureFramerate=60;
        new GameObject("Drawer QA").AddComponent<DrawerPointer416>().target=args[i+1];
    }

    Mouse mouse;
    DesktopPlayer player;
    Interaction416 rig;
    FreeGrab416 item;
    Camera cam;
    Transform eye;
    string target;
    int errors;
    Vector2 delta;
    float wheel,depth;
    bool down;
    Vector3 offset;
    Vector3 Pull => rig.drawer.position+new Vector3(.045f,.026f,0);

    void Update()
    {
        if (!player) return;
        InputSystem.Update();
        InputState.Change(mouse,new MouseState {
            delta=delta, scroll=Vector2.up*wheel,
            buttons=(ushort)((!player.Captured || down) ? 1 : 0)
        });
        mouse.MakeCurrent();
        delta=Vector2.zero;
        wheel=0;
    }

    void Aim(Vector3 at)
    {
        var rot=Quaternion.LookRotation(at-eye.position).eulerAngles;
        delta=new Vector2(Mathf.DeltaAngle(eye.eulerAngles.y,rot.y),-Mathf.DeltaAngle(eye.eulerAngles.x,rot.x))*10;
    }

    void Shot(string name)
    {
        var output=Path.Combine(Application.dataPath,"..","..","Views","PC");
        Directory.CreateDirectory(output);
        var active=RenderTexture.active;
        var rt=RenderTexture.GetTemporary(1366,768,24);
        cam.targetTexture=rt;
        cam.Render();
        RenderTexture.active=rt;
        var img=new Texture2D(1366,768,TextureFormat.RGB24,false);
        img.ReadPixels(new Rect(0,0,1366,768),0,0);
        img.Apply();
        File.WriteAllBytes(Path.Combine(output,target+"-"+name+".png"),img.EncodeToPNG());
        Destroy(img);
        cam.targetTexture=null;
        RenderTexture.active=active;
        RenderTexture.ReleaseTemporary(rt);
    }

    IEnumerator Wait(int frames=4)
    {
        while(frames-->0) yield return null;
    }

    IEnumerator Slide(float y)
    {
        Aim(Pull);
        yield return Wait(6);
        down=true;
        yield return Wait();
        for(int i=0;i<15;i++) {delta=new Vector2(0,y/15);yield return null;}
        yield return Wait(15);
        down=false;
        yield return Wait(9);
    }

    IEnumerator Carry(Vector3 center)
    {
        var at=center+offset;
        var from=eye.position+eye.forward*depth;
        for(int i=1;i<=24;i++)
        {
            var p=Vector3.Lerp(from,at,i/24f);
            Aim(p);
            float err=(p-eye.position).magnitude-depth;
            if(Mathf.Abs(err)>.0335f)
            {
                wheel=120*Mathf.Sign(err);
                depth+=Mathf.Sign(err)*.067f;
            }
            yield return null;
        }
        yield return Wait(17);
    }

    void Check(bool ok,string name)
    {
        if(!ok) errors++;
        Debug.Log($"PCDRAWER {(ok?"PASS":"FAIL")} {target}: {name}, position={item.Body.worldCenterOfMass:F4}, drawer={rig.drawer.position:F4}");
    }

    IEnumerator Start()
    {
        yield return Wait(12);
        player=FindFirstObjectByType<DesktopPlayer>();
        rig=FindFirstObjectByType<Interaction416>();
        item=rig.journal.parent.Find(target).GetComponent<FreeGrab416>();
        cam=player.GetComponentInChildren<Camera>();
        eye=cam.transform;
        mouse=InputSystem.AddDevice<Mouse>();
        InputSystem.settings=Instantiate(InputSystem.settings);
        InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
        InputSystem.settings.updateMode=InputSettings.UpdateMode.ProcessEventsManually;
        var motor=player.GetComponent<CharacterController>();
        motor.enabled=false;
        player.transform.position=new Vector3(-.435f,0,4.67f);
        motor.enabled=true;
        yield return Wait(15);
        rig.SendMessage("OnApplicationFocus",true);
        yield return Wait();

        float shut=rig.drawer.position.x;
        yield return Slide(-171);
        Check(rig.drawer.position.x-shut>.39f,"open");
        var initial=item.Body.worldCenterOfMass;
        Aim(initial);
        yield return Wait(12);
        Shot("hover");
        if(!Physics.Raycast(eye.position,eye.forward,out var hit,2.2f,Physics.IgnoreRaycastLayer,QueryTriggerInteraction.Ignore))
        {
            Check(false,"surface not visible");
            Application.Quit(1);
            yield break;
        }
        depth=hit.distance-.18f;
        offset=hit.point-initial;
        down=true;
        yield return Wait(16);
        Check(item.Held,"picked via mouse ray");
        Shot("lift");
        yield return Carry(rig.drawer.position+new Vector3(-.17f,.276f,0));
        Check(item.Held && item.Body.worldCenterOfMass.y>.826f,"carried across desk");
        yield return Carry(rig.drawer.position+new Vector3(-.17f,.079f,0));
        Shot("above");
        down=false;
        yield return Wait(53);
        var seated=item.Body.worldCenterOfMass;
        Check(!item.Held && seated.y<.705f && seated.y>.640f && Mathf.Abs(seated.z-rig.drawer.position.z)<.08f,"free drop into drawer");
        Shot("placed");
        yield return Slide(171);
        Check(Mathf.Abs(rig.drawer.position.x-shut)<.01f && seated.x-item.Body.worldCenterOfMass.x>.38f,"closed with loose prop");
        Aim(item.Body.worldCenterOfMass);yield return Wait();
        down=true;yield return Wait();
        Check(!item.Held,"cannot grab through closed worktop");
        down=false;yield return Wait(6);
        yield return Slide(-171);
        Check(rig.drawer.position.x-shut>.39f && Vector3.Distance(seated,item.Body.worldCenterOfMass)<.045f,"reopened without drift");
        Aim(item.Body.worldCenterOfMass);yield return Wait();
        down=true;yield return Wait(20);
        Check(item.Held && item.Body.worldCenterOfMass.y>.757f,"retrieved");
        Shot("retrieved");
        Debug.Log($"PCDRAWER END {target} failures={errors}");
        Application.Quit(errors);
    }
}
