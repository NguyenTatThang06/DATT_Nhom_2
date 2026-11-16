using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>Judge on touch-down, not release. The Editor setup removes the old onClick binding.</summary>
[RequireComponent(typeof(UnityEngine.UI.Button))]
public sealed class RhythmNoteButton : MonoBehaviour, IPointerDownHandler, ISubmitHandler
{
    public MiniGame6Manager manager;
    [Range(0, 5)] public int noteID;
    private UnityEngine.UI.Button button;
    private void Awake() { button = GetComponent<UnityEngine.UI.Button>(); }
    public void OnPointerDown(PointerEventData data)
    {
        if (data.button == PointerEventData.InputButton.Left) Press();
    }
    public void OnSubmit(BaseEventData data) { Press(); }
    private void Press()
    {
        if (manager && button && button.IsActive() && button.IsInteractable())
            manager.OnInputButtonPressed(noteID);
    }
}
