using DormFire.Desktop;
using UnityEngine;
using UnityEngine.InputSystem;

namespace DormFire.Room416
{
    internal sealed partial class Display416
    {
        DesktopPlayer desktop;
        Camera lens;
        RoomStream416 rooms;
        CampusDetails campus;
        int page;
        int far, scenery, preheat, angle, horizontal, vertical, drag, drone;
        bool inverted;
        readonly string[] distances=new string[6], controls=new string[7];
        internal float DragScale=>desktop?drag*.01f:1;
        int Page=>droneMenu?3:page;
        string[] Labels=>droneMenu?droneValues:page==1?distances:page==2?controls:values;

        void InitPC(Camera view,DesktopPlayer pc)
        {
            desktop=pc;
            lens=view;
            rooms=FindFirstObjectByType<RoomStream416>();
            campus=new CampusDetails(GameObject.Find("NingboTech"));
            int Read(string key,int fallback,int min,int max)=>
                Mathf.Clamp(PlayerPrefs.GetInt(prefix+key,fallback),min,max);
            far=Read("far",800,100,2000);
            scenery=Read("scenery",250,50,1000);
            preheat=Read("preheat",65,35,120);
            angle=Read("angle",70,55,95);
            horizontal=Read("horizontal",100,10,300);
            vertical=Read("vertical",100,10,300);
            drag=Read("drag",100,10,300);
            drone=Read("drone",100,10,300);
            inverted=Read("invert",0,0,1)!=0;
            ApplyPC();
        }

        void SavePC()
        {
            PlayerPrefs.SetInt(prefix+"far",far);
            PlayerPrefs.SetInt(prefix+"scenery",scenery);
            PlayerPrefs.SetInt(prefix+"preheat",preheat);
            PlayerPrefs.SetInt(prefix+"angle",angle);
            PlayerPrefs.SetInt(prefix+"horizontal",horizontal);
            PlayerPrefs.SetInt(prefix+"vertical",vertical);
            PlayerPrefs.SetInt(prefix+"drag",drag);
            PlayerPrefs.SetInt(prefix+"drone",drone);
            PlayerPrefs.SetInt(prefix+"invert",inverted?1:0);
        }

        void ApplyPC()
        {
            lens.farClipPlane=far;
            flight.SetViewAngle(angle);
            desktop.lookScale=new Vector2(horizontal,inverted?-vertical:vertical)*.01f;
            flight.lookScale=new Vector2(drone,inverted?-drone:drone)*.01f;
            if(rooms)rooms.SetPreheat(preheat*.1f);
            campus.Refresh(eye.position,Mathf.Min(far,scenery));
            distances[0]=far+" m";
            distances[1]=scenery+" m";
            distances[2]=(preheat*.1f).ToString("0.0",System.Globalization.CultureInfo.InvariantCulture)+" m";
            distances[3]=angle+"°";
            controls[0]=horizontal+"%";
            controls[1]=vertical+"%";
            controls[2]=inverted?"开":"关";
            controls[3]=drag+"%";
            controls[4]=drone+"%";
            dirty=true;
        }

        void AdjustPC(int step)
        {
            if(row==Labels.Length-1){row=page+5;page=0;dirty=true;return;}
            int Sensitivity(int n)=>Mathf.Clamp(n+10*step,10,300);
            if(page==1)
            {
                switch(row)
                {
                    case 0: far=Mathf.Clamp(far+100*step,100,2000);break;
                    case 1: scenery=Mathf.Clamp(scenery+50*step,50,1000);break;
                    case 2: preheat=Mathf.Clamp(preheat+5*step,35,120);break;
                    case 3: angle=Mathf.Clamp(angle+5*step,55,95);break;
                    case 4: far=800;scenery=250;preheat=65;angle=70;break;
                }
            }
            else
            {
                switch(row)
                {
                    case 0: horizontal=Sensitivity(horizontal);break;
                    case 1: vertical=Sensitivity(vertical);break;
                    case 2: inverted=!inverted;break;
                    case 3: drag=Sensitivity(drag);break;
                    case 4: drone=Sensitivity(drone);break;
                    case 5: horizontal=vertical=drag=drone=100;inverted=false;break;
                }
            }
            changed=true;
            ApplyPC();
        }

        void Pointer()
        {
            var mouse=Mouse.current;
            if(mouse==null || unfocused || paused)return;
            var pos=mouse.position.ReadValue();
            var local=eye.InverseTransformPoint(lens.ScreenToWorldPoint(new Vector3(pos.x,pos.y,1.35f)));
            var point=new Vector2(local.x,-local.y)/DisplayPanel416.PCScale(lens);
            if(Mathf.Abs(point.x)>312)return;
            int hit=DisplayPanel416.Hit(Page,point.y);
            if(hit<0)return;
            float wheel=mouse.scroll.ReadValue().y;
            bool click=mouse.leftButton.wasPressedThisFrame;
            if(!click && wheel==0 && mouse.delta.ReadValue().sqrMagnitude<.01f)return;
            if(row!=hit){row=hit;dirty=true;}
            if(click)Adjust(point.x<175?-1:1);
            else if(wheel!=0 && DisplayPanel416.Adjustable(Page,row))Adjust(wheel>0?1:-1);
        }
    }
}
