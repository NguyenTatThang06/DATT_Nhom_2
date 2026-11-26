using UnityEngine;

public class FishingPuddle : MonoBehaviour
{
    public enum Rarity
    {
        Common,
        Rare,
        Epic,
        Legend
    }

    public bool IsBeingFished { get; private set; }
    public Rarity Grade { get; private set; } = Rarity.Common;
    public float MelodyBeatDuration { get; private set; } = 1.5f;

    public void SetBeingFished(bool isBeingFished)
    {
        IsBeingFished = isBeingFished;
    }

    public void SetRarity(Rarity rarity, float melodyBeatDuration)
    {
        Grade = rarity;
        MelodyBeatDuration = Mathf.Max(0.5f, melodyBeatDuration);
    }
}
