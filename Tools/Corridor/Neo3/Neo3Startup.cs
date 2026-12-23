using System.IO;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;
using UnityEngine.SceneManagement;
using DormFire.VR;
using DormFire.Room416;

// Included only in the compatible local test APK. A rolling 2-minute trace
// survives suspend even when Android's system log has already wrapped.
public sealed class Neo3Startup : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Begin()
    {
        var go=new GameObject("Neo3 launch check");
        DontDestroyOnLoad(go);
        go.AddComponent<Neo3Startup>();
    }
    readonly Queue<string> samples=new(120);
    readonly List<Collider> desks=new(4);
    VRPlayer player;
    Camera cam;
    Display416 settings;
    BoxCollider door;
    float total,longest;
    int frames,deskFrames,doorFrames;
    bool dirty;
    void Start()
    {
        player=FindFirstObjectByType<VRPlayer>();
        var room=FindFirstObjectByType<Interaction416>();
        if(!player || !room)return;
        int suites=0;
        foreach(var id in new[]{20,21})for(int f=0;f<=6;f++)
        {
            var wet=GameObject.Find($"Dorm{id}/{f}F/WetRooms");
            if(wet && wet.transform.Find("Laundry") && wet.transform.Find("Showers") &&
                wet.transform.Find("Restroom"))suites++;
        }
        Debug.Log($"DFVR WetRooms suites={suites} start={room.name}");
        cam=player.GetComponentInChildren<Camera>();
        door=room.door.Find("Leaf").GetComponent<BoxCollider>();
        foreach(var c in room.GetComponentsInChildren<BoxCollider>(true))
            if(c.name=="Worktop")desks.Add(c);
    }
    void ResetWindow()
    {
        frames=deskFrames=doorFrames=0;
        total=longest=0;
    }
    void OnApplicationPause(bool pause)
    {
        Debug.Log("DFVR pause="+pause);
        if(pause)Flush();
        ResetWindow();
    }
    void OnApplicationQuit()=>Flush();
    void Flush()
    {
        if(!dirty)return;
        try
        {
            File.WriteAllLines(Path.Combine(Application.persistentDataPath,"display-last.txt"),samples);
            dirty=false;
        }
        catch(System.Exception ex){Debug.LogWarning("DFVR trace "+ex.Message);}
    }
    void LateUpdate()
    {
        int f=Time.frameCount;
        if(f==1 || f==10 || f==120 || f==600 || f==1800 || f==3600)
            Debug.Log($"DFVR scene={SceneManager.GetActiveScene().name} frame={f} xr={XRSettings.isDeviceActive} stereo={cam && cam.stereoEnabled} vr={player!=null} head={player?.headTracked?.action?.IsPressed()} left={player?.left.Valid} right={player?.right.Valid}");
        if(!cam || !player || !cam.stereoEnabled || !player.headTracked.action.IsPressed())
        {
            ResetWindow();
            return;
        }
        if(!settings)settings=FindFirstObjectByType<Display416>();
        if(!settings || settings.Open){ResetWindow();return;}
        float dt=Time.unscaledDeltaTime;
        var ray=new Ray(cam.transform.position,cam.transform.forward);
        foreach(var c in desks)
        {
            if(!c || !c.gameObject.activeInHierarchy)continue;
            var b=c.bounds;
            b.Expand(new Vector3(.22f,.75f,.22f));
            b.center+=Vector3.up*.22f;
            if(b.IntersectRay(ray,out float distance) && distance<3.5f){deskFrames++;break;}
        }
        if(door && door.gameObject.activeInHierarchy && door.bounds.IntersectRay(ray,out float d) && d<6)doorFrames++;
        frames++;
        total+=dt;
        longest=Mathf.Max(longest,dt);
        if(total<1)return;
        string view=deskFrames*2>frames?"desk":doorFrames*2>frames?"door":"other";
        string line=$"frame={f} view={view} fps={frames/total:F1} maxMs={longest*1000:F1} eye={XRSettings.eyeTextureWidth}x{XRSettings.eyeTextureHeight} scale={XRSettings.eyeTextureResolutionScale:F2} mirror={settings.Mirror} contacts={settings.ShadowCount} fast={Shader.IsKeywordEnabled("DF_ROOM_FAST")}";
        if(samples.Count==120)samples.Dequeue();
        samples.Enqueue(line);
        dirty=true;
        Debug.Log("DFVR sample "+line);
        ResetWindow();
    }
}
