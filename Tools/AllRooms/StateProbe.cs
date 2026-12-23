// Optional, in-memory round-trip checks of production room state. No prefab,
// editor or player settings changed. Run the test player with -stateProbe.
using System.Collections;
using System.Linq;
using UnityEngine;

namespace DormFire.Room416
{
    public sealed class StateProbe : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if(!System.Environment.GetCommandLineArgs().Contains("-stateProbe"))return;
            new GameObject("State probe").AddComponent<StateProbe>();
        }

        IEnumerator Start()
        {
            for(int i=0;i<22;i++)yield return null;
            int checks=0, failures=0;
            void Test(bool passed,string label)
            {
                checks++;
                if(!passed)failures++;
                Debug.Log("STATE "+(passed?"PASS ":"FAIL ")+label);
            }
            try
            {
                var live=FindObjectsByType<Interaction416>(FindObjectsSortMode.None)
                    .Single(r=>r.isActiveAndEnabled);
                live.TestState(Test);
            }
            catch(System.Exception e)
            {
                Debug.LogException(e);
                failures++;
            }
            Debug.Log($"STATE END checks={checks} failures={failures}");
            Application.Quit(failures);
        }
    }

    public sealed partial class Interaction416
    {
        // Exercise the actual lease & snapshot methods synchronously without
        // touching locked doors, positioning the camera, or simulating input.
        internal void TestState(System.Action<bool,string> test)
        {
            Transform Point(string name, Vector3 at,float yaw)
            {
                var a=new GameObject(name).transform;
                a.SetPositionAndRotation(at,Quaternion.Euler(0,yaw,0));
                return a;
            }
            var a=Point("A",new(-32.5f,63.4f,13.8f),180);
            var b=Point("B",new(15.7f,78.8f,-7.3f),0);
            var travelRoot=Point("Carry",Vector3.zero,0);
            var pristine=new RoomState416();
            ReleaseRoom(pristine,travelRoot);
            var one=pristine.Fresh();
            var two=pristine.Fresh();
            LoadRoom(a,one);
            test(loose.Length==22 && entry.Inserted && travelers.Count==0,"initial occupancy");
            Vector3 World(float x,float y,float z)=>transform.TransformPoint(x,y,z);
            void Place(FreeGrab416 p,Vector3 pos)
            {
                p.transform.SetPositionAndRotation(pos,transform.rotation);
                p.Body.position=pos;
                p.Body.rotation=transform.rotation;
                p.Body.linearVelocity=p.Body.angularVelocity=Vector3.zero;
                Physics.SyncTransforms();
            }
            bool Near(Vector3 u,Vector3 v)=>Vector3.Distance(u,v)<.0006f;
            Fitting416 Fit(string path)=>fittings.parts.Single(f=>f.root==transform.Find(path));
            void Toggle(Fitting416 f)
            {
                fittings.Begin(f,f.Point,1);
                fittings.End(f);
            }

            var chair=Fit("Bed3/Chair");
            var seat=chair.root.localPosition+new Vector3(.24f,0,-.02f);
            chair.root.SetLocalPositionAndRotation(seat,Quaternion.Euler(0,32,0));
            var slide=Fit("Entry/Sideboard/Front1");
            var s0=slide.root.localPosition;
            fittings.Begin(slide,slide.Point,1);
            fittings.Move(slide,false,slide.Point+transform.forward*.23f,0,0,0,0,.24f);
            fittings.End(slide);
            test(slide.travel>.225f && Near(slide.root.localPosition,s0+Vector3.forward*.23f),"reversed room sideboard rail");
            var upper=Fit("Bed4/Upper");
            var rest=upper.root.localPosition;
            fittings.Begin(upper,upper.Point,1);
            fittings.Move(upper,false,upper.Point+transform.right*.18f,0,0,0,0,.25f);
            fittings.End(upper);
            test(upper.travel>.195f && upper.root.localPosition.x>rest.x+.195f,"reversed room drawer drag");
            study.Slide(.405f,body,.45f,loose);
            test(study.Extension>.39f && Near(study.Pull,drawer.position+transform.right*.045f+Vector3.up*.026f),"C drawer extension and handle");
            var box=transform.Find("Bed3/StorageBox").GetComponent<FreeGrab416>();
            Place(box,World(-.36f,.69f,3.2f));
            var velocity=new Vector3(.37f,.2f,-.13f);
            box.Body.linearVelocity=transform.TransformDirection(velocity);
            box.Body.angularVelocity=transform.TransformDirection(new Vector3(.23f,-.31f,-.11f));
            var lamp=Fit("Entry/Switch1");
            Toggle(lamp);
            fittings.Lights(.2f);
            var tap=fittings.valves[0];
            var mug=transform.Find("Entry/WaterCooler/SpareCup").GetComponent<FreeGrab416>();
            Place(mug,World(.931f,.583f,.501f));
            Toggle(tap);
            dispenser.Tick(.63f);
            var water=mug.transform.Find("Water level");
            test(water.gameObject.activeSelf && dispenser.Levels.z>.31f && dispenser.Levels.z<.34f &&
                Near(transform.Find("Flow").position+Vector3.up*transform.Find("Flow").localScale.y,
                    tap.root.position-Vector3.up*.065f),$"actual rotated water stream reaches correct cup: {dispenser.Levels.z:F3}, cup={mug.transform.position:F4}, tap={tap.root.position:F4}");
            float level=water.localPosition.y;
            opening=48f;
            door.localRotation=Quaternion.Euler(0,-opening,0);
            unlocked=true;
            entry.Remove(body);
            var key=entry.key;
            Place(key,World(.55f,.13f,3.1f));
            key.Body.useGravity=true;
            ReleaseRoom(one,travelRoot);
            test(one.PreviewOff.x>.99f && two.PreviewOff==Vector4.zero,"preview light independent");
            test(!one.inserted && one.unlocked && one.doorAngle==48f && two.inserted && two.doorAngle==0,"door lock independent");
            ParkRoom();
            LoadRoom(b,two);
            test(entry.Inserted && Near(entry.key.transform.position,entry.plug.position) && !unlocked,"fresh key docked and locked");
            test(study.Extension<.002f && slide.travel==0 && upper.travel==0,"fresh storage positions");
            test(lamp.on && !tap.on && !water.gameObject.activeSelf && !transform.Find("Flow").gameObject.activeSelf,"fresh water and lamps");
            test(!Near(seat,chair.root.localPosition) && Quaternion.Angle(chair.root.localRotation,Quaternion.identity)<.05f,"fresh chair");
            ReleaseRoom(two,travelRoot);
            LoadRoom(a,one);
            test(!entry.Inserted && key.Body.useGravity && Near(key.Body.position,World(.55f,.13f,3.1f)) &&
                Quaternion.Angle(door.localRotation,Quaternion.Euler(0,-48,0))<.02f,$"recover loose key and open door: {entry.Inserted} g={key.Body.useGravity} p={key.Body.position:F4} expected={World(.55f,.13f,3.1f):F4} a={door.localEulerAngles.y:F2}");
            test(Near(seat,chair.root.localPosition) && Quaternion.Angle(chair.root.localRotation,Quaternion.Euler(0,32,0))<.05f,
                "chair pose roundtrip");
            test(!lamp.on && tap.on && water.gameObject.activeSelf && Mathf.Abs(level-water.localPosition.y)<.0001f,"water level and controls roundtrip");
            test(study.Extension>.39f && slide.travel>.22f && upper.travel>.195f,"storage travel roundtrip");
            test(Near(box.Body.position,World(-.36f,.69f,3.2f)) && Near(transform.InverseTransformDirection(box.Body.linearVelocity),velocity),
                $"moving prop position and velocity: {box.Body.position:F4} expected={World(-.36f,.69f,3.2f):F4} v={transform.InverseTransformDirection(box.Body.linearVelocity):F4}");
            Place(mug,World(.14f,.63f,-.66f));
            Place(key,World(.32f,.62f,-.75f));
            ReleaseRoom(one,travelRoot);
            test(travelers.Count==2 && one.Missing.Count==2 && two.Missing.Count==0,"two and only two migrated objects");
            LoadRoom(b,two);
            test(entry.Inserted && entry.key!=key && !key.transform.IsChildOf(transform) &&
                mug.transform.parent==travelRoot && water.gameObject.activeSelf,"carried cup and key are distinct from fresh suite");
            var otherMug=transform.Find("Entry/WaterCooler/SpareCup");
            test(otherMug && otherMug!=mug.transform && !otherMug.Find("Water level").gameObject.activeSelf,"native spare cup has no copied water");
            Place(mug,World(.931f,.583f,.501f));
            Toggle(tap);
            dispenser.Tick(.47f);
            test(water.localPosition.y>level+.01f && dispenser.Levels.z<.001f,"traveler can refill in another room");
            level=water.localPosition.y;
            ReleaseRoom(two,travelRoot);
            LoadRoom(a,one);
            test(nearCount()==1 && key==entry.key && !entry.Inserted && one.Missing.Count==1 && travelers.Count==1,
                $"only nearby original key reunites: {travelers.Count} missing={one.Missing.Count} key={key.transform.position:F4} cup={mug.transform.position:F4}");
            int nearCount()=>travelers.Count(t=>t==mug);
            ReleaseRoom(one,travelRoot);
            Place(mug,a.TransformPoint(.1f,.69f,.58f));
            LoadRoom(a,one);
            test(one.Missing.Count==0 && travelers.Count==0 && loose.Count(x=>x==mug)==1 && water.gameObject.activeSelf &&
                Mathf.Abs(water.localPosition.y-level)<.0001f,"one original cup returns with new water");
            ReleaseRoom(one,travelRoot);
            LoadRoom(b,two);
            ReleaseRoom(two,travelRoot);
            LoadRoom(a,one);
            test(water.gameObject.activeSelf && Mathf.Abs(water.localPosition.y-level)<.0001f && loose.Count(x=>x==mug)==1,
                "second cycle after cup returns");
        }
    }
}
