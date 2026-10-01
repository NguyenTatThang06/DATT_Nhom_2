using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;

public class NoteButtonUI : MonoBehaviour
{
    [Header("Cấu hình Nốt")]
    public int noteIndex; // 0: Do, 1: Re, 2: Mi, 3: Fa, 4: Sol, 5: La, 6: Si
    [SerializeField] private TextMeshProUGUI noteNameText;

    private void Awake()
    {
        // Đã xóa bỏ phần gán màu và event onClick ở đây 
        // vì MusicMiniGameUI sẽ đảm nhận toàn bộ việc quản lý logic và hiển thị màu.
    }

    public void SetupNote(int index, string noteName)
    {
        noteIndex = index;
        if (noteNameText != null)
        {
            noteNameText.text = noteName;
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

        // 2. Kích hoạt hiệu ứng hình ảnh (Chỉ phóng to nhẹ, tuyệt đối KHÔNG đổi màu)
        StopAllCoroutines();
        StartCoroutine(PlayButtonEffectRoutine());
    }

    private IEnumerator PlayButtonEffectRoutine()
    {
        // Phóng to nhẹ để tạo cảm giác bấm
        transform.localScale = Vector3.one * 1.15f;

        yield return new WaitForSeconds(0.12f);

        // Trở về trạng thái kích thước ban đầu
        transform.localScale = Vector3.one;
    }
}