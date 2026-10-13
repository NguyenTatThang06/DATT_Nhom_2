using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class SettingButton : MonoBehaviour
{
	[SerializeField] private RectTransform menuGroup;
	[SerializeField] private RectTransform settingsPanel;
	[SerializeField] private float menuShiftDistance = 250f;
	[SerializeField] private float panelSlideDistance = 500f;
	[SerializeField] private float animationDuration = 0.35f;

	private Button button;
	private Vector2 menuStartPosition;
	private Vector2 panelStartPosition;
	private Coroutine animationCoroutine;
	private bool isOpen;

	private void Awake()
	{
		button = GetComponent<Button>();

		if (button == null || menuGroup == null || settingsPanel == null)
		{
			Debug.LogError(
				$"{gameObject.name}: SettingButton cần Button, Menu Group và Settings Panel.",
				this
			);
			enabled = false;
			return;
		}

		menuStartPosition = menuGroup.anchoredPosition;
		panelStartPosition = settingsPanel.anchoredPosition;

		settingsPanel.gameObject.SetActive(true);
		settingsPanel.anchoredPosition = panelStartPosition + Vector2.right * panelSlideDistance;
		settingsPanel.gameObject.SetActive(false);

		button.onClick.AddListener(ToggleSettings);
	}

	private void ToggleSettings()
	{
		isOpen = !isOpen;

		if (isOpen)
		{
			settingsPanel.gameObject.SetActive(true);
		}

		if (animationCoroutine != null)
		{
			StopCoroutine(animationCoroutine);
		}

		animationCoroutine = StartCoroutine(AnimateLayout());
	}

	private IEnumerator AnimateLayout()
	{
		Vector2 menuFrom = menuGroup.anchoredPosition;
		Vector2 panelFrom = settingsPanel.anchoredPosition;
		Vector2 menuTo = menuStartPosition + (isOpen ? Vector2.left * menuShiftDistance : Vector2.zero);
		Vector2 panelTo = panelStartPosition + (isOpen ? Vector2.zero : Vector2.right * panelSlideDistance);
		float elapsed = 0f;

		while (elapsed < animationDuration)
		{
			elapsed += Time.unscaledDeltaTime;
			float progress = Mathf.Clamp01(elapsed / animationDuration);
			float easedProgress = progress * progress * (3f - 2f * progress);

			menuGroup.anchoredPosition = Vector2.LerpUnclamped(menuFrom, menuTo, easedProgress);
			settingsPanel.anchoredPosition = Vector2.LerpUnclamped(panelFrom, panelTo, easedProgress);
			yield return null;
		}

		menuGroup.anchoredPosition = menuTo;
		settingsPanel.anchoredPosition = panelTo;

		if (!isOpen)
		{
			settingsPanel.gameObject.SetActive(false);
		}

		animationCoroutine = null;
	}

	private void OnDestroy()
	{
		if (button != null)
		{
			button.onClick.RemoveListener(ToggleSettings);
		}
	}
}
