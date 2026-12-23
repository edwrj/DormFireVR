using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using DormFire.Room416;
using static UnityEngine.Vector3;
using Obj=UnityEngine.Object;

// Coordinates in metres. Mirroring is baked, never applied as negative collider scale.
public static partial class CampusBuilder
{
    const string A="Assets/DormFire/Building/";
    public const string Scene="Assets/DormFire/Scenes/DormBuilding_Graybox.unity";
    const float H=3.4f, Link=12.6f;
    const int Wall=0xf3efe3, Frame=0x25333c, Rail=0x532f29, Tile=0xecd7ae,
        Stone=0xb8bab6, Red=0xcc826b, Cream=0xffe1ae, Jade=0x9dd8c7, White=0xffffff;
    static Material mat;
    static Transform group;
    static int mirror;
    static readonly List<Vector3> vertices=new(),uv=new();
    static readonly List<Color32> colors=new();
    static readonly List<int> faces=new();
    static Transform Node(string name,Transform parent,Vector3 pos=default)
    {
        var tr=new GameObject(name).transform;
        tr.SetParent(parent,false);tr.localPosition=pos;return tr;
    }
    static void Begin(Transform parent,string name,Vector3 pos=default,int sign=1)
    {
        group=Node(name,parent,pos);mirror=sign;
        vertices.Clear();uv.Clear();colors.Clear();faces.Clear();
    }
    static string PathOf(Transform t)=>t.parent?PathOf(t.parent)+"_"+t.name:t.name;
    static void End()
    {
        var path=A+"Meshes/"+PathOf(group)+".asset";
        var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if(!mesh){mesh=new Mesh();AssetDatabase.CreateAsset(mesh,path);}
        mesh.Clear();mesh.name=PathOf(group);
        mesh.SetVertices(vertices);mesh.SetColors(colors);mesh.SetUVs(0,uv);mesh.SetTriangles(faces,0);
        mesh.RecalculateBounds();EditorUtility.SetDirty(mesh);
        group.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
        var r=group.gameObject.AddComponent<MeshRenderer>();
        r.sharedMaterial=mat;r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
    }
    static Vector3 Flip(Vector3 p)=>new(p.x,p.y,p.z*mirror);
    static void Quad(int c,Vector3 a,Vector3 b,Vector3 d,Vector3 e,int icon=63,float grid=0,float shade=1)
    {
        int n=vertices.Count;
        vertices.Add(Flip(a));vertices.Add(Flip(b));vertices.Add(Flip(d));vertices.Add(Flip(e));
        Color col=new Color32((byte)(c>>16),(byte)(c>>8),(byte)c,255);
        col=col.linear*shade;col.a=1;
        for(int j=0;j<4;j++){
            var v=col;
            if(j<2 && d.y-a.y>1.3f && icon==63)v*=.78f;
            colors.Add(v);
            float u=j==1||j==2?.981f:.019f;
            uv.Add(new((icon%8+u)/8,1-(icon/8+(j<2?.981f:.019f))/8,grid));
        }
        faces.Add(n);faces.Add(n+1);faces.Add(n+2);faces.Add(n);faces.Add(n+2);faces.Add(n+3);
    }
    static void Panel(Vector3 p,Vector3 width,Vector3 height,int icon=63,int c=White,float grid=0,float shade=1)
    {
        var a=p-(width+height)/2;
        Quad(c,a,a+width,a+width+height,a+height,icon,grid,shade);
    }
    static void Sign(int icon,float x,float y,float z,float w,float h,int side=1)
        =>Panel(new(x,y,z),right*(w*side*mirror),up*h,icon);
    static void Hit(string name,Vector3 p,Vector3 size,Quaternion q=default)
    {
        var t=Node(name,group,Flip(p));
        if(q!=default)t.localRotation=new Quaternion(q.x*mirror,q.y*mirror,q.z,q.w);
        t.gameObject.AddComponent<BoxCollider>().size=size;
    }
    static void Box(int c,Vector3 p,Vector3 s,Quaternion q,string solid=null,float grid=0)
    {
        var x=q*right*s.x;var y=q*up*s.y;var z=q*forward*s.z;
        Panel(p+y/2,x,z,63,c,grid);
        Panel(p-y/2,x,z,63,c,grid,.78f);
        float tile=c==Porcelain && s.y>1?-.4f:0;
        Panel(p+z/2,x,y,63,c,tile,.92f);Panel(p-z/2,x,y,63,c,tile,.87f);
        Panel(p+x/2,z,y,63,c,tile*2,.76f);Panel(p-x/2,z,y,63,c,tile*2,.69f);
        if(solid!=null)Hit(solid,p,s,q);
    }
    static void B(int c,float x,float y,float z,float w,float h,float d,string solid=null,float grid=0)
        =>Box(c,new(x,y,z),new(w,h,d),Quaternion.identity,solid,grid);
    static void Number(int value,float x,float y,float z,int side,bool floor=false)
    {
        int dir=side*mirror;
        float k=floor?.21f:.105f;
        if(floor){
            B(Frame,x,y,z,.54f,.4f,.032f);
            Sign(value,x-dir*.114f,y,z-side*.018f,.23f,.35f,side);
            Sign(10,x+dir*.114f,y,z-side*.018f,.23f,.35f,side);return;
        }
        B(Frame,x,y,z,k*3.65f,k*1.8f,.032f);
        Sign(value/100,x-dir*k,y,z-side*.018f,k,k*1.48f,side);
        Sign(value/10%10,x,y,z-side*.018f,k,k*1.48f,side);
        Sign(value%10,x+dir*k,y,z-side*.018f,k,k*1.48f,side);

    }
    static void Light(float x,float y,float z)
    {
        B(0x839093,x,y,z,.64f,.065f,.64f);
        Panel(new(x,y-.034f,z),right*.57f,forward*.57f);
    }
    static void Notice(float x,float z,int side,int icon)
    {
        B(Frame,x,1.52f,z,1.72f,1.04f,.06f);
        Sign(icon,x,1.52f,z-side*.032f,1.64f,.97f,side);
    }
    const int Alloy=0xa6b1b6, Porcelain=0xeaf2ee, Oak=0xc2b5a5, Deep=0x156763;
    // Width .32, finished corridor face at 1.22. A leaf has its own collider and hinge anchor.
    static void Portal(float x,int side,int number)
    {
        foreach(int k in new[]{-1,1}){
            float cx=x+k*1.34f;
            if(side>0&&((x< -29&&k==1)||(x>25&&k==-1)||(Mathf.Abs(x-4.2f)<.1f&&k==1))){
                foreach(int n in new[]{-1,1})
                    B(Wall,cx+n*.5825f,1.6f,1.38f,.355f,3.2f,.32f,"Pier");
                B(Wall,cx,.126f,1.38f,.81f,.252f,.32f,"Plinth");
                B(Wall,cx,2.58f,1.38f,.81f,1.24f,.32f,"Head");
                Cabinet(cx);
            }else B(Wall,cx,1.6f,side*1.38f,1.52f,3.2f,.32f,"Reveal");
            B(Frame,x+k*.546f,1.36f,side*1.43f,.068f,2.72f,.105f);
            B(Frame,x+k*.256f,2.413f,side*1.46f,.512f,.51f,.04f);
            Panel(new(x+k*.265f,2.41f,side*1.435f),right*.445f,up*.45f,63,number%3==0?0xc6b699:0x81999f);
        }
        B(Wall,x,2.96f,side*1.38f,1.16f,.48f,.32f,"Head");
        B(Frame,x,2.684f,side*1.43f,1.11f,.072f,.105f);
        B(Frame,x,2.112f,side*1.43f,1.11f,.115f,.105f);
        for(int i=-2;i<=2;i++)B(Frame,x+i*.173f,2.41f,side*1.393f,.019f,.49f,.02f);
        Hit("Transom",new(x,2.39f,side*1.43f),new(1.16f,.66f,.105f));
        B(Frame,x,.005f,side*1.39f,1.16f,.01f,.34f);
        Number(number,x,2.112f,side*1.356f,side);
        // Standard bays keep their closed leaf.
        var hinge=new Vector3(x-.477f,0,side*1.435f);
        var rotation=Quaternion.identity;
        Node("Hinge_"+number,group,Flip(hinge));
        void Leaf(int color,float dx,float y,float dz,float w,float h,float depth,string hit=null)
            =>Box(color,hinge+rotation*new Vector3(dx,y,dz*side),new(w,h,depth),rotation,hit);
        Leaf(0x48515a,.477f,1.027f,0,1.014f,2.046f,.048f,"Door");
        foreach(int face in new[]{-1,1}){
            Leaf(Alloy,.897f,1.04f,face*.035f,.073f,.22f,.026f);
            Leaf(Frame,.897f,1,face*.051f,.018f,.031f,.013f);
            Leaf(Alloy,.897f,1.1f,face*.077f,.037f,.037f,.074f);
            Leaf(0xd7dbd8,.837f,1.1f,face*.115f,.16f,.031f,.032f);
        }
    }
    static void Cabinet(float x)
    {
        B(0x434b4f,x,1.106f,1.505f,.81f,1.708f,.07f);
        Hit("Hydrant",new(x,1.106f,1.37f),new(.81f,1.708f,.34f));
        foreach(int k in new[]{-1,1}){
            B(Alloy,x+k*.396f,1.106f,1.218f,.048f,1.768f,.062f);
            B(0xb83424,x+k*.15f,.595f,1.36f,.18f,.47f,.17f);
            B(Frame,x+k*.15f,.86f,1.36f,.14f,.07f,.11f);
            B(Cream,x+k*.15f,.64f,1.268f,.125f,.14f,.01f);
        }
        foreach(float y in new[]{.25f,.94f,1.96f})B(Alloy,x,y,1.218f,.82f,.056f,.062f);
        Sign(12,x,1.445f,1.39f,.712f,.91f);
        foreach(float y in new[]{.83f,1.84f}){
            B(0xbc3128,x,y,1.2f,.69f,.14f,.021f);
            for(int j=-3;j<=3;j++)Panel(new(x+j*.075f,y,1.187f),right*.04f,up*.054f,63,Cream);
            B(Alloy,x-.32f,y-.28f,1.184f,.025f,.13f,.03f);
        }
        for(int i=0;i<2;i++)Panel(new(x+.21f+i*.056f,1.11f,1.211f),right*.019f,up*1.61f,63,0xbad1d6);
        for(int i=-5;i<=5;i++)Panel(new(x+i*.084f,.005f,.88f),right*.084f,forward*.048f,63,i%2==0?Frame:0xffcf41);
    }
    static void Drum(float x,float z,float radius,int color)
    {
        Vector3 o=new(x,.48f,z);
        Vector3 Rim(float a)=>o+new Vector3(Mathf.Cos(a),Mathf.Sin(a),0)*radius;
        for(int i=0;i<16;i++)Quad(color,o,Rim(i*Mathf.PI/8),Rim((i+1)*Mathf.PI/8),o);
    }
    // The three wet bays sit at the tail on every floor.
    static void WetRooms(int sign)
    {
        const float m=-23.1f,w=2.8f;
        B(0xc9d2d1,m,-.1f,-5.21f,3*w,.2f,7.7f,"Wet floor",.4f);
        B(Porcelain,m,3.07f,-5.21f,3*w,.26f,7.7f,"Wet ceiling",.6f);
        B(Wall,m,2.91f,-1.36f,1.68f,.58f,.28f,"Wet head");
        Sign(32,m,2.77f,-1.208f,.78f,.23f,-1);
        foreach(int k in new[]{1,-1}){
            float edge=m+w*1.5f*k,div=m+w*.5f*k;
            B(Wall,(edge+m+k*.84f)/2,1.6f,-1.36f,1.5f*w-.84f,3.2f,.28f,"Wet front");
            B(Frame,(edge+m+k*.84f)/2,.07f,-1.205f,1.5f*w-.84f,.14f,.03f);
            B(Porcelain,edge-k*.07f,1.6f,-5.2f,.14f,3.2f,7.4f,"Wet side");
            B(Porcelain,div,1.5f,-1.99f,.14f,3,.98f,"Partition");
            B(Porcelain,div,1.5f,-6.59f,.14f,3,4.62f,"Partition");
            B(Porcelain,div,2.77f,-3.38f,.14f,.46f,1.8f,"Head");
            B(Frame,div,.006f,-3.38f,.2f,.012f,1.8f);
            foreach(float z in new[]{-2.48f,-4.28f})B(Alloy,div,1.27f,z,.18f,2.54f,.052f);
            bool bath=k==sign;
            Panel(new(div-k*.08f,2.7f,-3.38f),forward*(-.71f*k*sign),up*.23f,bath?19:21);
            float sink=div-k*.37f;
            B(0x889393,sink,.69f,-6.54f,.6f,.16f,4.08f);
            Hit("Basin",new(sink,.45f,-6.54f),new(.62f,.9f,4.08f));
            foreach(float z in new[]{-4.57f,-6.54f,-8.51f})B(Porcelain,sink,.44f,z,.6f,.88f,.14f);
            foreach(int r in new[]{-1,1})B(White,sink+r*.255f,.82f,-6.54f,.09f,.16f,4.08f);
            B(Alloy,div-k*.09f,1.72f,-6.54f,.048f,.94f,4.02f);
            B(0xb0cbd1,div-k*.12f,1.72f,-6.54f,.016f,.86f,3.94f);
            for(int j=0;j<5;j++){
                float z=-4.98f-j*.78f;
                B(Alloy,div-k*.2f,1.11f,z,.28f,.046f,.05f);
                B(Frame,div-k*.32f,1.07f,z,.04f,.09f,.04f);
                B(Alloy,div-k*.18f,1.16f,z,.04f,.1f,.035f);
            }
            B(Frame,div-k*.08f,.055f,-6.59f,.023f,.11f,4.62f);
            B(Frame,div+k*.08f,.055f,-6.59f,.023f,.11f,4.62f);
            const float depth=1.02f;
            float front=edge-k*(depth+.14f);
            for(int i=0;i<=5;i++){
                float z=-3.1f-i*1.09f;
                B(bath?Alloy:Oak,front+k*depth/2,1.17f,z,depth,2.14f,.048f,"Booth");
                if(i==5)break;
                z-=.545f;
                if(bath){
                    B(Alloy,front,2.22f,z,.035f,.035f,1.09f);
                    float curtain=i==0?.24f:.91f;
                    for(int j=0;j<8;j++){
                        var p=new Vector3(front+(j%2)*.054f,.13f,z-.54f+j*curtain/8);
                        var q=new Vector3(front+((j+1)%2)*.054f,.13f,p.z+curtain/8);
                        Quad(j%2==0?Deep:0x298781,p,q,q+up*2.06f,p+up*2.06f);
                    }
                    Hit("Curtain",new(front,1.15f,z-.54f+curtain/2),new(.1f,2.16f,curtain));
                    B(Alloy,edge-k*.19f,1.59f,z,.033f,1.05f,.033f);
                    B(Alloy,edge-k*.32f,2.1f,z,.29f,.04f,.04f);
                    B(Frame,edge-k*.45f,2.06f,z,.145f,.05f,.145f);
                    B(Alloy,edge-k*.21f,1.08f,z,.14f,.065f,.24f);
                    Panel(new(edge-k*.56f,.004f,z),right*.13f,forward*.13f,63,Frame);
                }else{
                    B(Oak,front,1.16f,z,.052f,2.11f,1.04f,"Stall door");
                    B(Alloy,front-k*.04f,1.12f,z+.39f,.063f,.12f,.07f);
                    B(Frame,front,2.26f,z,.07f,.048f,1.1f);
                    if(i>0){
                        float bx=div+k*.27f;
                        B(White,bx,.69f,z,.39f,.49f,.38f,"Urinal");
                        B(White,div+k*.14f,1.01f,z,.14f,.63f,.38f);
                        B(Stone,bx,.94f,z,.24f,.018f,.28f);
                        B(Alloy,bx,.36f,z,.056f,.18f,.076f);
                        B(0x427891,front-k*.03f,1.75f,z,.017f,.095f,.095f);
                        B(Alloy,div+k*.225f,1.22f,z,.03f,.09f,.06f);
                        B(Oak,div+k*.32f,1.05f,z+.524f,.52f,1.21f,.045f,"Screen");
                    }
                }
            }
        }
        for(int j=-1;j<=1;j++){
            float x=m+w*j;
            B(Porcelain,x,.58f,-8.98f,w,1.16f,.16f,"Sill");
            B(Porcelain,x,2.98f,-8.98f,w,.44f,.16f,"Head");
            Glazing(new(x,1.96f,-8.98f),right*w,1.6f,4);
            B(Stone,x,1.16f,-8.84f,w,.05f,.2f);
            for(int slot=-3;slot<=3;slot++)B(Alloy,x+slot*.058f,2.932f,-5.36f,.032f,.012f,.34f);
            foreach(float z in new[]{-3.36f,-6.9f})Light(x,2.9f,z);
        }
        {
            for(int j=-1;j<=1;j+=2){
                float x=m+j*.37f;
                B(White,x,.48f,-8.51f,.72f,.96f,.68f,"Washer");
                B(Frame,x,.856f,-8.16f,.39f,.09f,.02f);
                Drum(x,-8.16f,.28f,Alloy);Drum(x,-8.15f,.23f,Frame);
            }
            B(Stone,m,1,-8.51f,1.5f,.08f,.77f);
        }
    }
    // One sloped box per run. Offset along the normal so both ends meet the landings.
    static void Flight(Vector3 start,Vector3 finish,float width,int count,bool both, int inside=1)
    {
        Vector3 delta=finish-start, flat=new(delta.x,0,delta.z);
        Quaternion yaw=Quaternion.LookRotation(flat);
        Quaternion slope=Quaternion.LookRotation(delta);
        var mid=(start+finish)/2;
        float step=delta.y/count,run=flat.magnitude/count;
        Box(0x939898,mid-slope*up*.09f,new(width,.18f,delta.magnitude),slope,"Ramp");
        for(int j=0;j<count;j++){
            var p=start+delta*((j+.5f)/count);
            Panel(p+up*step*.5f,yaw*right*width,yaw*forward*run,63,0xc7c6bf);
            Panel(p-yaw*forward*(run*.5f),yaw*right*width,up*step,63,0x808889);
            Panel(p+up*(step*.5f+.002f)-yaw*forward*(run*.39f),yaw*right*width,yaw*forward*.033f,63,Frame);
        }
        foreach(int s in new[]{-1,1}){
            var offset=yaw*right*(s*(width/2-.045f));
            // Both inside edges meet at the stair well.
            if(!both && s!=inside)continue;
            var center=mid+offset;
            Box(both?Frame:Rail,center+up*1.04f,new(.084f,.075f,delta.magnitude),slope);
            Hit("Handrail",center+up*.48f,new(.095f,1.06f,delta.magnitude+.12f),slope);
            for(int j=0;j<count;j+=4){
                int span=Mathf.Min(4,count-j);
                Panel(start+offset+delta*((j+.5f*span)/count)+up*.5f,delta*(span/(float)count),up,15);
            }
        }
    }
    static void Guard(Vector3 basePoint,Vector3 width)
    {
        var p=basePoint+up*.55f;
        int n=Mathf.CeilToInt(width.magnitude/1.35f);
        for(int j=0;j<n;j++)Panel(p+width*((j+.5f)/n-.5f),width/n,up*1.08f,15);
        var size=new Vector3(Mathf.Abs(width.x)+.07f,1.13f,Mathf.Abs(width.z)+.07f);
        Hit("Guard",p,size);
        Box(Frame,p+up*.54f,new(size.x,.07f,size.z),Quaternion.identity);
    }
    static void TailStair(float x,int f)
    {
        const int a=1;
        float door=x+.28f*a;
        B(Stone,x,-.1f,-2.28f,4.2f,.2f,1.84f,"Landing",.5f);
        B(Wall,x,3.01f,-1.34f,4.2f,.78f,.24f,"Head");
        foreach(int k in new[]{-1,1}){
            float gap=1.12f-k*a*.28f;
            B(Wall,door+k*(.98f+gap/2),1.31f,-1.34f,gap,2.62f,.24f,"Jamb");
            B(Frame,door+k*.98f,1.31f,-1.34f,.068f,2.62f,.28f);
            B(0x49545b,door+k*.935f,1.29f,-1.93f,.065f,2.58f,.94f,"Open door");
            B(Stone,door+k*.89f,1.1f,-2.3f,.04f,.23f,.04f);
            B(Wall,x+k*2.02f,1.7f,-5.21f,.16f,3.4f,7.7f,"Stair wall");
            B(Frame,x+k*1.93f,.075f,-2.33f,.025f,.15f,1.74f);
            if(f<6)B(Frame,x+k*1.93f,1.78f,-7.75f,.025f,.16f,2.3f);
        }
        B(Frame,door,2.61f,-1.34f,2.02f,.07f,.28f);
        B(Frame,door,.003f,-1.34f,1.96f,.006f,.25f);
        Sign(33,door,2.78f,-1.21f,.63f,.2f,-1);
        Sign(18,door,2.8f,-1.47f,.72f,.24f);
        Number(f,x-a*1.43f,1.68f,-1.19f,-1,true);
        Number(f,x-a*1.43f,1.68f,-1.49f,1,true);
        Notice(x+3.17f,-1.18f,-1,13);
        Light(x,3.15f,-2.4f);
        if(f<6){
            Flight(new(x+a,0,-3.2f),new(x+a,1.7f,-6.6f),1.84f,10,false,a);
            Flight(new(x-a,1.7f,-6.6f),new(x-a,H,-3.2f),1.84f,10,false,a);
            B(Stone,x,1.6f,-7.75f,4.2f,.2f,2.3f,"Half landing",.5f);
            B(Frame,x,1.76f,-8.88f,3.9f,.12f,.05f);
            B(Wall,x,2.14f,-8.98f,4.2f,.88f,.16f,"Sill");
            B(Wall,x,4.84f,-8.98f,4.2f,.52f,.16f,"Lintel");
            const float w=3.52f;
            foreach(int k in new[]{-1,1})
                B(Wall,x+k*(1.05f+w/4),3.58f,-8.98f,2.1f-w/2,2,.16f,"Pier");
            Glazing(new(x,3.58f,-8.98f),right*w,2,4);
            B(Stone,x,2.56f,-8.86f,w+.1f,.06f,.19f);
            Sign(33,x,2.08f,-8.89f,.5f,.16f,-1);
            Guard(new(x,1.7f,-6.6f),right*.23f);
        }
        if(f==0){
            B(Wall,x,.85f,-8.98f,4.2f,1.7f,.16f,"Base");
            B(Stone,x,-.1f,-6.05f,4.2f,.2f,5.7f,"Underflight",.5f);
        }
        if(f==6){
            B(Wall,x,2.45f,-8.98f,4.2f,1.5f,.16f,"Top");
            Guard(new(x+a,0,-3.2f),right*1.89f);
        }
        Guard(new(x,0,-3.2f),right*.2f);
    }
    // Enter perpendicular to the flights. The landing runs to the facade;
    // the first flight climbs towards the end window, along the corridor axis.
    static void HeadStair(int f,bool endWindow)
    {
        const float door=20.22f, start=21.48f, end=24.88f;
        B(Stone,20.19f,-.1f,-5.21f,2.58f,.2f,7.7f,"Landing",.5f);
        B(Wall,18.98f,1.7f,-5.21f,.16f,H,7.7f,"Stair wall");
        B(Frame,19.07f,.075f,-5.21f,.024f,.15f,7.7f);
        // Enclosed service space between the gallery and the well.
        B(Wall,24.39f,1.7f,-3.90f,5.82f,H,.16f,"Stair wall");
        B(Wall,21.56f,1.7f,-2.59f,.16f,H,2.46f,"Return wall");
        B(Stone,24.39f,-.1f,-2.59f,5.82f,.2f,2.46f,"Slab");
        B(Wall,24.25f,1.7f,-1.34f,6.1f,H,.24f,"Jamb");
        B(Wall,19.07f,1.7f,-1.34f,.34f,H,.24f,"Jamb");
        B(Wall,door,3.01f,-1.34f,1.96f,.78f,.24f,"Head");
        foreach(int k in new[]{-1,1}){
            B(Frame,door+k*.98f,1.31f,-1.34f,.068f,2.62f,.28f);
            B(0x49545b,door+k*.935f,1.29f,-1.93f,.065f,2.58f,.94f,"Open door");
            B(Stone,door+k*.89f,1.1f,-2.3f,.04f,.23f,.04f);
        }
        B(Frame,door,2.61f,-1.34f,2.02f,.07f,.28f);
        B(Frame,door,.003f,-1.34f,1.96f,.006f,.25f);
        Sign(33,door,2.78f,-1.21f,.63f,.2f,-1);
        Number(f,21.83f,1.68f,-1.19f,-1,true);
        Number(f,20.18f,1.58f,-8.86f,-1,true);
        Notice(23.64f,-1.18f,-1,13);
        Light(20.2f,3.15f,-3.4f);
        Light(20.2f,3.15f,-7.2f);
        // Inner wall opposite the doorway and a narrow clerestory over the landing.
        B(Wall,20.19f,1.02f,-8.98f,2.58f,2.04f,.16f,"Sill");
        Glazing(new(20.19f,2.44f,-8.98f),right*2.58f,.8f,3);
        B(Wall,20.19f,3.12f,-8.98f,2.58f,.56f,.16f,"Head");
        B(Frame,20.19f,.08f,-8.88f,2.58f,.16f,.04f);
        if(endWindow){
            B(Wall,24.39f,1.7f,-8.55f,5.82f,H,1.02f,"Stair wall");
        }else{
            // After rotation the end abuts 003. Light the landing from the courtyard.
            B(Wall,23.18f,1.7f,-8.55f,3.4f,H,1.02f,"Stair wall");
            B(Wall,27.22f,1.7f,-5.99f,.16f,H,4.1f,"Party wall");
            B(Frame,27.12f,1.78f,-6.42f,.04f,.16f,4.96f);
            Panel(new(27.13f,2.08f,-5.99f),back*.5f,up*.16f,33);
            if(f==0)B(Wall,26.09f,.85f,-8.98f,2.42f,1.7f,.16f,"Base");
            if(f==6)B(Wall,26.09f,2.45f,-8.98f,2.42f,1.5f,.16f,"Top");
            if(f<6){
                B(Wall,26.09f,2.14f,-8.98f,2.42f,.88f,.16f,"Sill");
                B(Wall,26.09f,4.84f,-8.98f,2.42f,.52f,.16f,"Head");
                Glazing(new(26.09f,3.58f,-8.98f),right*2.42f,2,3);
                B(Stone,26.09f,2.56f,-8.86f,2.42f,.06f,.19f);
                Sign(33,26.09f,2.08f,-8.89f,.5f,.16f,-1);
            }
        }
        B(Wall,endWindow?27.38f:27.22f,1.7f,-2.65f,.16f,H,2.58f,"Gable");
        B(Wall,endWindow?27.38f:27.22f,1.7f,-8.55f,.16f,H,1.02f,"Gable");
        if(f<6){
            Flight(new(start,0,-7),new(end,1.7f,-7),1.84f,10,false,-1);
            Flight(new(end,1.7f,-5),new(start,H,-5),1.84f,10,false,-1);
            B(Stone,26.09f,1.6f,endWindow?-5.99f:-6.42f,2.42f,.2f,endWindow?4.1f:4.96f,"Half landing",.5f);
            Guard(new(end,1.7f,-6),forward*.22f);
            if(endWindow){
                B(Wall,27.38f,2.14f,-5.99f,.16f,.88f,4.1f,"Sill");
                B(Wall,27.38f,4.84f,-5.99f,.16f,.52f,4.1f,"Head");
                foreach(int k in new[]{-1,1})
                    B(Wall,27.38f,3.58f,-5.99f+k*1.85f,.16f,2,.4f,"Pier");
                Glazing(new(27.38f,3.58f,-5.99f),forward*3.3f,2,4);
                B(Stone,27.25f,2.56f,-5.99f,.19f,.06f,3.4f);
                B(Frame,27.28f,1.78f,-5.99f,.04f,.16f,4.1f);
                Panel(new(27.29f,2.08f,-5.99f),back*.5f*mirror,up*.16f,33);
            }
        }
        if(f==0){
            if(endWindow)B(Wall,27.38f,.85f,-5.99f,.16f,1.7f,4.1f,"Base");
            if(!endWindow)B(Stone,26.09f,-.1f,-8.47f,2.42f,.2f,.86f,"Underflight",.5f);
            B(Stone,24.39f,-.1f,-6,5.82f,.2f,4.08f,"Underflight",.5f);
        }
        if(f==6){
            if(endWindow)B(Wall,27.38f,2.45f,-5.99f,.16f,1.5f,4.1f,"Top");
            Guard(new(start,0,-7),forward*1.99f);
        }
        Guard(new(start,0,-6),forward*.22f);
    }

    static void Glazing(Vector3 center,Vector3 width,float h,int panes,bool open=false)
    {
        var dim=new Vector3(Mathf.Abs(width.x)+.075f,h,Mathf.Abs(width.z)+.075f);
        if(!open)Hit("Glass",center,dim);
        for(int j=0;j<=panes;j++)
            Box(Frame,center+width*((float)j/panes-.5f),new(.074f,h,.074f),Quaternion.identity);
        foreach(float y in new[]{-.49f,.22f,.49f})
            Box(Frame,center+up*(y*h),new(dim.x,.074f,dim.z),Quaternion.identity);
        if(!open){
            // Subtle paired reflection strips, keeping the outdoor view clear.
            for(int j=0;j<panes;j++){
                var p=center+width*((j+.35f)/panes-.5f);
                Panel(p,width*(.022f/panes),up*h*.95f,63,0xb2d3dc);
            }
        }
    }
    static void Bay(float x,int side,int number,bool player,bool passage)
    {
        float z=side*1.29f;
        if(passage){
            foreach(int s in new[]{-1,1}){
                B(Wall,x+s*1.8f,1.6f,z,.6f,3.2f,.14f,"Portal");
                B(Wall,x+s*1.58f,1.6f,-5.68f,.16f,3.2f,8.64f,"Link wall");
                B(Red,x+s*1.8f,1.6f,-8.98f,.6f,3.2f,.16f,"Reveal");

            }
            B(Tile,x,-.1f,-5.68f,4.2f,.2f,8.64f,"Link floor",.6f);
            B(Wall,x,3.3f,-9.53f,4.2f,.2f,.94f,"Link roof",.6f);
            for(int i=0;i<2;i++)Light(x,3.15f,-3.4f-i*4);
            B(Frame,x,2.95f,z,3,.5f,.17f,"Portal head");
            Sign(28,x,2.824f,-1.19f,.72f,.24f,-1);
            Panel(new(x+1.49f,1.6f,-5),back*2*mirror,up*1.15f,14);
            return;
        }
        if(player)
        {
            // The room owns the inside face, jambs, door and transom. Join its
            // asymmetric opening to the original gallery without a second leaf.
            float center=x-.47f;
            foreach(int k in new[]{-1,1})
            {
                float edge=x+k*2.1f, opening=center+k*.56f;
                float w=Mathf.Abs(edge-opening), mid=(edge+opening)*.5f;
                B(Wall,mid,1.6f,1.311f,w,3.2f,.182f,"Reveal");
                B(Frame,mid,.073f,1.205f,w,.146f,.03f);
                B(Frame,center+k*.545f,1.356f,1.423f,.042f,2.712f,.094f);
            }
            B(Wall,center,2.95f,1.311f,1.12f,.50f,.182f,"Head");
            B(Frame,center,2.104f,1.403f,1.10f,.11f,.105f);
            B(Frame,center,2.677f,1.416f,1.10f,.063f,.094f);
            for(int j=-2;j<=2;j++) B(Frame,center+j*.174f,2.4f,1.416f,.019f,.48f,.026f);
            Number(number,center,2.104f,1.326f,1);
            B(Stone,x,-.10f,1.44f,4.2f,.20f,.16f,"Threshold");
            B(Frame,center,.002f,1.442f,1.075f,.004f,.164f);
            // Complete the slab over 506 below the room's own finished floor.
            B(0xede3ce,x,-.16f,5.29f,4.2f,.08f,7.54f,"Soffit");
            return;
        }
        Portal(x,side,number);
        B(0xede3ce,x,-.10f,side*5.21f,4.2f,.20f,7.7f,"Slab");
        B(Wall,x+2.02f,1.6f,side*5.21f,.16f,3.2f,7.7f,"Partition");
        B(Cream,x,1.6f,side*7.56f,4.2f,3.2f,.14f,"Facade");
        Sign(16,x,1.28f,side*7.635f,2.86f,2.56f,-side);
        B(Red,x,.32f,side*8.99f,4.2f,.64f,.14f,"Parapet");
        Panel(new(x,.91f,side*8.99f),right*4.2f,up*.56f,15);
        B(Frame,x,1.2f,side*8.99f,4.2f,.045f,.09f);
        B(Wall,x+1.33f,2.31f,side*7.87f,.91f,.58f,.48f);
        Sign(17,x+1.33f,2.31f,side*8.115f,.89f,.55f,-side);
        foreach(int k in new[]{-1,1})B(Frame,x+k*1.33f,.073f,side*1.205f,1.54f,.146f,.03f);
    }

    const int PlayerNumber=606;
    const string Suite="21_6F_606";
    static float BayCenter(int i)=>(i-7)*4.2f;
    static void Bays(Transform level,int id,int f,int side)
    {
        int sign=id==21?1:-1;
        Begin(level,side>0?"Even":"Odd_Public",side>0?forward*(sign*.6f):zero,sign);
        for(int i=0;i<14;i++)
        {
            if(side<0&&(i<3||i>11||(f==1&&i==10)))continue;
            int n=f*100+(side>0?28:25)-2*i;
            Bay(BayCenter(i),side,n,id==21 && n==PlayerNumber,false);
        }
        End();
    }
    static void Wing(int id)
    {
        int sign=id==21?1:-1;
        var root=Node("Dorm"+id,null);
        Transform standard=null;
        for(int f=0;f<=6;f++){
            var level=Node(f+"F",root,up*(f*H));
            Begin(level,"Gallery",default,sign);
            B(Tile,-2.1f,-.1f,.3f,58.8f,.2f,3.32f,"Corridor",.608f);
            B(White,-2.1f,3.08f,.3f,58.8f,.24f,3.04f,"Ceiling",.6f);
            for(int i=0;i<14;i++){
                float x=(i-7)*4.2f;
                Light(x,2.925f,.3f);

                if(i==4||i==10)Notice(x-2.1f,1.78f,1,i==4?13:14);
                if(i==4||i==12)Sign(33,x+1.42f,.39f,1.81f,.57f,.22f);
            }
            foreach(int s in new[]{-1,1}){
                float end=-2.1f+29.48f*s;
                B(Red,end,1.7f,5.81f,.16f,3.4f,7.7f,"Gable");
                if(s<0)B(Red,end,1.7f,-5.21f,.16f,3.4f,7.7f,"Gable");
                if(f==0){
                    B(Wall,end,1.7f,.3f,.16f,3.4f,3.32f,"End doors");
                    Panel(new(end-s*.09f,1.2f,.3f),forward*(-s*1.96f*sign),up*2.4f,36);
                    Panel(new(end+s*.09f,1.2f,.3f),forward*(s*1.96f*sign),up*2.4f,36);
                }else{
                    B(Wall,end,.44f,.3f,.16f,.88f,3.32f,"Sill");
                    B(Cream,end,3.11f,.3f,.16f,.58f,3.32f,"Lintel");
                    Glazing(new(end,1.85f,.3f),forward*3.25f,1.94f,3);
                }
            }
            End();
            foreach(int side in new[]{1,-1}) Bays(level,id,f,side);
            if(f!=1 && standard){
                var copy=Obj.Instantiate(standard,level,false);copy.name="WetRooms";
            }else{
                Begin(level,"WetRooms",default,sign);
                if(f==1)Bay(Link,-1,0,false,true);
                WetRooms(sign);
                if(f==0)standard=group;
                End();
            }
            foreach(int i in new[]{0,13}){
                if(i==0){
                    Begin(level,"WestStair",default,sign);
                    TailStair(-29.4f,f);
                }else{
                    // Rotate rather than reflect: both doors lead to a left turn.
                    Begin(level,"EastStair",sign>0?zero:right*46.2f);
                    if(sign<0)group.localRotation=Quaternion.Euler(0,180,0);
                    HeadStair(f,sign>0);
                }
                End();
            }
        }
        Begin(root,"Roof");
        B(Stone,-2.1f,23.7f,.3f*sign,59.4f,.2f,19.16f,"Roof");
        foreach(int s in new[]{1,-1}){
            B(Cream,-2.1f,24.05f,s*9+(s==sign?.6f:0),59,.5f,.2f);
            B(Cream,-2.1f+s*29.45f,24.05f,.3f*sign,.2f,.5f,18.6f);
            B(Cream,-2.1f+s*29.49f,18,4.8f+.6f*sign,.29f,4,4);
            Panel(new(-2.1f+s*29.65f,18,4.8f+.6f*sign),forward*(s*3.7f),up*2, id==21?31:30);
            B(Red,s>0?23.1f:-29.4f,24.8f,-5*sign,s>0?8.2f:4.1f,2,6);
            B(Stone,s>0?23.1f:-29.4f,25.88f,-5*sign,s>0?8.6f:4.5f,.16f,6.5f);
        }
        End();
        Bake(root);
    }
    static void Bake(Transform root)
    {
        var prefab=PrefabUtility.SaveAsPrefabAsset(root.gameObject,A+root.name+".prefab");
        Obj.DestroyImmediate(root.gameObject);
        if(!prefab)throw new System.Exception("Prefab write failed");
    }
    // Hall coordinates local to courtyard centre. East is the main entrance.
    static void Hall()
    {
        var root=Node("Commons",null);
        Begin(root,"Atrium");
        B(0xc2c9c9,19,-.1f,0,16,.2f,20,"Hall",.8f);
        B(White,19,6.7f,0,16.5f,.2f,20.25f,"Roof",.6f);
        B(Tile,12.6f,3.3f,0,3.2f,.2f,20,"Bridge",.6f);
        Guard(new(14.16f,H,0),forward*13.82f);
        B(Frame,14.17f,3.24f,0,.12f,.24f,20);
        B(Cream,11.07f,.54f,0,.14f,1.08f,20,"Sill");
        B(Cream,11.07f,3.48f,0,.14f,1.94f,20,"Spandrel");
        B(Cream,11.07f,6.34f,0,.14f,.52f,20,"Lintel");
        Glazing(new(11.07f,1.795f,0),forward*20,1.43f,16);
        Glazing(new(11.07f,5.265f,0),forward*20,1.63f,16);
        for(int j=-2;j<=2;j++){
            foreach(float x in new[]{12.55f,17,21,25})Light(x,6.55f,j*4);
        }
        foreach(int s in new[]{1,-1}){
            B(Red,12.6f,1.6f,10.47f*s,4.2f,3.2f,.94f,"Link base");
            B(Red,19,1.6f,9.91f*s,16,3.2f,.18f,"Side");
            B(Wall,19,1.6f,9.8f*s,16,3.2f,.04f);
            B(Frame,19,.08f,9.77f*s,16,.16f,.025f);
            B(Wall,20.55f,4.9f,s*9.91f,12.9f,3.4f,.18f,"Upper");
            B(Wall,11.05f,4.9f,9.91f*s,.1f,3.4f,.18f,"Upper");
            B(Wall,12.6f,6.36f,9.91f*s,3,.48f,.18f,"Header");
            Sign(s==1?31:30,12.6f,6.35f,9.81f*s,1.27f,.43f,s);
            AtriumStairs(s);
            B(Red,26.92f,3.3f,s*8.69f,.16f,6.6f,2.62f,"Brick");
            for(int row=0;row<32;row++)
                Panel(new(27.007f,row*.2f+.1f,s*8.69f),forward*2.6f,up*.012f,63,0xb56950);
            B(Cream,26.92f,3.3f,s*7.2f,.2f,6.6f,.38f,"Reveal");
            Glazing(new(26.92f,1.55f,s*4.3f),forward*5.6f,3.1f,4);
            B(Frame,26.92f,1.55f,s*1.49f,.22f,3.1f,.13f,"Door frame");
            Glazing(new(27.66f,1.45f,s*1.46f),right*1.45f,2.9f,1);
            B(Cream,28.12f,1.25f,s*1.37f,.055f,.63f,.06f);
            B(Red,27,5.82f,s*8.6f,.24f,.26f,2.8f);
            B(Cream,28.3f,3.19f,s*4.75f,3.3f,.27f,.18f);
        }
        Glazing(new(26.92f,4.54f,0),forward*14.2f,2.58f,10);
        B(Cream,26.92f,6.21f,0,.24f,.78f,14.2f,"Band");
        B(Frame,28.35f,3.36f,0,3.74f,.24f,12.5f,"Canopy");
        Panel(new(27.06f,6.22f,0),forward*4.5f,up*.68f,26);
        AtriumDesk();
        End();
        Bake(root);
    }
    static void AtriumStairs(int s,bool inset=false)
    {
        // Five risers towards the side wall, then a quarter turn onto the long run.
        Flight(new(21.23f,0,s*4.9f),new(21.23f,.85f,s*6.92f),2.16f,5,true);
        B(Stone,21.23f,.75f,s*8,2.16f,.2f,2.16f,"Corner",.54f);
        Flight(new(20.15f,.85f,s*8),new(14.2f,H,s*8),2.16f,15,true);
        Guard(new(21.23f,.85f,s*9.04f),right*2.16f);
        Guard(new(22.27f,.85f,s*8),forward*2.16f);
        Guard(new(14.16f,H,s*(inset?9.15f:9.45f)),forward*(inset?.18f:.78f));
        B(Jade,15.1f,1.34f,s*8,.66f,2.68f,2,"Support");
        // Close the low wedge, keeping the high part under the flight accessible.
        B(Jade,18.65f,.34f,s*8,2.98f,.68f,2,"Support");
        B(Jade,17.56f,1.12f,s*8,.8f,.88f,2,"Support");
        foreach(int face in new[]{-1,1}){
            float z=s*8+face*1.005f;
            Quad(Jade,new(17.16f,0,z),new(20.15f,0,z),new(20.15f,.76f,z),new(17.16f,2.03f,z));
            float xx=21.23f+face*1.059f;
            Quad(Jade,new(xx,0,s*4.9f),new(xx,0,s*6.92f),new(xx,.77f,s*6.92f),new(xx,0,s*4.9f));
        }
        B(Jade,17.17f,1f,s*8,.045f,2,2,"Under stair");
        B(Jade,21.23f,.325f,s*8,2.12f,.65f,2.12f,"Plinth");
        B(White,19.22f,1.01f,s*6.27f,1.37f,2.02f,.92f,"Vending");
        B(Frame,19.22f,1.25f,s*5.8f,1.22f,1.32f,.04f);
        B(Frame,19.22f,.32f,s*5.8f,.76f,.23f,.04f);
        for(int j=0;j<4;j++)for(int k=-3;k<=3;k++)
            B(new[]{Jade,Red,Cream,Stone}[(j+k+4)%4],19.22f+k*.16f,.84f+j*.28f,s*5.774f,.11f,.2f,.03f);
        foreach(float x in new[]{15.2f,23.7f}){
            B(Jade,x,3.3f,s*5.38f,.83f,6.6f,.83f);
            B(Frame,x,.16f,s*5.38f,.93f,.32f,.93f);
            // A continuous outer envelope avoids a ledge at capsule knee height.
            Hit("Column",new(x,3.3f,s*5.38f),new(.93f,6.6f,.93f));
            B(0x629e95,x,6.38f,s*5.38f,1.01f,.44f,1.01f);
            B(White,x,3.66f,s*5.38f,.87f,.1f,.87f);
        }
        if(!inset)Notice(24.36f,s*9.74f,s,s==1?13:14);
    }
    static void AtriumDesk()
    {
        for(int j=-6;j<=6;j++){
            B(0x517d73,14.45f,1.52f,j*.434f,.027f,3.04f,.025f);
        }
        B(0x396662,14.32f,1.59f,0,.24f,3.18f,6,"Backdrop");
        Panel(new(14.47f,2.19f,0),forward*3.54f,up*.72f,25);
        B(0xb68054,16.48f,.54f,0,1,1.08f,5.66f,"Service");
        B(Cream,16.48f,1.12f,0,1.15f,.1f,5.8f,"Desk");
        B(Frame,16.98f,.22f,0,.03f,.3f,5.67f);
        for(int j=-2;j<=2;j+=2){
            B(Frame,16.42f,1.33f,j,.09f,.32f,.57f);
            B(0x558887,16.47f,1.33f,j,.02f,.23f,.5f);
        }
        B(Frame,16,.83f,-4.07f,.15f,1.66f,1.26f,"Display");
        Panel(new(16.09f,.98f,-4.07f),forward*1.2f,up*1.23f,13);
    }
    // Rebuild only the two dormitory prefabs in a disposable editor scene.
    // Keep Commons, Campus, the original room scene and both control rigs intact.
    [MenuItem("DormFire/Building/Rebuild interior prefabs in isolated copy")]
    public static void BakeScene()
    {
        if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        mat=AssetDatabase.LoadAssetAtPath<Material>(A+"Campus.mat");
        if(!mat)throw new System.Exception("Campus material missing");
        Wing(21);Wing(20);
        AssetDatabase.SaveAssets();
        InstallRoom();
    }

    // Migrate only the former player bay, its thin upstairs slab and 606.
    public static void Upgrade606()
    {
        if(!Application.isBatchMode)throw new System.Exception("Use an isolated copy");
        mat=AssetDatabase.LoadAssetAtPath<Material>(A+"Campus.mat");
        const string path=A+"Dorm21.prefab";
        using(var scope=new PrefabUtility.EditPrefabContentsScope(path))
        {
            var wing=scope.prefabContentsRoot.transform;
            for(int f=4;f<=6;f++)
            {
                var level=wing.Find(f+"F");
                Obj.DestroyImmediate(level.Find("Even").gameObject);
                Bays(level,21,f,1);
                group.SetSiblingIndex(1);
            }
        }
        AssetDatabase.SaveAssets();
        InstallRoom();
    }

    // The old distant blocks used a fixed window pitch, leaving the last row
    // above the roof of the two facades visible from 606. Keep the pane sizes.
    static void AlignWindowsAcrossBalcony()
    {
        var mesh=GameObject.Find("Campus").GetComponent<MeshFilter>().sharedMesh;
        var points=mesh.vertices;
        bool dirty=false;
        foreach(var block in GameObject.Find("Campus").GetComponentsInChildren<BoxCollider>())
        {
            if(block.name!="Campus block" || Mathf.Abs(block.transform.position.z-38)>.01f) continue;
            float x=block.transform.position.x, roof=block.bounds.max.y;
            var panes=new List<int>();
            float highest=0;
            for(int j=0;j<points.Length;j+=4)
            {
                var middle=(points[j]+points[j+2])*.5f;
                if(Mathf.Abs(middle.x-x)>18 || Mathf.Abs(middle.z-30.49f)>.002f ||
                    Mathf.Abs(Mathf.Abs(points[j].y-points[j+2].y)-1.75f)>.002f) continue;
                panes.Add(j);
                highest=Mathf.Max(highest,middle.y);
            }
            if(highest+.875f<=roof) continue;
            foreach(int j in panes)
            {
                float shift=((points[j].y+points[j+2].y)*.5f-1.8f)*(highest-roof+1.6f)/(highest-1.8f);
                for(int k=0;k<4;k++)points[j+k].y-=shift;
            }
            dirty=true;
            Debug.Log($"606 skyline x={x} roof={roof} window count={panes.Count}");
        }
        if(!dirty)return;
        mesh.vertices=points;
        mesh.RecalculateBounds();
        EditorUtility.SetDirty(mesh);
    }

    static void InstallRoom()
    {
        var scene=EditorSceneManager.OpenScene(Scene);
        AlignWindowsAcrossBalcony();
        var template=EditorSceneManager.OpenScene("Assets/DormFire/Scenes/DormRoom_416.unity",OpenSceneMode.Additive);
        Transform Source(string key)=>template.GetRootGameObjects().Single(o=>o.name==key).transform;
        var room=Source("Room416");
        var rig=room.GetComponent<Interaction416>();
        var spawn=Source("C_Ground");
        var preview=Source("Preview");
        var old=scene.GetRootGameObjects().Single(o=>o.name=="21_4F_416" || o.name==Suite);
        Obj.DestroyImmediate(old);
        foreach(var t in new[]{room,spawn,preview}) SceneManager.MoveGameObjectToScene(t.gameObject,scene);
        EditorSceneManager.CloseScene(template,true);
        spawn.SetParent(room,false);
        preview.SetParent(room,false);
        room.name=Suite;
        room.position=new(BayCenter((28-PlayerNumber%100)/2),PlayerNumber/100*H,2.14f);
        spawn.localPosition=new(.08f,0,1.22f);
        spawn.localRotation=Quaternion.Euler(0,180,0);
        preview.SetPositionAndRotation(room.position+new Vector3(-1.57f,1.57f,-2.81f),
            Quaternion.LookRotation(new Vector3(1.1f,-.23f,2.81f)));
        Obj.DestroyImmediate(room.Find("Entry/Threshold").gameObject);
        FitEntry606(rig);
        RenderSettings.skybox=AssetDatabase.LoadAssetAtPath<Material>("Assets/DormFire/Room416/Morning.mat");
        EditorSceneManager.MarkSceneDirty(scene);
        AssetDatabase.SaveAssets();
        if(!EditorSceneManager.SaveScene(scene))throw new System.Exception("Scene save failed");
        Debug.Log("CAMPUS BAKED "+room.name+" at "+room.position);
    }
}
