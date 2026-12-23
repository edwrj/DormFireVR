using System;
using UnityEngine;
using UnityEditor;
using static UnityEngine.Vector3;

public static partial class CampusBuilder
{
    // World-space contact field for the close public areas only. The markings
    // and the room shaders are independent of this field. No runtime cameras.
    static void BridgeLight(Transform commons)
    {
        const int nx=256,ny=96,nz=240;
        const int count=nx*ny*nz;
        Vector3 low=new(10,-1,-32);
        var field=new float[count];
        void Rasterize(Transform part)
        {
            var mesh=part.GetComponent<MeshFilter>().sharedMesh;
            var world=part.localToWorldMatrix;
            var v=mesh.vertices;
            Vector3 Point(int i)=>(world.MultiplyPoint3x4(v[i])-low)*10;
            for(int i=0;i<v.Length;i+=4)
            {
                var a=Point(i);var b=Point(i+1);var c=Point(i+2);var d=Point(i+3);
                int h=Mathf.CeilToInt(Mathf.Max(Distance(a,d),Distance(b,c))*1.52f);
                int w=Mathf.CeilToInt(Mathf.Max(Distance(a,b),Distance(c,d))*1.52f);
                if(w*h<4)continue;
                for(int j=0;j<=h;j++){
                    var p=Lerp(a,d,(float)j/h);
                    var step=(Lerp(b,c,(float)j/h)-p)/w;
                    for(int k=0;k<=w;k++,p+=step){
                        int x=Mathf.FloorToInt(p.x),y=Mathf.FloorToInt(p.y),z=Mathf.FloorToInt(p.z);
                        if((uint)x<nx && (uint)y<ny && (uint)z<nz)field[x+nx*(y+ny*z)]=1;
                    }
                }
            }
        }
        foreach(Transform part in commons){
            if(part.name!="Glass"&&part.GetComponent<MeshFilter>())Rasterize(part);
        }
        foreach(int id in new[]{20,21}){
            var wing=GameObject.Find("Dorm"+id).transform;
            Rasterize(wing.Find("1F/LinkPassage"));
            if(wing.Find("Court wall"))Rasterize(wing.Find("Court wall"));
            if(wing.Find("Ground windows"))Rasterize(wing.Find("Ground windows"));
            Rasterize(wing.Find("Alley fittings"));
            Rasterize(wing.Find("Gable finish"));
        }
        var scratch=new float[count];
        void Filter(int stride,int length,int r){
            System.Threading.Tasks.Parallel.For(0,count/length,idx=>{
                int k=idx%stride+(idx/stride)*stride*length;
                float sum=0;
                for(int j=-r;j<length;j++,k+=stride){
                    if(j+r<length) sum+=field[k];
                    if(j>r) sum-=field[k-(2*r+1)*stride];
                    if(j>=0)scratch[k-r*stride]=sum/(2*r+1);
                }
            });
            (field,scratch)=(scratch,field);
        }
        void Blur(int r){
            Filter(1,nx,r);Filter(nx,ny,r);Filter(nx*ny,nz,r);
        }
        Blur(1);Blur(1);
        var tight=(float[])field.Clone();
        Blur(3);Blur(3);
        var contact=new byte[count];
        for(int i=0;i<count;i++)
            contact[i]=(byte)Mathf.Clamp(255*(1.16f-1.07f*tight[i]-1.34f*field[i]),60f,255f);
        const string path=A+"BridgeContact.asset";
        var tex=AssetDatabase.LoadAssetAtPath<Texture3D>(path);
        if(!tex){
            tex=new Texture3D(nx,ny,nz,TextureFormat.R8,false){wrapMode=TextureWrapMode.Clamp};
            AssetDatabase.CreateAsset(tex,path);
        }
        tex.SetPixelData(contact,0);
        tex.Apply(false);
        EditorUtility.SetDirty(tex);
        bridgeFinish.SetTexture("_Contact",tex);
        entryWall.SetTexture("_Contact",tex);
        EditorUtility.SetDirty(entryWall);
        EditorUtility.SetDirty(bridgeFinish);
    }
}
