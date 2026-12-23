using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using DormFire.Desktop;
using DormFire.Room416;

[DefaultExecutionOrder(-400)]
public class PointerCheck : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-pointerCheck")<0) return;
        Time.captureFramerate=60;
        new GameObject("Pointer check").AddComponent<PointerCheck>();
    }

    DesktopPlayer player;
    Transform eye;
    Mouse mouse;
    int errors;
    Vector2 pixels;
    bool down;

    void Update()
    {
        if(!player) return;
        InputState.Change(mouse,new MouseState{buttons=(ushort)((!player.Captured || down)?1:0), delta=pixels});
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
        Debug.Log("POINTER "+(ok?"PASS ":"FAIL ")+label);
    }

    IEnumerator Start()
    {
        yield return Frames(18);
        player=FindFirstObjectByType<DesktopPlayer>();
        eye=player.GetComponentInChildren<Camera>().transform;
        mouse=InputSystem.AddDevice<Mouse>();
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
        Aim(rig.journal.position);yield return Frames();
        down=true;yield return Frames(16);
        Verify(rig.journal.position.y>.865f,"book "+rig.journal.position);
        Aim(rig.drawer.position+new Vector3(-.147f,.07f,0));yield return Frames(22);
        down=false;yield return Frames(34);
        Verify(rig.journal.position.y<.66f,"insert "+rig.journal.position);
        Aim(Pull());yield return Frames();
        yield return Drag(170);
        Verify(rig.journal.position.x<-1.335f && rig.drawer.position.x< -1.21f,"close with book "+rig.drawer.position);
        Aim(Pull());yield return Frames();
        yield return Drag(-170);
        Verify(rig.journal.position.x> -1.04f,"reopen");
        Aim(rig.journal.position);yield return Frames();
        down=true;yield return Frames(16);
        Verify(rig.journal.position.y>.79f,"retrieve");
        Aim(new Vector3(-1.367f,.775f,4.37f));yield return Frames(20);
        down=false;yield return Frames(40);
        Verify(Vector3.Distance(rig.journal.position,new(-1.367f,.775f,4.37f))<.003f,"return");
        Debug.Log("POINTER END errors="+errors);
        Application.Quit(errors);
    }
}
