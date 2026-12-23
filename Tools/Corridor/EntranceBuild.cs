using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using static UnityEngine.Vector3;

public static class EntranceBuild
{
    public static void Bake()
    {
        var scene=EditorSceneManager.OpenScene("Assets/DormFire/Scenes/DormBuilding_Corridor.unity");
        CampusBuilder.BakeEntrances();
        EditorSceneManager.MarkSceneDirty(scene);
        AssetDatabase.SaveAssets();
        if(!EditorSceneManager.SaveScene(scene))throw new IOException("Scene save failed");
        Review();
    }
    public static void Review()
    {
        CorridorBuild.Verify();
        WetBuild.Survey();
        Views();
        int n=0;
        void Lane(Vector3 a,Vector3 b)
        {
            int count=Mathf.CeilToInt(Distance(a,b)*20);
            for(int j=0;j<=count;j++){
                var p=Lerp(a,b,j/(float)count);
                if(!Physics.Raycast(p+up*.25f,down,out var h,.5f,1,QueryTriggerInteraction.Ignore) ||
                   Mathf.Abs(p.y-h.point.y)>.135f)throw new Exception("Step out of range at "+p+" "+h.point);
                var hits=Physics.OverlapCapsule(h.point+up*.35f,h.point+up*1.53f,.276f,1,QueryTriggerInteraction.Ignore);
                if(hits.Length>0)throw new Exception("Blocked by "+hits[0].name+" at "+p);
                n++;
            }
        }
        foreach(int id in new[]{21,20}){
            var wing=GameObject.Find("Dorm"+id).transform;
            float s=id==21?1:-1;
            for(int f=0;f<=6;f++){
                var stair=wing.Find(f+"F/EastStair");
                if(!stair.Find("Floor "+f+"F") || f>0&&!stair.Find("Twin dorm door"))
                    throw new Exception("Missing landing detail");
                Vector3 P(float x,float z)=>stair.TransformPoint(x,0,z*s);
                Lane(P(20.22f,0),P(20.22f,-5.81f));
                if(f==0){
                    Lane(P(20.22f,.30f),P(27.90f,.30f));
                    Lane(P(27.90f,.30f),P(28.58f,.30f)-up*.46f);
                    Lane(P(28.58f,.30f)-up*.46f,P(30,.30f)-up*.46f);
                }
            }
        }
        Lane(new(34,-.46f,-11.55f),new(12,-.46f,-11.55f));
        Lane(new(34,-.46f,-28.45f),new(12,-.46f,-28.45f));
        Lane(new(25.4f,0,-20),new(31.6f,0,-20));
        Lane(new(31.6f,0,-20),new(32.62f,-.46f,-20));
        Lane(new(32.62f,-.46f,-20),new(40,-.46f,-20));
        Lane(new(31.04f,0,-20),new(31.04f,0,-17.09f));
        Lane(new(31.6f,0,-17.09f),new(35.18f,-.46f,-17.09f));
        Debug.Log($"ENTRANCES PASS {n} clear capsule and surface samples");
    }
    static void Views()
    {
        var cam=new GameObject("Entrance review").AddComponent<Camera>();
        cam.enabled=false;cam.nearClipPlane=.025f;cam.farClipPlane=170;
        cam.clearFlags=CameraClearFlags.Skybox;cam.backgroundColor=new(.72f,.84f,.94f);
        Directory.CreateDirectory("Entries");
        void View(string name,Vector3 p,Vector3 target,float fov,bool portrait=false)
        {
            cam.transform.SetPositionAndRotation(p,Quaternion.LookRotation(target-p));
            int w=portrait?900:1200,h=portrait?1200:900;
            cam.fieldOfView=fov;cam.aspect=(float)w/h;
            var last=RenderTexture.active;
            var rt=RenderTexture.GetTemporary(w,h,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Default,4);
            var tex=new Texture2D(w,h,TextureFormat.RGB24,false);
            cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;
            tex.ReadPixels(new Rect(0,0,w,h),0,0);tex.Apply();
            File.WriteAllBytes("Entries/"+name+".jpg",tex.EncodeToJPG(93));
            cam.targetTexture=null;RenderTexture.active=last;RenderTexture.ReleaseTemporary(rt);
            UnityEngine.Object.DestroyImmediate(tex);
        }
        Vector3 Head(float x,float y,float z)=>GameObject.Find("Dorm21/4F/EastStair").transform.TransformPoint(x,y,z);
        View("01",new(37.1f,1.16f,-1.42f),new(30.8f,2.31f,-1.28f),61);
        View("02",Head(19.56f,1.57f,-2.56f),Head(21.73f,1.24f,-5.17f),83,true);
        View("03",Head(19.67f,1.56f,-1.34f),Head(22f,1.35f,-1.47f),88,true);
        View("04",Head(23.91f,.44f,-3.415f),Head(19.06f,1.63f,-3.08f),59);
        View("05",new(30.21f,1.63f,-17.66f),new(31.32f,.60f,-22.22f),71);
        View("06",new(40.90f,1.12f,-20.85f),new(29.41f,3.12f,-20),63);
        View("07",new(35.76f,1.14f,2.37f),new(30.59f,2.80f,.49f),80,true);
        View("08",new(30.85f,1.61f,-23.23f),new(30.89f,1.53f,-17.25f),89,true);
        View("09",new(36.32f,1.15f,-9.92f),new(29.57f,2.87f,-10.76f),66);
        View("10",new(36.07f,1.14f,-11.40f),new(30.5f,6.16f,-6.70f),89,true);
        View("Overview",new(62,24,-16),new(22,9,-20),62);
        UnityEngine.Object.DestroyImmediate(cam.gameObject);
    }
}
