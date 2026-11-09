using UnityEngine;

public static class Minigame6Bridge
{
    // Lưu ID của con vật bị stress để khi chơi xong biết trả kết quả về cho ai
    public static string targetAnimalID = ""; 
    
    // Đánh dấu người chơi vừa từ Minigame 6 trở về Nông trại
    public static bool isReturningFromGame6 = false;
    
    // Kết quả Minigame: true = Win (Nhận Buff), false = Lose (Bị Debuff)
    public static bool lastGame6Result = false; 
}