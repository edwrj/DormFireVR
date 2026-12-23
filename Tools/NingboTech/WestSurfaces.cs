using UnityEngine;
using UnityEditor;
using System;
using System.IO;
using static UnityEngine.Mathf;
using static UnityEngine.Vector3;

public static partial class WestGate
{
    // Each cut is a stone surface, never a view plane. Reprojected image coordinates
    // are expressed at quarter resolution, with y=0 at the top of the narrow study.
    const int AW=4096,AH=2048;
    static Color32[] original,atlas;
    static int px,py,row;
    static readonly Rect[] tablet=new Rect[2];
    static Color32 Read(float x,float y){
        return original[Clamp((int)(x*4),0,8639)+8640*(2399-Clamp((int)(y*4),0,2399))];
    }
    static Rect Cut(float x,float y,float w,float h,float slope=0,int scale=4){
        int a=RoundToInt(w*scale),b=RoundToInt(h*scale);
        if(px+a+16>AW){px=0;py+=row;row=0;}
        if(py+b+16>AH)throw new Exception($"Surface atlas overflow {py+b+16}");
        int X=px+8,Y=py+8;
        for(int j=-8;j<b+8;j++)for(int i=-8;i<a+8;i++){
            float u=(Clamp(i,0,a-1)+.5f)/a,v=(Clamp(j,0,b-1)+.5f)/b;
            atlas[X+i+(Y+j)*AW]=Read(x+w*u,y+h*(1-v)+u*slope);
        }
        px+=a+16;row=Max(row,b+16);
        return new Rect((float)X/AW,(float)Y/AH,(float)a/AW,(float)b/AH);
    }
    static void Panel(string g,Rect r,float x0,float x1,float y0,float y1,float z,float type=1){
        var m=Part(g);int n=m.p.Count;
        void V(float x,float y,float u,float v)=>m.Add(new(x,y,z),new(u,v,type),Ink("FFFFFF"));
        V(x0,y0,r.xMin,r.yMin);V(x0,y1,r.xMin,r.yMax);
        V(x1,y1,r.xMax,r.yMax);V(x1,y0,r.xMax,r.yMin);
        m.Triangle(n,n+1,n+2);m.Triangle(n,n+2,n+3);
    }
    static Texture2D WriteMap(string file,Texture2D input,bool linear){
        string path=Dir+file+".png";
        File.WriteAllBytes(path,input.EncodeToPNG());UnityEngine.Object.DestroyImmediate(input);
        AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
        var ti=(TextureImporter)AssetImporter.GetAtPath(path);
        ti.npotScale=TextureImporterNPOTScale.None;ti.maxTextureSize=4096;ti.sRGBTexture=!linear;
        ti.textureCompression=TextureImporterCompression.Uncompressed;
        ti.mipmapEnabled=true;ti.anisoLevel=8;ti.filterMode=FilterMode.Trilinear;
        ti.wrapMode=TextureWrapMode.Clamp;ti.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }
    static Texture2D Surfaces(){
        var src=new Texture2D(2,2,TextureFormat.RGB24,false);
        if(!src.LoadImage(File.ReadAllBytes(Path.Combine(Environment.GetEnvironmentVariable("WEST_WORK"),"face.png"))) || src.width!=8640 || src.height!=2400)
            throw new InvalidDataException("Use the 8640x2400 rectilinear study.");
        original=src.GetPixels32();UnityEngine.Object.DestroyImmediate(src);
        atlas=new Color32[AW*AH];px=py=row=0;
        tablet[0]=Cut(558.6f,176.4f,170.5f,184.2f,-.65f);
        tablet[1]=Cut(1429.7f,171.8f,170.5f,184,-1.1f);
        // Clean, unobstructed areas of the inscribed tablets.
        foreach(int s in new[]{-1,1}){
            float x=13.88f*s;
            Panel(Seal,tablet[(s+1)/2],x-2.715f,x+2.715f,1.07f,6.947f,-.048f);
        }
        // Granite, title frieze and jambs. Padding on each cut avoids seams at a distance.
        var shaft=Cut(956.8f,219,27,170.8f,0,3);
        var end=Cut(522,163,21.9f,224,0,3);
        var outer=Cut(287,227,47.5f,160.2f,0,2);
        var narrow=Cut(206,226,52.6f,157.5f,0,2);
        var portico=Cut(92.25f,166.9f,428,56.5f,.4f,3);
        var wall=Cut(206,282.5f,52.6f,103.3f,0,3);
        px=0;py+=row;row=0;
        Sign();
        var top=Cut(522,86.1f,1115,42,-6,1);
        var frieze=Cut(768.5f,167.5f,622,51,-3.9f,3);
        var lintel=Cut(768,219.8f,187.2f,14,0,3);
        var shoulder=Cut(523,129.5f,242,31,-.5f,3);
        var baseCut=Cut(1421,358,191,30,0,3);
        var joint=Cut(749,132,15,32,0,3);
        var crown=Cut(550.5f,162.8f,191.6f,12.4f,0,3);
        var address=Cut(1848f,318.1f,13.4f,10.9f);
        // Adjacent squares on the pierced walls are laid on the same courses.
        var tile=Cut(206.1f,226,18.1f,17.7f);
        var link=Cut(206.1f,245.4f,52.4f,17.9f);
        Panel(Stone,top,-17.86f,17.86f,8.52f,9.93f,-.004f);
        Panel(Stone,frieze,-10,10,5.60f,7.31f,-.004f);
        Panel(Stone,lintel,-2.99f,2.99f,5.11f,5.60f,-.004f);
        foreach(int s in new[]{-1,1}){
            void Face(Rect r,float x,float X,float y,float Y,float z=-.004f){
                Panel(Stone,r,s==1?x:-X,s==1?X:-x,y,Y,z);
            }
            Face(shoulder,10,17.86f,7.49f,8.52f);
            Face(joint,10,10.70f,7.31f,7.49f);
            Face(shaft,3,3.92f,0,5.60f);
            Face(lintel,3.92f,10,5.11f,5.60f);
            Face(end,10,10.74f,0,7.49f);
            Face(end,17.10f,17.86f,0,7.49f);
            Face(baseCut,10.74f,17.10f,0,1.07f);
            Face(crown,10.74f,17.10f,6.947f,7.49f,-.004f);
            Face(wall,27.98f,29.78f,0,3.58f);
            Face(Cut(232,334.1f,24.3f,51.6f,0,3),25.34f,26.11f,0,1.77f);
            Face(link,27.98f,29.78f,4.205f,4.805f);
            Face(tile,28.58f,29.18f,3.58f,4.205f);
            Face(tile,28.58f,29.18f,4.805f,5.405f);
            Face(portico,17.86f,31.68f,5.45f,7.43f);
            Face(outer,23.76f,25.34f,0,5.45f);
            Face(narrow,26.11f,27.98f,0,5.45f);
            Face(narrow,29.78f,31.68f,0,5.45f);
        }
        Box(Stone,24.75f,2.074f,-.027f,.46f,.39f,.058f,"353E47");
        Panel(Stone,address,24.52f,24.98f,1.88f,2.268f,-.058f);
        // Visible signs beyond the open lanes. Only the unobstructed part of the
        // blue print survives between the post and the lowered boom.
        string notices="内广场 · 展板与值班岗";
        void Board(float x,float w,float height,string color){
            Box(notices,x,height/2,20.26f,w,height,.18f,"526572");
            Box(notices,x,height/2,20.155f,w-.065f,height-.07f,.05f,color);
            Barrier(x,height/2,20.26f,w,height,.18f);
        }
        Board(-10.99f,3.65f,1.975f,"5A8BC1");
        Panel(notices,Cut(879.5f,340.8f,48.55f,20.7f),-12.78f,-9.20f,.543f,1.938f,20.124f);
        Board(-2.87f,2.82f,1.59f,"16639C");
        Board(4.18f,3.49f,1.99f,"B4C0C4");
        for(int i=0;i<4;i++){
            float x=2.905f+i*.855f;
            Box(notices,x,1.411f,20.12f,.794f,.358f,.025f,"78353D");
            Box(notices,x,.745f,20.12f,.77f,.929f,.025f,"596271");
        }
        Box(notices,-13.57f,1.116f,17.12f,1.85f,2.25f,1.88f,"DFE4E4");
        Box(notices,-13.57f,2.275f,17.12f,2.01f,.112f,2.06f,"AFB9BA");
        Box(notices,-13.57f,1.487f,16.15f,1.67f,.959f,.045f,"456474");
        Box(notices,-13.57f,1.487f,16.12f,.051f,.96f,.061f,"CDD2D3");
        Barrier(-13.57f,1.116f,17.12f,1.85f,2.25f,1.88f);
        Carvings();
        Debug.Log("WEST atlas rows "+(py+row));
        var tex=new Texture2D(AW,AH,TextureFormat.RGB24,false);
        tex.SetPixels32(atlas);tex.Apply();atlas=null;original=null;
        return WriteMap("Granite",tex,false);
    }
    static void Relief(int side,float a,float b,float c,float d,float e,float f,float g,float h,float i){
        var r=tablet[(side+1)/2];
        var m=Part(Seal);int n=m.p.Count;
        void V(float u,float v,float z){
            m.Add(new(13.88f*side+(u-.5f)*5.43f,6.947f-5.877f*v,z-.048f),
                  new(r.x+r.width*u,r.y+r.height*(1-v),6),Ink("FFFFFF"));
        }
        V(a,b,c);V(d,e,f);V(g,h,i);m.Triangle(n,n+1,n+2);
    }
    static void Sign(){
        // Trace the actual gold calligraphy. Isolate the bronze from the blue stone,
        // extrude each run, cap exposed edges and remove the stamp beneath it.
        const int w=1872,h=232;
        const float W=14.94f,H=1.952f,Z=-.323f;
        var r=Cut(845.25f,117.7f,w/4,h/4,-2.9f);
        int start=RoundToInt(r.x*AW)+RoundToInt(r.y*AH)*AW;
        var mask=new bool[w*h];
        var ink=new Color32[w*h];
        for(int j=8;j<h-8;j++)for(int i=50;i<w-50;i++){
            var c=atlas[start+i+j*AW];ink[i+w*j]=c;
            mask[i+w*j]=c.r>c.b+8 && c.g>c.b+9 && c.r>65;
        }
        var m=Part("门额 · 立体鎏金校名");
        Vector3 P(int x,int y,float z)=>new((x/(float)w-.5f)*W,6.965f+y/(float)h*H,z);
        void Edge(int x,int y,int a,int b){
            m.Face(P(x,y,Z),P(a,b,Z),P(a,b,Z+.043f),P(x,y,Z+.043f),Ink("855E29"),4);
        }
        int count=0;
        for(int j=2;j<h-2;j++)for(int i=2;i<w-2;i++){
            int n=i+w*j;
            if(!mask[n])continue;
            if(!mask[n+1]&&!mask[n-1]&&!mask[n+w]&&!mask[n-w])continue;
            count++;
            int k=start+i+j*AW;
            // Stone immediately above or below each cell preserves the vertical joints.
            atlas[k]=Read(845.25f+i*.25f,121.9f-i*2.9f/w);
            if(!mask[n+1])Edge(i+1,j,i+1,j+1);
            if(!mask[n-1])Edge(i,j,i,j+1);
            if(!mask[n+w])Edge(i,j+1,i+1,j+1);
            if(!mask[n-w])Edge(i,j,i+1,j);
            if(!mask[n-1]){
                int t=i;float lum=0;
                while(t<w && mask[t+w*j])lum+=ink[(t++)+w*j].r;
                float luma=Clamp(lum/(t-i),126,234);
                m.Face(P(i,j,Z),P(i,j+1,Z),P(t,j+1,Z),P(t,j,Z),
                    new Color32((byte)luma,(byte)(luma*.886f),(byte)(luma*.47f),255),4);
            }
        }
        Debug.Log("WEST gold coverage "+count);
        if(count<3500)throw new Exception("Inscription not identified");
        Panel("门额 · 挂板",r,-W/2,W/2,6.965f,6.965f+H,Z+.042f);
    }
}
