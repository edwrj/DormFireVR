using UnityEngine;
using static UnityEngine.Vector3;

// A few fixed, simplified cycles give the alley a human scale. Keep the
// central lane, both doors and the surfaces at the window free of props.
public static partial class CampusBuilder
{
    static void CourtParking()
    {
        int[] enamel={0x2a505b,0x328489,0x984b3a,0x404856,0x4d8b89,0x325168};
        int current=0;
        void Park(float x,float z,int dir,bool box=false){
            var pos=new Vector3(x,PaveY,z);
            Vector3 P(float u,float y,float v=0)=>pos+new Vector3(dir*u,y,v);
            int paint=enamel[current++%enamel.Length];
            const int black=0x2e3336;
            float r=box?.272f:.317f;
            Hit("Parked cycle",P(0,.56f),new(1.73f,1.116f,.546f));
            foreach(float u in new[]{-.522f,.522f}){
                var p=P(u,r);
                foreach(float side in new[]{-.022f,.022f}){
                    Ring(p+forward*side,right,up,r,r-.039f,0x252c2f,20);
                    Ring(p+forward*side,right,up,r-.038f,r-.052f,0x9ca6ab,20);
                }
                Tube(p+back*.022f,p+forward*.022f,r,black,0,20);
                Tube(p+back*.022f,p+forward*.022f,r-.04f,0x687782,0,20);
                for(int j=0;j<7;j++){
                    var a=(right*Mathf.Cos(Mathf.PI*j/7)+up*Mathf.Sin(Mathf.PI*j/7))*(r-.039f);
                    Rod(p-a,p+a,.006f,0x98a5aa);
                }
                Tube(p+back*.066f,p+forward*.066f,.043f,black,0,10);
            }
            var hub=P(-.058f,r-.012f);
            var seat=P(-.183f,.778f);
            var fork=P(.32f,.79f);
            var stem=P(.29f,1.022f);
            Rod(hub,seat,.047f,paint);
            Rod(hub,fork,.057f,paint);
            Rod(hub,P(-.522f,r),.028f,paint);
            Rod(seat,P(-.522f,r),.028f,paint);
            Rod(seat+down*.078f,fork,.041f,paint);
            Rod(fork,stem,.026f,Steel);
            Rod(seat,seat+up*.122f,.029f,Steel);
            Box(black,seat+up*.14f,new(.229f,.063f,.134f),Quaternion.identity);
            Rod(stem+back*.252f,stem+forward*.252f,.026f,Steel);
            foreach(int side in new[]{-1,1}){
                Rod(fork,P(.522f,r,side*.05f),.031f,paint);
                var grip=stem+forward*(side*.248f);
                Rod(grip,grip+left*(.127f*dir)+up*.023f,.04f,black);
                var pedal=hub+up*(.143f*side)+forward*(.096f*side);
                Rod(hub,pedal,.022f,Steel);
                B(black,pedal.x,pedal.y,pedal.z,.111f,.024f,.09f);
            }
            Ring(hub,right,up,.117f,.092f,Steel,12);
            B(0x46545a,x-.472f*dir,PaveY+r*2+.099f,z,.383f,.039f,.24f);
            Rod(P(-.54f,r*2+.09f),P(-.522f,r),.019f,0x505257);
            if(box){
                B(paint,x-.50f*dir,PaveY+.774f,z,.62f,.25f,.413f);
                B(black,x-.50f*dir,PaveY+.921f,z,.648f,.051f,.44f);
                B(0x8c4b47,x-.73f*dir,PaveY+.727f,z,.21f,.078f,.44f);
            }else{
                Vector3 c=P(.522f,.816f);
                B(0x414d50,c.x,c.y,c.z,.32f,.205f,.311f);
                B(0x202a32,c.x,PaveY+.92f,c.z,.313f,.013f,.292f);
                for(int j=-2;j<=2;j++)
                    B(0x5f6765,c.x+j*.056f,c.y,c.z,.012f,.19f,.317f);
                Rod(P(.522f,r),c,.016f,0x404850);
            }
            Rod(hub,P(-.211f,.006f,.144f),.018f,black);
        }
        Park(20.22f,-12.721f,1);
        Park(22.38f,-12.618f,-1);
        Park(25.22f,-12.736f,1);
        Park(15.91f,-10.49f,1,true);
        Park(13.17f,-12.75f,-1,true);
        Park(21.56f,-27.31f,-1);
    }
}
