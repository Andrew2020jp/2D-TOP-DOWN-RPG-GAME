using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

// Reserved for a future story ending. Only an explicit call can start it.
// Defeating a keeper, collecting relics or leaving an area never ends a session.
public class GameEnding : MonoBehaviour
{
    private const string MAIN_MENU_SCENE = "Main Menu";
    private const float DELAY_BEFORE_FADE = 2f;
    private const float FADE_DURATION = 1.5f;

    private bool endingStarted;
    private bool canReturnToMenu;
    private CanvasGroup canvasGroup;

    public void PlayEnding()
    {
        if (endingStarted) return;
        endingStarted = true;
        StartCoroutine(EndingRoutine());
    }

    private void Update()
    {
        if (canReturnToMenu && Input.anyKeyDown) ReturnToMainMenu();
    }

    private IEnumerator EndingRoutine()
    {
        // let the death VFX play before taking over the screen
        yield return new WaitForSeconds(DELAY_BEFORE_FADE);

        BuildEndingCanvas();
        Time.timeScale = 0f;

        while (canvasGroup.alpha < 1f)
        {
            canvasGroup.alpha += Time.unscaledDeltaTime / FADE_DURATION;
            yield return null;
        }

        canReturnToMenu = true;
    }

    private void ReturnToMainMenu()
    {
        Time.timeScale = 1f;
        if (Cinderport.HarborGame.Instance) Cinderport.HarborGame.Instance.Save();

        if (ActiveWeapon.Instance != null)
        {
            Destroy(ActiveWeapon.Instance.gameObject);
        }
        if (PlayerController.Instance != null)
        {
            Destroy(PlayerController.Instance.gameObject);
        }

        SceneManager.LoadScene(MAIN_MENU_SCENE);
    }

    private void BuildEndingCanvas()
    {
        GameObject canvasObject = new GameObject("Ending Canvas");
        canvasObject.transform.SetParent(transform);

        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 999;

        CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);

        canvasGroup = canvasObject.AddComponent<CanvasGroup>();
        canvasGroup.alpha = 0f;

        Image background = CreateChild<Image>(canvasObject.transform, "Background");
        background.color = Color.black;
        StretchToFill(background.rectTransform);

        TMP_FontAsset font = TMP_Settings.defaultFontAsset;

        TextMeshProUGUI title = CreateChild<TextMeshProUGUI>(canvasObject.transform, "Title");
        SetUpText(title, font, "The End", 96, Color.white, new Vector2(0f, 120f));

        TextMeshProUGUI subtitle = CreateChild<TextMeshProUGUI>(canvasObject.transform, "Subtitle");
        SetUpText(subtitle, font, "You defeated the final boss.\nThanks for playing!",
            34, new Color(0.8f, 0.8f, 0.8f), new Vector2(0f, -20f));

        TextMeshProUGUI hint = CreateChild<TextMeshProUGUI>(canvasObject.transform, "Hint");
        SetUpText(hint, font, "Press any key to return to the main menu",
            24, new Color(0.6f, 0.6f, 0.6f), new Vector2(0f, -200f));
    }

    private T CreateChild<T>(Transform parent, string name) where T : Component
    {
        GameObject child = new GameObject(name);
        child.transform.SetParent(parent, false);
        return child.AddComponent<T>();
    }

    private void SetUpText(TextMeshProUGUI text, TMP_FontAsset font, string content, int size, Color color, Vector2 anchoredPosition)
    {
        text.font = font;
        text.text = content;
        text.fontSize = size;
        text.color = color;
        text.alignment = TextAlignmentOptions.Center;

        RectTransform rectTransform = text.rectTransform;
        rectTransform.sizeDelta = new Vector2(1600f, 200f);
        rectTransform.anchoredPosition = anchoredPosition;
    }

    private void StretchToFill(RectTransform rectTransform)
    {
        rectTransform.anchorMin = Vector2.zero;
        rectTransform.anchorMax = Vector2.one;
        rectTransform.offsetMin = Vector2.zero;
        rectTransform.offsetMax = Vector2.zero;
    }
}
