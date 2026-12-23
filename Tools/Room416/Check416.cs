using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using System.Collections;
using System.Linq;
using DormFire.Desktop;

// Only in the isolated Windows preview build. Opt in with -roomCheck.
[DefaultExecutionOrder(-500)]
public class Check416:MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Begin()
    {
        if(System.Environment.GetCommandLineArgs().Contains("-roomCheck")){
            Time.captureFramerate=30;
            new GameObject("Check416").AddComponent<Check416>();
        }
    }
    DesktopPlayer player;
    Transform body;
    Keyboard keys;
    Mouse mouse;
    int errors,checks;
    Vector3? to;
    void Update(){
        if(!body)return;
        if(!player.Captured){
            InputState.Change(mouse,new MouseState{buttons=1});
            mouse.MakeCurrent();keys.MakeCurrent();return;
        }
        Vector3 dir=to.HasValue?(to.Value-body.position):body.forward;dir.y=0;
        float turn=Vector3.SignedAngle(body.forward,dir,Vector3.up);
        InputState.Change(keys,to.HasValue?new KeyboardState(Key.W,Key.LeftShift):new KeyboardState());
        InputState.Change(mouse,new MouseState{delta=new Vector2(10*turn,0)});
        mouse.MakeCurrent();keys.MakeCurrent();
    }
    void Check(bool pass,string label){
        ++checks;if(!pass)++errors;
        Debug.Log($"416CHECK {(pass?"PASS":"FAIL")} {label} {body.position:F3}");
    }
    IEnumerator Go(float x,float z,string label,bool block=false){
        to=new Vector3(x,0,z);
        for(int i=0;i<200 && Vector3.ProjectOnPlane(body.position-to.Value,Vector3.up).magnitude>.055f;i++){
            yield return null;
            if(body.position.y<-.1f||body.position.y>.10f){++errors;break;}
            if(block && i>44)break;
        }
        float left=Vector3.ProjectOnPlane(body.position-to.Value,Vector3.up).magnitude;
        Check(block?(left>.2f && left<.92f):left<.06f,label);
        to=null;yield return null;
    }
    IEnumerator Start(){
        yield return null;yield return null;
        player=FindFirstObjectByType<DesktopPlayer>();
        body=player.transform;keys=InputSystem.AddDevice<Keyboard>();mouse=InputSystem.AddDevice<Mouse>();
        InputSystem.settings=Instantiate(InputSystem.settings);
        InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
        InputSystem.settings.updateMode=InputSettings.UpdateMode.ProcessEventsManually;
        Check(Camera.allCamerasCount==1 && Mathf.Abs(body.position.x-.08f)<.01f,"spawn");
        Check(FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).All(m=>m.sharedMaterial && m.sharedMaterial.shader.isSupported),"materials");
        yield return new WaitForEndOfFrame();
        for(int i=0;i<105;i++)yield return null;
        var cam=player.GetComponentInChildren<Camera>();
        var rt=RenderTexture.GetTemporary(1280,800,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Default,4);
        cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;
        var tex=new Texture2D(1280,800,TextureFormat.RGB24,false);
        tex.ReadPixels(new Rect(0,0,1280,800),0,0);tex.Apply();
        var file=System.Environment.GetEnvironmentVariable("ROOM416_CHECK_FRAME");
        if(!string.IsNullOrEmpty(file))System.IO.File.WriteAllBytes(file,tex.EncodeToJPG(96));
        Destroy(tex);cam.targetTexture=null;RenderTexture.active=null;RenderTexture.ReleaseTemporary(rt);
        yield return Go(-.46f,.6f,"approach door");
        yield return Go(-.46f,-.3f,"door closed",true);
        yield return Go(.02f,1.53f,"turn");
        yield return Go(.39f,2.27f,"desk 1");
        yield return Go(-.39f,2.27f,"desk 4");
        yield return Go(0,3.47f,"ladder aisle");
        yield return Go(-.4f,4.59f,"desk 3");
        yield return Go(.4f,4.59f,"desk 2");
        yield return Go(.03f,5.66f,"approach balcony");
        yield return Go(.03f,6.63f,"threshold");
        yield return Go(1.41f,6.63f,"balcony right, former washer area");
        yield return Go(1.41f,7.36f,"extended right side");
        yield return Go(1.41f,8.22f,"right parapet",true);
        Check(body.position.z>7.40f && body.position.z<7.52f,"right stop moved one tile");
        yield return Go(1.41f,6.63f,"return from right edge");
        yield return Go(.03f,6.63f,"back to centre");
        yield return Go(.03f,7.208f,"balcony");
        yield return Go(.03f,7.78f,"walk beyond old centre rail");
        yield return Go(.03f,8.51f,"railing",true);
        Check(body.position.z>7.78f && body.position.z<7.88f,"centre stop moved one tile");
        yield return Go(.03f,5.49f,"re-enter bedroom");
        yield return Go(.03f,1.22f,"back to entry");
        Debug.Log($"416CHECK DONE {checks} errors {errors}");
        Application.Quit(errors);
    }
}

