using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class InforRod : MonoBehaviour
{
    [SerializeField] private Image rodIcon;
    [SerializeField] private TMP_Text rodInformation;

    private void Awake()
    {
        if (rodIcon == null)
        {
            Debug.LogError($"{name}: Chưa gán Image hiển thị icon cần câu.", this);
        }

        if (rodInformation == null)
        {
            Debug.LogError($"{name}: Chưa gán Text hiển thị thông tin cần câu.", this);
        }
    }

    private void OnEnable()
    {
        Shop.EquippedRodChanged += DisplayRod;
        DisplayRod(Shop.EquippedRodData, Shop.EquippedRodItem);
    }

    private void OnDisable()
    {
        Shop.EquippedRodChanged -= DisplayRod;
    }

    private void DisplayRod(FishingRodData rodData, ItemData rodItem)
    {
        Sprite rodSprite = rodData != null
            ? rodData.Icon
            : rodItem != null ? rodItem.itemIcon : null;

        if (rodIcon != null)
        {
            rodIcon.sprite = rodSprite;
            rodIcon.enabled = rodSprite != null;
        }

        if (rodInformation != null)
        {
            if (rodData != null)
            {
                rodInformation.text = rodData.GetInformation();
            }
            else if (rodItem != null)
            {
                rodInformation.text =
                    $"{rodItem.itemName}\nChưa gán FishingRodData trong Shop nên chỉ số cần câu chưa được áp dụng.";
            }
            else
            {
                rodInformation.text = "Chưa trang bị cần câu";
            }
        }
    }
}
