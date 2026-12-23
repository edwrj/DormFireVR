#if UNITY_EDITOR
using System.Collections;
using System.IO;
using DormFire.Desktop;
using DormFire.VR;
using Unity.XR.CoreUtils;
using Unity.XR.PXR;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation;

[DefaultExecutionOrder(-900)]
public class CampusHands : MonoBehaviour
{
    XRSimulatedHMD hmd;
    XRSimulatedController l, r;

    public Vector2 Axis; public bool Touch,Lower;
    Vector3 head=new(.11f,1.62f,.08f);
    Vector3 left,right;
    Quaternion gaze=Quaternion.identity;
    bool leftValid=true, rightValid=true, headValid=true;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Setup()
    {
        if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-hands")<0) return;
        Time.captureFramerate=30;
        var spawn=FindFirstObjectByType<VRSpawn>(FindObjectsInactive.Include);
        spawn.simulateInEditor=true;
        Debug.Log("VR setup");
    }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Run()
    {
        if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-hands")<0) return;
        Debug.Log("VR running");
        new GameObject("Simulator").AddComponent<CampusHands>();
    }

    void Awake()
    {
        Debug.Log("VR Awake");
        InputSystem.settings=Instantiate(InputSystem.settings);
        InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
        InputSystem.settings.updateMode=InputSettings.UpdateMode.ProcessEventsManually;
        InputSystem.RegisterLayout<XRSimulatedHMD>();
        InputSystem.RegisterLayout<XRSimulatedController>();
        hmd=InputSystem.AddDevice<XRSimulatedHMD>();
        l=InputSystem.AddDevice<XRSimulatedController>();
        r=InputSystem.AddDevice<XRSimulatedController>();
        InputSystem.SetDeviceUsage(l,CommonUsages.LeftHand);
        InputSystem.SetDeviceUsage(r,CommonUsages.RightHand);
        Rest();
    }

    void Rest()
    {
        left=head+new Vector3(-.19f,-.24f,.44f);
        right=head+new Vector3(.19f,-.24f,.44f);
    }
    void Update()
    {
        InputSystem.Update();
        InputState.Change(hmd,new XRSimulatedHMDState{
            isTracked=headValid,trackingState=headValid?3:0,centerEyePosition=head,devicePosition=head,
            centerEyeRotation=gaze,deviceRotation=gaze});
        Rest();
        if(Lower){
            float x=Touch?-.68f:0;
            left=head+new Vector3(x,-.77f,.20f);
            right=head+new Vector3(x,-.77f,-.20f);
        }
        Send(l,left,Axis,leftValid,-20);
        Send(r,right,Vector2.zero,rightValid,20);
    }
    void Send(XRSimulatedController device,Vector3 pos,Vector2 axis,bool valid,float roll)
    {
        InputState.Change(device,new XRSimulatedControllerState{
            isTracked=valid,trackingState=valid?3:0,devicePosition=pos,
            deviceRotation=Quaternion.Euler(12,0,roll),primary2DAxis=axis});
    }
}
#endif
