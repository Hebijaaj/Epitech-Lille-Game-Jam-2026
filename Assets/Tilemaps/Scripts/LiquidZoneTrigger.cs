using UnityEngine;

public class LiquidZoneTrigger : MonoBehaviour
{
    public LiquidZone zone;
    public LiquidTile liquid;

    void OnTriggerEnter(Collider other)
    {
        if (zone != null && liquid != null) zone.OnEnterLiquid(liquid, other);
    }
}
