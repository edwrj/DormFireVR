using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using static UnityEngine.Vector3;
using static UnityEngine.Mathf;
using Obj=UnityEngine.Object;

public static partial class WestGate
{
    const string Stone="正立面 · 蓝灰花岗岩",Seal="校训 · 两翼浮雕",Masonry="门洞 · 石材挂板",
        Frame="两翼 · 开敞白梁",Return="门内 · 梁底与门楣",Lantern="射灯与监控",
        Glass="门房 · 侧窗与背窗",Arcade="外廊 · 深色格栅";
    const float D=5.97f;
    static void Ashlar(float a,float b,float c,float d,float depth=D){
        Box(Masonry,(a+b)/2,(c+d)/2,depth/2,b-a,d-c,depth,"768DA4",5);
        if(c<2)Barrier((a+b)/2,(c+d)/2,depth/2,b-a,d-c,depth);
    }
    static void Carriageways(){
        Ashlar(-10,10,5.60f,7.31f);
        Ashlar(-17.86f,17.86f,8.52f,9.93f,.54f);
        Box(Frame,0,9.78f,3.24f,35.7f,.298f,5.43f,"D9D8D2");
        Box(Frame,0,8.01f,5.74f,35.7f,.23f,.39f,"F3F3EC");
        Box("门额 · 挂板",0,7.941f,.091f,14.94f,1.952f,.74f,"849AAF",5);
        Box("门额 · 挂板",0,6.961f,-.123f,14.95f,.03f,.325f,"334254");
        for(int k=-1;k<=1;k++){
            float x=k*6.96f,w=k==0?6:6.08f;
            Box(Return,x,5.355f,.23f,w,.49f,.46f,"9BA7AF");
            Box(Return,x,5.405f,D-.23f,w,.39f,.46f,"CDC5BD");
            Box(Return,x,5.58f,D/2,w,.034f,D-.93f,"BDB5AD");
            for(int j=0;j<5;j++){
                Box(Return,x,5.54f,.51f+j*1.23f,w,.085f,.081f,"C1B8AD");
                Box(Return,x,5.18f,1+j*.986f,w,.025f,.039f,"8B8580");
            }
            Box(Return,x,5.035f,.62f,w,.12f,.41f,"B1A9A5");
            Box(Return,x,4.954f,.66f,w-.08f,.05f,.1f,"D9CEC3");
            Box(Return,x,5.024f,D-.29f,w-.085f,.25f,.24f,"6D6561");
            for(int j=0;j<6;j++)Box(Return,x,4.92f+j*.043f,D-.42f,w-.13f,.013f,.027f,"B6ADA4");
            Box(Lantern,x,5.022f,.46f,.068f,.18f,.085f,"3C3B38");
            Box(Lantern,x,4.92f,.38f,.147f,.119f,.24f,"95938A");
            Rod(Lantern,new(x,4.915f,.27f),new(x,4.91f,.22f),.046f,"151F26");
        }
        foreach(int s in new[]{-1,1}){
            void Pier(float a,float b,float c,float d,float depth=D)=>Ashlar(s<0?-b:a,s<0?-a:b,c,d,depth);
            Pier(3,3.92f,0,5.60f);
            Pier(10,17.86f,7.49f,8.52f,.5f);
            Pier(10,10.74f,0,7.49f);
            Pier(17.10f,17.86f,0,7.49f);
            Pier(10.74f,17.10f,0,1.07f);
            Pier(17.86f,31.68f,5.45f,7.43f);
            // End walls have four punched square lights and one tall slot.
            Pier(23.76f,25.34f,0,5.45f,.83f);
            void Wing(float a,float b,float c,float d)=>Pier(a,b,c,d,.235f);
            Wing(25.34f,26.11f,0,1.77f);
            Wing(25.34f,26.11f,5.35f,5.45f);
            Wing(26.11f,27.98f,0,5.45f);
            Wing(29.78f,31.68f,0,5.45f);
            Wing(27.98f,29.78f,0,3.58f);
            Wing(27.98f,29.78f,4.205f,4.805f);
            Wing(27.98f,29.78f,5.405f,5.45f);
            Wing(28.58f,29.18f,3.58f,5.405f);
            // The end screen is only one facing deep. Another perforated screen
            // borders the rear walkway, leaving an open guard post in between.
            void Rear(float a,float b,float c,float d,float z,float depth){
                Box(Masonry,s*(a+b)/2,(c+d)/2,z,b-a,d-c,depth,"8D9499",5);
                if(c<1.7f)Barrier(s*(a+b)/2,(c+d)/2,z,b-a,d-c,depth);
            }
            Rear(23.76f,24.54f,0,5.45f,5.49f,.86f);
            Rear(24.54f,26.11f,0,3.29f,5.75f,.27f);
            Rear(26.11f,28,0,5.45f,5.75f,.27f);
            Rear(29.8f,31.67f,0,5.45f,5.75f,.27f);
            Rear(28,29.8f,0,3.61f,5.75f,.27f);
            Rear(28,29.8f,4.21f,4.8f,5.75f,.27f);
            Rear(28.6f,29.2f,3.61f,5.45f,5.75f,.27f);
            Rear(24.54f,25.18f,4.93f,5.45f,5.75f,.27f);
            Rear(24.4f,24.61f,0,3.04f,2.96f,4.31f);
            Rear(30.78f,31.63f,0,5.45f,2.92f,5.41f);
            // Through the apertures one sees the opposite pier and the guard-room ceiling.
            Box(Frame,8.9f*s,7.87f,3.58f,.34f,1.17f,.32f,"DBDFDF");
            Box(Return,s*20.81f,5.37f,2.99f,5.9f,.14f,5.77f,"B4AA9E");
            for(int j=0;j<=4;j++)Box(Return,20.81f*s,5.18f,.48f+1.26f*j,5.9f,.3f,.24f,"CDC5BC");
            Box(Seal,s*13.88f,4.008f,.115f,5.43f,5.877f,.32f,"515462");
            Box(Seal,s*13.88f,7.218f,.065f,6.36f,.545f,.128f,"5F7284",5);
            Box(Seal,s*13.88f,4.008f,1.21f,5.45f,5.877f,2.0f,"797572");
            Barrier(s*13.88f,2.9f,2.94f,6.45f,5.8f,6.0f);
            foreach(float u in new[]{10.955f,16.95f}){
                Box(Glass,s*u,4.011f,.178f,.476f,5.88f,.11f,"253443");
                for(int j=0;j<3;j++)Box(Glass,s*u,2.07f+j*1.87f,.108f,.369f,1.84f,.05f,j==1?"43492F":"192732");
            }
            // Clerestory, mullions, flush light panels and the glazed inner face of the booth.
            Box(Glass,s*9.955f,1.685f,3.21f,.23f,3.37f,5.31f,"AAA6A3",5);
            Box(Glass,s*9.952f,4.212f,3.21f,.23f,1.71f,5.31f,"DDDBD0");
            for(int j=0;j<=4;j++)Box(Glass,s*9.79f,3.68f,.57f+j*1.312f,.10f,.035f,.11f,"1A1F20");
            Box(Glass,s*9.804f,3.364f,3.217f,.086f,.073f,5.3f,"242631");
            for(int j=0;j<5;j++)Box(Glass,s*9.807f,4.25f,.57f+j*1.312f,.088f,1.78f,.093f,"23222A");
            for(int j=0;j<2;j++)Box(Glass,s*9.82f,1.7f,.641f+j*4.55f,.126f,3.4f,.425f,"2A2426");
            Box(Glass,s*13.88f,2.3f,5.775f,6.35f,3.25f,.16f,"405364");
            Box(Glass,s*13.88f,5.686f,5.79f,6.35f,3.5f,.27f,"A2ADB4",5);
            for(int j=0;j<=5;j++)Box(Glass,s*13.88f+(j-2.5f)*1.22f,2.31f,5.895f,.078f,3.3f,.112f,"202C35");
            Box(Glass,s*13.88f,4.076f,5.98f,6.35f,.31f,1.22f,"C6C7C5");
            // Slender, open frame above each pedestrian entrance.
            for(int j=0;j<2;j++){
                float z=j==0?.21f:5.75f;
                Box(Frame,s*28.15f,9.47f,z,20.65f,.64f,.42f,j==0?"B3C9DA":"D8D9D8");
                Box(Frame,s*28.15f,9.154f,z,20.63f,.027f,.429f,"C3B9AC");
                Box(Frame,s*8.71f,7.375f,z,2.6f,.126f,.41f,"D1C5B8");
                Box(Frame,s*8.71f,8.482f,z,2.6f,.114f,.406f,"C9BCAC");
            }
            for(int j=0;j<4;j++){
                float u=s*(18.12f+j*6.45f);
                Box(Frame,u,9.484f,2.98f,.48f,.59f,5.66f,"CFD9DE");
                Box(Frame,u,9.193f,2.97f,.49f,.031f,5.65f,"D8CFC3");
                foreach(float z in new[]{.22f,5.75f})Box(Frame,u,8.31f,z,.445f,1.82f,.454f,"C0D1DF");
            }
            Box(Arcade,s*36.01f,6.50f,3.0f,8.66f,1.85f,5.87f,"25323E");
            Box(Arcade,s*36.01f,5.57f,3.0f,8.66f,.13f,5.87f,"777366");
            for(int i=0;i<58;i++)Box(Arcade,s*(31.77f+i*.149f),6.65f,-.125f,.057f,1.123f,.29f,"4C5B62");
            Ashlar(39.75f*s-.32f,39.75f*s+.32f,0,5.57f);
        }
        foreach(float x in new[]{-23.55f,-16.85f,-10.08f,-3.39f,3.35f,10.11f,23.58f}){
            float y=Abs(x)>19?9.81f:9.93f;
            Box(Lantern,x,y+.052f,.11f,.149f,.118f,.138f,"605D54");
            Box(Lantern,x,y+.129f,-.025f,.309f,.172f,.284f,"D3C79C");
            Box(Lantern,x,y+.122f,-.17f,.284f,.136f,.021f,"EDDEB3");
        }
    }
    public static void Install(){
        if(!Application.isBatchMode || !Directory.GetCurrentDirectory().Replace('\\','/').Contains("/.utmp/"))
            throw new InvalidOperationException("Use a verified, isolated Win64 copy");
        CorridorBuild.Verify();
        var sc=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        var site=GameObject.Find("NingboTech").transform;
        var old=site.GetComponentsInChildren<MeshFilter>(true).Where(f=>
            f.name.StartsWith("West gate - ") || f.name.StartsWith("AX 西门 · ") || f.name=="字标 · 浙大宁波理工学院").ToList();
        if(old.Count!=9)throw new InvalidOperationException("Inspect west gate source objects");
        var pos=old.Single(o=>o.name.EndsWith("ashlar piers and lintels")).transform.position;
        foreach(var o in old)o.gameObject.SetActive(false);
        if(site.Find("WestGate"))Obj.DestroyImmediate(site.Find("WestGate").gameObject);
        parts.Clear();
        root=new GameObject("WestGate").transform;
        root.SetParent(site,false);root.rotation=Quaternion.Euler(0,-96,0);
        root.position=pos+up*.10f-root.forward*3.01f;
        Carriageways();Forecourt();Equipment();EquipmentColliders();
        var sheet=Surfaces();
        var shader=Shader.Find("DormFire/WestGate");
        if(!shader || ShaderUtil.ShaderHasError(shader))throw new Exception("Check west gate shader");
        var mat=new Material(shader){name="West daylight"};
        mat.SetTexture("_Panels",sheet);mat.SetTexture("_Paving",Concrete());mat.SetTexture("_Cast",PavingShade());
        mat=Store(mat,"West daylight.mat");
        foreach(var pair in parts)pair.Value.Save(pair.Key,mat);
        Debug.Log($"WEST groups {parts.Count} tris {parts.Values.Sum(p=>p.tri.Count)/3} colliders {root.GetComponents<BoxCollider>().Length}");
        EditorSceneManager.MarkSceneDirty(sc);AssetDatabase.SaveAssets();
        if(!EditorSceneManager.SaveScene(sc))throw new Exception("Gate save failed");
        CorridorBuild.Verify();CorridorBuild.VerifyFacades();
        Debug.Log("WEST saved and verified");
    }
}
