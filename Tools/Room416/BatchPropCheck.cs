// Isolated Windows player only. No prop transforms, gravity or hand anchors written.
using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using DormFire.Desktop;
using DormFire.Room416;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Stopwatch=System.Diagnostics.Stopwatch;

[DefaultExecutionOrder(-400)]
public sealed class BatchPropCheck:MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        var a=Environment.GetCommandLineArgs();
        bool test=a.Contains("-batchPropCheck"), perf=a.Contains("-profile416");
        if(!test && !perf)return;
        Time.captureFramerate=60;
        new GameObject("R7 controller replay").AddComponent<BatchPropCheck>().profile=perf;
    }

    bool profile,down;
    Mouse mouse;
    Vector2 pixels;
    Transform eye;
    DesktopPlayer player;
    Interaction416 rig;
    int errors,checks;

    void Update()
    {
        if(Time.frameCount>2500){Debug.LogError("BATCH TIMEOUT");Application.Quit(93);return;}
        if(!player)return;
        InputSystem.Update();
        InputState.Change(mouse,new MouseState {buttons=(ushort)((!player.Captured || down)?1:0),delta=pixels});
        mouse.MakeCurrent();
        pixels=default;
    }

    void Aim(Vector3 at)
    {
        var q=Quaternion.LookRotation(at-eye.position).eulerAngles;
        pixels=new Vector2(Mathf.DeltaAngle(eye.eulerAngles.y,q.y),-Mathf.DeltaAngle(eye.eulerAngles.x,q.x))*10;
    }

    IEnumerator Wait(int n){while(n-->0)yield return null;}
    void Check(bool ok,string name)
    {
        checks++;
        if(!ok)errors++;
        Debug.Log($"BATCH {(ok?"PASS":"FAIL")} {name}");
    }

    void Place(Vector3 p)
    {
        var body=player.GetComponent<CharacterController>();
        body.enabled=false;
        float z=p.z<3.47f?Mathf.Min(3.01f,p.z):Mathf.Max(3.93f,p.z);
        // Face the recessed filling bay rather than reaching through its side.
        player.transform.position=p.z<.7f && p.x>.8f && p.x<1.2f
            ?new Vector3(.855f,0,1.32f):new Vector3(.405f*Mathf.Sign(p.x),0,z);
        body.enabled=true;
    }

    IEnumerator Start()
    {
        yield return Wait(12);
        player=FindFirstObjectByType<DesktopPlayer>();rig=FindFirstObjectByType<Interaction416>();
        eye=player.GetComponentInChildren<Camera>().transform;
        mouse=InputSystem.AddDevice<Mouse>();
        InputSystem.settings=Instantiate(InputSystem.settings);
        InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
        InputSystem.settings.updateMode=InputSettings.UpdateMode.ProcessEventsManually;
        var all=rig.GetComponentsInChildren<FreeGrab416>().OrderBy(o=>o.transform.position.y).ThenBy(o=>o.name).ToArray();
        var initial=all.Select(o=>o.transform.position).ToArray();
        yield return Wait(70);
        rig.SendMessage("OnApplicationFocus",true);
        yield return Wait(5);
        if(profile){yield return Timing(all);Application.Quit(0);yield break;}
        Check(all.Length==21 && all.All(o=>o.Body && !o.Body.isKinematic && o.Body.useGravity),"21 dynamic reusable props");
        float maxMotion=all.Select((o,i)=>(initial[i]-o.transform.position).magnitude).Max();
        Check(maxMotion<.012f,"scene remains stable "+maxMotion);
        foreach(var o in all)
        {
            Vector3 p=o.GetComponentInChildren<BoxCollider>().bounds.center;
            Place(p);yield return Wait(3);
            Aim(p);yield return Wait(6);
            var start=o.transform.position;
            down=true;yield return Wait(12);
            Check(o.HandCount==1,o.name+" mouse starts at visible source "+p.ToString("F3")+" actual="+(all.FirstOrDefault(x=>x.Held)?.name??"none"));
            Aim(p+Vector3.up*.066f);yield return Wait(9);
            Check(o.Held && (start-o.transform.position).magnitude>.059f,o.name+" lift / withdraw "+(start-o.transform.position).magnitude);
            down=false;yield return Wait(9);
            Check(!o.Held && o.Body.useGravity,o.name+" let go");
        }
        yield return Wait(90);
        Check(all.All(o=>o.transform.position.y>-.02f && !o.Held),"all supported after release");
        Debug.Log($"BATCH END checks={checks} failed={errors}");
        Application.Quit(errors);
    }

    IEnumerator Timing(FreeGrab416[] items)
    {
        // Same expanded scene, uncapped synthetic frames. Time the script path,
        // not the renderer, with a cached delegate to avoid reflection overhead.
        var tick=(Action)Delegate.CreateDelegate(typeof(Action),rig,
                 typeof(Interaction416).GetMethod("LateUpdate",BindingFlags.Instance|BindingFlags.NonPublic));
        const int repeats=160, passes=3;
        var samples=new double[items.Length*passes*4];
        long alloc=0;
        int index=0;
        for(int pass=0;pass<passes;pass++)
        foreach(var o in items)
        {
            Vector3 p=o.GetComponentInChildren<BoxCollider>().bounds.center;
            Place(p);yield return Wait(2);Aim(p);yield return Wait(3);
            for(int k=0;k<4;k++)
            {
                yield return null;
                for(int w=0;w<8;w++)tick();
                long a=GC.GetAllocatedBytesForCurrentThread();
                long t=Stopwatch.GetTimestamp();
                for(int i=0;i<repeats;i++)tick();
                long elapsed=Stopwatch.GetTimestamp()-t;
                alloc+=GC.GetAllocatedBytesForCurrentThread()-a;
                samples[index++]=elapsed*1e6/Stopwatch.Frequency/repeats;
            }
        }
        Array.Sort(samples);
        Debug.Log($"PROFILE416 player={Application.unityVersion} props={items.Length} steps={samples.Length} calls={samples.Length*repeats} p50us={samples[samples.Length/2]:F3} p95us={samples[(int)(samples.Length*.95)]:F3} meanus={samples.Average():F3} gcBytes={alloc}");
    }
}

