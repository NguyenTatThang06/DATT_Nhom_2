using UnityEngine;
using PlayFab;
using PlayFab.ClientModels;

public class PlayerDataManager : MonoBehaviour
{
    public static PlayerDataManager Instance { get; private set; }

    private PlayFabPlayerData playerData;
    private string playFabId;

    [Header("UI")]
    public string PlayerID => playFabId;
    public string Username { get; private set; }
    public int Level => playerData != null ? playerData.level : 1;
    public int EXP => playerData != null ? playerData.exp : 0;
    public int Apple => playerData != null ? playerData.apple : 0;
    public int ExpToNextLevel => baseExpToLevelUp;

    [Header("LEVEL SYSTEM")]
    [SerializeField] private int baseExpToLevelUp = 100;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    public void SetPlayerInfo(string id, string username)
    {
        playFabId = id;
        Username = username;

        Debug.Log("PLAYER INFO UPDATED!");
        Debug.Log("Player ID: " + playFabId);
        Debug.Log("Username: " + Username);
    }

    public void LoadPlayerData()
    {
        GetUserDataRequest request = new GetUserDataRequest();

        PlayFabClientAPI.GetUserData(
            request,
            OnDataReceived,
            OnDataError
        );
    }

    // private void OnDataReceived(GetUserDataResult result)
    // {
    //     Debug.Log("PLAYER DATA LOADED!");
    //     if (result.Data == null || result.Data.Count == 0)
    //     {
    //         Debug.Log("NO PLAYER DATA FOUND!");
    //         return;
    //     }

    //     foreach (var item in result.Data)
    //     {
    //         Debug.Log(item.Key + ": " + item.Value.Value);
    //     }
    // }

    private void OnDataReceived(GetUserDataResult result)
    {
        Debug.Log("PLAYER DATA LOADED!");

        playerData = new PlayFabPlayerData();

        bool hasLevel = result.Data != null && result.Data.ContainsKey("Level");

        bool hasExp = result.Data != null && result.Data.ContainsKey("EXP");

        bool hasApple = result.Data != null && result.Data.ContainsKey("Apple");

        if (!hasLevel && !hasExp)
        {
            Debug.Log("NEW PLAYER DATA DETECTED!");

            SavePlayerData();
            return;
        }

        if (!hasLevel || !hasExp)
        {
            Debug.LogError("PLAYER DATA IS INCOMPLETE!");
            return;
        }

        if (!int.TryParse(result.Data["Level"].Value, out int level) ||
            !int.TryParse(result.Data["EXP"].Value, out int exp))
        {
            Debug.LogError("PLAYER DATA FORMAT IS INVALID!");
            return;
        }

        playerData.level = level;
        playerData.exp = exp;

        if (hasApple)
        {
            if (!int.TryParse(result.Data["Apple"].Value, out int apple))
            {
                Debug.LogError("APPLE DATA FORMAT IS INVALID!");
                return;
            }

            playerData.apple = apple;
        }

        Debug.Log("EXISTING PLAYER DATA FOUND!");
        Debug.Log("LEVEL: " + playerData.level);
        Debug.Log("EXP: " + playerData.exp);
        Debug.Log("APPLE: "+ playerData.apple);
        
        if(!hasApple)
        {
            SavePlayerData();
        }
    }   

    private void OnDataError(PlayFabError error)
    {
        Debug.LogError("LOAD PLAYER DATA FAILED!");
        Debug.LogError(error.GenerateErrorReport());
    }

    public void SavePlayerData()
    {
        if (playerData == null)
        {
            Debug.LogError("PLAYER DATA IS NULL!");
            return;
        }

        UpdateUserDataRequest request = new UpdateUserDataRequest
        {
            Data = new System.Collections.Generic.Dictionary<string, string>
            {
                { "Level", playerData.level.ToString() },
                { "EXP", playerData.exp.ToString() },
                { "Apple", playerData.apple.ToString() }
            }
        };

        PlayFabClientAPI.UpdateUserData(
            request,
            OnDataSaved,
            OnSaveError
        );
    }

    private void OnDataSaved(UpdateUserDataResult result)
    {
        Debug.Log("PLAYER DATA SAVED SUCCESSFULLY!");
    }

    private void OnSaveError(PlayFabError error)
    {
        Debug.LogError("SAVE PLAYER DATA FAILED!");
        Debug.LogError(error.GenerateErrorReport());
    }

    public void AddExp(int amount)
    {
        if (playerData == null)
        {
            Debug.LogError("PLAYER DATA NOT LOADED!");
            return;
        }

        if (amount <= 0)
        {
            Debug.LogWarning("EXP AMOUNT MUST BE GREATER THAN 0!");
            return;
        }

        playerData.exp += amount;

        while (playerData.exp >= baseExpToLevelUp)
        {
            playerData.exp -= baseExpToLevelUp;
            playerData.level++;

            Debug.Log("LEVEL UP! NEW LEVEL: " + playerData.level);
        }

        Debug.Log("CURRENT LEVEL: " + playerData.level);
        Debug.Log("CURRENT EXP: " + playerData.exp);

        SavePlayerData();
    }

    public void AddApple(int amount)
    {
        if (playerData == null)
        {
            Debug.LogError("PLAYER DATA NOT LOADED!");
            return;
        }

        if (amount <= 0)
        {
            Debug.LogWarning("APPLE AMOUNT MUST BE GREATER THAN 0!");
            return;
        }

        playerData.apple += amount;

        Debug.Log("APPLE RECEIVED: " + amount);
        Debug.Log("TOTAL APPLE: " + playerData.apple);

        SavePlayerData();
    }

}
