using UnityEngine;

[DisallowMultipleComponent]
public sealed class PlayerInventory : MonoBehaviour
{
    [SerializeField, Min(0)] private int itemCount;

    public void CollectItem()
    {
        if (itemCount < int.MaxValue)
        {
            itemCount++;
        }
    }
}
