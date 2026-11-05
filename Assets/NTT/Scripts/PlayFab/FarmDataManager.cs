using UnityEngine;
using PlayFab;
using PlayFab.ClientModels;
using System.Collections.Generic;

public class FarmDataManager : MonoBehaviour
{
    public static FarmDataManager Instance { get; private set; }
    
    public FarmData Data = new FarmData(); // Nơi chứa dữ liệu thực tế

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    public void LoadFarmData()
    {
        PlayFabClientAPI.GetUserData(new GetUserDataRequest(), result =>
        {
            if (result.Data != null && result.Data.ContainsKey("FarmData"))
            {
                Data = JsonUtility.FromJson<FarmData>(result.Data["FarmData"].Value);
                Debug.Log("Đã load FarmData thành công!");

                    // THÊM DÒNG NÀY ĐỂ TẢI DỮ LIỆU KHO VÀO INVENTORY MANAGER:
                if (InventoryManager.Instance != null)
                {
                    InventoryManager.Instance.LoadFromCloud();
                }
            }
            else
            {
                Debug.Log("Acc mới, chưa có FarmData. Bắt đầu tạo mới.");
                SaveFarmData(); // Khởi tạo cục data rỗng lên mây
            }
        }, error => Debug.LogError(error.GenerateErrorReport()));
    }

    public void SaveFarmData()
    {
        string json = JsonUtility.ToJson(Data);
        UpdateUserDataRequest request = new UpdateUserDataRequest
        {
            Data = new Dictionary<string, string> { { "FarmData", json } }
        };

        PlayFabClientAPI.UpdateUserData(request, 
            result => Debug.Log("Lưu FarmData lên PlayFab OK!"), 
            error => Debug.LogError(error.GenerateErrorReport()));
    }
}