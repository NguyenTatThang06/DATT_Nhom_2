
using UnityEngine;
using PlayFab;
using PlayFab.ClientModels;

// [LEVEL SYSTEM - ADDED - 24/11/2026]
// Bổ sung thư viện phục vụ event và lưu dữ liệu.
using System;
using System.Collections.Generic;

public class PlayerDataManager : MonoBehaviour
{
    public static PlayerDataManager Instance { get; private set; }

    // [LEVEL SYSTEM - ADDED - 26/11/2026]
    // Cho phép các UI đăng ký mà không cần polling.
    public static event Action InstanceChanged;

    private PlayFabPlayerData playerData;
    private string playFabId;

    [Header("UI")]
    public string PlayerID => playFabId;
    public string Username { get; private set; }

    public int Level => playerData != null ? playerData.level : 1;
    public int EXP => playerData != null ? playerData.exp : 0;
    public int Apple => playerData != null ? playerData.apple : 0;
    public int ExpToNextLevel => baseExpToLevelUp;

    // [LEVEL SYSTEM - MODIFIED - 24/11/2026]
    // Cố định 100 EXP để tăng một Level theo yêu cầu nhóm.
    // Tránh cấu hình sai ngưỡng EXP trong Inspector.
    private const int baseExpToLevelUp = 100;

    // [LEVEL SYSTEM - ADDED - 24/11/2026]
    // Theo dõi tiến độ EXP và trạng thái tải/lưu dữ liệu.
    public int RemainingExpToNextLevel =>
        Mathf.Max(0, baseExpToLevelUp - EXP);

    public float ExpProgress =>
        Mathf.Clamp01((float)EXP / baseExpToLevelUp);

    public bool IsLoaded { get; private set; }
    public bool IsSaving => isSaving;

    public bool HasUnsavedChanges =>
        isSaving || savePending;

    // [LEVEL SYSTEM - ADDED - 24/11/2026]
    // Event để UI tự cập nhật khi dữ liệu thay đổi.
    // OnLevelUp truyền Level cũ và Level mới.
    public event Action OnPlayerDataChanged;
    public event Action<int, int> OnLevelUp;

    // [LEVEL SYSTEM - ADDED - 24/11/2026]
    // Quản lý các yêu cầu tải/lưu PlayFab.
    private bool isLoading;
    private bool isSaving;
    private bool savePending;
    private int sessionVersion;
    // [LEVEL SYSTEM - BUG FIX - 26/11/2026]
    // Giữ EXP đã nhận từ chuồng cho tới khi Level của cùng tài khoản tải xong.
    private int pendingMinigame6Exp;

    // [LEVEL SYSTEM - ADDED - 26/11/2026]
    // Theo dõi lần gửi lại PlayFab của phiên hiện tại.
    private Coroutine saveRetry;
    private int saveRetryDelay = 5;

    private bool HasActiveSession => !string.IsNullOrEmpty(playFabId) &&
        PlayFabClientAPI.IsClientLoggedIn() && PlayFabSettings.staticPlayer.PlayFabId == playFabId;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
        // [LEVEL SYSTEM - ADDED - 26/11/2026]
        // Dùng cùng vòng đời với dữ liệu để giữ hàng chờ thông báo qua các scene.
        gameObject.AddComponent<LevelUpPopup>().Initialize(this);
        InstanceChanged?.Invoke();
    }

    // [LEVEL SYSTEM - ADDED - 24/11/2026]
    // Xóa tham chiếu Singleton khi Manager bị hủy.
    private void OnDestroy()
    {
        // [LEVEL SYSTEM - MODIFIED - 26/11/2026]
        // Báo cho UI khi singleton bị hủy.
        if (Instance != this) return;
        Instance = null;
        InstanceChanged?.Invoke();
    }

    // [LEVEL SYSTEM - MODIFIED - 24/11/2026]
    // Reset trạng thái dữ liệu khi thay đổi tài khoản.
    // Thông báo UI cập nhật thông tin người chơi.
    public void SetPlayerInfo(string id, string username)
    {
        if (playFabId != id)
        {
            sessionVersion++;
            // [LEVEL SYSTEM - ADDED - 26/11/2026]
            // Hủy lịch lưu thuộc tài khoản cũ khi đổi phiên.
            CancelSaveRetry();
            saveRetryDelay = 5;
            // [LEVEL SYSTEM - BUG FIX - 26/11/2026]
            // Không chuyển EXP chờ sang tài khoản khác.
            pendingMinigame6Exp = 0;

            playerData = null;

            IsLoaded = false;
            isLoading = false;
            isSaving = false;
            savePending = false;
        }

        playFabId = id;
        Username = username;

        Debug.Log("PLAYER INFO UPDATED!");
        Debug.Log("Player ID: " + playFabId);
        Debug.Log("Username: " + Username);

        NotifyDataChanged();
    }

    // [LEVEL SYSTEM - MODIFIED - 24/11/2026]
    // Ngăn tải dữ liệu nhiều lần đồng thời.
    // Không tải đè lên dữ liệu đang chờ lưu.
    // Bỏ qua callback thuộc phiên đăng nhập cũ.
    public void LoadPlayerData()
    {
        // [LEVEL SYSTEM - MODIFIED - 26/11/2026]
        // Chỉ tải sau khi ID dữ liệu khớp phiên PlayFab hiện tại.
        if (isLoading || !HasActiveSession)
            return;

        if (isSaving || savePending)
        {
            Debug.LogWarning(
                "PLAYER DATA HAS UNSAVED CHANGES!"
            );
            // [LEVEL SYSTEM - ADDED - 26/11/2026]
            // Giữ snapshot trong RAM và thử lưu lại khi đăng nhập lại cùng tài khoản.
            TrySendSave();
            return;
        }

        isLoading = true;
        IsLoaded = false;

        NotifyDataChanged();

        int version = sessionVersion;

        GetUserDataRequest request =
            // [LEVEL SYSTEM - MODIFIED - 26/11/2026]
            // Gắn rõ tài khoản của lần tải.
            new GetUserDataRequest { PlayFabId = playFabId };

        PlayFabClientAPI.GetUserData(
            request,
            result =>
            {
                if (version != sessionVersion)
                    return;

                OnDataReceived(result);
            },
            error =>
            {
                if (version != sessionVersion)
                    return;

                OnDataError(error);
            }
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
    //
    //     foreach (var item in result.Data)
    //     {
    //         Debug.Log(item.Key + ": " + item.Value.Value);
    //     }
    // }

    // [LEVEL SYSTEM - MODIFIED - 24/11/2026]
    // Kiểm tra toàn bộ dữ liệu trước khi khởi tạo playerData.
    // Không reset dữ liệu tài khoản nếu dữ liệu bị thiếu.
    // Người chơi mới bắt đầu Level 1, EXP 0.
    // Chuẩn hóa EXP nếu dữ liệu cũ có EXP >= 100.
    // Giữ nguyên các Key PlayFab: Level, EXP, Apple.
    private void OnDataReceived(GetUserDataResult result)
    {
        isLoading = false;

        var data = result.Data;

        bool hasLevel =
            data != null && data.ContainsKey("Level");

        bool hasExp =
            data != null && data.ContainsKey("EXP");

        bool hasApple =
            data != null && data.ContainsKey("Apple");

        int level = 1;
        int exp = 0;
        int apple = 0;

        if (hasLevel != hasExp)
        {
            Debug.LogError(
                "PLAYER DATA IS INCOMPLETE!"
            );
            return;
        }

        if (hasLevel && hasExp)
        {
            bool validLevel = int.TryParse(
                data["Level"].Value,
                out level
            );

            bool validExp = int.TryParse(
                data["EXP"].Value,
                out exp
            );

            if (!validLevel ||
                !validExp ||
                level < 1 ||
                exp < 0)
            {
                Debug.LogError(
                    "PLAYER DATA FORMAT IS INVALID!"
                );
                return;
            }
        }

        if (hasApple)
        {
            if (!int.TryParse(
                    data["Apple"].Value,
                    out apple) ||
                apple < 0)
            {
                Debug.LogError(
                    "APPLE DATA FORMAT IS INVALID!"
                );
                return;
            }
        }

        bool isNewPlayer = !hasLevel && !hasExp;

        bool needsNormalization =
            exp >= baseExpToLevelUp;

        if (needsNormalization)
        {
            long normalizedLevel =
                (long)level + exp / baseExpToLevelUp;

            if (normalizedLevel > int.MaxValue)
            {
                Debug.LogError("LEVEL OVERFLOW!");
                return;
            }

            level = (int)normalizedLevel;
            exp %= baseExpToLevelUp;
        }

        playerData = new PlayFabPlayerData();

        playerData.level = level;
        playerData.exp = exp;
        playerData.apple = apple;

        IsLoaded = true;

        if (isNewPlayer)
        {
            Debug.Log("NEW PLAYER DATA DETECTED!");
        }
        else
        {
            Debug.Log("EXISTING PLAYER DATA FOUND!");
        }

        Debug.Log("PLAYER DATA LOADED!");
        Debug.Log("LEVEL: " + Level);
        Debug.Log("EXP: " + EXP);
        Debug.Log("APPLE: " + Apple);

        if (isNewPlayer ||
            !hasApple ||
            needsNormalization)
        {
            SavePlayerData();
        }

        NotifyDataChanged();
        // [LEVEL SYSTEM - BUG FIX - 26/11/2026]
        // Cấp EXP đã chuyển giao sau khi nhận snapshot Level hợp lệ.
        FlushPendingMinigame6Exp();
    }

    // [LEVEL SYSTEM - MODIFIED - 24/11/2026]
    // Cập nhật trạng thái khi tải PlayFab thất bại.
    private void OnDataError(PlayFabError error)
    {
        isLoading = false;
        IsLoaded = false;

        Debug.LogError("LOAD PLAYER DATA FAILED!");
        Debug.LogError(error.GenerateErrorReport());

        NotifyDataChanged();
    }

    // [LEVEL SYSTEM - MODIFIED - 24/11/2026]
    // Chỉ lưu khi dữ liệu đã tải thành công.
    // Sử dụng hàng đợi để hạn chế các lần lưu ghi đè nhau.
    public void SavePlayerData()
    {
        if (!IsLoaded || playerData == null)
        {
            Debug.LogError("PLAYER DATA NOT LOADED!");
            return;
        }

        savePending = true;

        TrySendSave();
    }

    // [LEVEL SYSTEM - ADDED - 24/11/2026]
    // Chỉ gửi một yêu cầu lưu tại một thời điểm.
    // Không thay đổi cấu trúc dữ liệu PlayFab hiện tại.
    private void TrySendSave()
    {
        // [LEVEL SYSTEM - ADDED - 26/11/2026]
        // Tránh gửi snapshot sang tài khoản khác hoặc khi đã mất phiên.
        if (!HasActiveSession) return;
        if (isSaving ||
            !savePending ||
            !IsLoaded ||
            playerData == null)
        {
            return;
        }

        // [LEVEL SYSTEM - ADDED - 26/11/2026]
        // Đã gửi ngay nên hủy lần thử lại đang hẹn.
        CancelSaveRetry();
        isSaving = true;
        savePending = false;

        int version = sessionVersion;

        UpdateUserDataRequest request =
            new UpdateUserDataRequest
            {
                Data = new Dictionary<string, string>
                {
                    { "Level", playerData.level.ToString() },
                    { "EXP", playerData.exp.ToString() },
                    { "Apple", playerData.apple.ToString() }
                }
            };

        PlayFabClientAPI.UpdateUserData(
            request,
            result =>
            {
                if (version != sessionVersion)
                    return;

                OnDataSaved(result);
            },
            error =>
            {
                if (version != sessionVersion)
                    return;

                OnSaveError(error);
            }
        );
    }

    // [LEVEL SYSTEM - MODIFIED - 24/11/2026]
    // Tiếp tục lưu nếu dữ liệu thay đổi trong lúc gửi request.
    private void OnDataSaved(UpdateUserDataResult result)
    {
        isSaving = false;

        // [LEVEL SYSTEM - ADDED - 26/11/2026]
        // Trả thời gian chờ về mặc định sau khi kết nối ổn định.
        saveRetryDelay = 5;

        Debug.Log("PLAYER DATA SAVED SUCCESSFULLY!");

        if (savePending)
        {
            TrySendSave();
        }
    }

    // [LEVEL SYSTEM - MODIFIED - 24/11/2026]
    // Giữ trạng thái chờ lưu nếu xảy ra lỗi mạng.
    private void OnSaveError(PlayFabError error)
    {
        isSaving = false;
        savePending = true;

        Debug.LogError("SAVE PLAYER DATA FAILED!");
        Debug.LogError(error.GenerateErrorReport());
        // [LEVEL SYSTEM - ADDED - 26/11/2026]
        // Lần thử sau lấy dữ liệu mới nhất thay vì gửi lại snapshot cũ.
        if (HasActiveSession && saveRetry == null)
            saveRetry = StartCoroutine(RetrySaveAfterDelay(sessionVersion));
    }

    // [LEVEL SYSTEM - ADDED - 26/11/2026]
    // Thử lại theo thời gian thực, tối đa 30 giây giữa hai lần gửi.
    private System.Collections.IEnumerator RetrySaveAfterDelay(int version)
    {
        yield return new WaitForSecondsRealtime(saveRetryDelay);
        saveRetry = null;
        if (version != sessionVersion) yield break;
        saveRetryDelay = Mathf.Min(30, saveRetryDelay * 2);
        TrySendSave();
    }

    private void CancelSaveRetry()
    {
        if (saveRetry == null) return;
        StopCoroutine(saveRetry);
        saveRetry = null;
    }

    private void OnApplicationPause(bool paused)
    {
        // [LEVEL SYSTEM - BUG FIX - 26/11/2026]
        // Thử tải lại khi ứng dụng về foreground nếu vẫn còn EXP thắng chờ dữ liệu.
        if (paused) return;
        if (!IsLoaded && pendingMinigame6Exp > 0) LoadPlayerData();
        TrySendSave();
    }

    // [LEVEL SYSTEM - BUG FIX - 26/11/2026]
    // Chuồng chỉ gọi một lần trước khi dọn bridge. Không cấp EXP cho phiên không có tài khoản hoặc đã đổi người chơi.
    internal void QueueMinigame6Win(string playerId)
    {
        if (string.IsNullOrEmpty(playerId) || PlayerID != playerId) return;
        pendingMinigame6Exp += LevelSystemSettings.Minigame6WinExp;
    }

    internal void FlushPendingMinigame6Exp()
    {
        if (!IsLoaded || pendingMinigame6Exp == 0) return;
        int amount = pendingMinigame6Exp;
        pendingMinigame6Exp = 0;
        AddExp(amount);
    }

    // [LEVEL SYSTEM - ADDED - 24/11/2026]
    // Cho phép thử lưu lại dữ liệu sau khi gặp lỗi mạng.
    public void RetrySavePlayerData()
    {
        TrySendSave();
    }

    // [LEVEL SYSTEM - MODIFIED - 24/11/2026]
    // Giữ cơ chế 100 EXP tăng 1 Level của code gốc.
    // Hỗ trợ tăng nhiều cấp và giữ lại EXP dư.
    // Sử dụng long để tránh tràn số khi tính EXP.
    // Phát event để UI tự cập nhật và thông báo Level Up.
    public void AddExp(int amount)
    {
        if (!IsLoaded || playerData == null)
        {
            Debug.LogError("PLAYER DATA NOT LOADED!");
            return;
        }

        if (amount <= 0)
        {
            Debug.LogWarning(
                "EXP AMOUNT MUST BE GREATER THAN 0!"
            );
            return;
        }

        int oldLevel = playerData.level;

        long totalExp =
            (long)playerData.exp + amount;

        long gainedLevels =
            totalExp / baseExpToLevelUp;

        long newLevel =
            (long)oldLevel + gainedLevels;

        if (newLevel > int.MaxValue)
        {
            Debug.LogError("LEVEL OVERFLOW!");
            return;
        }

        playerData.level = (int)newLevel;

        playerData.exp =
            (int)(totalExp % baseExpToLevelUp);

        Debug.Log("EXP RECEIVED: +" + amount);
        Debug.Log("CURRENT LEVEL: " + Level);

        Debug.Log(
            "CURRENT EXP: " +
            EXP + "/" + baseExpToLevelUp
        );

        SavePlayerData();

        NotifyDataChanged();

        if (Level > oldLevel)
        {
            Debug.Log(
                $"LEVEL UP! {oldLevel} -> {Level}"
            );

            OnLevelUp?.Invoke(oldLevel, Level);
        }
    }

    // [LEVEL SYSTEM - ADDED - 24/11/2026]
    // Kiểm tra điều kiện Level để mở rộng lãnh thổ.
    // Chỉ kiểm tra Level, chưa xử lý Coin hoặc mua đất.
    public bool HasRequiredLevel(int requiredLevel)
    {
        return IsLoaded &&
               requiredLevel >= 1 &&
               Level >= requiredLevel;
    }

    // [LEVEL SYSTEM - MODIFIED - 24/11/2026]
    // Giữ nguyên chức năng AddApple của code gốc.
    // Bổ sung kiểm tra dữ liệu và tràn số.
    // Thông báo UI cập nhật số lượng Apple.
    public void AddApple(int amount)
    {
        if (!IsLoaded || playerData == null)
        {
            Debug.LogError("PLAYER DATA NOT LOADED!");
            return;
        }

        if (amount <= 0)
        {
            Debug.LogWarning(
                "APPLE AMOUNT MUST BE GREATER THAN 0!"
            );
            return;
        }

        long newApple =
            (long)playerData.apple + amount;

        if (newApple > int.MaxValue)
        {
            Debug.LogError("APPLE OVERFLOW!");
            return;
        }

        playerData.apple = (int)newApple;

        Debug.Log("APPLE RECEIVED: " + amount);
        Debug.Log("TOTAL APPLE: " + playerData.apple);

        SavePlayerData();

        NotifyDataChanged();
    }

    // [LEVEL SYSTEM - ADDED - 24/11/2026]
    // Thông báo cho các UI đang sử dụng dữ liệu người chơi.
    private void NotifyDataChanged()
    {
        OnPlayerDataChanged?.Invoke();
    }
}
