using UnityEngine;

public class MusicTrigger : MonoBehaviour
{
    [Header("Bài nhạc yêu cầu cho vật thể này")]
    public SongData targetSong; // Bài nhạc riêng cho vật thể này

    [Header("Tham chiếu đến UI Mini-game")]
    public MusicMiniGameUI miniGameUI; // Kéo MusicMiniGamePanel vào đây

    // Giả lập hàm này được gọi khi người chơi bấm nút tương tác (F, E, click chuột...)
    public void TriggerMusicMinigame()
    {
        if (miniGameUI != null && targetSong != null)
        {
            // Bật màn hình Mini-game lên (nếu nó đang bị ẩn)
            miniGameUI.gameObject.SetActive(true);
            
            // Lệnh quan trọng nhất: Truyền bài hát vào và bắt đầu thử thách!
            miniGameUI.StartChallenge(targetSong);
            
            Debug.Log($"Đã kích hoạt thử thách âm nhạc cho bài: {targetSong.songName}");
        }
        else
        {
            Debug.LogWarning("Chưa gán UI hoặc Bài nhạc cho vật thể này!");
        }
    }

    // Dành cho việc test nhanh bằng cách click chuột trực tiếp vào vật thể 3D/2D trong game
    private void OnMouseDown()
    {
        TriggerMusicMinigame();
    }
}