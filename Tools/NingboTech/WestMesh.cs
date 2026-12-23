using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using System;
using System.Collections.Generic;
using System.Globalization;
using static UnityEngine.Vector3;

// Metres, from the foot of the facade on its centre line. +z looks into campus.
public static partial class WestGate
{
    const string Dir="Assets/DormFire/NingboTech/WestGate/";
    static Transform root;
    static readonly Dictionary<string,Batch> parts=new();
    static readonly Dictionary<string,Color32> palette=new();
    static Color32 Ink(string s){
        if(!palette.TryGetValue(s,out var c)){
            uint n=uint.Parse(s,NumberStyles.HexNumber,CultureInfo.InvariantCulture);
            palette[s]=c=new Color32((byte)(n>>16),(byte)(n>>8),(byte)n,255);
        }
        return c;
    }
    static T Store<T>(T item,string file) where T:UnityEngine.Object{
        string path=Dir+file;
        var old=AssetDatabase.LoadAssetAtPath<T>(path);
        if(!old){AssetDatabase.CreateAsset(item,path);return item;}
        EditorUtility.CopySerialized(item,old);UnityEngine.Object.DestroyImmediate(item);
        EditorUtility.SetDirty(old);return old;
    }
    sealed class Batch{
        public readonly List<Vector3> p=new(),uv=new();
        public readonly List<int> tri=new();
        readonly List<Color32> colors=new();
        public void Add(Vector3 v,Vector3 st,Color32 c){p.Add(v);uv.Add(st);colors.Add(c);}
        public void Triangle(int a,int b,int c){tri.Add(a);tri.Add(b);tri.Add(c);}
        public void Face(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color32 col,float kind=0){
            int n=p.Count;var k=new Vector3(0,0,kind);
            Add(a,k,col);Add(b,k,col);Add(c,k,col);Add(d,k,col);
            Triangle(n,n+1,n+2);Triangle(n,n+2,n+3);
        }
        public void Save(string name,Material mat){
            var m=new Mesh{name=name};
            if(p.Count>65535)m.indexFormat=IndexFormat.UInt32;
            m.SetVertices(p);m.SetColors(colors);m.SetUVs(0,uv);m.SetTriangles(tri,0);m.RecalculateBounds();
            m=Store(m,name+".asset");
            var obj=new GameObject(name);
            obj.transform.SetParent(root,false);
            obj.AddComponent<MeshFilter>().sharedMesh=m;
            var r=obj.AddComponent<MeshRenderer>();r.sharedMaterial=mat;
            r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;
            r.lightProbeUsage=LightProbeUsage.Off;r.reflectionProbeUsage=ReflectionProbeUsage.Off;
        }
    }
    static Batch Part(string name){
        if(!parts.TryGetValue(name,out var p))parts[name]=p=new Batch();
        return p;
    }
    static void Block(string g,Vector3 o,Vector3 a,Vector3 b,Vector3 d,string hex,float kind=0){
        var m=Part(g);var k=Ink(hex);
        void Side(Vector3 u,Vector3 v,Vector3 z){
            var c=o-z;
            m.Face(c-u-v,c-u+v,c+u+v,c+u-v,k,kind);
            c=o+z;
            m.Face(c-u-v,c+u-v,c+u+v,c-u+v,k,kind);
        }
        Side(a,b,d);Side(d,a,b);Side(b,d,a);
    }
    static void Box(string g,float x,float y,float z,float w,float h,float d,string hex,float kind=0){
        Block(g,new(x,y,z),right*(w*.5f),up*(h*.5f),forward*(d*.5f),hex,kind);
    }
    static void Beam(string g,Vector3 a,Vector3 b,float w,float d,string hex){
        var dir=(b-a).normalized;
        var across=Cross(dir,Mathf.Abs(dir.z)>.98f?right:forward).normalized;
        Block(g,(a+b)*.5f,across*w*.5f,(b-a)*.5f,Cross(across,dir)*d*.5f,hex);
    }
    static void Rod(string g,Vector3 a,Vector3 b,float radius,string hex,int sides=10)
        =>Tube(g,a,b,radius,radius,hex,sides);
    static void Tube(string g,Vector3 a,Vector3 b,float r1,float r2,string hex,int sides=16){
        var m=Part(g);var c=Ink(hex);var t=(b-a).normalized;
        var u=Cross(t,Mathf.Abs(t.y)>.9f?forward:up).normalized;
        var v=Cross(t,u);
        int start=m.p.Count;
        for(int i=0;i<sides;i++){
            float phi=i*Mathf.PI*2/sides;
            var n=u*Mathf.Cos(phi)+v*Mathf.Sin(phi);
            m.Add(a+n*r1,zero,c);m.Add(b+n*r2,zero,c);
            int s=start+i*2,e=start+(i+1)%sides*2;
            m.Triangle(s,e,s+1);m.Triangle(e,e+1,s+1);
            if(i>0 && i<sides-1){m.Triangle(start,e,s);m.Triangle(start+1,s+1,e+1);}
        }
    }
    static void Barrier(float x,float y,float z,float w,float h,float depth){
        var c=root.gameObject.AddComponent<BoxCollider>();c.center=new(x,y,z);c.size=new(w,h,depth);
    }
}
