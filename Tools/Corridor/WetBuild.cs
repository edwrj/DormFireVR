using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using static UnityEngine.Vector3;
using Obj=UnityEngine.Object;

// Use in a disposable project with CorridorBuild and the original Corridor scene.
public static class WetBuild
{
    const string ScenePath="Assets/DormFire/Scenes/DormBuilding_Corridor.unity";
    const string Dir="Assets/DormFire/Building/";
    public static void Bake()
    {
        var scene=EditorSceneManager.OpenScene(ScenePath);
        CampusBuilder.BakePhotoRooms();
        EditorSceneManager.MarkSceneDirty(scene);
        AssetDatabase.SaveAssets();
        if(!EditorSceneManager.SaveScene(scene))throw new IOException("Could not save corridor scene");
        CorridorBuild.Verify();
        Survey();
        Views();
    }
    static Transform Room(int id=21,int f=6)=>GameObject.Find("Dorm"+id).transform.Find(f+"F/WetRooms");
    public static void Survey()
    {
        Physics.SyncTransforms();
        int steps=0;
        foreach(int b in new[]{21,20})for(int f=0;f<=6;f++)
        {
            var room=Room(b,f);
            var colliders=room.GetComponentsInChildren<BoxCollider>();
            if(colliders.Count(c=>c.name=="Curtain")!=10||colliders.Count(c=>c.name=="Stall door")!=7||
                colliders.Count(c=>c.name=="Urinal")!=6||colliders.Count(c=>c.name=="Washer")!=2)
                throw new Exception("Incomplete fixtures");
            void Line(float x,float z,float x1,float z1){
                var a=room.TransformPoint(x,0,z);var p=room.TransformPoint(x1,0,z1);
                int n=Mathf.CeilToInt(Distance(a,p)*20);
                for(int j=0;j<=n;j++){
                    var pos=Lerp(a,p,(float)j/n);
                    if(!Physics.Raycast(pos+up*.1f,down,out var h,.115f,1,QueryTriggerInteraction.Ignore))
                        throw new Exception($"No deck {pos}");
                    var hits=Physics.OverlapCapsule(pos+up*.32f,pos+up*1.58f,.27f,1,QueryTriggerInteraction.Ignore);
                    if(hits.Length!=0)throw new Exception($"Blocked at {pos} by {hits[0].name}");
                    steps++;
                }
            }
            Line(-.79f,0,-.79f,-2.89f);
            Line(-.79f,-2.89f,0,-3.68f);
            Line(0,-3.68f,0,-7.9f);
            Line(-.79f,-2.91f,3.69f,-2.91f);
            Line(3.69f,-2.91f,3.69f,-8.55f);
            Line(3.69f,-3.965f,4.98f,-3.965f);
            Line(-.79f,-2.56f,-3.32f,-2.56f);
            Line(-3.32f,-2.56f,-3.32f,-8.51f);
        }
        Debug.Log($"WET 14 suites floor and capsule samples PASS {steps}");
    }
    public static void Play()
    {
        CorridorBuild.Verify();
        Survey();
        Views(false);
        CorridorBuild.Play();
    }
    static void Views(bool bakeMirror=true)
    {
        var cam=new GameObject("Photo review").AddComponent<Camera>();
        cam.enabled=false;cam.nearClipPlane=.025f;cam.farClipPlane=135;
        cam.clearFlags=CameraClearFlags.Skybox;cam.backgroundColor=new(.72f,.84f,.94f);
        Directory.CreateDirectory("Views");
        void View(string name,float x,float y,float z,float dx,float dy,float dz,float fov=68,bool portrait=false)
        {
            var room=Room();
            cam.transform.SetPositionAndRotation(room.TransformPoint(x,y,z),Quaternion.LookRotation(room.TransformDirection(dx,dy,dz)));
            int w=portrait?960:1280,h=portrait?1280:960;
            if(name=="Mirror")w=h=1024;
            cam.fieldOfView=fov;cam.aspect=(float)w/h;
            var last=RenderTexture.active;
            var rt=RenderTexture.GetTemporary(w,h,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Default,4);
            var tex=new Texture2D(w,h,TextureFormat.RGB24,false);
            cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;
            tex.ReadPixels(new Rect(0,0,w,h),0,0);tex.Apply();
            File.WriteAllBytes(name=="Mirror"?Dir+"WetReflection.jpg":"Views/"+name+".jpg",tex.EncodeToJPG(94));
            cam.targetTexture=null;RenderTexture.active=last;RenderTexture.ReleaseTemporary(rt);Obj.DestroyImmediate(tex);
        }
        if(bakeMirror){
            View("Mirror",.86f,1.6f,-1.625f,0,0,-1,120);
            AssetDatabase.ImportAsset(Dir+"WetReflection.jpg",ImportAssetOptions.ForceSynchronousImport);
            var m=AssetDatabase.LoadAssetAtPath<Material>(Dir+"WetInterior.mat");
            m.SetTexture("_Reflection",AssetDatabase.LoadAssetAtPath<Texture2D>(Dir+"WetReflection.jpg"));
            EditorUtility.SetDirty(m);AssetDatabase.SaveAssets();
        }
        View("01",-.203f,1.552f,-2.188f,.013f,-.16f,-1,74);
        View("02",-3.68f,1.59f,-8.567f,.04f,-.23f,1,81,true);
        View("03",-1.483f,1.53f,-2.537f,1,-.22f,-.415f,76);
        View("04",-.351f,1.534f,-3.624f,.603f,-.234f,1,76);
        View("05",2.705f,1.468f,-2.806f,1,-.373f,.279f,93,true);
        View("06",3.208f,1.476f,-2.189f,.557f,-.147f,-1,81);
        View("07",-1.49f,1.561f,-2.347f,-1,-.22f,-.236f,85,true);
        View("08",3.704f,1.559f,-6.063f,-.017f,-.152f,1,70);
        View("09",3.696f,1.556f,-3.617f,.028f,-.187f,-1,70);
        View("10",-4.012f,1.42f,-1.993f,-1,-.594f,.014f,68,true);
        View("11",-3.226f,1.535f,-2.352f,-.038f,-.188f,-1,68);
        View("12",-.013f,1.548f,-5.751f,-.018f,-.196f,1,67);
        View("13",-.79f,1.56f,.77f,.045f,-.117f,-1,68);
        Obj.DestroyImmediate(cam.gameObject);
    }
}

