using UnityEngine;

public class Building : MonoBehaviour
{
    // Œš•¨‚Ì–¼‘O
    [SerializeField] private string buildingName;

    // Œš•¨‚Ì–¼‘O‚ðŽæ“¾
    public string GetBuildingName()
    {
        return buildingName;
    }
}