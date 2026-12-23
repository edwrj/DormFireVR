using System;
using System.Linq;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using DormFire.Room416;
using DormFire.Desktop;
using DormFire.VR;
using static UnityEngine.Object;

// Build the saved scene. Bake is a historical conversion from AllRooms only.
public static class CorridorBuild
{
    const string Scene="Assets/DormFire/Scenes/DormBuilding_Corridor.unity";
    public static void Bake()
    {
        if(File.Exists(Scene))throw new Exception("Legacy conversion would replace the current Corridor scene");
        var scene=EditorSceneManager.OpenScene("Assets/DormFire/Scenes/DormBuilding_AllRooms.unity");
        CampusBuilder.BakeCorridor();
        EditorSceneManager.MarkSceneDirty(scene);
        AssetDatabase.SaveAssets();
        if(!EditorSceneManager.SaveScene(scene,Scene))throw new Exception("Save failed");
        WetBuild.Bake();
    }
    public static void Verify()
    {
        var scene=EditorSceneManager.OpenScene(Scene);
        var loader=FindFirstObjectByType<RoomStream416>();
        if(!loader || !loader.doorSurface || loader.transform.childCount!=320 || !loader.suite ||
            loader.suite.name!="21_6F_606" || !loader.suite.door.GetComponent<ExteriorLock606>())
            throw new Exception("Incomplete streaming set");
        if(FindObjectsByType<DesktopSpawn>(FindObjectsSortMode.None).Length!=1 ||
           FindObjectsByType<VRSpawn>(FindObjectsSortMode.None).Length!=1 ||
           FindObjectsByType<Interaction416>(FindObjectsSortMode.None).Length!=1)
           throw new Exception("Unexpected player or interaction count");
        var list=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Component>(true)).ToList();
        if(list.Any(c=>!c) || list.OfType<MeshFilter>().Any(m=>!m.sharedMesh) ||
           list.OfType<Renderer>().Any(r=>!r.sharedMaterial || !r.sharedMaterial.shader.isSupported ||
             ShaderUtil.ShaderHasError(r.sharedMaterial.shader)))throw new Exception("Missing scripts / meshes / materials / shaders");
        Debug.Log("CORRIDOR VERIFIED 320 addresses; one rig and paired spawns; renderer dependencies resolved");
    }
    // Check the saved result after the yard and the facade are both baked.
    // A shared mesh overwritten by another generator still has a valid GUID,
    // a material and an enabled renderer. Inspect the actual geometry too.
    public static void VerifyFacades()
    {
        var anchors=GameObject.Find("DormRoomAnchors");
        var plants=GameObject.Find("Commons/Courtyard plants");
        if(!anchors || anchors.transform.childCount!=320 || !plants)
            throw new Exception("Missing room exteriors or courtyard planting");
        var planting=plants.GetComponent<MeshFilter>().sharedMesh;
        int ground=0,terraces=0;
        foreach(Transform anchor in anchors.transform){
            var skin=anchor.Find("Exterior");
            var mesh=skin ? skin.GetComponent<MeshFilter>()?.sharedMesh : null;
            var renderer=skin ? skin.GetComponent<MeshRenderer>() : null;
            bool court=anchor.position.y<.1f && (anchor.position.z+20)*anchor.forward.z<0;
            bool occupied=anchor.name=="21_6F_606";
            if(!mesh || mesh==planting || mesh.name!=(court?"BridgeGroundBay":"BridgeTerrace") ||
               !renderer || !renderer.enabled || !skin.gameObject.activeSelf ||
               anchor.gameObject.activeSelf==occupied ||
               !renderer.sharedMaterial || renderer.sharedMaterial.shader.name!="DormFire/BridgeBay")
                throw new Exception($"Invalid facade at {anchor.name}: {mesh?.name}");
            // The occupied 606 has an inactive proxy. Use its actual mesh
            // and transform, even if the renderer has not updated its AABB.
            var c=anchor.InverseTransformPoint(skin.TransformPoint(mesh.bounds.center));
            var e=Vector3.Scale(mesh.bounds.extents,skin.lossyScale);
            if(Mathf.Abs(c.x)>.03f || e.x<1.9f || e.x>2.12f ||
               Quaternion.Angle(skin.rotation,anchor.rotation)>.01f ||
               Mathf.Abs(c.y-e.y)>.18f || Mathf.Abs(c.y+e.y-3.3f)>.06f ||
               Mathf.Abs(c.z-e.z+.11f)>.05f || Mathf.Abs(c.z+e.z-(court?8.14f:8.29f))>.06f)
                throw new Exception($"Misplaced facade at {anchor.name}: center={c:F3} extents={e:F3}");
            if(court)ground++; else terraces++;
        }
        if(ground!=18 || terraces!=302)throw new Exception("Unexpected facade counts");
        Debug.Log($"BRIDGE FACADES PASS {terraces} terraces + {ground} ground bays, separate planting");
    }
    public static void BakeBuild(){Bake();Build();}
    // Both targets run from <checkout>/.utmp/<project>. Compare even unreferenced
    // scripts, Resources, and GUIDs. A dependency-only check misses stale scripts.
    public static string CheckMainline()
    {
        var map=GameObject.Find("NingboTech");
        if(!map || GameObject.Find("Campus") || !map.transform.Find("00 Ground") ||
           map.GetComponentsInChildren<MeshRenderer>().Length<5496 || !GameObject.Find("Commons/Porch"))
            throw new Exception("Missing campus, duplicate backdrop or missing porch");
        var hall=GameObject.Find("Commons/Atrium");
        if(!hall || hall.GetComponentsInChildren<BoxCollider>().Count(c=>c.name=="Link glass")!=4 ||
            !GameObject.Find("Commons/Court paving") || !GameObject.Find("Commons/Service yard"))
            throw new Exception("Missing straight spans or open underpasses");
        var finish=hall.GetComponent<MeshRenderer>().sharedMaterial;
        if(!finish || finish.shader.name!="DormFire/BridgeFinish" || !finish.GetTexture("_Print") ||
            !finish.GetTexture("_Contact") || ShaderUtil.ShaderHasError(finish.shader))
            throw new Exception("Missing contact field, signage or bridge finish");
        var brick=GameObject.Find("Commons/Brickwork")?.GetComponent<MeshRenderer>()?.sharedMaterial;
        if(!brick || brick.shader.name!="DormFire/EntryWall" ||
           brick.GetTexture("_Contact")!=finish.GetTexture("_Contact"))
            throw new Exception("Exterior brickwork lost its shared contact field");
        foreach(var wing in new[]{"Dorm20","Dorm21"})
        {
            if(!GameObject.Find(wing+"/1F/LinkPassage") || !GameObject.Find(wing+"/Ground windows") ||
                !GameObject.Find(wing+"/Alley fittings"))
                throw new Exception("Incomplete alley: "+wing);
            if(!GameObject.Find(wing+"/Street steps") || !GameObject.Find(wing+"/Stair glass"))
                throw new Exception("Missing entrances: "+wing);
            for(int i=0;i<=6;i++)
            {
                var floor=wing+"/"+i+"F/";
                if(!GameObject.Find(floor+"EastStair/Floor "+i+"F") || !GameObject.Find(floor+"WetRooms/Showers"))
                    throw new Exception("Missing landing or wet rooms: "+floor);
            }
        }
        VerifyFacades();
        const string folder="Assets/DormFire";
        var root=Path.GetFullPath("../..");
        string[] Files(string dir)=>Directory.GetFiles(Path.Combine(dir,folder),"*",SearchOption.AllDirectories)
            .Select(p=>Path.GetRelativePath(dir,p).Replace('\\','/')).OrderBy(p=>p,StringComparer.Ordinal).ToArray();
        var files=Files(root);
        if(!files.SequenceEqual(Files(Directory.GetCurrentDirectory())))
            throw new Exception("Stale isolated Assets/DormFire file list");
        var stamp=new StringBuilder();
        foreach(var file in files)
        {
            var digest=Hash(file);
            if(digest!=Hash(Path.Combine(root,file)))throw new Exception("Stale isolated file: "+file);
            stamp.Append(file).Append(' ').Append(digest).Append('\n');
        }
        var id=Digest(Encoding.UTF8.GetBytes(stamp.ToString()));
        Debug.Log($"MAINLINE {id} files={files.Length} scene={Hash(Scene)}");
        return id;
    }
    static string Hex(byte[] bytes)=>BitConverter.ToString(bytes).Replace("-","");
    static string Digest(byte[] bytes){ using var sha=SHA256.Create(); return Hex(sha.ComputeHash(bytes)); }
    static string Hash(string path){ using var f=File.OpenRead(path); using var sha=SHA256.Create(); return Hex(sha.ComputeHash(f)); }
    public static void Receipt(string id,string output)
    {
        EditorSceneManager.OpenScene(Scene);
        if(id!=CheckMainline())throw new Exception("Sources changed during build");
        File.WriteAllLines(output+".source",new[]{id,Hash(output)});
    }
    public static void Build()
    {
        Verify();
        var id=CheckMainline();
        WetBuild.Survey();
        var b=BuildPipeline.BuildPlayer(new[]{Scene},"Windows/DormBuilding.exe",
            BuildTarget.StandaloneWindows64,BuildOptions.Development);
        Debug.Log($"CORRIDOR BUILD {b.summary.result} errors={b.summary.totalErrors} bytes={b.summary.totalSize}");
        if(b.summary.result!=UnityEditor.Build.Reporting.BuildResult.Succeeded)throw new Exception("Build failed");
        Receipt(id,"Windows/DormBuilding_Data/level0");
    }
    public static void Play()
    {
        Verify();
        CheckMainline();
        FindFirstObjectByType<VRSpawn>().simulateInEditor=true;
        EditorApplication.delayCall+=EditorApplication.EnterPlaymode;
    }
}
