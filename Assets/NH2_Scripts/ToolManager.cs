using System;
using UnityEngine;

public class ToolManager : MonoBehaviour
{
    public static ToolManager Instance { get; private set; }

    [SerializeField]
    private ToolType currentTool = ToolType.None;

    public ToolType CurrentTool => currentTool;

    public event Action<ToolType> OnToolChanged;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    private void Start()
    {
        OnToolChanged?.Invoke(currentTool);
    }

    public void SelectTool(ToolType tool)
    {
        currentTool = tool;

        Debug.Log(
            $"Selected Tool: {currentTool}"
        );

        OnToolChanged?.Invoke(
            currentTool
        );
    }

    public void SelectHoe()
    {
        SelectTool(ToolType.Hoe);
    }

    public void SelectSeed()
    {
        SelectTool(ToolType.Seed);
    }

    public void SelectWater()
    {
        SelectTool(ToolType.Water);
    }

    public void SelectHarvest()
    {
        SelectTool(ToolType.Harvest);
    }

    public void SelectHand()
    {
        SelectTool(ToolType.Hand);
    }

    public void SelectRemoveFarm()
    {
        SelectTool(ToolType.RemoveFarm);
    }

    public void CancelTool()
    {
        currentTool =
            ToolType.None;

        Debug.Log(
            "Tool Cancelled"
        );

        OnToolChanged?.Invoke(
            currentTool
        );
    }

    public bool IsToolSelected(
        ToolType tool)
    {
        return currentTool == tool;
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }
}