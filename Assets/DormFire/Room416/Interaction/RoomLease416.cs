using System.Collections.Generic;
using UnityEngine;

namespace DormFire.Room416
{
    // The 606 suite is a single lease. The player, controller hands and grip
    // anchors are never duplicated or moved by a room change.
    public sealed partial class Interaction416
    {
        internal readonly List<FreeGrab416> travelers=new();
        internal bool Flying => display && display.Flying;
        internal Transform Observer => Flying ? eye : body.transform;
        internal Transform Look => eye;
        internal bool CanRelocate => !seating.Seated && !Owned(Item.Fitting)
            && !Owned(Item.Knob) && !Owned(Item.Key) && !Owned(Item.Drawer)
            && !Owned(Item.Journal) && !openingCrack;

        sealed class Journey
        {
            internal int slot;
            internal RoomState416 home;
            internal bool frozen,located;
            internal Transform owner;
            internal Vector3 lastPosition;
            internal Vector3 velocity,spin;
        }
        readonly List<Journey> routes=new();
        readonly List<GameObject> parkedGroups=new();
        RoomState416 leased;
        bool parked, dormant;
        // When the only thing in reach is the exterior hardware, do not run
        // the room's loose objects. Preserve a moving object until it settles.
        internal void ConditionProps(bool inside)
        {
            if(parked || inside!=dormant)return;
            if(!inside)
            {
                foreach(var p in loose)
                {
                    if(!p.gameObject.activeSelf || p==entry.key)continue;
                    if(p.Held || (!p.Body.isKinematic && !p.Body.IsSleeping() &&
                        (p.Body.linearVelocity.sqrMagnitude>.0025f || p.Body.angularVelocity.sqrMagnitude>.01f)))return;
                }
            }
            foreach(var p in loose)
            {
                if(!p.gameObject.activeSelf || p==entry.key || p.Held)continue;
                var b=p.Body;
                if(!inside)
                {
                    b.collisionDetectionMode=CollisionDetectionMode.Discrete;
                    b.isKinematic=true;
                    b.detectCollisions=false;
                }
                else
                {
                    b.isKinematic=false;
                    b.detectCollisions=true;
                    b.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;
                    p.IgnorePlayer(body);
                    b.Sleep();
                }
            }
            dormant=!inside;
        }

        internal void ParkRoom()
        {
            if(parked)return;
            leased=null;
            parked=true;
            foreach(Transform group in transform)
            {
                if(!group.gameObject.activeSelf || group.name=="Contact cue" || group.name=="C_Ground")continue;
                parkedGroups.Add(group.gameObject);
                group.gameObject.SetActive(false);
            }
            Shader.SetGlobalFloat(ContactCount,0);
            Fittings416.ResetLights();
        }
        internal void LoadRoom(Transform anchor, RoomState416 state)
        {
            transform.SetPositionAndRotation(anchor.position,anchor.rotation);
            if(parked)
            {
                parked=false;
                foreach(var go in parkedGroups)go.SetActive(true);
                parkedGroups.Clear();
            }
            Vector4 origin=anchor.position;
            origin.w=anchor.forward.z;
            Shader.SetGlobalVector(Origin,origin);
            // The mirror proxy takes world-space vertices. Keep its reflection
            // plane in the correct corridor wall even on the opposite bank.
            reflectedProps.transform.SetPositionAndRotation(
                new Vector3(0,0,2*anchor.position.z+.024f*origin.w),Quaternion.identity);
            leased=state;
            RestoreRoom(state);
            for(int i=routes.Count-1;i>=0;i--)
            {
                if(routes[i].home!=state)continue;
                var p=travelers[i];
                var v=anchor.InverseTransformPoint(p.transform.position);
                if(!p.Held && (Mathf.Abs(v.x)>2.05f || v.z < -1.85f || v.z>8.5f ||
                    v.y<-.03f || v.y>3.25f))continue;
                Welcome(i,p);
            }
            Physics.SyncTransforms();
        }

        void Welcome(int i,FreeGrab416 p)
        {
            int slot=routes[i].slot;
            var blank=loose[slot];
            if(!p.gameObject.activeSelf)p.gameObject.SetActive(true);
            Thaw(p,routes[i]);
            p.transform.SetParent(blank.transform.parent,true);
            p.transform.SetSiblingIndex(blank.transform.GetSiblingIndex());
            BindNative(slot,p);
            leased.Missing.Remove(slot);
            blank.gameObject.SetActive(false);
            Destroy(blank.gameObject);
            travelers.RemoveAt(i);
            routes.RemoveAt(i);
            p.IgnorePlayer(body);
        }

        // Replace a native slot without replacing the body held by the user.
        // Journal storage, tap fill levels, highlighting and key identity all
        // have references to that same slot.
        void BindNative(int slot,FreeGrab416 next)
        {
            var old=loose[slot];
            int index=old.VisualIndex;
            SwapProp416(old,next);
            if(old==entry.key)entry.key=next;
            next.VisualIndex=index;
            old.VisualIndex=0;
            next.Surface.SetPropertyBlock(null);
            surfaces[index]=next.Surface;
            surfacePose[index]=next.transform;
            loose[slot]=next;
            for(int k=0;k<casters.Length;k++)
                if(casters[k]==old){casters[k]=next;visual[k]=default;break;}
        }
        internal void ReleaseRoom(RoomState416 state,Transform travelRoot)
        {
            ConditionProps(true);
            foreach(var g in grips)
            {
                g.near=Item.None;
                if(g.held!=Item.Free)g.prop=null;
                g.fitting=null;
            }
            for(int i=0;i<fadeCount;i++)
            {
                int id=fade[i];
                surfaces[id].SetPropertyBlock(null);
                brightness[id]=targetLight[id]=0;
                litLastFrame[id]=false;
            }
            fadeCount=0;
            CaptureRoom(state);
            for(int i=0;i<loose.Length;i++)
            {
                var prop=loose[i];
                if(!prop.gameObject.activeSelf || entry.IsDocked(prop))continue;
                var v=transform.InverseTransformPoint(prop.Body.position);
                if(!prop.Held && v.z>=-.055f && Mathf.Abs(v.x)<2.1f && v.z<8.6f &&
                    v.y>=-.035f && v.y<3.36f)continue;
                state.Missing.Add(i);
                var t=prop.transform;
                var substitute=Instantiate(prop,t.parent,false);
                substitute.name=prop.name;
                substitute.transform.SetSiblingIndex(t.GetSiblingIndex());
                if(prop==entry.key)state.inserted=false;
                BindNative(i,substitute);
                t.SetParent(travelRoot,true);
                prop.InDrawer=false;
                travelers.Add(prop);
                routes.Add(new Journey{home=state,slot=i});
            }
        }

        static void Thaw(FreeGrab416 p,Journey route)
        {
            if(!route.frozen)return;
            route.frozen=false;
            var b=p.Body;
            b.isKinematic=false;
            b.detectCollisions=true;
            b.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;
            b.useGravity=!p.Held;
            b.linearVelocity=route.velocity;
            b.angularVelocity=route.spin;
            if(route.velocity.sqrMagnitude+route.spin.sqrMagnitude<.0001f)b.Sleep();
        }

        internal void TickTravelers(RoomStream416 stream)
        {
            for(int i=travelers.Count-1;i>=0;i--)
            {
                var p=travelers[i];
                var route=routes[i];
                var pos=p.transform.position;
                // A prop in the corridor can come within reach after the player
                // already approached its door. Return the same object, not a copy.
                if(!p.Held && (!route.located || (route.lastPosition-pos).sqrMagnitude>.000001f))
                {
                    route.owner=stream.InteriorAt(pos);
                    route.located=true;
                    route.lastPosition=pos;
                }
                if(leased==route.home && (p.Held || route.owner==stream.Current))
                {
                    Welcome(i,p);
                    continue;
                }
                if(p.Held)continue;
                bool near=(pos-body.transform.position).sqrMagnitude<11*11;
                var owner=route.owner;
                bool active=owner ? stream.Current==owner : near;
                bool show=active || (near && owner && stream.Displayed(owner));
                if(p.gameObject.activeSelf!=show)
                {
                    p.gameObject.SetActive(show);
                    if(show)p.IgnorePlayer(body);
                }
                if(active)
                {
                    Thaw(p,route);
                    continue;
                }
                if(route.frozen)continue;
                var b=p.Body;
                route.velocity=b.linearVelocity;
                route.spin=b.angularVelocity;
                route.frozen=true;
                b.collisionDetectionMode=CollisionDetectionMode.Discrete;
                b.isKinematic=true;
                b.detectCollisions=false;
            }
        }
    }
}
