using System;
using System.Collections.Generic;
using UnityEngine;
using PlayFab;
using PlayFab.ClientModels;

public class FarmDataManager : MonoBehaviour
{
    public static FarmDataManager Instance { get; private set; }
    public FarmData Data = new FarmData();

    public bool IsLoaded { get; private set; }
    public event Action OnFarmDataLoaded;

    private bool loading;
    private bool saving;
    private bool saveQueued;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    public void LoadFarmData()
    {
        // Tránh hai đối tượng cùng gọi làm cloud load chồng nhau.
        if (loading || IsLoaded) return;
        loading = true;

        PlayFabClientAPI.GetUserData(new GetUserDataRequest(), result =>
        {
            loading = false;
            if (result.Data != null && result.Data.ContainsKey("FarmData"))
            {
                Data = JsonUtility.FromJson<FarmData>(result.Data["FarmData"].Value);
                Debug.Log("Đã tải FarmData từ PlayFab.");
            }
            else
            {
                Data = new FarmData();
                Debug.Log("Tài khoản chưa có FarmData.");
            }

            if (Data == null) Data = new FarmData();
            if (Data.inventory == null) Data.inventory = new List<InventoryItemSaveData>();
            if (Data.animals == null) Data.animals = new List<AnimalSaveData>();
            if (Data.plots == null) Data.plots = new List<PlotSaveData>();

            IsLoaded = true;
            if (InventoryManager.Instance != null)
                InventoryManager.Instance.LoadFromCloud();

            // Để AnimalManager khôi phục pen sau khi cloud đã sẵn sàng.
            OnFarmDataLoaded?.Invoke();
        }, error =>
        {
            loading = false;
            Debug.LogError("Không tải được FarmData: " + error.GenerateErrorReport());
        });
    }

    // Xếp hàng cập nhật để các lần Save Inventory/Animals không đua nhau
    // ghi đè JSON FarmData bằng những bản cũ hơn.
    public void SaveFarmData()
    {
        if (!IsLoaded)
        {
            Debug.LogWarning("Bỏ qua lưu FarmData vì dữ liệu cloud chưa tải xong.");
            return;
        }

        saveQueued = true;
        SendSaveIfNeeded();
    }

    private void SendSaveIfNeeded()
    {
        if (saving || !saveQueued) return;
        saving = true;
        saveQueued = false;
        string json = JsonUtility.ToJson(Data);

        var request = new UpdateUserDataRequest
        {
            Data = new Dictionary<string, string> { { "FarmData", json } }
        };

        PlayFabClientAPI.UpdateUserData(request,
            result =>
            {
                saving = false;
                Debug.Log("Lưu FarmData lên PlayFab OK.");
                SendSaveIfNeeded();
            },
            error =>
            {
                saving = false;
                // Không tự gửi lại vô hạn khi mất mạng.
                saveQueued = true;
                Debug.LogError("Không lưu được FarmData: " + error.GenerateErrorReport());
            });
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }
}
