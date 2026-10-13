using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;

public class NoteButtonUI : MonoBehaviour
{
    [Header("Cấu hình Nốt")]
    public int noteIndex; // 0: Do, 1: Re, 2: Mi, 3: Fa, 4: Sol, 5: La, 6: Si

    [Header("UI References")]
    [SerializeField] private TextMeshProUGUI noteNameText; // Hiển thị "do", "re"...
    [SerializeField] private TextMeshProUGUI keyNameText;  // Hiển thị phím bấm "Q", "W"...
    [SerializeField] private Image iconImage;             // Icon xanh ngọc ở giữa

    /// <summary>
    /// Hàm khởi tạo thông tin cho nút phím
    /// </summary>
    public void SetupNote(int index, string noteName, string keyName, Sprite iconSprite)
    {
        noteIndex = index;

        if (noteNameText != null)
        {
            noteNameText.text = noteName;
        }

        if (keyNameText != null)
        {
            keyNameText.text = keyName;
        }

        if (iconImage != null)
        {
            if (iconSprite != null)
            {
                iconImage.sprite = iconSprite;
                iconImage.gameObject.SetActive(true);
            }
            else
            {
                iconImage.gameObject.SetActive(false);
            }
        }
    }

    public void PlayThisNote()
    {
        // 1. Phát âm thanh nốt nhạc thông qua InstrumentManager
        if (InstrumentManager.Instance != null && InstrumentManager.Instance.currentInstrument != null)
        {
            AudioClip noteClip = InstrumentManager.Instance.currentInstrument.GetClipForNote(noteIndex);
            if (noteClip != null)
            {
                AudioSource.PlayClipAtPoint(noteClip, Camera.main.transform.position);
            }
            else
            {
                Debug.LogWarning($"[NoteButtonUI] Chưa gán file âm thanh cho nốt số {noteIndex}!");
            }
        }

        // 2. Kích hoạt hiệu ứng hình ảnh (Phóng to nhẹ khi bấm)
        StopAllCoroutines();
        StartCoroutine(PlayButtonEffectRoutine());
    }

    private IEnumerator PlayButtonEffectRoutine()
    {
        transform.localScale = Vector3.one * 1.15f;
        yield return new WaitForSeconds(0.12f);
        transform.localScale = Vector3.one;
    }
}