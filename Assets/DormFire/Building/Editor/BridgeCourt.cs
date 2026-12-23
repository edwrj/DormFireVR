using System;
using UnityEditor;
using UnityEngine;
using static UnityEngine.Vector3;
using Obj=UnityEngine.Object;

public static partial class CampusBuilder
{
    const float PaveY=-.437f, PostFace=-16.52f;
    static void BakeCourt(Transform commons)
    {
        // Replace only the map's old elongated proxy in this scene. Preserve the
        // imported asset, map transform and corresponding mesh-collider owner.
        var post=GameObject.Find("NingboTech/03 Institutes/菜鸟驿站_1019041924");
        if(!post)return;
        if(Distance(post.transform.position,new(-8.4f,-.525f,-20))>.06f ||
           !post.GetComponent<MeshCollider>())throw new InvalidOperationException("Check parcel kiosk registration");
        Begin(null,"BridgeParcelShell");
        B(Porphyry,(PostFace-29.40f)*.5f,1.457f,-19.95f,PostFace+29.40f,3.981f,16.54f);
        for(int f=0;f<faces.Count;f+=3){
            var a=vertices[faces[f]];
            var n=Cross(vertices[faces[f+1]]-a,vertices[faces[f+2]]-a);
            if(Dot(n,a-new Vector3((PostFace-29.40f)*.5f,1.457f,-19.95f))<0)
                (faces[f+1],faces[f+2])=(faces[f+2],faces[f+1]);
        }
        for(int i=0;i<vertices.Count;i++)vertices[i]=post.transform.InverseTransformPoint(vertices[i]);
        End();
        var mesh=group.GetComponent<MeshFilter>().sharedMesh;
        post.GetComponent<MeshFilter>().sharedMesh=mesh;
        post.GetComponent<MeshCollider>().sharedMesh=mesh;
        post.GetComponent<MeshRenderer>().sharedMaterial=entryWall;
        Obj.DestroyImmediate(group.gameObject);

        void Area(string label,string asset,Action draw){
            RemoveSection(commons,label);
            Begin(null,"Bridge"+asset);
            draw();
            Attach(commons,label,bridgeFinish);
            group.localPosition=-commons.position;
        }
        Area("Court paving","Paving",PavedRoute);
        Area("Service yard","Annex",ServiceCourt);
        Area("Parcel shutters","Post",ParcelStation);
        Area("Courtyard plants","Garden",CourtPlanting);
        Area("Cycle parking","Parking",CourtParking);
    }

    static void PavedRoute()
    {
        void Patch(float a,float b,float c,float d){
            B(0xa5a7a4,(a+b)*.5f,PaveY-.063f,(c+d)*.5f,b-a,.126f,d-c,"Ground",Paving);
        }
        Patch(-33.10f,15.2f,-30.96f,-9.04f);
        Patch(15.2f,34.51f,-13.27f,-9.04f);
        Patch(15.2f,34.51f,-30.96f,-26.73f);
        foreach(int side in new[]{1,-1}){
            float Z(float offset)=>-20+offset*side;
            foreach(float x in new[]{-12.18f,-1.77f,9.87f,31.39f}){
                float z=Z(8.48f);
                B(0x525f5b,x,PaveY+.004f,z,.78f,.01f,.70f);
                B(0x4c8d80,x,PaveY+.012f,z,.715f,.012f,.625f);
                for(int k=-4;k<=4;k++){
                    B(0x45746c,x+k*.068f,PaveY+.021f,z,.012f,.008f,.556f);
                    B(0x64978b,x,PaveY+.022f,z+k*.056f,.621f,.008f,.012f);
                }
            }
            var cover=new Vector3(14.45f,PaveY+.009f,Z(8.37f));
            Ring(cover,right,forward,.396f,0,0x546462,28);
            Ring(cover+up*.004f,right,forward,.358f,0,0x547f72,28);
            foreach(float r in new[]{.115f,.194f,.31f})
                Ring(cover+up*.007f,right,forward,r,r-.014f,0x465e57,24);
            foreach(float x in new[]{-12,-9,-6,-3,0}){
                B(0xd1d0c2,x,PaveY+.006f,Z(8.65f),.045f,.011f,2.10f);
                B(0xd1d0c2,x+1.5f,PaveY+.006f,Z(7.59f),3.03f,.011f,.043f);
            }
            B(0xf1f0e0,26.34f,PaveY+.007f,Z(7.81f),10.43f,.011f,.064f);
            foreach(float x in new[]{21.15f,31.54f})
                B(0xf1f0e0,x,PaveY+.007f,Z(7.31f),.058f,.011f,.957f);
        }
    }

    static void ServiceCourt()
    {
        // A low brick wing continues the blank wall beneath the rear windows.
        // Its roof stays below the 1F sills, leaving the view to the court open.
        const float a=3.75f,b=15.18f,c=(a+b)/2;
        FinishBox(0xc79786,c,1.43f,-20,b-a,3.92f,13.47f,BrickFace,"Service wing");
        B(0x85898a,c,3.376f,-20,b-a+.01f,.18f,13.49f,"Roof");
        foreach(int s in new[]{-1,1}){
            float z=-20+s*6.674f;
            FinishBox(Porphyry,c,3.65f,z,b-a,.524f,.144f,BrickFace);
            B(0xcac8c0,c,3.933f,z,b-a,.061f,.176f);
            B(0x918980,c,-.291f,z+.075f*s,b-a,.33f,.041f);
            var top=new Vector3(a+.24f,3.47f,z+.162f*s);
            Tube(top,top+down*3.821f,.073f,0xded6c8);
            Tube(top,top-forward*(.152f*s),.081f,0xded6c8);
            foreach(float y in new[]{.08f,1.92f,3.28f})
                Tube(new(top.x,y,top.z),new(top.x,y+.078f,top.z),.091f,0xb0a999);
            B(0xf0e7d8,top.x,3.19f,top.z,.229f,.236f,.216f);
        }
        FinishBox(Porphyry,a+.061f,3.65f,-20,.122f,.524f,13.207f,BrickFace);
        B(0xcec9c0,a+.06f,3.934f,-20,.164f,.063f,13.45f);
        foreach(float z in new[]{-24.3f,-20,-15.7f}){
            B(0x345458,a-.015f,1.33f,z,.055f,1.53f,2.75f);
            for(int j=-1;j<=1;j++)
                FinishBox(0x799696,a-.05f,1.33f,z+j*.90f,.021f,1.431f,.84f,SoftGlass);
        }
    }

    static void ParcelStation()
    {
        float c=(PostFace-29.40f)*.5f;
        B(0x848783,c,3.45f,-19.95f,12.96f,.10f,16.63f);
        foreach(float z in new[]{-11.72f,-28.18f}){
            FinishBox(0xd6a48e,c,3.72f,z,12.92f,.616f,.161f,BrickFace);
            B(0xc9c1b2,c,4.043f,z,13.02f,.056f,.204f);
            int s=z>-20?1:-1;
            for(int j=0;j<4;j++){
                float x=-18.24f-j*3.04f;
                B(Pine,x,1.251f,z+s*.056f,2.204f,1.723f,.06f);
                foreach(int k in new[]{-1,1})
                    FinishBox(0x658a8d,x+k*.531f,1.251f,z+s*.103f,1.024f,1.632f,.039f,SoftGlass);
            }
        }
        foreach(float x in new[]{PostFace-.052f,-29.356f}){
            FinishBox(Porphyry,x,3.72f,-19.95f,.152f,.602f,16.42f,BrickFace);
            B(0xa59588,x,4.045f,-19.95f,.202f,.056f,16.49f);
        }
        foreach(float z in new[]{-13.65f,-17.35f,-22.57f,-26.27f}){
            B(Iron,PostFace+.024f,1.097f,z,.076f,3.08f,3.31f);
            B(0xbdc7c8,PostFace+.073f,1.105f,z,.069f,3.016f,3.166f);
            for(int i=0;i<31;i++)
                B(0x9ba9aa,PostFace+.118f,-.334f+i*.096f,z,.024f,.013f,3.12f);
            B(0x708181,PostFace+.12f,.147f,z,.029f,.082f,.435f);
            B(0x778688,PostFace+.083f,2.699f,z,.26f,.32f,3.39f);
        }
        B(0x575d60,PostFace+.34f,2.954f,-19.95f,.934f,.099f,16.55f,"Small canopy");
        B(0xd1d1cb,PostFace+.34f,3.02f,-19.95f,.986f,.043f,16.64f);
        B(0x253f43,PostFace+.045f,.949f,-19.946f,.136f,2.785f,1.626f);
        foreach(int k in new[]{-1,1}){
            B(0x658084,PostFace+.128f,1.086f,-19.946f+k*.375f,.063f,2.26f,.675f);
            B(0xa8bbb8,PostFace+.19f,.79f,-19.946f+k*.096f,.049f,.536f,.042f);
            B(0x495659,PostFace-.342f,4.186f,-13.01f+k*.56f,.64f,.827f,.884f);
        }
        B(0x303943,PostFace,4.548f,-20.2f,.163f,1.024f,9.32f);
        foreach(int k in new[]{-1,1})
            B(0x46514f,PostFace-.08f,4.036f,-20.2f+k*3.65f,.113f,.86f,.144f);
        CourtPrint(0,new(PostFace+.094f,4.548f,-20.2f),forward*9.21f,up*.918f);
    }
    static void CourtPlanting(){
        foreach(int s in new[]{-1,1}){
            B(0x83897d,2.8f,-.253f,-20+s*5.83f,1.575f,.397f,1.55f,"Bed");
            for(int j=0;j<3;j++)Shrub(new(2.58f+.181f*j,.36f,-20+s*(5.39f+j*.41f)),new(.727f,.64f,.71f),j);
            // Small ornamental trees within each existing bed, clear of the
            // projecting canopy, lane and ramp. Model the branches as wood.
            var root=new Vector3(31.17f,-.04f,-20+s*6.243f);
            var knot=root+up*1.653f+right*.081f;
            Tube(root,knot,.081f,0x70523e,0,8);
            for(int k=0;k<6;k++){
                float a=k*1.0472f+.27f*s;
                var dir=right*Mathf.Cos(a)+forward*Mathf.Sin(a);
                var elbow=knot+dir*.38f+up*(.42f+.11f*(k%3));
                var tip=elbow+dir*.42f+up*.26f;
                Tube(knot-up*.206f,elbow,.043f,0x604639,0,7);
                Tube(elbow,tip,.029f,0x644e3d,0,6);
                Shrub(tip,new(.693f,.463f,.74f),k);
                for(int r=0;r<3;r++){
                    float alpha=a+(r-1)*.24f;
                    var d=right*Mathf.Cos(alpha)+forward*Mathf.Sin(alpha);
                    var mid=tip+d*.373f+up*.041f;
                    var end=mid+d*.188f+down*(.45f+.12f*((r+k)%4));
                    Rod(tip,mid,.019f,0x51443b);
                    Rod(mid,end,.014f,0x52443b);
                    Shrub(end+up*.18f,new(.128f,.28f,.13f),k+r+1);
                }
            }
        }
    }
    static void Shrub(Vector3 p,Vector3 r,int seed){
        int[] greens={0x548060,0x46765b,0x628860,0x698f68};
        Vector3 Pt(int i,int j){
            float a=i*Mathf.PI/4+j*.257f;
            float b=(j-2)*Mathf.PI*.25f;
            return p+Scale(r,new Vector3(Mathf.Cos(a)*Mathf.Cos(b),Mathf.Sin(b),Mathf.Sin(a)*Mathf.Cos(b)));
        }
        for(int j=0;j<4;j++)for(int i=0;i<8;i++)
            Quad(greens[(seed+i+j)%4],Pt(i,j),Pt(i+1,j),Pt(i+1,j+1),Pt(i,j+1),63,0,.61f+.147f*j);
    }
}
