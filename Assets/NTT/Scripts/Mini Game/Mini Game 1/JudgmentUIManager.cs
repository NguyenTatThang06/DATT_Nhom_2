using UnityEngine;
using TMPro;
using System.Collections;

public class JudgmentUIManager : MonoBehaviour
{
    public static JudgmentUIManager Instance { get; private set; } // Singleton để dễ gọi

    private TextMeshProUGUI judgmentText;

    [Header("Cài đặt Màu sắc")]
    public Color perfectColor = Color.yellow;
    public Color greatColor = Color.green;
    public Color coolColor = Color.cyan;
    public Color missColor = Color.red;

    void Awake()
    {
        // Khởi tạo Singleton
        if (Instance == null) { Instance = this; }
        else { Destroy(gameObject); }

        judgmentText = GetComponent<TextMeshProUGUI>();
        if (judgmentText != null) judgmentText.text = ""; // Xóa chữ ban đầu
    }

    // Hàm để gọi từ bên ngoài khi có phán xét
    public void ShowJudgment(string type)
    {
        if (judgmentText == null) return;

        StopAllCoroutines(); // Dừng hiệu ứng cũ nếu có nốt mới

        switch (type)
        {
            case "Perfect":
                judgmentText.text = "PERFECT";
                judgmentText.color = perfectColor;
                break;
            case "Great":
                judgmentText.text = "GREAT";
                judgmentText.color = greatColor;
                break;
            case "Cool":
                judgmentText.text = "COOL";
                judgmentText.color = coolColor;
                break;
            case "Miss":
                judgmentText.text = "MISS";
                judgmentText.color = missColor;
                break;
        }

        StartCoroutine(FadeOutText());
    }

    IEnumerator FadeOutText()
    {
        // Hiệu ứng phình to lên một chút
        transform.localScale = Vector3.one * 1.2f;
        
        // Thời gian hiển thị rõ ràng
        yield return new WaitForSeconds(0.2f);

        // Thu nhỏ lại và mờ đi
        float duration = 0.3f;
        float elapsed = 0f;
        Color originalColor = judgmentText.color;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float alpha = Mathf.Lerp(1f, 0f, elapsed / duration);
            judgmentText.color = new Color(originalColor.r, originalColor.g, originalColor.b, alpha);
            transform.localScale = Vector3.Lerp(Vector3.one * 1.2f, Vector3.one, elapsed / duration);
            yield return null;
        }

        judgmentText.text = ""; // Ẩn hẳn
    }
}