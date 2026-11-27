
using System.Collections;
using UnityEngine;
using TMPro;
using UnityEngine.InputSystem;

public class GameStarter : MonoBehaviour
{
    [SerializeField] private TMP_Text startText;
    [SerializeField] private GameObject startPanel;
    [SerializeField] private TMP_Text countdownText;
    [SerializeField] private MusicManager musicManager;
    [SerializeField] private ObjectManager objectManager;
    [SerializeField] private GameObject changeMngBtn;

    private bool hasStarted = false;

    private void Awake()
    {
        Application.targetFrameRate = 120;
        QualitySettings.vSyncCount = 0;
    }

    private void Start()
    {
        startText.gameObject.SetActive(true);
        startPanel.SetActive(true);
        countdownText.gameObject.SetActive(false);
    }

    private void Update()
    {
        if (hasStarted)
            return;

        bool mouseClicked =
            Mouse.current != null &&
            Mouse.current.leftButton.wasPressedThisFrame;

        bool screenTouched =
            Touchscreen.current != null &&
            Touchscreen.current.primaryTouch.press.wasPressedThisFrame;

        if (mouseClicked || screenTouched)
        {
            hasStarted = true;
            StartCoroutine(CountdownRoutine());
        }
    }

    private IEnumerator CountdownRoutine()
    {
        startText.gameObject.SetActive(false);
        countdownText.gameObject.SetActive(true);
        changeMngBtn.SetActive(false);

        for (int i = 3; i >= 1; i--)
        {
            countdownText.text = i.ToString();
            yield return new WaitForSeconds(1f);
        }

        countdownText.text = "GO!";
        musicManager.StartMusic();
        objectManager.StartSpawning();

        yield return new WaitForSeconds(0.5f);
        countdownText.gameObject.SetActive(false);
        startPanel.SetActive(false);
    }
}
