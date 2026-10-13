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

    [SerializeField] private Vector3 rarityLabelOffset = new Vector3(0f, 1f, 0f);

    public bool IsBeingFished { get; private set; }
    public Rarity Grade { get; private set; } = Rarity.Common;
    public float MelodyBeatDuration { get; private set; } = 1.5f;

    private TextMesh rarityLabel;

    private void Awake()
    {
        CreateRarityLabel();
        SetRarity(Rarity.Common, MelodyBeatDuration, rarityLabelOffset);
    }

    public void SetBeingFished(bool isBeingFished)
    {
        IsBeingFished = isBeingFished;
    }

    public void SetRarity(Rarity rarity, float melodyBeatDuration, Vector3 labelOffset)
    {
        Grade = rarity;
        MelodyBeatDuration = Mathf.Max(0.5f, melodyBeatDuration);
        rarityLabelOffset = labelOffset;

        if (rarityLabel == null)
        {
            return;
        }

        rarityLabel.text = GetRarityName(rarity);
        rarityLabel.color = GetRarityColor(rarity);
        rarityLabel.transform.localPosition = rarityLabelOffset;
    }

    private void CreateRarityLabel()
    {
        GameObject labelObject = new GameObject("Puddle Rarity Label");
        labelObject.transform.SetParent(transform, false);
        rarityLabel = labelObject.AddComponent<TextMesh>();
        rarityLabel.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        rarityLabel.anchor = TextAnchor.LowerCenter;
        rarityLabel.alignment = TextAlignment.Center;
        rarityLabel.fontSize = 48;
        rarityLabel.characterSize = 0.1f;
        rarityLabel.richText = false;

        MeshRenderer labelRenderer = labelObject.GetComponent<MeshRenderer>();
        labelRenderer.sortingOrder = 100;
    }

    private string GetRarityName(Rarity rarity)
    {
        switch (rarity)
        {
            case Rarity.Rare:
                return "RARE";
            case Rarity.Epic:
                return "EPIC";
            case Rarity.Legend:
                return "LEGEND";
            default:
                return "COMMON";
        }
    }

    private Color GetRarityColor(Rarity rarity)
    {
        switch (rarity)
        {
            case Rarity.Rare:
                return new Color(0.3f, 0.75f, 1f);
            case Rarity.Epic:
                return new Color(0.8f, 0.4f, 1f);
            case Rarity.Legend:
                return new Color(1f, 0.72f, 0.15f);
            default:
                return new Color(0.9f, 0.92f, 0.98f);
        }
    }
}
