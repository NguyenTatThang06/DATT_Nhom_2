using UnityEngine;
using UnityEngine.InputSystem;

public class RhythmInputManager : MonoBehaviour
{
    [Header("Phím tắt cho 4 làn")]
    public Key lane0Key = Key.A;
    public Key lane1Key = Key.S;
    public Key lane2Key = Key.K;
    public Key lane3Key = Key.L;

    void Update()
    {
        if (Keyboard.current == null) return;

        HandleKeyboardInput(0, lane0Key);
        HandleKeyboardInput(1, lane1Key);
        HandleKeyboardInput(2, lane2Key);
        HandleKeyboardInput(3, lane3Key);
    }

    private void HandleKeyboardInput(int laneIndex, Key key)
    {
        // Bấm phím xuống
        if (Keyboard.current[key].wasPressedThisFrame)
        {
            ProcessLaneDown(laneIndex);
        }

        // Nhả phím lên
        if (Keyboard.current[key].wasReleasedThisFrame)
        {
            ProcessLaneUp(laneIndex);
        }
    }

    // GỌI KHI NHẤN (PC hoặc Mobile)
    public void ProcessLaneDown(int laneIndex)
    {
        // Ưu tiên 1: Ăn nốt ngắn thấp nhất trước
        NoteTile shortNote = FindLowestHittableShortNote(laneIndex);
        if (shortNote != null)
        {
            shortNote.HitNote();
            return;
        }

        // Ưu tiên 2: Không có nốt ngắn thì ăn nốt dài
        SwipeNoteTile longNote = FindLowestHittableLongNote(laneIndex);
        if (longNote != null)
        {
            longNote.StartHolding();
        }
    }

    // GỌI KHI NHẢ TAY
    public void ProcessLaneUp(int laneIndex)
    {
        SwipeNoteTile holdingNote = FindHoldingLongNoteInLane(laneIndex);
        if (holdingNote != null)
        {
            holdingNote.StopHolding();
        }
    }

    // --- THUẬT TOÁN TÌM NỐT THẤP NHẤT (Khắc phục lỗi ấn 2 lần) ---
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