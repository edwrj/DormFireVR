// Copy to Assets/Editor in an isolated project.
using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using DormFire.Room416;
using DormFire.Desktop;
using DormFire.VR;
using static UnityEngine.Object;

public static class SuiteEditor
{
    static void Check(bool valid,string label)
    {
        if(!valid)throw new Exception(label);
        Debug.Log("606 PASS "+label);
    }
    public static void Verify()
    {
        var scene=EditorSceneManager.OpenScene(CampusBuilder.Scene);
        var root=GameObject.Find("21_6F_606").transform;
        var rig=root.GetComponent<Interaction416>();
        var spawn=FindFirstObjectByType<DesktopSpawn>();
        var vr=FindFirstObjectByType<VRSpawn>();
        Check(!GameObject.Find("21_4F_416") && rig && rig.door.Find("Outside") &&
            !root.Find("Entry/Threshold") && root.Find("Balcony/GreenDoor/Bolt") &&
            root.Find("Entry/WaterCooler/ValveHot"),"one furnished R9 room, corridor access");
        Check(spawn && spawn.previewCamera && spawn.playerPrefab && vr && vr.playerPrefab &&
            vr.transform==spawn.transform && !vr.simulateInEditor &&
            FindObjectsByType<DesktopSpawn>(FindObjectsSortMode.None).Length==1 &&
            FindObjectsByType<VRSpawn>(FindObjectsSortMode.None).Length==1,"single spawn for both platforms");
        var wing=GameObject.Find("Dorm21").transform;
        Check(wing.Find("4F/Even/Hinge_416") && !wing.Find("6F/Even/Hinge_606") &&
            !wing.Find("4F/Even/Open 416") && GameObject.Find("Dorm20/6F/Even/Hinge_606"),"ordinary 416, no fixed 606 door in 21");
        int Rooms(string name)=>GameObject.Find(name).GetComponentsInChildren<Transform>().Count(t=>t.name.StartsWith("Hinge_"));
        int count=Rooms("Dorm21")+1;
        Check(count==160 && Rooms("Dorm20")==count,"160 bays per building");
        var entry=rig.door.GetComponent<ExteriorLock606>();
        Check(entry && entry.cues && entry.pull.parent==rig.door && entry.plug.parent==rig.door &&
            entry.key && entry.key.transform.parent==root && entry.key.GetComponent<Rigidbody>().isKinematic &&
            Vector3.Distance(entry.plug.position,entry.key.transform.position)<.0001f &&
            !rig.knob.Find("Outside"),"independent pull, barrel, one docked free key");
        var meshes=root.GetComponentsInChildren<MeshFilter>();
        Debug.Log($"606 SIZE renderers={meshes.Length} triangles={meshes.Sum(m=>m.sharedMesh.triangles.Length/3)} colliders={root.GetComponentsInChildren<Collider>().Length} bodies={root.GetComponentsInChildren<Rigidbody>().Length}");
        var components=scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<Component>(true)).ToArray();
        Check(components.All(c=>c) && components.OfType<MeshFilter>().All(m=>m.sharedMesh)
            && components.OfType<Renderer>().All(r=>r.sharedMaterial && r.sharedMaterial.shader.isSupported && !ShaderUtil.ShaderHasError(r.sharedMaterial.shader)),"components, meshes and shaders");
        Physics.SyncTransforms();
        var pos=root.position;
        Check(Vector3.Distance(pos,new(16.8f,20.4f,2.14f))<.001f,"21, 6F, bay 06");
        var origin=pos+new Vector3(-.47f,1.25f,-1);
        Check(Physics.Raycast(origin,Vector3.forward,out var hit,1.6f) && hit.transform.IsChildOf(rig.door),"moving leaf is the first solid");
        rig.door.localRotation=Quaternion.Euler(0,-87,0);
        Physics.SyncTransforms();
        Check(!Physics.CapsuleCast(origin-Vector3.up*.91f,origin+Vector3.up*.2f,.28f,Vector3.forward,2.3f,1),"open door clears standing capsule");
        rig.door.localRotation=Quaternion.identity;
        Check(Physics.Raycast(new(-4.2f,14.7f,0),Vector3.forward,out hit,2.5f) && hit.transform.name=="Door","416 closed");
        Check(Physics.Raycast(new(16.8f,18.3f,4.6f),Vector3.up,out hit,2) && Mathf.Abs(hit.point.y-20.2f)<.006f,"506 ceiling");
    }
    public static void KeyBuild(){CampusBuilder.UpgradeKey606();Build();}
    public static void InstallAndBuild(){CampusBuilder.Upgrade606();Build();}
    public static void Build()
    {
        Verify();
        var b=BuildPipeline.BuildPlayer(new[]{CampusBuilder.Scene},"Windows/DormBuilding.exe",
            BuildTarget.StandaloneWindows64,BuildOptions.Development);
        Debug.Log($"606 BUILD {b.summary.result} errors={b.summary.totalErrors} bytes={b.summary.totalSize}");
        Check(b.summary.result==UnityEditor.Build.Reporting.BuildResult.Succeeded,"Win64");
    }
    public static void Play()
    {
        EditorSceneManager.OpenScene(CampusBuilder.Scene);
        FindFirstObjectByType<VRSpawn>().simulateInEditor=true;
        EditorApplication.delayCall+=EditorApplication.EnterPlaymode;
    }
}
