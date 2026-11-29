using UnityEngine;

public class LiquidZoneTrigger : MonoBehaviour
{
    public LiquidZone zone;
    public LiquidTile liquid;

    void OnTriggerEnter(Collider other)
    {
        if (zone != null && liquid != null) zone.OnEnterLiquid(liquid, other);
    }
    void OnTriggerStay(Collider other)
    {
        if (zone != null && liquid != null && zone.deadly) zone.OnEnterLiquid(liquid, other);
    }
}
