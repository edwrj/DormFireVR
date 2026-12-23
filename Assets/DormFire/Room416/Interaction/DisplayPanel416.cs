using System.Collections.Generic;
using UnityEngine;

namespace DormFire.Room416
{
    // Static Chinese captions cut from one atlas. One draw call, no dependency on
    // Android system fonts, UI event modules, or a full-screen stereo canvas.
    sealed class DisplayPanel416
    {
        const string Glyphs="画面设置预流畅均衡高清自定义晰度镜倒影接触阴材质细节帧率显示开关低完整简化右摇杆上下选择左调闭方向键0123456789%BFPS<>·游戏迷你无人机飞行升降空格加速刹车鼠标扳移动转回起点WADCtrlhifkm/限视角制返握翻进入按住可后用距与载控远景植被街具离寝室垂直野恢复本页默认值水平灵敏反物件拖或滚轮见范围仅响环.°";
        readonly List<Vector3> points=new(512);
        readonly List<Vector2> uv=new(512);
        readonly List<Color32> colors=new(512);
        readonly List<int> triangles=new(768);
        readonly Mesh mesh;
        readonly Material material;
        readonly GameObject panel;
        static readonly Color32 Paper=new(245,251,255,255), Mint=new(55,235,177,255),
            Muted=new(156,192,208,255), Ink=new(3,7,11,252), Active=new(6,36,41,255);

        internal DisplayPanel416(Transform eye)
        {
            panel=new GameObject("Display settings",typeof(MeshFilter),typeof(MeshRenderer));
            panel.transform.SetParent(eye,false);
            panel.transform.localPosition=Vector3.forward*1.35f;
            mesh=new Mesh{name="Settings overlay"};
            mesh.MarkDynamic();
            panel.GetComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=panel.GetComponent<MeshRenderer>();
            renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows=false;
            material=new Material(Resources.Load<Shader>("RoomDisplay"));
            material.mainTexture=Resources.Load<Texture2D>("RoomGlyphs");
            renderer.sharedMaterial=material;
        }

        internal void Dispose()
        {
            Object.Destroy(mesh);
            Object.Destroy(material);
            Object.Destroy(panel);
        }

        void Quad(float x,float y,float w,float h,Color32 color,int glyph=-1)
        {
            int start=points.Count;
            float u=(glyph%16)/16f,v=1-(glyph/16)/16f;
            for(int j=0;j<4;j++)
            {
                int dx=j==1||j==2?1:0,dy=j>=2?1:0;
                points.Add(new Vector3(x+w*dx,-y-h*dy,0)*.00148f);
                colors.Add(color);
                uv.Add(glyph<0 ? new Vector2(.97f,.03f) :
                    new Vector2(u+(.02f+dx*.96f)/16,v-(.02f+dy*.96f)/16));
            }
            triangles.Add(start);triangles.Add(start+1);triangles.Add(start+2);
            triangles.Add(start);triangles.Add(start+2);triangles.Add(start+3);
        }

        void Text(string text,float x,float y,float size,Color32 color,bool right=false)
        {
            float Advance(char c)=>c==' '?size*.36f:c=='%'?size*.8f:c<128?size*.53f:size*.86f;
            if(right)foreach(char c in text)x-=Advance(c);
            foreach(char c in text)
            {
                float step=Advance(c);
                int glyph=Glyphs.IndexOf(c);
                if(glyph>=0)Quad(x+(step-size)*.5f,y-size*.5f,size,size,color,glyph);
                x+=step;
            }
        }

        static readonly string[][] Pages={
            new[]{"画面预设","","镜面倒影","接触阴影","材质细节","帧率显示","视距与加载","鼠标控制","无人机设置"},
            new[]{"远景视距","植被与街具加载距离","寝室预加载距离","垂直视野","恢复本页默认值","返回游戏设置"},
            new[]{"水平灵敏度","垂直灵敏度","反转上下视角","物件拖动灵敏度","无人机灵敏度","恢复本页默认值","返回游戏设置"},
            new[]{"迷你无人机","速度上限","视角限制","返回游戏设置"}
        };
        static readonly string[] Titles={"游戏设置","视距与加载","鼠标控制","无人机设置"};
        static readonly string[] Notes={"方向键或鼠标滚轮调整","远景视距限制可见范围","反转仅影响环视与飞行","WASD 飞行   Shift 加速   右键刹车"};
        internal static float PCScale(Camera cam)=>
            2*1.35f*Mathf.Tan(cam.fieldOfView*Mathf.Deg2Rad*.5f)*Mathf.Min(.00133f,cam.aspect*.0013f);
        internal void Resize(Camera cam)
        {
            panel.transform.localScale=Vector3.one*(cam?PCScale(cam)/.00148f:1);
        }
        static int Y(int page,int i)=>-177+(page==0 && i>1?i-1:i)*51;
        internal static int Hit(int page,float y)
        {
            for(int i=0;i<Pages[page].Length;i++)
                if(!(page==0 && i==1) && Mathf.Abs(y-Y(page,i))<25)return i;
            return -1;
        }
        internal static bool Adjustable(int page,int i)=>page==0?i<6:
            i<Pages[page].Length-(page==3?1:2);

        void Desktop(int page,int row,string[] values,string counter)
        {
            Quad(-336,-310,672,620,Ink);
            Quad(-302,-273,6,37,Mint);
            Text(Titles[page],-278,-256,43,Paper);
            Text(counter,301,-256,31,Mint,true);
            Quad(-302,-217,604,2,Active);
            for(int i=0;i<values.Length;i++)
            {
                if(page==0 && i==1)continue;
                int y=Y(page,i);
                bool focus=i==row;
                if(focus)
                {
                    Quad(-311,y-24,622,48,Active);
                    Quad(-311,y-24,4,48,Mint);
                }
                bool back=page!=0 && i==values.Length-1;
                Text((back?"< ":"")+Pages[page][i],-288,y,31,focus?Paper:Muted);
                if(Adjustable(page,i))
                {
                    Text("<",91,y,31,focus?Mint:Muted);
                    Text(values[i],252,y,31,focus?Mint:Paper,true);
                }
                else if(page==0 && i==8)Text(values[i],252,y,29,Muted,true);
                if(!back)Text(">",280,y,31,focus?Mint:Muted);
            }
            Quad(-302,222,604,2,Active);
            Text(Notes[page],-296,264,24,Muted);
            Text("F2 关闭",298,264,25,Mint,true);
        }

        internal void Draw(bool open,bool showFps,int fps,int row,bool vr,bool drone,string[] values,
            int speed,int limitKmh,bool impact,int page)
        {
            panel.SetActive(open || showFps || speed>=0);
            if(!panel.activeSelf)return;
            points.Clear();uv.Clear();triangles.Clear();colors.Clear();
            string counter=fps>0?fps+" FPS":"FPS";
            if(open && !vr)Desktop(page,row,values,counter);
            else if(open)
            {
                Quad(-309,-290,618,580,Ink);
                Quad(-276,-257,6,34,Mint);
                Text(drone?"无人机设置":"游戏设置",-252,-240,43,Paper);
                Text(counter,271,-240,33,Mint,true);
                Quad(-274,-204,548,1,Active);
                for(int i=0;i<values.Length;i++)
                {
                    if(!drone && !vr && i==1)continue;
                    int y=drone?DroneRows[i]:-171+(vr?i*56:(i==0?0:i-1)*67);
                    bool focus=i==row;
                    bool enter=!drone && i==6, back=drone && i==3;
                    if(focus)Quad(-285,y-27,570,54,Active);
                    if(back)
                    {
                        Text("< 返回游戏设置",-261,y,31,focus?Mint:Muted);
                        continue;
                    }
                    if(focus && !enter)Text("<",drone?48:92,y,34,Mint);
                    if(focus || enter)Text(">",246,y,34,focus?Mint:Muted);
                    Text(drone?DroneCaptions[i]:Captions[i],-261,y,35,focus?Paper:Muted);
                    Text(values[i],218,y,35,focus?Mint:Paper,true);
                }
                if(drone)
                {
                    for(int i=0;i<Flight416.MaxKmh/Flight416.StepKmh;i++)
                        Quad(-261+44*i,-46,40,6,i*Flight416.StepKmh<limitKmh?Mint:Active);
                    Text(vr?"关闭后可用右杆上下翻转":"关闭后可用鼠标上下翻转",-258,77,24,Muted);
                    Quad(-274,112,548,1,Active);
                }
                Quad(-274,206,548,1,Active);
                if(drone)
                {
                    Text(vr?"左杆移动 右杆转向":"WASD 飞行 鼠标转向",-272,229,23,Paper);
                    Text(vr?"右扳机加速 左扳机刹车":"Shift 加速 鼠标右键刹车",-272,261,23,Muted);
                    Text("关机回起点",270,229,22,Muted,true);
                }
                else if(row==6)Text(vr?"右摇杆向右 进入设置":"方向键向右 进入设置",-272,248,25,Paper);
                else Text(vr?"右摇杆 上下选择 左右调整":"方向键 上下选择 左右调整",-272,248,25,Muted);
                Text(vr?"B 关闭":"F2 关闭",270,257,27,Mint,true);
            }
            else
            {
                if(showFps)
                {
                    Quad(-66,-354,132,42,Ink);
                    Text(counter,53,-333,29,Mint,true);
                }
                if(speed>=0)
                {
                    Color32 accent=impact?new Color32(255,136,67,255):Mint;
                    if(!vr)
                    {
                        Quad(-13,-1,8,2,accent);
                        Quad(5,-1,8,2,accent);
                        Quad(-1,-1,2,2,Paper);
                    }
                    Quad(-100,277,200,51,new Color32(3,13,19,198));
                    Text(speed.ToString(),-12,301,36,Paper,true);
                    Text("km/h",0,302,24,Muted);
                    Quad(-100,324,200,4,Active);
                    Quad(-100,324,200f*speed/limitKmh,4,accent);
                    Quad(-100,277,4,47,accent);
                }
            }
            mesh.Clear();
            mesh.SetVertices(points);mesh.SetUVs(0,uv);mesh.SetColors(colors);
            mesh.SetTriangles(triangles,0);
        }
        static readonly string[] Captions={"画面预设","清晰度","镜面倒影","接触阴影","材质细节","帧率显示","无人机设置"};
        static readonly string[] DroneCaptions={"迷你无人机","速度上限","视角限制"};
        static readonly int[] DroneRows={-163,-89,32,158};
    }
}
