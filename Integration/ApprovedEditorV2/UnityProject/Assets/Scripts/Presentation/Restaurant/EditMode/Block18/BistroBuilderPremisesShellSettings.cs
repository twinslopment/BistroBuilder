using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Appearance/openings of the immutable premises. Dimensions continue
/// to come from PremisesBoundaryRuntimeProvider, never a second room model.</summary>
[DisallowMultipleComponent]
public sealed class BistroBuilderPremisesShellSettings : MonoBehaviour, IBistroBuilderPremisesSurfaceSource
{
    [Serializable] public sealed class Opening
    {
        public string side = "north";
        [Range(0, 1)] public float position = .5f;
        public float width = 1.8f, bottom = 1f, height = 1.35f;
        public bool door;
    }
    [SerializeField] private bool visible = true;
    [SerializeField] private List<Opening> openings = new List<Opening> {
        new Opening { side="south", position=.5f, width=1.8f, bottom=0, height=2.3f, door=true },
        new Opening { side="north", position=.25f }, new Opening { side="north", position=.65f },
        new Opening { side="west", position=.3f }, new Opening { side="east", position=.7f }
    };
    public bool TryWrite(List<BistroBuilderWallRecord> walls, List<BistroBuilderOpeningRecord> fills)
    {
        walls.Clear(); fills.Clear();
        if (!visible || !BistroBuilderPremisesBoundaryRuntimeProvider.TryResolve(gameObject.scene, walls)) return false;
        for (int i = 0; i < openings.Count; i++)
        {
            var plan = openings[i]; var id = new BistroBuilderEditId("premises-boundary-" + plan.side);
            var host = walls.Find(w => w.wallId == id);
            if (host == null || plan.width <= 0 || plan.height <= 0) continue;
            fills.Add(new BistroBuilderOpeningRecord {
                openingId=new BistroBuilderEditId("premises-opening-"+i), hostWallId=id,
                axisPosition01=plan.position, width=plan.width, bottomElevation=plan.bottom,
                height=plan.height, openingType=plan.door?"door":"window" });
        }
        return true;
    }
}
