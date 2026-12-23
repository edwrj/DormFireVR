using DormFire.Room416;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using static UnityEngine.Vector3;
using Obj=UnityEngine.Object;

public static partial class CampusBuilder
{
    // Batch migration of the current building, without reassembling the room.
    public static void UpgradeKey606()
    {
        if(!Application.isBatchMode)throw new System.Exception("Use an isolated copy");
        mat=AssetDatabase.LoadAssetAtPath<Material>(A+"Campus.mat");
        var scene=EditorSceneManager.OpenScene(Scene);
        var rig=GameObject.Find(Suite).GetComponent<Interaction416>();
        var old=rig.knob.Find("Outside");
        if(old)Obj.DestroyImmediate(old.gameObject);
        var hardware=rig.door.GetComponent<ExteriorLock606>();
        if(hardware)
        {
            Obj.DestroyImmediate(hardware.pull.gameObject);
            Obj.DestroyImmediate(hardware.plug.gameObject);
            Obj.DestroyImmediate(hardware.key.gameObject);
            Obj.DestroyImmediate(rig.transform.Find("Entry/Strike606").gameObject);
            Obj.DestroyImmediate(hardware);
        }
        FitEntry606(rig);
        EditorSceneManager.MarkSceneDirty(scene);
        AssetDatabase.SaveAssets();
        if(!EditorSceneManager.SaveScene(scene))throw new System.Exception("606 save failed");
    }

    static void FitEntry606(Interaction416 rig)
    {
        var set=rig.door.gameObject.AddComponent<ExteriorLock606>();
        set.cues=AssetDatabase.LoadAssetAtPath<Texture2D>(A+"KeyHints.png");
        // Measured from the flat exterior skin of the leaf, at local z=-.036.
        Vector3 handle=new(.903f,1.048f,-.073f);
        Vector3 cylinder=new(.926f,.943f,-.047f);
        Begin(rig.door,"Outside",handle);
        set.pull=group;
        Bow606();
        var o=cylinder-handle;
        // Recessed dark surround, time-worn brass face, narrow reveal round plug.
        Round606(o,.026f,.026f,.0114f,.009f,0x503526);
        Round606(o,.026f,.022f,.009f,.007f,0x694b37);
        Round606(o,.022f,.0195f,.007f,.008f,0x392c25);
        Round606(o,.0198f,.0182f,.008f,.0045f,0xc58d56);
        Round606(o,.0183f,.0097f,.0045f,.0038f,0xac7243);
        Round606(o,.0098f,.0085f,.0038f,.0038f,0x573a26);
        foreach(int sign in new[]{-1,1})
            Round606(o+right*(.0231f*sign),.00155f,0,.0068f,.0068f,0x322728,8);
        End();
        Begin(rig.door,"Cylinder",cylinder);
        set.plug=group;
        Round606(zero,.0086f,.0076f,.0046f,.0008f,0xe1af6a);
        Round606(zero,.00765f,0,.0008f,.0008f,0xc68f54);
        B(0x292428,0,0,.00022f,.0044f,.012f,.0015f);
        B(0x292428,.0022f,-.002f,.00018f,.002f,.0054f,.0015f);
        End();
        // Thin rebate on the existing jamb, not an added projecting keeper.
        Begin(rig.transform.Find("Entry"),"Strike606",new(.0384f,.944f,.046f));
        B(0x96a3ab,0,0,0,.0018f,.073f,.039f);
        B(0x19222a,-.0012f,0,0,.0008f,.034f,.019f);
        foreach(int side in new[]{-1,1})
            B(0x495256,-.0012f,.028f*side,0,.001f,.0045f,.0045f);
        End();

        Begin(rig.transform,"RoomKey606",rig.transform.InverseTransformPoint(set.plug.position));
        Key606();
        End();
        // The same tiny prop participates in normal pickup, hand-off, drop and throw.
        var body=group.gameObject.AddComponent<Rigidbody>();
        body.mass=.027f;
        body.useGravity=false;
        body.isKinematic=true;
        body.angularDamping=.17f;
        set.key=group.gameObject.AddComponent<FreeGrab416>();
        foreach(var c in set.key.GetComponentsInChildren<Collider>())
            c.gameObject.layer=LayerMask.NameToLayer("Ignore Raycast");
    }

    static void Round606(Vector3 o,float r,float s,float z,float end,int color,int n=20)
    {
        Vector3 V(float a,float radius,float depth)=>o+new Vector3(
            Mathf.Cos(a)*radius,Mathf.Sin(a)*radius,depth);
        for(int i=0;i<n;i++)
        {
            float a=i*2*Mathf.PI/n,b=(i+1)*2*Mathf.PI/n;
            float lit=.86f+.14f*Mathf.Sin(a+.3f);
            Quad(color,V(a,r,z),V(b,r,z),V(b,s,end),V(a,s,end),shade:lit);
        }
    }

    static void Bow606()
    {
        // Low-poly stamped bow: a folded arch with two bright bevels, widened
        // ends and two recessed screw heads per foot. Coordinates in mm.
        Quaternion q=Quaternion.AngleAxis(-15,forward);
        Vector3 V(float x,float y,float projection)=>q*new Vector3(x,y,37-projection)*.001f;
        foreach(int side in new[]{-1,1})
        {
            float y=side*61;
            Vector2[] outline={new(-14,-11),new(14,-11),new(18,-7),new(18,7),
                new(14,11),new(-14,11),new(-18,7),new(-18,-7)};
            Vector3 Rim(int i,float p,float scale)=>V(outline[i].x*scale,y+outline[i].y*scale,p);
            for(int i=0;i<8;i++)
            {
                int j=(i+1)%8;
                Quad(i<2?0x627078:0xd7e0e2,Rim(i,-.4f,1),Rim(j,-.4f,1),Rim(j,4,.89f),Rim(i,4,.89f));
                Quad(0xb4bcc2,Rim(i,4,.89f),Rim(j,4,.89f),V(0,y,4),V(0,y,4));
            }
            foreach(int k in new[]{-1,1})
            {
                var center=V(k*10,y+side*1.5f,4.1f);
                Round606(center,.0043f,.0031f,0,-.0015f,0x736054,10);
                Round606(center,.0032f,0,-.0015f,-.0015f,0x4c413a,10);
                foreach(float angle in new[]{23f,113f})
                    Box(0x231d1a,center+back*.0017f,new(.0044f,.00085f,.00045f),
                        Quaternion.AngleAxis(angle*k,forward));
            }
        }
        float[] station={-56,-53,-51,-48,-43,-35,-23,0,23,35,43,48,51,53,56};
        float[] depth={2,6,15,23,29,34,37,38,37,34,29,23,15,6,2};
        float[] width={10,8,7,7,7.5f,8.5f,9.5f,10,9.5f,8.5f,7.5f,7,7,8,10};
        Vector3 Section(int i,int j)
        {
            int before=Mathf.Max(0,i-1),after=Mathf.Min(station.Length-1,i+1);
            var normal=new Vector2(depth[before]-depth[after],station[after]-station[before]).normalized;
            float d=j==0||j==5?-2.5f:j==1||j==4?1.6f:3f;
            return V((j<3?-1:1)*(width[i]-(j==2||j==3?1.6f:0)),station[i]+normal.x*d,depth[i]+normal.y*d);
        }
        int[] finish={0x81929e,0xf8fbf8,0xc2ccd0,0xe7eef1,0x72818a,0x55616a};
        for(int i=0;i<station.Length-1;i++)
        for(int j=0;j<6;j++)
        {
            int k=(j+1)%6;
            float light=.67f+.31f*Mathf.Sin((i+1)*.47f)*Mathf.Sin((i+1)*.47f);
            Quad(finish[j],Section(i,j),Section(i+1,j),Section(i+1,k),Section(i,k),shade:light);
        }
        Hit("Grip",V(0,0,36),new(.020f,.080f,.009f),q);
        foreach(int s in new[]{-1,1})
            Hit("Bend",V(0,50*s,18),new(.017f,.015f,.036f),q*Quaternion.Euler(22*s,0,0));
    }

    static void Key606()
    {
        // A single solid brass silhouette with a through-hole, two raised rails
        // and a small notched edge. Local +Z is the insertion direction.
        const int gold=0xf1c66d, edge=0xb57b34, light=0xffdf8d;
        Vector3 V(float y,float z,float x)=>new Vector3(x,y,z)*.001f;
        Vector2[] rim={new(0,-34),new(4,-33),new(6,-30),new(7,-27),new(11,-24),new(13,-20),
            new(12.5f,-16),new(10,-13),new(6,-11),new(5,-7),new(0,-7),new(-5,-7),
            new(-6,-11),new(-10,-13),new(-12.5f,-16),new(-13,-20),new(-11,-24),new(-7,-27),
            new(-6,-30),new(-4,-33)};
        Vector3 Bow(int i,float x,float scale=1)
        {
            var p=rim[i];
            return V(p.x*scale,-21+(p.y+21)*scale,x);
        }
        Vector3 Hole(int i,float x)
        {
            var p=(rim[i]+new Vector2(0,27)).normalized*3.25f;
            return V(p.x,p.y-27,x);
        }
        for(int i=0;i<rim.Length;i++)
        {
            int j=(i+1)%rim.Length;
            Quad(i<10?light:edge,Bow(i,-1.55f),Bow(j,-1.55f),Bow(j,1.55f),Bow(i,1.55f));
            Quad(0x885425,Hole(i,-2),Hole(j,-2),Hole(j,2),Hole(i,2));
            foreach(int s in new[]{-1,1})
            {
                Quad(light,Bow(i,s*1.55f),Bow(j,s*1.55f),Bow(j,2*s,.915f),Bow(i,2*s,.915f));
                Quad(gold,Bow(i,2*s,.915f),Bow(j,2*s,.915f),Hole(j,2*s),Hole(i,2*s));
            }
        }
        float[] z={-8,-5,-4,2,5,8,11,13,16,20,21,24,27,30};
        float[] tooth={5.6f,5.6f,4,4,2.4f,4,4,1.9f,4,2.5f,4,4,3,1.2f};
        Vector3 Tip(int i,int j)=>V(j==0||j==1?tooth[i]:(i==z.Length-1?-2:-4.1f),z[i],j==0||j==3?-1.65f:1.65f);
        int[] blade={light,gold,edge,gold};
        for(int i=0;i<z.Length-1;i++)
        for(int j=0;j<4;j++)
        {
            int k=(j+1)%4;
            Quad(blade[j],Tip(i,j),Tip(i+1,j),Tip(i+1,k),Tip(i,k));
        }
        int t=z.Length-1;
        Quad(gold,Tip(t,0),Tip(t,1),Tip(t,2),Tip(t,3));
        foreach(int s in new[]{-1,1})
        {
            B(edge,.00172f*s,-.002f,.010f,.00032f,.0011f,.036f);
            B(light,.00181f*s,-.0003f,.010f,.00038f,.001f,.036f);
            B(edge,.00206f*s,0,-.016f,.00019f,.012f,.001f);
            B(light,.00206f*s,0,-.018f,.00019f,.015f,.001f);
        }
        Hit("Bow",new(0,0,-.020f),new(.005f,.023f,.026f));
        Hit("Blade",new(0,0,.011f),new(.0044f,.0085f,.038f));
    }
}
