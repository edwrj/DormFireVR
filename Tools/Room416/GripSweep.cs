#if UNITY_EDITOR
using UnityEngine;
using UnityEditor.SceneManagement;
using DormFire.Room416;
using System.Linq;
using System;
using System.IO;
using System.Collections.Generic;

public static class GripSweep
{
    public static void Run()
    {
        EditorSceneManager.OpenScene("Assets/DormFire/Scenes/DormRoom_416.unity");
        var rig=UnityEngine.Object.FindFirstObjectByType<Interaction416>();
        var props=rig.GetComponentsInChildren<FreeGrab416>();
        var init=typeof(FreeGrab416).GetMethod("Awake",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
        foreach(var p in props) init.Invoke(p,null);
        Physics.SyncTransforms();
        var mesh=new Mesh();
        var lines=new List<string>();
        foreach(bool left in new[]{true,false})
        {
            var root=UnityEngine.Object.Instantiate(left?rig.leftModel:rig.rightModel).transform;
            var skin=root.GetComponentInChildren<SkinnedMeshRenderer>();
            var bones=skin.bones;
            var fit=new GripFit416(root,bones,bones.Select(t=>t.localRotation).ToArray(),left?1:-1);
            foreach(var prop in props)
            {
                if(!new[]{"Journal","Cup","StorageBox","R7_1_Archive","R7_1_Reader","R7_1_Aloe","R7_Entry_Aloe","R7_2_Pencils","R7_1_Mug"}.Contains(prop.name))continue;
                var coll=prop.GetComponentsInChildren<BoxCollider>();
                var ct=coll[0]; var core=ct.transform.TransformPoint(ct.center);
                var local=coll.Select(c=>c.transform.worldToLocalMatrix).ToArray();
                var a=coll.Select(c=>c.center).ToArray();var b=coll.Select(c=>c.size*.5f).ToArray();
                for(int sample=0;sample<54;sample++)
                {
                    var dir=new Vector3((sample%3-1)*.66f,(sample/3%3-1)*.66f,0);
                    int side=sample/9;
                    dir=new Vector3(dir.x,dir.y,side%2*2-1);
                    if(side/2==0)(dir.x,dir.z)=(dir.z,dir.x);
                    if(side/2==1)(dir.y,dir.z)=(dir.z,dir.y);
                    Vector3 from=core+ct.transform.rotation*Vector3.Scale(dir,ct.size*.56f);
                    var hit=prop.Closest(from);
                    var rot=Quaternion.LookRotation(new Vector3(-1,0,.17f));
                    fit.Clear();
                    fit.Resolve(prop,hit,rot,out var pos,out var q);
                    root.SetPositionAndRotation(pos,q);
                    fit.Apply(1);
                    skin.BakeMesh(mesh,false);
                    var points=mesh.vertices;
                    float depth=0;int deep=0,near=0;
                    var x=skin.transform.localToWorldMatrix;
                    for(int v=0;v<points.Length;v++)
                    {
                        var world=x.MultiplyPoint3x4(points[v]);
                        float gap=10;
                        for(int i=0;i<coll.Length;i++)
                        {
                            var p=local[i].MultiplyPoint3x4(world)-a[i];
                            var e=new Vector3(Mathf.Abs(p.x),Mathf.Abs(p.y),Mathf.Abs(p.z))-b[i];
                            var sdf=Vector3.Max(Vector3.zero,e).magnitude+Mathf.Min(Mathf.Max(e.x,Mathf.Max(e.y,e.z)),0);
                            gap=Mathf.Min(gap,sdf);
                        }
                        if(gap<-.005f)deep++;
                        if(Mathf.Abs(gap)<.004f)near++;
                        depth=Mathf.Max(-gap,depth);
                    }
                    lines.Add($"{prop.name}\t{left}\t{sample}\t{depth*1000:F2}\t{deep}\t{near}");
                }
            }
        }
        File.WriteAllLines("sweep.tsv",lines);
        Debug.Log("SWEEP DONE "+lines.Count);
    }
}
#endif

