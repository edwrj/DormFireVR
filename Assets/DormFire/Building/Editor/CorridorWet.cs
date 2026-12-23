using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using static UnityEngine.Vector3;
using Obj = UnityEngine.Object;

// Corridor derivative only. In this module +X is left on entry and -Z points
// to the courtyard. Rotate the complete module for 20 to preserve handedness.
public static partial class CampusBuilder
{
    const float WetAxis=-21.29f, BathAxis=3.69f;
    const int Enamel=0xfffdf6, Zinc=0xb8c1c5, Ash=0xc4b7ab, Ink=0x243239,
        Marine=0x184a73, Frost=0xe1f1f2, Foam=0x8ad3cd, Sea=0x196f76;
    // Surface IDs in WetInterior.shader, packed in the existing atlas UV stream.
    const float FloorTile=1, WallTile=2, CeilingTile=3, Grain=4, Chrome=5,
        Fabric=6, Glow=7, Mirror=8, Privacy=9, CrossGrain=10;

    public static void BakePhotoRooms()
    {
        if(!Application.isBatchMode)throw new InvalidOperationException("Bake in an isolated copy");
        var scene=SceneManager.GetActiveScene();
        if(scene.name!="DormBuilding_Corridor")throw new InvalidOperationException("Expected corridor scene");
        var campus=AssetDatabase.LoadAssetAtPath<Material>(A+"Campus.mat");
        const string path=A+"WetInterior.mat";
        mat=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(!mat){
            mat=new Material(Shader.Find("DormFire/WetInterior"));
            AssetDatabase.CreateAsset(mat,path);
        }
        mat.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(A+"WetSigns.png");
        mat.enableInstancing=true;
        EditorUtility.SetDirty(mat);
        var prototype=Node("WetRooms",null);
        void Section(string name, Action draw)
        {
            Begin(null,"WetPhoto_"+name);
            draw();
            if(vertices.Count>=65535)throw new InvalidOperationException(name+" exceeds 16-bit indices");
            End();
            group.SetParent(prototype,false);
            group.name=name;
            Debug.Log($"WET {name} {vertices.Count/2} triangles");
        }
        Section("Shell",WetShell);
        Section("Laundry",Laundry);
        Section("Showers",Showers);
        Section("Restroom",Restroom);
        WetContactShadows(prototype);
        mat=campus;
        foreach(int id in new[]{21,20})
        {
            int hand=id==21?1:-1;
            float dx=id==21?3.26f:5.14f;
            var wing=scene.GetRootGameObjects().Single(g=>g.name=="Dorm"+id).transform;
            for(int f=0;f<=6;f++)
            {
                var level=wing.Find(f+"F");
                var old=level.Find("WetRooms");
                if(!old.Find("Wet floor") || !level.Find("ServiceReturn"))
                    throw new InvalidOperationException("Run on the unmodified Corridor layout");
                // The old 1F mesh bundled the bridge throat with the sinks.
                // Retain that exact deck and trimmed cap, including all colliders.
                if(f==1)RetainLink(old,id);
                else Obj.DestroyImmediate(old.gameObject);
                Obj.DestroyImmediate(level.Find("ServiceReturn").gameObject);
                Begin(null,$"WetPhoto_{id}_Return"+(f==1?"Link":"Standard"),default,hand);
                void Close(float a,float b){
                    if(b-a<.001f)return;
                    float x=(a+b)/2,w=b-a;
                    B(Wall,x,1.7f,-1.36f,w,H,.28f,"Service return");
                    B(Frame,x,.073f,-1.205f,w,.146f,.03f);
                    B(Red,x,1.7f,-8.98f,w,H,.16f,"Service facade");
                    B(Stone,x,-.1f,-5.21f,w,.2f,7.7f);
                }
                Close(-27.3f,WetAxis-5.65f);
                Close(WetAxis+5.65f,-18.9f+dx);
                if(f==1)BridgeReveals(Link+dx);
                End();group.name="ServiceReturn";group.SetParent(level,false);
                var room=Obj.Instantiate(prototype,level,false);
                room.name="WetRooms";
                room.SetLocalPositionAndRotation(right*WetAxis,Quaternion.Euler(0,id==21?0:180,0));
            }
        }
        Obj.DestroyImmediate(prototype.gameObject);
        Physics.SyncTransforms();
        CheckBridge();
    }

    // Rasterize the shared geometry once into a small local occlusion field.
    // Thin screens, feet and rails contribute without extra real-time lights.
    static void WetContactShadows(Transform root)
    {
        const int nx=256,ny=64,nz=176;
        const float scale=22;
        int count=nx*ny*nz;
        var field=new float[count];
        foreach(var filter in root.GetComponentsInChildren<MeshFilter>()){
            var points=filter.sharedMesh.vertices;
            for(int k=0;k<points.Length;k+=4){
                Vector3 a=points[k],b=points[k+1],c=points[k+2],d=points[k+3];
                int h=Mathf.CeilToInt(Mathf.Max(Distance(a,d),Distance(b,c))*scale*1.7f);
                int w=Mathf.CeilToInt(Mathf.Max(Distance(a,b),Distance(c,d))*scale*1.7f);
                if(h+w<4)continue;
                h=Mathf.Max(1,h);w=Mathf.Max(1,w);
                for(int j=0;j<=h;j++){
                    var p=Lerp(a,d,(float)j/h);var step=(Lerp(b,c,(float)j/h)-p)/w;
                    for(int i=0;i<=w;i++,p+=step){
                        int x=(int)(p.x*scale+128),y=(int)(p.y*scale+3),z=(int)(p.z*scale+203);
                        if((uint)x<nx && (uint)y<ny && (uint)z<nz)
                            field[x+nx*(y+ny*z)]=1;
                    }
                }
            }
        }
        var temp=new float[count];
        void Blur(int stride,int length,int radius){
            // Sliding box filter along independent lines, zero beyond bounds.
            System.Threading.Tasks.Parallel.For(0,count/length,line=>{
                int j=line%stride+(line/stride)*stride*length;
                float sum=0;
                for(int k=-radius;k<length;k++,j+=stride){
                    if(k+radius<length)sum+=field[j];
                    if(k>radius)sum-=field[j-(radius*2+1)*stride];
                    if(k>=0)temp[j-radius*stride]=sum/(radius*2+1);
                }
            });
            (field,temp)=(temp,field);
        }
        void Pass(int r){Blur(1,nx,r);Blur(nx,ny,r);Blur(nx*ny,nz,r);}
        Pass(1);Pass(1);
        var tight=(float[])field.Clone();
        Pass(3);Pass(3);
        var data=new byte[count];
        for(int i=0;i<count;i++)
            data[i]=(byte)Mathf.Clamp(255*(1.08f-.95f*tight[i]-1.38f*field[i]),56,255);
        const string path=A+"WetContact.asset";
        var tex=AssetDatabase.LoadAssetAtPath<Texture3D>(path);
        if(!tex){
            tex=new Texture3D(nx,ny,nz,TextureFormat.R8,false){wrapMode=TextureWrapMode.Clamp};
            AssetDatabase.CreateAsset(tex,path);
        }
        tex.SetPixelData(data,0);
        tex.Apply(false);
        EditorUtility.SetDirty(tex);
        mat.SetTexture("_Contact",tex);
    }

    static void RetainLink(Transform old,int id)
    {
        int split=old.Find("Wet floor").GetSiblingIndex();
        if(split!=9)throw new InvalidOperationException("Unexpected 1F connection");
        for(int i=old.childCount-1;i>=split;i--)Obj.DestroyImmediate(old.GetChild(i).gameObject);
        old.name="LinkPassage";
        var filter=old.GetComponent<MeshFilter>();
        var source=filter.sharedMesh;
        // Six piers, deck, roof, two light boxes and their faces, lintel and two signs.
        const int count=11*24+4*4;
        if(source.vertices.Take(count).Any(p=>p.x<10) || source.vertices[count].x>0)
            throw new InvalidOperationException("Unexpected link vertex order");
        string path=A+$"Meshes/WetPhoto_{id}_Passage.asset";
        var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if(!mesh){mesh=new Mesh();AssetDatabase.CreateAsset(mesh,path);}
        mesh.Clear();
        mesh.vertices=source.vertices.Take(count).ToArray();
        mesh.colors32=source.colors32.Take(count).ToArray();
        var tex=new System.Collections.Generic.List<Vector3>();
        source.GetUVs(0,tex);mesh.SetUVs(0,tex.Take(count).ToList());
        mesh.triangles=source.triangles.Take(count/4*6).ToArray();
        EditorUtility.SetDirty(mesh);
        filter.sharedMesh=mesh;
    }

    static void FinishBox(int c,float x,float y,float z,float w,float h,float d,float surface,string solid=null)
    {
        int start=uv.Count;
        B(c,x,y,z,w,h,d,solid);
        for(int i=start;i<uv.Count;i++)uv[i]=new(uv[i].x,uv[i].y,surface);
    }
    static void Tube(Vector3 a,Vector3 b,float radius,int c=Zinc,float surface=Chrome,int n=8)
    {
        var axis=(b-a).normalized;
        var x=Cross(axis,Mathf.Abs(axis.y)>.9f?forward:up).normalized*radius;
        var z=Cross(axis,x);
        Vector3 Rim(int i)=>x*Mathf.Cos(i*2*Mathf.PI/n)+z*Mathf.Sin(i*2*Mathf.PI/n);
        for(int i=0;i<n;i++){
            var p=Rim(i);var q=Rim(i+1);
            Quad(c,a+p,a+q,b+q,b+p,63,surface,.81f+.18f*Mathf.Cos((i+.5f)*4*Mathf.PI/n));
        }
    }
    static void Ring(Vector3 p,Vector3 u,Vector3 v,float r,float inner,int c,int n=16,float surface=0)
    {
        Vector3 Ray(int j)=>u*Mathf.Cos(j*2*Mathf.PI/n)+v*Mathf.Sin(j*2*Mathf.PI/n);
        for(int i=0;i<n;i++){
            var a=Ray(i);var b=Ray(i+1);
            Quad(c,p+a*r,p+b*r,p+b*inner,p+a*inner,63,surface);
        }
    }
    static void Badge(Vector3 p,Vector3 across,int number,float diameter=.062f)
        =>Panel(p,across*diameter,up*diameter,number);
    // The skin and the reveal meet at the trim. Never draw a wall end
    // behind the reveal: with Cull Off both would own the same pixels.
    // Colliders retain the original width, depth and contact planes.
    static void LaundryPortal()
    {
        const float x=-.79f,half=.84f,trim=.048f,outer=half+trim;
        const float hall=-1.22f,inside=-1.5f,front=-1.19f,rear=-1.517f;
        const float head=2.48f,clear=2.43f,baseH=.146f;
        // Use shared endpoints rather than reconstructing corners from
        // differently sized box centres along the vertical seams.
        void Face(int c,float a,float b,float y0,float y1,float z,float surface=0,float shade=1)
            =>Quad(c,new(a,y0,z),new(b,y0,z),new(b,y1,z),new(a,y1,z),63,surface,shade);
        void Reveal(float a,float y0,float y1,float z0,float z1,float shade=1)
            =>Quad(Ink,new(a,y0,z0),new(a,y0,z1),new(a,y1,z1),new(a,y1,z0),63,0,shade);
        void Cap(int c,float a,float b,float y,float z0,float z1)
            =>Quad(c,new(a,y,z0),new(b,y,z0),new(b,y,z1),new(a,y,z1));
        Hit("Wet head",new(x,2.84f,-1.36f),new(2*half,.72f,.28f));
        foreach(int s in new[]{-1,1}){
            float jamb=x+s*half,edge=x+s*outer,limit=s*5.65f;
            Hit("Wet front",new((limit+jamb)*.5f,1.6f,-1.36f),
                new(Mathf.Abs(limit-jamb),3.2f,.28f));
            Face(Wall,edge,limit,baseH,2.96f,hall,0,.92f);
            Face(Enamel,edge,limit,0,2.60f,inside,WallTile);
            Face(Frame,edge,limit,0,baseH,front,0,.92f);
            Cap(Frame,edge,limit,baseH,hall,front);

            Reveal(jamb,.012f,clear,rear,front,.78f);
            Reveal(edge,baseH,head,hall,front);
            Reveal(edge,0,head,rear,inside);
            foreach(float face in new[]{front,rear}){
                Face(Ink,edge,jamb,0,clear,face);
                Face(Ink,edge,jamb,clear,head,face);
            }
            Cap(Ink,edge,jamb,head,hall,front);
            Cap(Ink,edge,jamb,head,rear,inside);
        }
        Face(Wall,x-outer,x+outer,head,2.96f,hall,0,.92f);
        Face(Enamel,x-outer,x+outer,head,2.60f,inside,WallTile);
        foreach(float face in new[]{front,rear}){
            Face(Ink,x-half,x+half,clear,head,face);
            Face(Ink,x-half,x+half,0,.012f,face);
        }
        Cap(Ink,x-half,x+half,clear,rear,front);
        Cap(Ink,x-half,x+half,head,hall,front);
        Cap(Ink,x-half,x+half,head,rear,inside);
        Cap(Ink,x-half,x+half,.012f,rear,front);
        Panel(new(x,2.72f,-1.208f),left*.68f,up*.195f,20);
    }

    static void WetShell()
    {
        B(0xc9c9c7,0,-.1f,-5.21f,11.3f,.2f,7.7f,"Wet floor",FloorTile);
        B(0xf4f2ea,0,2.9f,-5.21f,11.3f,.60f,7.7f,"Wet ceiling",CeilingTile);
        LaundryPortal();
        foreach(int s in new[]{-1,1}){
            FinishBox(Enamel,s*5.59f,1.6f,-5.2f,.12f,3.2f,7.4f,WallTile,"Wet side");
            float a=s>0?2.24f:1.82f,b=s>0?3.26f:3.08f;
            void Partition(float from,float to)=>FinishBox(Enamel,s*1.79f,1.3f,-(from+to)/2,.12f,2.6f,to-from,WallTile,"Partition");
            Partition(1.5f,a);Partition(b,8.9f);
            B(Enamel,s*1.79f,2.45f,-(a+b)/2,.12f,.3f,b-a,"Head");
            // Flush side thresholds: no bottom face sharing the tile plane.
            float x=s*1.79f,z=-(a+b)/2;
            Panel(new(x,.012f,z),right*.16f,forward*(b-a),63,Ink);
            foreach(int k in new[]{-1,1})
                Panel(new(x+k*.08f,.006f,z),forward*(b-a),up*.012f,63,Ink);
            foreach(float end in new[]{-a,-b})
                Panel(new(x,.006f,end),right*.16f,up*.012f,63,Ink);
        }
        foreach(int i in new[]{-1,0,1}){
            float x=i*3.725f,width=i==0?3.60f:3.85f;
            float ledge=i==0?1.02f:1.13f;
            FinishBox(Enamel,x,ledge/2,-8.98f,width,ledge,.16f,WallTile,"Sill");
            B(Cream,x,2.88f,-8.98f,width,.64f,.16f,"Lintel");
            B(Enamel,x,ledge,-8.85f,width,.044f,.18f);
            Hit("Glass",new(x,1.8f,-8.98f),new(width,1.54f,.08f));
            const int green=0x204443;
            for(int k=-2;k<=2;k++){
                float xx=x+k*.56f;
                B(green,xx,1.64f,-8.97f,.045f,1.24f,.074f);
                if(k!=0)B(Alloy,xx-.026f,1.58f,-8.916f,.021f,.12f,.04f);
            }
            foreach(float y in new[]{ledge+.04f,2.25f,2.535f})B(green,x,y,-8.97f,2.28f,.054f,.08f);
            B(green,x,2.39f,-8.97f,.046f,.3f,.08f);
            foreach(int k in new[]{-1,1}){
                float d=width/2-1.14f;
                FinishBox(Enamel,x+k*(1.14f+d/2),(2.56f+ledge)/2,-8.98f,d,2.56f-ledge,.16f,WallTile,"Reveal");
            }
            if(i!=0)Panel(new(x,1.69f,-9.012f),right*2.25f,up*1.13f,63,Frost,Privacy);
            foreach(float depth in new[]{2.53f,4.85f,7.67f}){
                float cx=i<0?x+.32f:x;
                // A continuous bevel from the ceiling to the diffuser. A
                // backing box just behind the emitter shimmers at grazing angles.
                Vector3 p=new(cx,2.574f,-depth);
                Panel(p,right*.565f,forward*.565f,63,White,Glow);
                foreach(var axis in new[]{right,left,forward,back}){
                    var side=Cross(up,axis);
                    var rim=p+axis*.31f+up*.026f;
                    var light=p+axis*.2825f;
                    Quad(Zinc,rim-side*.31f,rim+side*.31f,light+side*.2825f,light-side*.2825f);
                }
                if(i==0||depth<3)continue;
                for(int k=0;k<7;k++){
                    float r=.46f-.055f*k;
                    B(k%2==0?0xdddcd6:0x687073,cx,2.593f-.002f*k,-depth+.69f,r,.015f,r);
                }
            }
        }
    }

    static void Bowl(Vector3 p,float radius,float height,int tint,bool full=false)
    {
        int n=16;
        Vector3 Ray(int i)=>new(Mathf.Cos(i*Mathf.PI/8),0,Mathf.Sin(i*Mathf.PI/8));
        for(int i=0;i<n;i++){
            var a=Ray(i)*radius;var b=Ray(i+1)*radius;
            Vector3 t=p+up*height;
            float shade=.78f+.22f*Mathf.Cos(i*Mathf.PI/8);
            Quad(tint,p+a*.76f,p+b*.76f,t+b,t+a,63,0,shade);
            Quad(tint,t+a,t+b,p+b*.66f+up*.01f,p+a*.66f+up*.01f,63,0,.54f);
            Quad(Enamel,t+a*1.035f,t+b*1.035f,t+b*.93f,t+a*.93f);
        }
        Ring(p+up*.012f,right,forward,radius*.73f,0,tint);
        if(full)for(int i=0;i<5;i++)
            Box(i%2==0?Ink:0x4c6367,p+new Vector3(.04f*(i-2),height-.026f,0),
                new(.085f,.095f,.19f),Quaternion.Euler(i*13-23,7*i,23-i*9));
    }
    static void Pump(Vector3 p,int c,float h=.22f)
    {
        Tube(p,p+up*h,.041f,c,0,12);
        Ring(p+up*h,right,forward,.041f,0,c,12);
        Tube(p+up*h,p+up*(h+.042f),.014f,Marine,0);
        B(Marine,p.x+.016f,p.y+h+.046f,p.z,.068f,.013f,.025f);
        Tube(p+up*(h*.28f),p+up*(h*.75f),.042f,Enamel,0,12);
    }
    static void Tap(Vector3 p,Vector3 outwards)
    {
        Vector3 t=p+outwards*.172f;
        Ring(p+outwards*.008f,Cross(up,outwards),up,.039f,0,Zinc,12,Chrome);
        Tube(p,t,.017f);
        Tube(t+up*.032f,t-up*.032f,.019f);
        Tube(t+up*.027f,t+up*.064f,.008f,Ink);
        Tube(t+up*.058f-outwards*.016f,t+up*.058f+outwards*.047f,.009f,Ink);
        Ring(t-up*.032f,right,forward,.02f,0,Ink,8);
    }
    static void Laundry()
    {
        const int counter=0xaaa6a2;
        B(counter,.86f,1.01f,-1.86f,1.52f,.16f,.72f,"Counter");
        B(counter,.142f,.465f,-1.86f,.084f,.93f,.72f);
        Hit("Counter leg",new(.142f,.47f,-1.86f),new(.084f,.94f,.72f));
        B(counter,.86f,1.13f,-1.55f,1.52f,.08f,.09f);
        B(Alloy,.88f,1.65f,-1.53f,1.18f,.943f,.05f);
        Panel(new(.88f,1.65f,-1.558f),right*1.15f,up*.913f,63,Frost,Mirror);
        B(Enamel,.235f,2.24f,-1.58f,.31f,.205f,.146f);
        B(Ink,.235f,2.24f,-1.657f,.25f,.106f,.014f);
        for(int k=0;k<4;k++)B(Zinc,.15f+k*.052f,2.24f,-1.672f,.04f,.076f,.023f);
        B(Enamel,.184f,1.53f,-1.518f,.17f,.083f,.025f);
        Panel(new(.186f,1.797f,-1.515f),right*.18f,up*.32f,24);
        Panel(new(1.72f,1.78f,-1.85f),back*.52f,up*1.26f,16);
        Box(0x299ec8,new(.42f,1.256f,-1.697f),new(.205f,.33f,.084f),Quaternion.Euler(-13,0,0));
        var pouch=Quaternion.Euler(-13,0,0);
        Panel(new Vector3(.42f,1.256f,-1.697f)+pouch*back*.044f,right*.205f,pouch*up*.321f,23);
        B(White,.483f,1.427f,-1.66f,.047f,.031f,.045f);
        Tube(new(.286f,1.09f,-1.94f),new(.286f,1.205f,-1.94f),.044f,0xffbf43,0,12);
        Ring(new(.286f,1.206f,-1.94f),right,forward,.046f,0,0xb67129);
        Ring(new(.286f,1.207f,-1.94f),right,forward,.046f,.04f,0xffdb76);
        Ring(new(.243f,1.153f,-1.94f),right,up,.032f,.023f,0xffc050);
        B(Frost,.288f,1.242f,-1.94f,.03f,.081f,.023f);
        B(Marine,.288f,1.269f,-1.94f,.033f,.025f,.025f);
        for(int j=0;j<2;j++){
            float x=.55f+j*.688f;
            B(Ink,x,.047f,-1.904f,.56f,.086f,.51f);
            B(Enamel,x,.477f,-1.89f,.666f,.846f,.65f,"Washer");
            B(White,x,.811f,-2.222f,.651f,.155f,.02f);
            B(Ink,x+.078f,.815f,-2.235f,.225f,.118f,.009f);
            B(Alloy,x-.18f,.78f,-2.235f,.17f,.021f,.013f);
            B(Marine,x+.259f,.79f,-2.237f,.071f,.055f,.014f);
            for(int i=0;i<4;i++)B(Alloy,x+.013f+.041f*i,.78f,-2.241f,.019f,.005f,.006f);
            B(0x79979b,x+.122f,.837f,-2.241f,.037f,.014f,.006f);
            B(Foam,x-.268f,.677f,-2.22f,.066f,.085f,.016f);
            Panel(new(x,1.01f,-2.223f),right*.214f,up*.091f,14+j);
            Vector3 o=new(x,.452f,-2.219f);
            Ring(o,right,up,.257f,0,Alloy,32,Chrome);
            Ring(o+back*.003f,right,up,.25f,0,White,32);
            Ring(o+back*.006f,right,up,.226f,0,0x161f29,32);
            Ring(o+back*.009f,right,up,.177f,0,0x516271,32);
            Ring(o+back*.011f,right,up,.163f,0,0x293642,32);
            Ring(o+back*.012f+down*.039f,right,up,.116f,.09f,0x415461,24);
            Quad(0x788c9a,o+new Vector3(-.1f,.10f,-.016f),o+new Vector3(.085f,.125f,-.016f),
                o+new Vector3(.132f,.056f,-.016f),o+new Vector3(-.13f,.019f,-.016f));
        }

        // Hinge is on the washer side of the shower vestibule.
        var hinge=new Vector3(1.85f,0,-2.29f);
        var turn=Quaternion.Euler(0,16,0);
        void Door(int c,float dx,float y,float z,float w,float h,float d,string hit=null)=>
            Box(c,hinge+turn*new Vector3(dx,y,z),new(w,h,d),turn,hit);
        Door(Ink,.466f,.49f,0,.94f,.98f,.052f);
        Door(0x324041,.466f,.494f,-.031f,.81f,.846f,.014f);
        Door(Frost,.47f,1.59f,0,.84f,1.22f,.024f);
        Door(Ink,.47f,2.22f,0,.94f,.068f,.055f);
        Door(Ink,.47f,1.003f,0,.94f,.075f,.055f);
        foreach(float dx in new[]{.03f,.91f})Door(Ink,dx,1.12f,0,.06f,2.24f,.058f);
        Door(Ink,.892f,.964f,-.061f,.052f,.197f,.054f);
        Hit("Open frosted door",hinge+turn*right*.47f+up*1.12f,new(.94f,2.24f,.064f),turn);
        foreach(int s in new[]{-1,1}){
            float a=s>0?3.61f:3.43f,b=8.31f,len=b-a,z=-(a+b)*.5f;
            float x=s*1.425f;
            // A single apron and an inset basin floor. The former two
            // full-length boxes left coplanar end caps facing the doorway.
            B(Enamel,x,.681f,z,.603f,.059f,len);
            Panel(new(x,.717f,z),right*.431f,forward*(len-.184f),63,0xbdbcb4);
            Hit("Basin lip",new(x,.778f,z),new(.61f,.248f,len));
            foreach(int k in new[]{-1,1}){
                B(Enamel,x+k*.26f,.79f,z,.09f,.204f,len);
                B(White,x+k*.26f,.895f,z,.098f,.018f,len);
            }
            Tube(new(x,.53f,-a),new(x,.53f,-b),.039f,0xd7d8cf,0);
            for(int j=0;j<=3;j++){
                float zz=-a-.047f-j*(len-.094f)/3;
                B(Enamel,x,.34f,zz,.599f,.68f,.091f,"Basin support");
                if(j==0||j==3)B(Enamel,x,.778f,zz,.507f,.24f,.09f);
                if(j==3)continue;
                Ring(new(x,.721f,zz-.68f),right,forward,.052f,0,Ink);
                Ring(new(x,.723f,zz-.68f),right,forward,.052f,.035f,Zinc);
                Tube(new(x,.53f,zz-.68f),new(x,.67f,zz-.68f),.04f,Enamel,0);
            }
            int count=s>0?8:5;
            for(int j=0;j<count;j++){
                float zz=-a-.45f-j*(len-.99f)/(count-1);
                Tap(new(s*1.725f,1.065f,zz),left*s);
                Badge(new(s*1.725f,1.316f,zz),back*s,s>0?13-j:1+j);
                if(s>0 && j>=2 && j%2==0){
                    Tube(new(1.67f,1.151f,zz-.1f),new(1.67f,1.602f,zz-.1f),.022f,Enamel,0);
                    B(Ink,1.656f,1.388f,zz-.1f,.124f,.208f,.159f);
                    B(0x699add,1.589f,1.438f,zz-.117f,.012f,.052f,.073f);
                }
            }
            Panel(new(s*1.724f,1.86f,-4.81f),back*(.31f*s),up*.12f,18);
            Panel(new(s*1.724f,1.86f,-6.89f),back*(.48f*s),up*.162f,19);
            FinishBox(Enamel,s*1.643f,1.3f,-7.99f,.175f,2.6f,.26f,WallTile);
        }
        Panel(new(1.725f,1.713f,-3.645f),back*.517f,up*.461f,17);
        B(Enamel,0,.806f,-8.604f,3.46f,.188f,.588f,"Rear counter");
        B(Ink,0,.352f,-8.678f,3.4f,.704f,.36f,"Cabinet");
        for(int j=0;j<6;j++){
            float x=(j-2.5f)*.554f;
            FinishBox(Ash,x,.422f,-8.472f,.544f,.536f,.046f,Grain);
            B(Zinc,x+(j%2==0?.216f:-.216f),.626f,-8.426f,.022f,.06f,.04f);
        }
        foreach(float x in new[]{-.554f,.554f})B(Enamel,x,.356f,-8.417f,.092f,.71f,.214f);
        Bowl(new(1.4f,0,-3.935f),.195f,.34f,0x74b6a2);
        Bowl(new(1.198f,.904f,-4.455f),.195f,.112f,Enamel,true);
        Bowl(new(.48f,.901f,-8.56f),.148f,.235f,Sea);
        Bowl(new(-.61f,.901f,-8.48f),.172f,.088f,0xfddab4);
        Bowl(new(-1.35f,.901f,-8.54f),.197f,.104f,Foam);
        Pump(new(.19f,.901f,-8.562f),Foam);
    }

    static void Showers()
    {
        // The view back out between the rails frames the lockers, not the gallery.
        foreach(int s in new[]{-1,1}){
            FinishBox(Enamel,BathAxis+s*1.29f,1.3f,-3.495f,1.1f,2.6f,.13f,WallTile,"Shower reveal");
            B(Alloy,BathAxis+s*.747f,1.151f,-3.494f,.026f,2.302f,.15f);
        }
        B(Enamel,BathAxis,2.45f,-3.495f,1.48f,.3f,.13f,"Shower head");
        Panel(new(2.544f,1.586f,-3.425f),left*.33f,up*.421f,22);
        B(Ink,BathAxis,.006f,-3.495f,1.49f,.012f,.155f);
        B(0x87969a,4.305f,.92f,-1.72f,1.56f,1.84f,.43f);
        Hit("Lockers",new(4.305f,.926f,-1.784f),new(1.56f,1.852f,.56f));
        for(int i=0;i<3;i++){
            float y=.35f+.6f*i;
            B(0xc9c8c1,3.523f,y,-1.778f,.026f,.59f,.545f);
            B(Alloy,3.508f,y,-1.778f,.009f,.434f,.424f);
            B(0xd1d1cc,3.501f,y,-1.778f,.009f,.419f,.41f);
        }
        for(int row=0;row<3;row++)for(int col=0;col<4;col++){
            float x=3.72f+.39f*col,y=.355f+.6f*row;
            B(0x54616a,x,y,-1.94f,.373f,.572f,.014f);
            B(Enamel,x,y-.291f,-1.987f,.39f,.026f,.12f);
            B(Enamel,x-.189f,y,-1.987f,.016f,.598f,.12f);
            B(Alloy,x,y+.014f,-1.99f,.378f,.015f,.107f);
            float angle=(col,row) switch {(0,1)=>-71,(0,2)=>-47,(2,2)=>-84,(2,0)=>-19,(3,1)=>-24,_=>0};
            var q=Quaternion.Euler(0,angle,0);
            Vector3 hinge=new(x+.186f,y,-2.063f);
            void Face(int c,float a,float b,float z,float w,float h,float d)=>
                Box(c,hinge+q*new Vector3(a,b,z),new(w,h,d),q);
            Face(row==1?0x589dd3:0xd6d5cb,-.184f,0,0,.37f,.564f,.028f);
            Face(0x646e73,-.315f,0,-.018f,.045f,.096f,.019f);
            Face(Enamel,-.328f,0,-.036f,.014f,.08f,.025f);
            Ring(hinge+q*new Vector3(-.066f,.206f,-.017f),q*right,up,.029f,0,Ink,10);
            if(angle!=0){
                Hit("Locker door",hinge-q*right*.185f,new(.37f,.564f,.03f),q);
                Face(0xc6c6c1,-.184f,0,.015f,.367f,.55f,.007f);
                Face(0x858987,-.19f,-.119f,.021f,.172f,.207f,.016f);
                Face(0x444950,-.19f,.076f,.021f,.119f,.008f,.009f);
                Face(Zinc,-.154f,-.049f,.042f,.016f,.049f,.032f);
                Face(Zinc,-.318f,.036f,.026f,.032f,.042f,.042f);
            }
        }
        B(Enamel,4.305f,1.855f,-1.79f,1.575f,.03f,.567f);
        Pump(new(3.718f,1.871f,-1.91f),White);
        Pump(new(3.85f,1.871f,-1.84f),Sea,.197f);
        Bowl(new(3.314f,0,-1.895f),.184f,.314f,0xb9dede);
        Bowl(new(3.314f,.304f,-1.895f),.18f,.108f,Foam,true);
        for(int k=0;k<8;k++)B(k%2==0?Ink:0xffcf53,3.03f,.006f,-1.54f-.075f*k,.045f,.012f,.075f);
        foreach(int s in new[]{-1,1}){
            float x=BathAxis+s*.71f,wall=BathAxis+s*1.84f;
            B(0x8e8980,x+s*.566f,.009f,-6.23f,1.13f,.018f,5.34f);
            Tube(new(x,2.187f,-3.552f),new(x,2.187f,-8.892f),.019f);
            for(int i=0;i<=5;i++){
                float z=-3.586f-i*1.052f;
                FinishBox(Ash,x+s*.567f,1.083f,z,1.128f,1.957f,.036f,Grain,"Shower divider");
                FinishBox(0xd3c9bf,x+s*.014f,1.094f,z,.045f,2.034f,.144f,Grain);
                foreach(float offset in new[]{-.049f,.049f}){
                    Vector3 foot=new(x,.016f,z+offset);
                    Tube(foot,foot+up*.134f,.014f);
                    Tube(foot,foot+up*.019f,.035f);
                    Tube(foot+up*2.017f,foot+up*2.183f,.014f);
                }
                if(i==5)break;
                float mid=z-.526f;
                var source=new Vector3(wall,2.148f,mid);
                var neck=source-right*(s*.384f);
                Tube(source,neck,.016f);
                Tube(neck,neck+down*.072f,.018f);
                Ring(neck+down*.073f,right,forward,.051f,0,Ink,12);
                Tube(neck+down*.052f,neck+down*.072f,.05f);
                B(Zinc,wall-s*.04f,1.09f,mid,.081f,.083f,.253f);
                Tube(new(wall-s*.089f,1.09f,mid),new(wall-s*.089f,2.15f,mid),.012f);
                B(Ink,wall-s*.045f,1.47f,mid+.225f,.091f,.21f,.139f);
                Ring(new(wall-s*.3f,.021f,mid),right,forward,.073f,0,Ink);
                float width=(s,i) switch {(-1,1)=>.659f,(1,2)=>.785f,(1,0)=>.184f,_=>.283f+.056f*((i+1)%3)};
                float end=z-.962f;
                // Pleats gather at the rings and flare a little towards the free hem.
                Vector3 Cloth(int k,int l){
                    float t=k/16f,h=l/5f;
                    return new(x+s*(.034f*Mathf.Cos(k*Mathf.PI/2+.49f*Mathf.Sin(6*h+t*9+i))+.049f*Mathf.Sin(4*t+3*h+i)+.028f*h),
                        2.151f-2.027f*h+.028f*h*Mathf.Sin(11*t+i),
                        end+t*width+h*(.082f*t+.014f*Mathf.Sin(9*t+i)));
                }
                for(int k=0;k<16;k++){
                    if(k%4==0)Ring(new(x,2.177f,end+k*width/16),right,up,.037f,.028f,White,10);
                    for(int l=0;l<5;l++)Quad(0x108e98,Cloth(k,l),Cloth(k+1,l),Cloth(k+1,l+1),Cloth(k,l+1),
                        63,Fabric,.68f+.39f*Mathf.Cos((k+.15f)*Mathf.PI/2));
                }
                Hit("Curtain",new(x,1.135f,end+width/2+.025f),new(.089f,2.026f,width+.05f));
            }
        }
        Pump(new(4.235f,0,-5.81f),0x20a997);
        Bowl(new(3.231f,0,-6.968f),.181f,.095f,Foam,true);
    }

    static void Restroom()
    {
        const float face=-4.105f;
        B(0xaca9a4,-4.79f,.067f,-5.505f,1.48f,.134f,6.79f,"Stall podium",FloorTile);
        B(0x302f32,-4.834f,1.201f,-5.5f,1.366f,2.126f,6.671f);
        FinishBox(Zinc,face,2.337f,-5.5f,.063f,.045f,6.748f,Chrome);
        for(int j=0;j<=7;j++){
            float z=-2.14f-.96f*j;
            FinishBox(Ash,face,1.27f,z,.044f,2.1f,j==0?.215f:.234f,Grain);
            if(j==0)FinishBox(Ash,-4.829f,1.27f,z,1.391f,2.098f,.04f,Grain,"End panel");
            foreach(float dz in new[]{-.076f,.076f}){
                var p=new Vector3(face,.134f,z+dz);
                Tube(p,p+up*.14f,.012f);
                Tube(p,p+up*.014f,.035f,0xb18c60);
            }
            if(j==7)break;
            float mid=z-.48f;
            FinishBox(j%3==2?0xcabeb3:0xd2c6bb,face,1.19f,mid,.039f,1.94f,.711f,Grain,"Stall door");
            Badge(new(face+.024f,1.757f,mid),forward,j+1,.06f);
            foreach(float y in new[]{.447f,1.938f}){
                FinishBox(Zinc,face+.033f,y,z-.115f,.033f,.072f,.084f,Chrome);
                Tube(new(face+.058f,y-.044f,z-.115f),new(face+.058f,y+.044f,z-.115f),.01f);
            }
            var latch=new Vector3(face+.022f,1.08f,mid-.286f);
            Ring(latch,forward,up,.039f,0,Zinc,14,Chrome);
            Ring(latch+right*.004f,forward,up,.016f,0,Ink,12);
            Tube(latch-up*.095f,latch+right*.074f-up*.095f,.019f);
            Ring(latch+right*.074f-up*.095f,forward,up,.02f,0,Zinc,8);
        }
        Hit("Cubicle row",new(-4.83f,1.23f,-5.5f),new(1.36f,2.19f,6.72f));
        // Low service sink recessed beside door 1.
        B(Enamel,-5.31f,.168f,-1.805f,.208f,.336f,.224f);
        B(Enamel,-5.29f,.314f,-1.805f,.476f,.083f,.486f);
        B(0xc0c2b9,-5.29f,.36f,-1.805f,.446f,.017f,.445f);
        foreach(int s in new[]{-1,1}){
            B(Enamel,-5.29f,.448f,-1.805f+s*.229f,.475f,.236f,.043f);
            B(Enamel,-5.29f+s*.219f,.448f,-1.805f,.043f,.236f,.484f);
            B(White,-5.29f,.563f,-1.805f+s*.233f,.498f,.043f,.051f);
            B(White,-5.29f+s*.222f,.563f,-1.805f,.055f,.043f,.486f);
        }
        Hit("Mop basin",new(-5.29f,.291f,-1.805f),new(.49f,.582f,.51f));
        Tap(new(-5.523f,.824f,-1.805f),right);

        void Screen(float z)
        {
            var a=new Vector3(-1.85f,.236f,z);var b=a+left*.469f;
            var c=b+up*.8f;var d=c+new Vector3(.123f,.133f,0);var e=a+up*.933f;
            foreach(float off in new[]{-.013f,.013f}){
                var o=forward*off;
                Quad(0xa0948a,a+o,b+o,c+o,e+o,63,CrossGrain);
                Quad(0xa0948a,c+o,d+o,e+o,e+o,63,CrossGrain);
            }
            void Edge(Vector3 p,Vector3 q)=>Quad(0x716456,p+back*.013f,q+back*.013f,q+forward*.013f,p+forward*.013f);
            Edge(a,b);Edge(b,c);Edge(c,d);Edge(d,e);
            foreach(float y in new[]{.316f,1.087f})B(Zinc,-1.876f,y,z,.054f,.037f,.108f);
            Hit("Screen",a+new Vector3(-.2345f,.464f,0),new(.469f,.928f,.027f));
        }
        for(int j=0;j<6;j++){
            float z=-3.975f-.75f*j-(j>=4?.51f:0);
            if(j==0||j==4)Screen(z+.375f);
            Screen(z-.375f);
            Badge(new(-1.855f,1.49f,z),back,j+1);
            var tap=new Vector3(-1.85f,1.174f,z);
            Tube(tap,tap+left*.135f,.022f);
            Tube(tap+left*.135f,tap+left*.135f+down*.21f,.012f);
            Tube(tap+left*.122f+forward*.061f,tap+left*.122f+back*.061f,.018f);
            var o=new Vector3(-2.115f,.538f,z);
            Hit("Urinal",o+up*.123f+right*.019f,new(.491f,.71f,.36f));
            Tube(o+down*.209f,o+down*.076f,.065f,Enamel,0,12);
            B(Enamel,-1.909f,.729f,z,.119f,.56f,.337f);
            B(White,-1.955f,.98f,z,.17f,.056f,.338f);
            B(0xe7ebe6,-1.975f,.751f,z,.017f,.424f,.265f);
            for(int s=-1;s<=1;s+=2){
                float zz=z+s*.15f;
                Quad(Enamel,new(-1.95f,.47f,zz),new(-2.176f,.529f,zz),new(-2.061f,.969f,zz),new(-1.95f,.969f,zz));
                Quad(White,new(-2.176f,.529f,zz),new(-2.176f,.529f,zz-s*.028f),new(-2.061f,.969f,zz-s*.028f),new(-2.061f,.969f,zz));
            }
            Vector3 Ray(int i)=>new(.221f*Mathf.Cos(i*Mathf.PI/8),0,.18f*Mathf.Sin(i*Mathf.PI/8));
            for(int i=0;i<16;i++){
                var a=Ray(i);var b=Ray(i+1);
                Quad(Enamel,o+a,o+b,o+b*.9f+down*.06f,o+a*.9f+down*.06f,63,0,.82f+.15f*Mathf.Sin(i*.8f));
                Quad(Enamel,o+a*.9f+down*.06f,o+b*.9f+down*.06f,o+b*.457f+down*.126f,o+a*.457f+down*.126f,63,0,.78f);
                Quad(White,o+a,o+b,o+b*.84f,o+a*.84f);
                Quad(0xd4dcd9,o+a*.84f,o+b*.84f,o-down*.076f,o-down*.076f);
            }
        }
        FinishBox(Enamel,-2.057f,1.3f,-6.849f,.414f,2.6f,.456f,WallTile,"Riser");
        Panel(new(-1.856f,1.749f,-5.864f),back*.33f,up*.146f,18);
        Panel(new(-1.856f,1.683f,-5.485f),back*.252f,up*.265f,21);
    }
}
