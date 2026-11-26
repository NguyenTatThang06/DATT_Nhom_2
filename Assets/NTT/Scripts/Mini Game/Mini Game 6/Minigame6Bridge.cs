/// <summary>
/// Giữ trạng thái chuồng trong RAM giữa Farm -> Mini Game 6 -> Farm.
/// Không lưu tiến độ minigame; chỉ giữ đồng hồ chuồng đứng yên khi đang chơi.
/// </summary>
public static class Minigame6Bridge
{
    public static string targetAnimalID = "";
    public static bool isReturningFromGame6 = false;
    public static bool lastGame6Result = false;

    public static bool hasPenSnapshot = false;
    public static float snapshotTimer = 0f;
    public static bool snapshotRolledStress = false;

    // [LEVEL SYSTEM - BUG FIX - 26/11/2026]
    // Snapshot ghi nhận tài khoản đã bắt đầu lượt giải cứu.
    public static string SnapshotPlayerId { get; private set; }

    public static void CapturePen(AnimalPenManager pen)
    {
        // [LEVEL SYSTEM - BUG FIX - 26/11/2026]
        // Giữ kết quả đang chờ chuyển giao trước khi bắt đầu lượt khác.
        if (pen == null || isReturningFromGame6) return;
        SnapshotPlayerId = PlayerDataManager.Instance?.PlayerID;
        targetAnimalID = pen.penID;
        snapshotTimer = pen.currentTimer;
        snapshotRolledStress = pen.hasRolledStress;
        hasPenSnapshot = true;
        isReturningFromGame6 = false;
        lastGame6Result = false;
    }

    // [LEVEL SYSTEM - BUG FIX - 26/11/2026]
    // Chỉ giao một lần, và chỉ giao kết quả có snapshot từ chuồng thật.
    public static void BeginReturn(bool won)
    {
        if (isReturningFromGame6 || !hasPenSnapshot || string.IsNullOrEmpty(targetAnimalID)) return;
        lastGame6Result = won;
        isReturningFromGame6 = true;
    }

    public static void ClearAfterDelivery()
    {
        // [LEVEL SYSTEM - BUG FIX - 26/11/2026]
        // Xóa tài khoản snapshot sau khi PA2 đã nhận và EXP đã được chuyển vào hàng đợi.
        SnapshotPlayerId = null;
        targetAnimalID = "";
        isReturningFromGame6 = false;
        lastGame6Result = false;
        hasPenSnapshot = false;
        snapshotTimer = 0f;
        snapshotRolledStress = false;
    }
}
