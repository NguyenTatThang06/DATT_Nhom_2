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

    public static void CapturePen(AnimalPenManager pen)
    {
        if (pen == null) return;
        targetAnimalID = pen.penID;
        snapshotTimer = pen.currentTimer;
        snapshotRolledStress = pen.hasRolledStress;
        hasPenSnapshot = true;
        isReturningFromGame6 = false;
        lastGame6Result = false;
    }

    public static void ClearAfterDelivery()
    {
        targetAnimalID = "";
        isReturningFromGame6 = false;
        lastGame6Result = false;
        hasPenSnapshot = false;
        snapshotTimer = 0f;
        snapshotRolledStress = false;
    }
}
