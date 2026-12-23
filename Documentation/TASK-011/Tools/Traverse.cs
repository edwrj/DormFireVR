using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using DormFire.Desktop;
using DormFire.VR;
using static UnityEngine.InputSystem.Key;

// Isolated test copy only. No Transform writes, including during reversals.
[DefaultExecutionOrder(-500)]
public class Traverse:MonoBehaviour
{
    DesktopPlayer desktop;
    Keyboard keys;
    Mouse mouse;
    CharacterController cc;
    bool vr,walking;
    Vector3 dest,previous;
    float distance,maxRise,maxFall;
    int frames,checks,fails,air;
    Unity.Profiling.ProfilerRecorder calls,batches,tris;
    long peak,peakTri,peakBatches;
    Vector3 P=>cc.transform.position;
#if UNITY_EDITOR
    CampusHands hands;
#endif
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Run(){
        if(!System.Environment.GetCommandLineArgs().Contains("-traverse"))return;
        Time.captureFramerate=30;
        new GameObject("Route").AddComponent<Traverse>();
    }
    void Update(){
        if(!cc)return;
        Vector3 v=Vector3.ProjectOnPlane(dest-P,Vector3.up).normalized;
#if UNITY_EDITOR
        if(vr){
            hands.Axis=walking?new Vector2(-v.x,-v.z):Vector2.zero;
            return;
        }
#endif
        if(desktop && !desktop.Captured){
            Debug.Log($"ROUTE RECAPTURE focus={Application.isFocused}");
            InputSystem.QueueStateEvent(mouse,new MouseState{buttons=1});
            InputSystem.Update();
            return;
        }
        float delta=walking?Vector3.SignedAngle(cc.transform.forward,v,Vector3.up):0;
        InputSystem.QueueStateEvent(keys,walking?new KeyboardState(W):new KeyboardState());
        InputSystem.QueueStateEvent(mouse,new MouseState{delta=new Vector2(delta*10,0)});
        InputSystem.Update();
    }
    void Check(bool valid,string title){
        checks++;if(!valid)fails++;
        Debug.Log($"ROUTE {(valid?"PASS":"FAIL")} {title} {P:F3}");
    }
    void Quit(){
        Debug.Log($"ROUTE PROFILER peakDraw={peak} peakBatches={peakBatches} peakTriangles={peakTri} GPU={SystemInfo.graphicsDeviceName} size={Screen.width}x{Screen.height}");
        calls.Dispose();batches.Dispose();tris.Dispose();
        Debug.Log($"ROUTE END {Application.platform} vr={vr} checks={checks} failed={fails} frames={frames} length={distance:F2} maxRise={maxRise:F3} maxFall={maxFall:F3} air={air} allocatedMiB={UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong()/1048576}");
#if UNITY_EDITOR
        UnityEditor.EditorApplication.Exit(fails);
#else
        Application.Quit(fails);
#endif
    }
    IEnumerator Go(float x,float z,float y,string label,bool push=false){
        dest=new(x,y,z);
        int left=60+(int)(Vector3.Distance(P,dest)*(vr?42:28));
        walking=true;
        while(left-->0&&(push||Vector3.ProjectOnPlane(P-dest,Vector3.up).magnitude>(vr?.054f:.088f))){
            yield return null;
            frames++;
            if(calls.Valid)peak=System.Math.Max(peak,calls.LastValue);
            if(batches.Valid)peakBatches=System.Math.Max(peakBatches,batches.LastValue);
            if(tris.Valid)peakTri=System.Math.Max(peakTri,tris.LastValue);
            var step=P-previous;previous=P;distance+=step.magnitude;
            maxRise=Mathf.Max(maxRise,step.y);maxFall=Mathf.Min(maxFall,step.y);
            if(!cc.isGrounded){air++;if(air<10)Debug.Log($"ROUTE AIR {label} {P:F3} delta={step:F3}");}
            if(P.y<-.3f||step.magnitude>.28f)break;
        }
        walking=false;
        for(int j=0;j<5;j++)yield return null;
        previous=P;
        bool ok=(push||Vector3.Distance(P,dest)<.16f)&&Mathf.Abs(P.y-y)<.12f;
        Check(ok,label);
        if(!ok){Quit();yield break;}
    }
    IEnumerator Stair(int from,int to,float x=21,int s=1){
        float z=s==1?0:-40;
        int dir=from<to?1:-1;
        yield return Go(x,z-s*2.59f,from*3.4f,"Stair entry");
        for(int f=from;f!=to;f+=dir){
            yield return Go(x+dir,z-s*2.59f,f*3.4f,"Turn");
            if(f==4&&dir==1&&s==1){
                yield return Go(x+dir,z-s*4.9f,14.45f,"Stop on slope");
                var stop=P;for(int j=0;j<15;j++)yield return null;
                Check((P-stop).magnitude<.035f,"Hold");
                yield return Go(x+dir,z-s*2.6f,13.6f,"Reverse");
            }
            yield return Go(x+dir,z-s*7.52f,(f+.5f*dir)*3.4f,"Half landing");
            yield return Go(x-dir,z-s*7.52f,(f+.5f*dir)*3.4f,"Return");
            yield return Go(x-dir,z-s*2.59f,(f+dir)*3.4f,(f+dir)+"F");
        }
        yield return Go(x,z-s*2.59f,to*3.4f,"Align");
        yield return Go(x,z,to*3.4f,"Exit stair");
    }
    IEnumerator Start(){
        calls=Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render,"Draw Calls Count");
        batches=Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render,"Batches Count");
        tris=Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render,"Triangles Count");
        vr=System.Environment.GetCommandLineArgs().Contains("-hands");
        if(!vr){
            InputSystem.settings=Instantiate(InputSystem.settings);
#if UNITY_EDITOR
            InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
            InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.updateMode=InputSettings.UpdateMode.ProcessEventsManually;
            keys=InputSystem.AddDevice<Keyboard>();mouse=InputSystem.AddDevice<Mouse>();
        }
        for(int i=0;i<12;i++)yield return null;
        cc=FindFirstObjectByType<CharacterController>();
        desktop=FindFirstObjectByType<DesktopPlayer>();
        Debug.Log($"ROUTE BEGIN focus={Application.isFocused} captured={desktop?.Captured}");
#if UNITY_EDITOR
        if(vr)hands=FindFirstObjectByType<CampusHands>();
#endif
        previous=P;
        Check(Vector3.Distance(P,new(-.35f,13.6f,4.76f))<.025f&&Camera.allCamerasCount==1&&
            FindObjectsByType<CharacterController>(FindObjectsSortMode.None).Length==1,"Single player C_Ground");
        yield return Go(0,4.76f,13.6f,"Aisle");
        yield return Go(0,8.2f,13.6f,"Balcony");
        yield return Go(0,9.6f,13.6f,"Parapet",true);
        Check(P.z>8.56f&&P.z<8.74f,"Parapet stop");
        yield return Go(0,0,13.6f,"Through 416");
        yield return Go(21,0,13.6f,"Gallery");
        yield return Stair(4,6);
        yield return Go(28,0,20.4f,"End window",true);
        Check(P.x>26.9f&&P.x<27.15f,"Window stop");
        yield return Go(21,0,20.4f,"Back");
        yield return Stair(6,0);
        yield return Stair(0,1);
        yield return Go(12.6f,0,3.4f,"21 link");
        yield return Go(12.6f,-20,3.4f,"Atrium");
        yield return Go(15,-20,3.4f,"Rail",true);
        Check(P.x>13.7f&&P.x<13.97f,"Void protected");
#if UNITY_EDITOR
        if(vr){
            hands.Lower=true;
            for(int j=0;j<10;j++)yield return null;
            hands.Touch=true;
            for(int j=0;j<12;j++)yield return null;
            var rig=FindFirstObjectByType<VRPlayer>();
            Debug.Log($"ROUTE HANDS {rig.left.pose.position:F3} -> {rig.left.hand.transform.position:F3} ; {rig.right.pose.position:F3} -> {rig.right.hand.transform.position:F3}");
            Check(rig.left.hand.Blocked&&rig.right.hand.Blocked&&rig.left.hand.transform.position.x<14.15f&&rig.right.hand.transform.position.x<14.15f,"Both hands on rail");
            hands.Touch=false;
            for(int j=0;j<12;j++)yield return null;
            hands.Lower=false;
            Check(!rig.left.hand.Blocked&&!rig.right.hand.Blocked,"Release");
        }
#endif
        yield return Go(12.6f,-20,3.4f,"Bridge");
        yield return Go(12.6f,-40,3.4f,"20 link");
        if(!vr){
            yield return Go(-25.2f,-40,3.4f,"20 west");
            yield return Stair(1,6,-25.2f,-1);
            yield return Stair(6,0,-25.2f,-1);
            yield return Go(-32,-40,0,"20 base end",true);
            Check(P.x> -31.32f&&P.x< -31.12f,"End doors blocked");
            yield return Go(21,-40,0,"20 east");
            yield return Stair(0,6,21,-1);
            yield return Stair(6,1,21,-1);
            yield return Go(12.6f,-40,3.4f,"20 return");
            yield return Go(12.6f,0,3.4f,"21 return");
            yield return Go(-25.2f,0,3.4f,"21 west");
            yield return Stair(1,6,-25.2f);
            yield return Stair(6,0,-25.2f);
            yield return Go(-25.2f,-2.53f,0,"Base");
            yield return Go(-26.2f,-2.8f,0,"Locked approach");
            yield return Go(-26.2f,-4,0,"Locked contact",true);
            Check(P.z> -3&&P.z< -2.82f,"Locked door");
            yield return Go(-24.2f,-2.78f,0,"Shift");
            yield return Go(-24.2f,-4.9f,.85f,"Mid flight");
            yield return Go(-25.6f,-4.9f,.85f,"Rail push",true);
            Check(P.x> -24.88f&&P.x< -24.7f,"Stair handrail");
            yield return Go(-24.7f,-7.52f,1.7f,"Follow rail");
            yield return Go(-26.2f,-7.52f,1.7f,"Return");
            yield return Go(-26.2f,-2.77f,3.4f,"1F");
            yield return Go(-25.2f,-2.55f,3.4f,"Finish turn");
            yield return Go(-25.2f,0,3.4f,"21 gallery");
            yield return Go(-19,.8f,3.4f,"Wall approach");
            yield return Go(-14,.8f,3.4f,"Wall follow");
            yield return Go(12.6f,0,3.4f,"Link again");
        }
        yield return Go(12.6f,-12,3.4f,"North stair");
        yield return Go(23,-12,0,"North down");
        yield return Go(23,-28,0,"Cross lobby");
        yield return Go(12.6f,-28,3.4f,"South up");
        yield return Go(23,-28,0,"South down");
        yield return Go(23,-20,0,"Desk");
        yield return Go(29,-20,-.01f,"Entrance");
        yield return Go(46,-20,-.01f,"Finish");
        Quit();
    }
}
