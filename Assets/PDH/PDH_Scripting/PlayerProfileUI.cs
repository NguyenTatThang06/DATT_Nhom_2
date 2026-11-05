using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class PlayerProfileUI : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    [Header("PLAYER INFO")]
    [SerializeField] private TMP_Text playerIDText;
    [SerializeField] private TMP_Text usernameText;

    [Header("PLAYER PROGRESS")]
    [SerializeField] private TMP_Text levelText;
    [SerializeField] private TMP_Text expText;
    [SerializeField] private TMP_Text appleText;
    [SerializeField] private Slider expSlider;
    void Start()
    {
        UpdatePlayerProfile();
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    private void UpdatePlayerProfile()
    {
        PlayerDataManager manager = PlayerDataManager.Instance;

        if (manager == null)
        {
            Debug.LogError("PLAYER DATA MANAGER NOT FOUND!");
            return;
        }

        playerIDText.text = "Player ID: " + manager.PlayerID;
        usernameText.text = manager.Username;
        levelText.text = "Level: " + manager.Level;
        expText.text = "EXP: " + manager.EXP;
        appleText.text = "APPLE: " + manager.Apple;
        expSlider.value = manager.EXP;
    }

    public void AddExpTest()
    {
        PlayerDataManager.Instance.AddExp(500);
        UpdatePlayerProfile();
    }

}
