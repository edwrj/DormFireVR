using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using static UnityEngine.Vector3;
using Obj=UnityEngine.Object;

// Optional regression in a disposable project with WetBuild and CorridorBuild.
// Run EntryAudit.Inspect after importing the Corridor scene. No scene or mesh is saved.
public static class EntryAudit
{

    public static void Inspect()
    {
        CorridorBuild.Verify();
        WetBuild.Survey();
        string dir=Environment.GetEnvironmentVariable("WET_REVIEW")??"Entry";
        Directory.CreateDirectory(dir);
        foreach(int id in new[]{21,20}){
            var room=GameObject.Find("Dorm"+id).transform.Find("6F/WetRooms");
            var sources=room.parent.GetComponentsInChildren<MeshFilter>().Where(f=>f.name=="Gallery"||f.name=="Shell"||f.name=="Laundry"||f.name=="ServiceReturn"||f.name=="WestStair"||f.name=="Odd_Public").ToArray();

            Render(room,sources,dir+"/"+id);
        }
    }

    static void Render(Transform room,MeshFilter[] sources,string path)
    {
        var cam=new GameObject("Entry scan").AddComponent<Camera>();
        cam.enabled=false;cam.fieldOfView=72;cam.nearClipPlane=.04f;cam.farClipPlane=135;
        int width=960,height=540;
        var old=RenderTexture.active;
        var rt=RenderTexture.GetTemporary(width,height,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Default,1);
        var tex=new Texture2D(width,height,TextureFormat.RGB24,false);
        cam.targetTexture=rt;
        var variants=sources.Select(f=>{
            var original=f.sharedMesh;
            var reversed=Obj.Instantiate(original);
            var src=original.triangles;var dst=new int[src.Length];
            for(int i=0;i<src.Length;i+=3)Array.Copy(src,i,dst,src.Length-3-i,3);
            reversed.triangles=dst;
            return (f,original,reversed);
        }).ToArray();
        var shots=new List<(Vector3 pos,Vector3 target)>();
        for(int i=0;i<=12;i++)
            shots.Add((new(-6.79f+i,1.56f,.54f),new(-.79f,1.42f,-1.37f)));
        for(int i=0;i<=8;i++)shots.Add((new(-.77f,1.58f,.05f-i*.21f),new(-.79f,.08f,-1.51f)));
        for(int i=0;i<=8;i++)shots.Add((new(-1.45f+i*.29f,1.57f,-3.04f),new(-.1f,1.33f,-1.41f)));
        int total=0,peak=0;
        foreach(var shot in shots){
            int index=shots.IndexOf(shot);
            var pos=room.TransformPoint(shot.pos);
            cam.transform.SetPositionAndRotation(pos,Quaternion.LookRotation(room.TransformPoint(shot.target)-pos));
            Color32[] Sample(bool reverse){
                foreach(var item in variants)item.f.sharedMesh=reverse?item.reversed:item.original;
                cam.Render();RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,width,height),0,0);tex.Apply();
                if(!reverse && (index==2||index==6||index==9||index==18||index==26))
                    File.WriteAllBytes(path+"-"+index+".png",tex.EncodeToPNG());
                return tex.GetPixels32();
            }
            var normal=Sample(false);var reversed=Sample(true);
            int count=0;
            for(int n=0;n<normal.Length;n++){
                var a=normal[n];var b=reversed[n];
                if(Math.Abs(a.r-b.r)+Math.Abs(a.g-b.g)+Math.Abs(a.b-b.b)>15){
                    count++;normal[n]=new Color32(255,0,100,255);
                }
            }
            if(count>0){
                tex.SetPixels32(normal);tex.Apply();
                File.WriteAllBytes(path+"-"+index+"-diff.png",tex.EncodeToPNG());
            }
            total+=count;peak=Mathf.Max(peak,count);
        }
        foreach(var item in variants){item.f.sharedMesh=item.original;Obj.DestroyImmediate(item.reversed);}
        cam.targetTexture=null;RenderTexture.active=old;RenderTexture.ReleaseTemporary(rt);
        Obj.DestroyImmediate(cam.gameObject);Obj.DestroyImmediate(tex);
        Debug.Log($"ENTRY {path} frames={shots.Count} changedPixels={total} peak={peak}");
    }
}
