
using UnityEngine;

public class TreeInteract : MonoBehaviour
{
    // Cây đã bị chặt chưa?
    private bool treeCutDown = false;

    public bool TreeCutDown => treeCutDown;

    // Gọi khi cây chặt xong
    public void TreeIsCutDown()
    {
        treeCutDown = true;

        Debug.Log("🌳 CÂY ĐÃ BỊ CHẶT!");
    }
}
