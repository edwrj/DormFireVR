using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using DormFire.Desktop;
using static UnityEngine.InputSystem.Key;

[DefaultExecutionOrder(-500)]
public class WalkCheck : MonoBehaviour
{
    DesktopPlayer player;
    CharacterController body;
    Camera eye;
    Keyboard keys;
    Mouse mouse;
    Vector3 P => transform.position;
    readonly HashSet<string> hits = new();
    int failures, frames, airborne;
    float drift;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Begin()
    {
        if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-walkCheck") < 0) return;
        Time.captureFramerate = 60;
        GameObject.Find("DormRoom_Graybox").AddComponent<WalkStarter>();
    }

    void Check(bool ok, string title)
    {
        if (!ok) failures++;
        Debug.Log($"WALK {(ok ? "PASS" : "FAIL")} {title} {P:F3}");
    }

    void OnControllerColliderHit(ControllerColliderHit hit)
    {
        if (hit.normal.y < .5f) hits.Add(hit.collider.name);
    }

    void Shot(string name)
    {
        if (!Application.isEditor) return;
        var old = RenderTexture.active;
        var rt = RenderTexture.GetTemporary(1280,720,24);
        eye.targetTexture = rt;
        eye.Render();
        RenderTexture.active = rt;
        var image = new Texture2D(1280,720,TextureFormat.RGB24,false);
        image.ReadPixels(new Rect(0,0,1280,720),0,0);
        image.Apply();
        File.WriteAllBytes(name+".png",image.EncodeToPNG());
        Destroy(image);
        eye.targetTexture = null;
        RenderTexture.active = old;
        RenderTexture.ReleaseTemporary(rt);
    }

    IEnumerator Drive(int count, params Key[] pressed)
    {
        for (int i=0;i<count;i++)
        {
            pendingKeys=new KeyboardState(pressed);
            yield return null;
            frames++;
            if (!body.isGrounded) airborne++;
            drift = Mathf.Max(drift, Mathf.Abs(P.y));
        }
    }

    IEnumerator Look(float dx,float dy,bool click=false)
    {
        pendingMouse=new MouseState {delta=new Vector2(dx,dy),buttons=(ushort)(click?1:0)};
        yield return Drive(1);
    }

    // Isolate individual contact approaches after the uninterrupted route.
    void ResetCase(float x,float z,float yaw=180)
    {
        body.enabled=false;
        transform.SetPositionAndRotation(new Vector3(x,0,z),Quaternion.Euler(0,yaw,0));
        body.enabled=true;
        hits.Clear();
        Physics.SyncTransforms();
    }

    KeyboardState pendingKeys;
    MouseState pendingMouse;
    void Update()
    {
        if (keys==null) return;
        InputSystem.QueueStateEvent(keys,pendingKeys);
        InputSystem.QueueStateEvent(mouse,pendingMouse);

        InputSystem.Update();
        pendingMouse=default;
    }

    IEnumerator Start()
    {
        player=GetComponent<DesktopPlayer>();
        body=GetComponent<CharacterController>();
        eye=GetComponentInChildren<Camera>();
#if UNITY_EDITOR
        var transient = Instantiate(InputSystem.settings);
        transient.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        InputSystem.settings = transient;
#endif
        InputSystem.settings.updateMode = InputSettings.UpdateMode.ProcessEventsManually;
        keys=InputSystem.AddDevice<Keyboard>();
        mouse=InputSystem.AddDevice<Mouse>();
        yield return Drive(5);
        Debug.Log($"WALK {Application.platform} {Application.unityVersion} play={Application.isPlaying} eye={eye.transform.position:F3} capture={player.Captured} cursor={Cursor.lockState}");
        Check(Vector3.Distance(P,new Vector3(1.65f,0,3.4f))<.01f && transform.forward.z<-.99f &&
            Mathf.Abs(eye.transform.position.y-1.62f)<.01f && Camera.allCamerasCount==1 && body.isGrounded,"spawn");
        Shot("Spawn");
        yield return Drive(1,Escape);
        yield return Drive(4,W);
        Check(!player.Captured && P.z>3.39f,"Esc "+Cursor.lockState);
        yield return Look(0,0,true);
        Check(player.Captured,"click "+Cursor.lockState);
        yield return Look(0,0);
        yield return Drive(9,A);
        Check(Mathf.Abs(P.x-2.01f)<.01f,"A");
        yield return Drive(6,D,LeftShift);
        Check(Mathf.Abs(P.x-1.91f)<.01f,"D Shift");
        yield return Drive(6,A,RightShift);
        yield return Drive(10,S);
        Check(Mathf.Abs(P.z-3.8f)<.01f,"S");
        yield return Look(1800,-100);
        Check(transform.forward.z>.99f && eye.transform.forward.y<-.15f,"mouse yaw pitch");
        Shot("Aisle");
        yield return Drive(83,W);
        Check(P.z>7 && P.z<7.2f,"W balcony");
        Shot("Balcony");
        yield return Drive(20,W);
        Check(P.z<7.35f && hits.Contains("Parapet"),"parapet");
        yield return Look(-1800,100);
        Shot("Return");
        yield return Drive(155,W);
        Shot("Door");
        yield return Drive(55,W);
        Check(P.z<-.3f && P.z>-.5f && hits.Contains("TemporaryCorridorLimits"),"through doorway");
        yield return Drive(52,S);
        Check(P.z>1.5f,"back inside");

        foreach(var c in new[]{("Ladder",3.4f,1.2f),("Front_Post",5.27f,.999f),
            ("Chair_Back",4.2f,1.05f),("Wardrobe",4.92f,.65f),("Study",4.71f,.65f)})
        {
            ResetCase(2,c.Item2);
            yield return Drive(45,D);
            Check(hits.Contains(c.Item1) && Mathf.Abs(P.x-c.Item3-.28f)<.05f,c.Item1+" "+string.Join(",",hits));
            yield return Drive(10,A);
            Check(P.x>c.Item3+.6f,"release");
        }
        ResetCase(1.2f,4.71f);
        yield return Drive(25,D,LeftShift);
        yield return Drive(22,S,D,LeftShift);
        Check(hits.Contains("Study") && hits.Contains("Wardrobe") && P.z>4.92f,"slow desk to cabinet");
        yield return Drive(18,A);
        Check(P.x>1.6f,"desk corner release");
        ResetCase(2,6.95f);
        yield return Drive(60,D);
        Check(P.x>.23f && P.x<.33f && hits.Contains("Left"),"wall");
        ResetCase(1.55f,2.25f);
        yield return Drive(60,W,D);
        Check(hits.Contains("Chair_Seat") && P.z<1.55f && P.x>.9f,"diagonal chair "+string.Join(",",hits));
        ResetCase(1.52f,3.5f);
        yield return Drive(90,W,D,LeftShift);
        Check(hits.Contains("Ladder") && P.z<2.65f,"slow ladder slide");
        ResetCase(2.55f,.9f);
        yield return Drive(30,W);
        Check(hits.Contains("Right") && P.z>0,"jamb");
        yield return Drive(15,W,D);
        yield return Drive(15,W);
        Check(P.z<0,"jamb recovery");
        Check(drift<.015f && airborne==0,$"frames={frames} maxY={drift:F5} airborne={airborne}");
        Debug.Log("WALK END failures="+failures);
#if UNITY_EDITOR
        UnityEditor.EditorApplication.Exit(failures);
#else
        Application.Quit(failures);
#endif
    }
}

public class WalkStarter : MonoBehaviour
{
    IEnumerator Start()
    {
        yield return null;
        FindFirstObjectByType<DesktopPlayer>().gameObject.AddComponent<WalkCheck>();
    }
}