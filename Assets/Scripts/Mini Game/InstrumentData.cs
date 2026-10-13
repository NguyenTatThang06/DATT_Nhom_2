using UnityEngine;

[CreateAssetMenu(fileName = "NewInstrument", menuName = "MelodyFarm/Instrument Data")]
public class InstrumentData : ScriptableObject
{
    [Header("Thông tin cơ bản")]
    public string instrumentName;      // Tên nhạc cụ (Ví dụ: "Lo-fi Acoustic Guitar", "Wooden Flute")
    public Sprite instrumentIcon;      // Icon hiển thị trong kho đồ hoặc menu chọn nhạc cụ

    [Header("Âm thanh các nốt (Đồ, Rê, Mi, Fa, Sol, La, Si)")]
    public AudioClip noteDo;
    public AudioClip noteRe;
    public AudioClip noteMi;
    public AudioClip noteFa;
    public AudioClip noteSol;
    public AudioClip noteLa;
    public AudioClip noteSi;

    /// <summary>
    /// Lấy file âm thanh tương ứng dựa vào chỉ số nốt (Index từ 0 đến 6)
    /// </summary>
    public AudioClip GetClipForNote(int noteIndex)
    {
        switch (noteIndex)
        {
            case 0: return noteDo;
            case 1: return noteRe;
            case 2: return noteMi;
            case 3: return noteFa;
            case 4: return noteSol;
            case 5: return noteLa;
            case 6: return noteSi;
            default:
                Debug.LogWarning($"[InstrumentData] Index nốt {noteIndex} không hợp lệ!");
                return null;
        }
    }
}