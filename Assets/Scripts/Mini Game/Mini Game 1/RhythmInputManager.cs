using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch; 

public class RhythmInputManager : MonoBehaviour
{
    [Header("Vùng Cảm Ứng (Kéo thả 4 vùng UI của 4 làn vào đây)")]
    [Tooltip("Tạo 4 UI Image trong suốt ở đáy các làn để làm vùng bấm")]
    public RectTransform[] laneTouchZones = new RectTransform[4]; 

    [Header("Phím tắt cho PC")]
    public Key lane0Key = Key.A;
    public Key lane1Key = Key.S;
    public Key lane2Key = Key.K;
    public Key lane3Key = Key.L;

    [Header("Camera UI (Chỉ điền nếu Canvas là Screen Space - Camera)")]
    public Camera uiCamera; 

    void OnEnable()
    {
        EnhancedTouchSupport.Enable();
    }

    void OnDisable()
    {
        EnhancedTouchSupport.Disable();
    }

    void Update()
    {
        // 1. NHẬN DIỆN PHÍM BẤM TRÊN PC
        if (Keyboard.current != null)
        {
            HandleKeyboardInput(0, lane0Key);
            HandleKeyboardInput(1, lane1Key);
            HandleKeyboardInput(2, lane2Key);
            HandleKeyboardInput(3, lane3Key);
        }

        // 2. NHẬN DIỆN CHẠM CẢM ỨNG ĐA ĐIỂM DỰA VÀO VÙNG UI
        if (Touch.activeTouches.Count > 0)
        {
            foreach (var touch in Touch.activeTouches)
            {
                // Gọi hàm check xem ngón tay chạm vào UI của làn nào
                int laneIndex = GetLaneFromTouchPosition(touch.screenPosition);
                
                if (laneIndex == -1) continue;

                if (touch.phase == UnityEngine.InputSystem.TouchPhase.Began)
                {
                    ProcessLaneDown(laneIndex);
                }
                else if (touch.phase == UnityEngine.InputSystem.TouchPhase.Ended || touch.phase == UnityEngine.InputSystem.TouchPhase.Canceled)
                {
                    ProcessLaneUp(laneIndex);
                }
            }
        }
    }

    private void HandleKeyboardInput(int laneIndex, Key key)
    {
        if (Keyboard.current[key].wasPressedThisFrame)
        {
            ProcessLaneDown(laneIndex);
        }

        if (Keyboard.current[key].wasReleasedThisFrame)
        {
            ProcessLaneUp(laneIndex);
        }
    }

    // --- HÀM TÌM LÀN DỰA TRÊN VÙNG UI (RECT TRANSFORM) ---
    private int GetLaneFromTouchPosition(Vector2 touchPos)
    {
        for (int i = 0; i < laneTouchZones.Length; i++)
        {
            if (laneTouchZones[i] != null)
            {
                // Kiểm tra xem điểm chạm có nằm CHÍNH XÁC bên trong khung UI của làn này không
                if (RectTransformUtility.RectangleContainsScreenPoint(laneTouchZones[i], touchPos, uiCamera))
                {
                    return i; // Trả về số thứ tự làn tương ứng
                }
            }
        }
        return -1; // Chạm ra ngoài vùng các làn -> Không làm gì cả
    }

    // --- CÁC HÀM XỬ LÝ ĂN NỐT ---

    public void ProcessLaneDown(int laneIndex)
    {
        NoteTile shortNote = FindLowestHittableShortNote(laneIndex);
        if (shortNote != null)
        {
            shortNote.HitNote();
            return;
        }

        SwipeNoteTile longNote = FindLowestHittableLongNote(laneIndex);
        if (longNote != null)
        {
            longNote.StartHolding();
        }
    }

    public void ProcessLaneUp(int laneIndex)
    {
        SwipeNoteTile holdingNote = FindHoldingLongNoteInLane(laneIndex);
        if (holdingNote != null)
        {
            holdingNote.StopHolding();
        }
    }

    private NoteTile FindLowestHittableShortNote(int laneIndex)
    {
        NoteTile[] allNotes = FindObjectsByType<NoteTile>(FindObjectsSortMode.None);
        NoteTile lowestNote = null;
        float minY = float.MaxValue;

        foreach (NoteTile note in allNotes)
        {
            if (note.laneIndex == laneIndex && note.IsInHitZone())
            {
                if (note.transform.localPosition.y < minY)
                {
                    minY = note.transform.localPosition.y;
                    lowestNote = note;
                }
            }
        }
        return lowestNote;
    }

    private SwipeNoteTile FindLowestHittableLongNote(int laneIndex)
    {
        SwipeNoteTile[] allNotes = FindObjectsByType<SwipeNoteTile>(FindObjectsSortMode.None);
        SwipeNoteTile lowestNote = null;
        float minY = float.MaxValue;

        foreach (SwipeNoteTile note in allNotes)
        {
            if (note.laneIndex == laneIndex && note.IsInHitZone() && !note.isHolding)
            {
                if (note.transform.localPosition.y < minY)
                {
                    minY = note.transform.localPosition.y;
                    lowestNote = note;
                }
            }
        }
        return lowestNote;
    }

    private SwipeNoteTile FindHoldingLongNoteInLane(int laneIndex)
    {
        SwipeNoteTile[] allNotes = FindObjectsByType<SwipeNoteTile>(FindObjectsSortMode.None);
        foreach (SwipeNoteTile note in allNotes)
        {
            if (note.laneIndex == laneIndex && note.isHolding)
            {
                return note;
            }
        }
        return null;
    }
}