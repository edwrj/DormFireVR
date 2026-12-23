using DormFire.VR;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.XR;

namespace DormFire.Room416
{
    [DefaultExecutionOrder(-50)]
    internal sealed partial class Display416 : MonoBehaviour
    {
        const string Fast="DF_ROOM_FAST", Two="DF_CONTACT_TWO", Off="DF_CONTACT_OFF";
        static readonly string[] Names={"流畅","均衡","高清"};
        static readonly int[] Scales={70,85,100};
        string[] values;
        readonly string[] droneValues=new string[4];
        bool droneMenu;
        Flight416 flight;
        internal bool Flying=>flight!=null && flight.Active;
        internal bool DroneMenu=>droneMenu;
        internal int LimitKmh=>flight.LimitKmh;
        internal bool ViewLimited=>flight.ViewLimited;
        int speed;
        bool impact,paused,unfocused;
        Transform eye;
        VRPlayer vr;
        UnityEngine.InputSystem.XR.XRController source;
        ButtonControl menuButton;
        Vector2Control menuStick;
        DisplayPanel416 panel;
        int preset,scale,shadows,row,fps,frames;
        bool mirror,detail,counter,open,wasDown,armed,dirty,changed;
        float elapsed,originalScale;
        string prefix;
        internal bool Mirror=>mirror;
        internal bool Open=>open;
        internal int ShadowCount=>shadows==2?6:shadows*2;

        internal void Init(Camera view,VRPlayer player,DormFire.Desktop.DesktopPlayer pc)
        {
            eye=view.transform;
            flight=new Flight416(view,player,pc);
            vr=player;
            values=new string[vr?7:9];
            prefix=vr?"display.vr.":"display.pc.";
            flight.SetLimit(PlayerPrefs.GetInt(prefix+"limitKmh",Flight416.MaxKmh));
            flight.SetViewLimited(PlayerPrefs.GetInt(prefix+"viewLimited",1)!=0);
            Preset(Mathf.Clamp(PlayerPrefs.GetInt(prefix+"preset",vr?1:2),0,2));
            scale=Mathf.Clamp(PlayerPrefs.GetInt(prefix+"scale",scale),65,100);
            mirror=PlayerPrefs.GetInt(prefix+"mirror",mirror?1:0)!=0;
            shadows=Mathf.Clamp(PlayerPrefs.GetInt(prefix+"shadow",shadows),0,2);
            detail=PlayerPrefs.GetInt(prefix+"detail",detail?1:0)!=0;
            counter=PlayerPrefs.GetInt(prefix+"fps",0)!=0;
            if(!vr)InitPC(view,pc);
            originalScale=vr?XRSettings.eyeTextureResolutionScale:1;
            Apply();
        }

        void Preset(int i)
        {
            preset=i;
            scale=Scales[i];
            mirror=detail=i==2;
            shadows=i;
        }

        static void Keyword(string name,bool active)
        {
            if(active)Shader.EnableKeyword(name);
            else Shader.DisableKeyword(name);
        }

        void Apply()
        {
            if(vr && XRSettings.isDeviceActive && Mathf.Abs(XRSettings.eyeTextureResolutionScale-scale*.01f)>.001f)
                XRSettings.eyeTextureResolutionScale=scale*.01f;
            Keyword(Fast,!detail);
            Keyword(Two,shadows==1);
            Keyword(Off,shadows==0);
            bool standard=(!vr || scale==Scales[preset]) && mirror==(preset==2) && detail==(preset==2) && shadows==preset;
            values[0]=standard?Names[preset]:"自定义";
            values[1]=scale+"%";
            values[2]=mirror?"开":"关";
            values[3]=shadows==2?"完整":shadows==1?"低":"关";
            values[4]=detail?"完整":"简化";
            values[5]=counter?"开":"关";
            UpdateDroneLabels();
#if UNITY_ANDROID && !UNITY_EDITOR
            Debug.Log($"DFVR display scale={scale} mirror={mirror} contacts={ShadowCount} detail={detail} fps={counter}");
#endif
        }

        void UpdateDroneLabels()
        {
            values[values.Length-1]=droneValues[0]=Flying?"开":"关";
            droneValues[1]=LimitKmh+" km/h";
            droneValues[2]=ViewLimited?"开":"关";
            droneValues[3]="";
            dirty=true;
        }

        void Adjust(int step)
        {
            if(page!=0){AdjustPC(step);return;}
            if(droneMenu)
            {
                switch(row)
                {
                    case 0:
                        if(!Flying)GetComponent<Interaction416>().PrepareFlight();
                        flight.Toggle();
                        break;
                    case 1:
                        flight.SetLimit(LimitKmh+step*Flight416.StepKmh);
                        changed=true;
                        break;
                    case 2:
                        flight.SetViewLimited(!ViewLimited);
                        changed=true;
                        break;
                    case 3:
                        droneMenu=false;
                        row=values.Length-1;
                        break;
                }
                UpdateDroneLabels();
                return;
            }
            switch(row)
            {
                case 0: Preset((preset+step+3)%3); break;
                case 1: scale=Mathf.Clamp(scale+step*5,65,100); break;
                case 2: mirror=!mirror; break;
                case 3: shadows=(shadows+step+3)%3; break;
                case 4: detail=!detail; break;
                case 5: counter=!counter; break;
                case 6 when !vr:
                case 7:
                    page=row-5;
                    row=0;
                    dirty=true;
                    return;
                case 6:
                case 8:
                    droneMenu=true;
                    row=0;
                    dirty=true;
                    return;
            }
            changed=true;
            Apply();
        }

        void Save()
        {
            if(!changed)return;
            PlayerPrefs.SetInt(prefix+"preset",preset);
            PlayerPrefs.SetInt(prefix+"scale",scale);
            PlayerPrefs.SetInt(prefix+"mirror",mirror?1:0);
            PlayerPrefs.SetInt(prefix+"shadow",shadows);
            PlayerPrefs.SetInt(prefix+"detail",detail?1:0);
            PlayerPrefs.SetInt(prefix+"fps",counter?1:0);
            PlayerPrefs.SetInt(prefix+"limitKmh",LimitKmh);
            PlayerPrefs.SetInt(prefix+"viewLimited",ViewLimited?1:0);
            if(desktop)SavePC();
            PlayerPrefs.Save();
            changed=false;
        }

        void Update()
        {
            if(!eye)return;
            var keyboard=Keyboard.current;
            bool down=keyboard!=null && keyboard.f2Key.isPressed;
            if(vr && vr.right.Valid)
            {
                var right=UnityEngine.InputSystem.XR.XRController.rightHand;
                if(source!=right)
                {
                    source=right;
                    menuButton=right?.TryGetChildControl<ButtonControl>("secondaryButton");
                    // Turn is filtered to horizontal sectors. Read the same physical
                    // stick directly for four-way navigation (PICO and simulator).
                    menuStick=right?.TryGetChildControl<Vector2Control>("thumbstick") ??
                              right?.TryGetChildControl<Vector2Control>("primary2DAxis");
                }
                down|=menuButton?.isPressed==true;
            }
            campus?.Refresh(eye.position,Mathf.Min(far,scenery));
            bool toggle=down && !wasDown;
            if(toggle || (desktop && open && keyboard!=null && keyboard.escapeKey.wasPressedThisFrame))
            {
                open=!open;
                if(vr)vr.settingsOpen=open;
                else desktop.Menu(open);
                page=0;
                if(!open)Save();
                row=0;droneMenu=false;armed=false;dirty=true;
            }
            wasDown=down;
            Vector2 stick=vr && vr.right.Valid ? menuStick?.ReadValue() ?? vr.right.Stick : Vector2.zero;
            if(open)
            {
                if(desktop && !toggle)Pointer();
                if(keyboard!=null)
                {
                    if(keyboard.upArrowKey.isPressed)stick.y=1;
                    if(keyboard.downArrowKey.isPressed)stick.y=-1;
                    if(keyboard.leftArrowKey.isPressed)stick.x=-1;
                    if(keyboard.rightArrowKey.isPressed || keyboard.enterKey.isPressed)stick.x=1;
                }
                if(stick.sqrMagnitude<.08f)armed=true;
                if(armed && stick.sqrMagnitude>.42f)
                {
                    armed=false;
                    if(Mathf.Abs(stick.y)>Mathf.Abs(stick.x))
                    {
                        int step=stick.y>0?-1:1;
                        int rows=Labels.Length;
                        row=(row+step+rows)%rows;
                        if(Page==0 && !vr && row==1)row+=step;
                        dirty=true;
                    }
                    else Adjust(stick.x>0?1:-1);
                }
            }
            if(Flying)
            {
                flight.Tick(open || paused || unfocused,stick);
                int nextSpeed=Mathf.RoundToInt(flight.Speed*3.6f);
                dirty|=speed!=nextSpeed || impact!=flight.Impact;
                speed=nextSpeed;
                impact=flight.Impact;
            }
            // Discard the initial scene load or resume interval, before the
            // first complete frame. Later slow frames count normally.
            if(elapsed==0 && fps==0 && Time.unscaledDeltaTime>.5f)return;
            elapsed+=Time.unscaledDeltaTime;
            frames++;
            if(elapsed>=1)
            {
                int next=Mathf.RoundToInt(frames/elapsed);
                dirty|=next!=fps && (open || counter);
                fps=next;frames=0;elapsed=0;
            }
            if(open && desktop && panel!=null)panel.Resize(lens);
            if(!dirty)return;
            dirty=false;
            if(panel==null && (open || counter || Flying))panel=new DisplayPanel416(eye);
            if(desktop && panel!=null)panel.Resize(open?lens:null);
            panel?.Draw(open,counter,fps,row,vr,droneMenu,Labels,
                Flying?speed:-1,LimitKmh,impact,Page);
        }

        void OnApplicationFocus(bool focus)=>unfocused=!focus;

        void OnApplicationPause(bool paused)
        {
            this.paused=paused;
            if(paused)Save();
            else if(eye){elapsed=0;frames=0;Apply();}
        }

        void OnDestroy()
        {
            Save();
            flight?.Dispose();
            panel?.Dispose();
            Keyword(Fast,false);Keyword(Two,false);Keyword(Off,false);
            if(vr)
            {
                vr.settingsOpen=false;
                if(XRSettings.isDeviceActive && originalScale>0)XRSettings.eyeTextureResolutionScale=originalScale;
            }
        }
    }
}
