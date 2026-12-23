using System.Collections.Generic;
using UnityEngine;

namespace DormFire.Room416
{
    // A session snapshot is pure data: no reference to the pooled suite, its
    // meshes, colliders, hands, or another room's copy of these arrays. Stable
    // paths only have to be built for the prototype, before any prop migrates.
    internal sealed class RoomState416
    {
        internal struct Fixture
        {
            internal string path;
            internal Vector3 position;
            internal Quaternion rotation;
            internal float travel;
            internal bool on;
        }

        internal struct Loose
        {
            internal string path;
            internal Vector3 position, velocity, spin;
            internal Quaternion rotation;
            internal bool sleeping;
        }

        internal float doorAngle;
        internal bool unlocked, openingCrack, stored, inserted=true;
        internal int keySlot=-1;
        internal Vector3 drawer, levels;
        internal Vector4 PreviewOff { get; set; }
        internal Fixture[] parts;
        internal Loose[] props;
        internal readonly HashSet<int> Missing=new();

        internal RoomState416 Fresh()
        {
            var copy=new RoomState416 {
                doorAngle=doorAngle, unlocked=unlocked, openingCrack=openingCrack, inserted=inserted,
                keySlot=keySlot, stored=stored, drawer=drawer, levels=levels, PreviewOff=PreviewOff,
                parts=(Fixture[])parts.Clone(),props=(Loose[])props.Clone()
            };
            copy.Missing.UnionWith(Missing);
            return copy;
        }

        internal void ApplyPreview(Transform clone)
        {
            // Only update the lightweight visual copy. It has no active rig,
            // scripts, solver state, or shared lighting side effects.
            var door=clone.Find("Entry/Door");
            if(door)door.localRotation=Quaternion.Euler(0,-doorAngle,0);
            var slide=clone.Find("Bed3/Drawer");
            if(slide)slide.localPosition=drawer;
            foreach(var f in parts)
            {
                var t=clone.Find(f.path);
                if(t)t.SetLocalPositionAndRotation(f.position,f.rotation);
            }
            for(int i=0;i<props.Length;i++)
            {
                ref var s=ref props[i];
                var t=clone.Find(s.path);
                if(!t)continue;
                bool visible=!Missing.Contains(i);
                if(t.gameObject.activeSelf!=visible)t.gameObject.SetActive(visible);
                if(!visible)continue;
                if(i==keySlot && inserted && door)
                {
                    var plug=door.Find("Cylinder");
                    if(plug){t.SetPositionAndRotation(plug.position,plug.rotation);continue;}
                }
                t.SetPositionAndRotation(clone.TransformPoint(s.position),clone.rotation*s.rotation);
            }
        }
    }

    public sealed partial class Interaction416
    {
        string RelativeName(Transform t)=>t.parent==transform ? t.name : RelativeName(t.parent)+"/"+t.name;

        internal void CaptureRoom(RoomState416 s)
        {
            s.doorAngle=opening;
            s.unlocked=unlocked;
            s.openingCrack=openingCrack;
            s.inserted=entry && entry.Inserted;
            s.stored=study.Stored;
            s.drawer=drawer.localPosition;
            s.levels=dispenser.Levels;
            s.PreviewOff=fittings.LightState;
            s.parts??=new RoomState416.Fixture[fittings.parts.Count];
            for(int i=0;i<s.parts.Length;i++)
            {
                var part=fittings.parts[i];
                ref var f=ref s.parts[i];
                f.path??=RelativeName(part.root);
                f.position=part.root.localPosition;
                f.rotation=part.root.localRotation;
                f.travel=part.travel;
                f.on=part.on;
            }
            var inverse=Quaternion.Inverse(transform.rotation);
            s.props??=new RoomState416.Loose[loose.Length];
            for(int i=0;i<s.props.Length;i++)
            {
                var p=loose[i];
                // A traveler owns the actual body. It must not be snapshotted
                // into both the room of origin and its current location.
                if(!p || p.Held || s.Missing.Contains(i) || !p.transform.IsChildOf(transform))continue;
                if(entry && p==entry.key)s.keySlot=i;
                ref var saved=ref s.props[i];
                saved.path??=RelativeName(p.transform);
                var b=p.Body;
                // Docked keys follow the animated lock in LateUpdate.
                saved.position=transform.InverseTransformPoint(b.isKinematic?p.transform.position:b.position);
                saved.rotation=inverse*(b.isKinematic?p.transform.rotation:b.rotation);
                saved.sleeping=b.isKinematic || b.IsSleeping();
                saved.velocity=saved.sleeping?Vector3.zero:inverse*b.linearVelocity;
                saved.spin=saved.sleeping?Vector3.zero:inverse*b.angularVelocity;
            }
        }

        internal void RestoreRoom(RoomState416 s)
        {
            opening=s.doorAngle;
            unlocked=s.unlocked || opening>.01f;
            openingCrack=s.openingCrack;
            turn=0;
            blocked=false;
            door.localRotation=Quaternion.Euler(0,-opening,0);
            knob.localRotation=Quaternion.identity;
            drawer.localPosition=s.drawer;
            study.Restore(s.stored,assistedReturn);
            for(int i=0;i<s.parts.Length;i++)
            {
                var part=fittings.parts[i];
                ref var f=ref s.parts[i];
                part.held=part.blocked=false;
                part.travel=f.travel;
                part.on=f.on;
                part.root.SetLocalPositionAndRotation(f.position,f.rotation);
            }
            for(int i=0;i<s.props.Length;i++)
            {
                var p=loose[i];
                if(!p || p.Held || !p.transform.IsChildOf(transform))continue;
                bool key=entry && p==entry.key;
                if(s.Missing.Contains(i))
                {
                    if(key && entry.Inserted)entry.Remove(body);
                    if(p.gameObject.activeSelf)p.gameObject.SetActive(false);
                    continue;
                }
                if(!p.gameObject.activeSelf)p.gameObject.SetActive(true);
                p.InDrawer=false;
                if(key && s.inserted){entry.PutIn();continue;}
                if(key && (entry.Inserted || p.Body.isKinematic))entry.Remove(body);
                ref var saved=ref s.props[i];
                var b=p.Body;
                var position=transform.TransformPoint(saved.position);
                var rotation=transform.rotation*saved.rotation;
                // Use a teleport, not MovePosition: no interpolated flight from
                // the old floor. Put the room's own props back, not the player's.
                // Parent motion leaves a transform dirty until the next sync.
                // Set the visual pose too, or SyncTransforms can overwrite a
                // Rigidbody-only restore with the previous room's local pose.
                p.transform.SetPositionAndRotation(position,rotation);
                b.position=position;
                b.rotation=rotation;
                if(b.isKinematic)b.isKinematic=false;
                b.detectCollisions=true;
                b.useGravity=true;
                b.linearVelocity=transform.rotation*saved.velocity;
                b.angularVelocity=transform.rotation*saved.spin;
                p.IgnorePlayer(body);
                if(saved.sleeping)b.Sleep();
                else b.WakeUp();
            }
            Physics.SyncTransforms();
            fittings.Lights(0);
            dispenser.Restore(s.levels);
            submitted=false;
        }

        // The interaction rig keeps its slot indices when a live rigidbody
        // crosses into a different suite. Keep auxiliary systems in sync too.
        internal void SwapProp416(FreeGrab416 from,FreeGrab416 to)
        {
            if(from.transform==journal)
            {
                journal=to.transform;
                study.Rebind(journal);
            }
            dispenser.Swap(from.transform,to.transform);
        }
    }
}
