using UnityEngine;
using UnityEngine.SceneManagement; // Dùng để đổi Scene

public class StressIconClick : MonoBehaviour
{
    public Animal parentAnimal; // Kéo script Animal của con vật vào đây

    private void Awake()
    {
        // Tự động tìm script Animal ở cha nếu quên kéo
        if (parentAnimal == null) parentAnimal = GetComponentInParent<Animal>();
    }

    // Hàm này của Unity, tự chạy khi click chuột/chạm tay vào BoxCollider2D
    private void OnMouseDown()
    {
        // Chỉ bấm được nếu con vật đang thực sự bị Stress
        if (parentAnimal != null && parentAnimal.currentState == AnimalState.Stressed)
        {
            Debug.Log($"[StressIcon] Người chơi đang vào Minigame 6 để cứu {parentAnimal.animalID}");

            // 1. Lưu lại ID của con vật này vào cầu nối
            Minigame6Bridge.targetAnimalID = parentAnimal.animalID;
            
            // 2. Chuyển sang Scene Minigame 6
            // Nhớ thay "Minigame6_Scene" bằng tên chuẩn Scene của bro trong Build Settings
            SceneManager.LoadScene("Mini Game 6"); 
        }
    }
}