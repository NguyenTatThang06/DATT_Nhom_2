using UnityEngine;

public class InstrumentManager : MonoBehaviour
{
    public static InstrumentManager Instance;

    [Header("Nhạc cụ hiện tại đang sử dụng trong game")]
    public InstrumentData currentInstrument;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject); // Giữ nguyên qua các Scene
        }
        else
        {
            Destroy(gameObject);
        }
    }

    /// <summary>
    /// Trang bị một nhạc cụ mới (Ví dụ khi người chơi nhặt được hoặc chọn trong menu)
    /// </summary>
    public void EquipInstrument(InstrumentData newInstrument)
    {
        if (newInstrument != null)
        {
            currentInstrument = newInstrument;
            Debug.Log($"🎵 Đã chuyển sang nhạc cụ: {currentInstrument.instrumentName}");
        }
    }
}