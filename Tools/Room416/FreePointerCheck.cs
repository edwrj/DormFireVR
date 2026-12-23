using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using DormFire.Desktop;
using DormFire.Room416;

[DefaultExecutionOrder(-400)]
public class FreePointerCheck : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-freePointerCheck")<0) return;
        Time.captureFramerate=60;
        new GameObject("Pointer check").AddComponent<FreePointerCheck>();
    }

    DesktopPlayer player;
    Transform eye;
    Mouse mouse;
    int errors;
    Vector2 pixels;
    bool down; Keyboard keys; Key press, throwKey=Key.F;

    void Update()
    {
        if(Time.frameCount>3200){Debug.LogError("FREEPOINTER TIMEOUT");Application.Quit(92);return;} if(!player) return;
        InputSystem.Update(); InputState.Change(keys,press==Key.None?new KeyboardState():new KeyboardState(press)); keys.MakeCurrent(); InputState.Change(mouse,new MouseState{buttons=(ushort)(((!player.Captured || down)?1:0)), delta=pixels});
        mouse.MakeCurrent();
        pixels=default;
    }

    void Aim(Vector3 at)
    {
        var rot=Quaternion.LookRotation(at-eye.position).eulerAngles;
        pixels=new Vector2(Mathf.DeltaAngle(eye.eulerAngles.y,rot.y),-Mathf.DeltaAngle(eye.eulerAngles.x,rot.x))*10;
    }

    IEnumerator Frames(int n=4) { while(n-->0)yield return null; }
    IEnumerator Drag(float y)
    {
        down=true;yield return Frames();
        for(int i=0;i<12;i++){pixels=new Vector2(0,y/12);yield return null;}
        yield return Frames(14);
        down=false;yield return Frames(6);
    }

    void Verify(bool ok,string label)
    {
        if(!ok) errors++;
        Debug.Log("FREEPOINTER "+(ok?"PASS ":"FAIL ")+label);
    }

    IEnumerator Start()
    {
        yield return Frames(18);
        player=FindFirstObjectByType<DesktopPlayer>();
        eye=player.GetComponentInChildren<Camera>().transform;
        mouse=InputSystem.AddDevice<Mouse>(); keys=InputSystem.AddDevice<Keyboard>(); var args=System.Environment.GetCommandLineArgs(); int at=System.Array.IndexOf(args,"-freeThrowKey"); if(at>=0 && at+1<args.Length && System.Enum.TryParse<Key>(args[at+1],true,out var parsed))throwKey=parsed;
        InputSystem.settings=Instantiate(InputSystem.settings);
        InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
        InputSystem.settings.updateMode=InputSettings.UpdateMode.ProcessEventsManually;
        var rig=FindFirstObjectByType<Interaction416>();
        yield return Frames(15);
        rig.SendMessage("OnApplicationFocus",true);
        yield return Frames();

        Aim(rig.knob.position);yield return Frames();
        down=true;yield return Frames();
        pixels=new Vector2(45,0);yield return Frames(12);
        Verify(Quaternion.Angle(rig.knob.localRotation,Quaternion.identity)>30,"unlock "+eye.forward);
        yield return Drag(-104);
        Verify(Quaternion.Angle(rig.door.rotation,Quaternion.identity)>18,"pull "+rig.door.eulerAngles);

        Aim(rig.knob.position);yield return Frames();
        yield return Drag(120);
        Verify(Quaternion.Angle(rig.door.rotation,Quaternion.identity)<.1f,"shut");
        var body=player.GetComponent<CharacterController>();
        body.enabled=false;
        player.transform.position=new Vector3(-.435f,0,4.67f);
        body.enabled=true;
        yield return Frames();
        var start=rig.drawer.position;
        Vector3 Pull()=>rig.drawer.position+new Vector3(.045f,.026f,0);
        Aim(Pull());yield return Frames();
        yield return Drag(-167);
        Verify(rig.drawer.position.x-start.x>.35f,"drawer "+rig.drawer.position);

        var book=rig.journal.GetComponent<FreeGrab416>();
        var all=FindObjectsByType<FreeGrab416>(FindObjectsSortMode.None);
        motor=player.GetComponent<CharacterController>();
        Verify(book && all.Length==21, "twenty-one props in actual player scene");
        if(!book){Application.Quit(1);yield break;}
        yield return RecoveryFrames();
        origin=book.transform.position;
        aimReset=book.transform.rotation;
        Aim(Center(book));yield return Frames(7);
        down=true;yield return Frames(13);
        Verify(book.HandCount==1,"grab book with left mouse");
        var from=book.transform.position;
        Aim(eye.position+(Center(book)-eye.position)+new Vector3(.28f,.06f,-.27f));
        yield return Frames(19);
        Verify(Vector3.Distance(from,book.transform.position)>.09f,"mouse places object in new direction");
        var before=book.transform.rotation;
        press=Key.E;yield return Frames(26);press=Key.None;yield return Frames(12);
        Verify(Quaternion.Angle(before,book.transform.rotation)>14,"desktop E yaw while the mouse holds the book");
        var drop=book.transform.position;
        down=false;yield return Frames(60);
        Verify(book.HandCount==0 && (book.transform.position.y<drop.y-.05f||Vector3.Distance(book.transform.position,drop)<.16f) &&
               Vector3.Distance(book.transform.position,origin)>.10f,"released book stays where dropped, not auto returned");

        // Shoot a ray at the new resting object and release with the actual PC throw key.
        Aim(Center(book));yield return Frames(12);
        down=true;yield return Frames(15);
        Verify(book.HandCount==1,"regrab same released book on Windows");
        var startThrow=book.transform.position;
        press=throwKey;yield return Frames(4);press=Key.None;yield return Frames(3);
        bool wasThrown=book.HandCount==0 && new Vector2(book.Body.linearVelocity.x,book.Body.linearVelocity.z).magnitude>.35f;
        Verify(wasThrown,"dedicated throw releases imparted velocity "+book.Body.linearVelocity);
        down=false;yield return Frames(58);
        Verify(Vector3.Distance(book.transform.position,startThrow)>.15f && book.transform.position.y>=-.045f,"thrown object travels then collides");
        Debug.Log("FREEPOINTER END errors="+errors);
        Application.Quit(errors);
    }

    CharacterController motor;
    Vector3 origin;
    Quaternion aimReset;
    IEnumerator RecoveryFrames(){yield return Frames(10);}
    Vector3 Center(FreeGrab416 body)
    {
        var cols=body.GetComponentsInChildren<Collider>();
        for(int i=0;i<cols.Length;i++)if(cols[i].enabled&&!cols[i].isTrigger)return cols[i].bounds.center;
        return body.transform.position;
    }
}




