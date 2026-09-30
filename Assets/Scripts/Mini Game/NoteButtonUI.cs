using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class NoteButtonUI : MonoBehaviour
{
    [Header("Chỉ số nốt nhạc (0: Do, 1: Re, 2: Mi, 3: Fa, 4: Sol, 5: La, 6: Si)")]
    public int noteIndex; 

    [Header("UI Components")]
    [SerializeField] private TextMeshProUGUI noteNameText;

    private Button noteButton;

    private void Awake()
    {
        noteButton = GetComponent<Button>();
        if (noteButton != null)
        {
            noteButton.onClick.AddListener(PlayThisNote);
        }
    }

    /// <summary>
    /// Hàm thiết lập nhanh tên hiển thị và chỉ số cho nút
    /// </summary>
    public void SetupNote(int index, string noteName)
    {
        noteIndex = index;
        if (noteNameText != null)
        {
            noteNameText.text = noteName;
        }
    }

    /// <summary>
    /// Phát âm thanh của nốt dựa theo nhạc cụ hiện tại trong InstrumentManager
    /// </summary>
    public void PlayThisNote()
    {
        if (InstrumentManager.Instance == null || InstrumentManager.Instance.currentInstrument == null)
        {
            Debug.LogWarning("Chưa trang bị nhạc cụ nào trong InstrumentManager!");
            return;
        }

        // Lấy đúng file âm thanh của nốt này từ nhạc cụ đang chọn
        AudioClip noteClip = InstrumentManager.Instance.currentInstrument.GetClipForNote(noteIndex);

        if (noteClip != null)
        {
            // Sử dụng một AudioSource tạm thời hoặc AudioSource chung để phát
            AudioSource.PlayClipAtPoint(noteClip, Camera.main.transform.position);
            
            // TODO: Thêm hiệu ứng chớp sáng (visual effect) tại đây nếu muốn
            Debug.Log($"🎵 Chơi nốt index: {noteIndex}");
        }
        else
        {
            Debug.LogWarning($"Chưa gán file âm thanh cho nốt số {noteIndex} trong nhạc cụ hiện tại!");
        }
    }
}