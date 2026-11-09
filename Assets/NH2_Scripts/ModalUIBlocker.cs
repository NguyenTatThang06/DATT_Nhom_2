
using System;
using System.Collections.Generic;
using UnityEngine;

public class ModalUIBlocker : MonoBehaviour
{
    private static readonly HashSet<int> activeModalPanels =
        new HashSet<int>();

    public static bool IsModalOpen
    {
        get { return activeModalPanels.Count > 0; }
    }

    public static event Action<bool> ModalStateChanged;

    private bool isRegistered;

    [RuntimeInitializeOnLoadMethod(
        RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticState()
    {
        activeModalPanels.Clear();
        ModalStateChanged = null;
    }

    private void OnEnable()
    {
        bool wasAlreadyOpen = IsModalOpen;

        activeModalPanels.Add(GetInstanceID());

        isRegistered = true;

        if (!wasAlreadyOpen && IsModalOpen)
        {
            ModalStateChanged?.Invoke(true);
        }
    }

    private void OnDisable()
    {
        if (!isRegistered)
            return;

        activeModalPanels.Remove(GetInstanceID());

        isRegistered = false;

        if (!IsModalOpen)
        {
            ModalStateChanged?.Invoke(false);
        }
    }
}
