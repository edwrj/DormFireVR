using System.Collections.Generic;
using UnityEngine;

namespace DormFire.Room416
{
    // Keep ground, buildings and street collisions independent of the detail radius.
    // Batch distance checks by 24 m cells, with a margin at the unload boundary.
    sealed class CampusDetails
    {
        sealed class Cell
        {
            internal Bounds bounds;
            internal bool loaded=true;
            internal readonly List<Renderer> items=new();
        }
        readonly Dictionary<Vector2Int,Cell> cells=new();
        Vector3 last;
        int radius;

        internal CampusDetails(GameObject campus)
        {
            if(!campus)return;
            foreach(var lod in campus.GetComponentsInChildren<LODGroup>())
            {
                var item=lod.GetComponent<MeshRenderer>();
                if(!item || !item.enabled)continue;
                lod.enabled=false;
                var p=item.bounds.center;
                var id=new Vector2Int(Mathf.FloorToInt(p.x/24),Mathf.FloorToInt(p.z/24));
                if(!cells.TryGetValue(id,out var cell))
                    cells[id]=cell=new Cell{bounds=item.bounds};
                cell.bounds.Encapsulate(item.bounds);
                cell.items.Add(item);
            }
        }

        internal void Refresh(Vector3 position,int range)
        {
            if(radius==range && (position-last).sqrMagnitude<9)return;
            bool resized=radius!=range;
            last=position;
            radius=range;
            foreach(var cell in cells.Values)
            {
                float limit=range+(cell.loaded && !resized?12:0);
                bool show=cell.bounds.SqrDistance(position)<=limit*limit;
                if(show==cell.loaded)continue;
                cell.loaded=show;
                foreach(var item in cell.items)item.enabled=show;
            }
        }
    }
}
