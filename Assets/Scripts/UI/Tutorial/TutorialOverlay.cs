using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Tutorial Overlay (Phase 1.5 section 8): one reusable overlay that shows the
// five static pages of TutorialContent, one at a time.
//   - Opens automatically when the demo starts, unless "Don't Show Again" is
//     saved (8.4). Restart Battle does not show it again in the same session.
//   - Uses its own pause source (Tutorial), so closing it restores the
//     previous Tactical Pause state, and blocks selection and orders (8.5).
//     The Battle Menu does not open over it.
//   - Presentation only: it never touches units, commands or combat.
public class TutorialOverlay : MonoBehaviour
{
    [Header("Content")]
    [SerializeField] private TutorialContent content;

    [Header("Layout (reference pixels)")]
    [Tooltip("Above the pause label (90), below the Battle Menu (95) and the result screen (100).")]
    [SerializeField] private int canvasSortingOrder = 93;
    [SerializeField] private Color backdropColor = new(0f, 0f, 0f, 0.6f);
    [SerializeField] private Vector2 panelSize = new(960f, 600f);
    [SerializeField] private Color panelColor = new(0.12f, 0.12f, 0.15f, 0.96f);
    [Tooltip("Optional: Tutorial Overlay Background art (9.4). Sliced sprites are drawn 9-sliced.")]
    [SerializeField] private Sprite panelSprite;
    [SerializeField] private Color textColor = Color.white;
    [SerializeField] private Color dimTextColor = new(1f, 1f, 1f, 0.6f);
    [SerializeField] private float titleFontSize = 38f;
    [SerializeField] private float bodyFontSize = 25f;
    [SerializeField] private float pageCounterFontSize = 20f;
    [SerializeField] private float padding = 48f;
    [Tooltip("Width of the optional page illustration, beside the text.")]
    [SerializeField] private float illustrationWidth = 260f;

    [Header("Buttons")]
    [SerializeField] private Vector2 buttonSize = new(190f, 56f);
    [SerializeField] private float buttonSpacing = 16f;
    [SerializeField] private float buttonFontSize = 22f;
    [SerializeField] private Color buttonColor = new(0.25f, 0.27f, 0.33f, 1f);
    [SerializeField] private Color primaryButtonColor = new(0.78f, 0.6f, 0.2f, 1f);
    [Tooltip("Optional: Navigation Button art (9.4).")]
    [SerializeField] private Sprite buttonSprite;

    [Header("Labels")]
    [SerializeField] private string previousLabel = "Previous";
    [SerializeField] private string nextLabel = "Next";
    [SerializeField] private string startBattleLabel = "Start Battle";
    [SerializeField] private string skipLabel = "Skip";
    [SerializeField] private string dontShowAgainLabel = "Don't show again";

    // Shown once per launch: Restart Battle reloads the scene, and the
    // tutorial is for "starting the demo" (8.2), not every restart.
    private static bool shownThisSession;

    private TutorialNavigator navigator;
    private BattlePauseController pauseController;

    private GameObject root;
    private TextMeshProUGUI titleText;
    private TextMeshProUGUI bodyText;
    private TextMeshProUGUI pageCounterText;
    private Image illustration;
    private Button previousButton;
    private Button nextButton;
    private TextMeshProUGUI nextButtonText;
    private Toggle dontShowAgainToggle;

    public bool IsOpen => root != null && root.activeSelf;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => shownThisSession = false;

    private void Start()
    {
        if (shownThisSession || TutorialPreferences.DontShowAgain)
            return;

        if (content == null || content.PageCount == 0)
        {
            Debug.LogWarning("TutorialOverlay: no Tutorial Content assigned; the tutorial is skipped.");
            return;
        }

        Open();
    }

    public void Open()
    {
        if (IsOpen || content == null || content.PageCount == 0 || BattleEndController.IsBattleOver)
            return;

        // A menu that is already open closes first, so only one screen owns input.
        BattleMenu menu = FindAnyObjectByType<BattleMenu>();
        if (menu != null)
            menu.Close();

        if (root == null)
            Build();

        shownThisSession = true;
        navigator = new TutorialNavigator(content.PageCount);
        dontShowAgainToggle.SetIsOnWithoutNotify(TutorialPreferences.DontShowAgain);

        root.SetActive(true);
        ShowPage();
        SetPause(true);
    }

    public void Close()
    {
        if (!IsOpen)
            return;

        root.SetActive(false);
        SetPause(false);
    }

    private void SetPause(bool open)
    {
        if (pauseController == null)
            pauseController = FindAnyObjectByType<BattlePauseController>();

        if (pauseController != null)
            pauseController.SetSource(PauseSource.Tutorial, open);
    }

    private void OnPrevious()
    {
        if (navigator.Previous())
            ShowPage();
    }

    private void OnNext()
    {
        if (navigator.Next())
            ShowPage();
        else
            Close(); // Start Battle on the final page.
    }

    private void OnSkip() => Close();

    // 8.4: saved as soon as it changes, so it holds even if the game is quit
    // while the tutorial is open.
    private void OnDontShowAgainChanged(bool value) => TutorialPreferences.DontShowAgain = value;

    private void ShowPage()
    {
        TutorialContent.Page page = content.GetPage(navigator.Current);

        titleText.text = page != null ? page.title : string.Empty;
        bodyText.text = page != null ? page.body : string.Empty;
        pageCounterText.text = $"{navigator.Current + 1} / {navigator.PageCount}";

        bool hasPicture = page != null && page.illustration != null;
        illustration.gameObject.SetActive(hasPicture);
        if (hasPicture)
            illustration.sprite = page.illustration;

        // The text uses the full width unless there is a picture beside it.
        bodyText.rectTransform.offsetMax = new Vector2(
            hasPicture ? -(padding + illustrationWidth + 24f) : -padding,
            bodyText.rectTransform.offsetMax.y);

        previousButton.interactable = navigator.CanGoPrevious;
        nextButtonText.text = navigator.IsLastPage ? startBattleLabel : nextLabel;
    }

    // ==========================================
    // BUILD (runtime UI, like the Battle Menu)
    // ==========================================

    private void Build()
    {
        root = RuntimeUi.CreateCanvas("TutorialOverlay", transform, canvasSortingOrder, receivesClicks: true);

        // Dims the battle and catches every click behind the panel.
        Image backdrop = RuntimeUi.CreateImage("Backdrop", root.transform, backdropColor, raycastTarget: true);
        RuntimeUi.Stretch(backdrop.rectTransform);

        Image panel = RuntimeUi.CreateImage("Panel", root.transform, panelColor, raycastTarget: true);
        ApplySprite(panel, panelSprite);
        RuntimeUi.Place(panel.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, panelSize);

        titleText = RuntimeUi.CreateText("Title", panel.transform, string.Empty, titleFontSize,
            textColor, FontStyles.Bold, TextAlignmentOptions.Left);
        RuntimeUi.Place(titleText.rectTransform, new Vector2(0f, 1f), new Vector2(padding, -padding * 0.75f),
            new Vector2(panelSize.x - padding * 2f - 120f, 56f));

        pageCounterText = RuntimeUi.CreateText("PageCounter", panel.transform, string.Empty, pageCounterFontSize,
            dimTextColor, FontStyles.Normal, TextAlignmentOptions.Right);
        RuntimeUi.Place(pageCounterText.rectTransform, new Vector2(1f, 1f), new Vector2(-padding, -padding * 0.75f),
            new Vector2(120f, 56f));

        // Body: between the title and the button row.
        float top = padding * 0.75f + 56f + 20f;
        float bottom = padding * 0.75f + buttonSize.y + 24f;

        bodyText = RuntimeUi.CreateText("Body", panel.transform, string.Empty, bodyFontSize,
            textColor, FontStyles.Normal, TextAlignmentOptions.TopLeft);
        RectTransform body = bodyText.rectTransform;
        body.anchorMin = Vector2.zero;
        body.anchorMax = Vector2.one;
        body.offsetMin = new Vector2(padding, bottom);
        body.offsetMax = new Vector2(-padding, -top);
        bodyText.textWrappingMode = TextWrappingModes.Normal;
        bodyText.lineSpacing = 8f;
        bodyText.paragraphSpacing = 10f;

        illustration = RuntimeUi.CreateImage("Illustration", panel.transform, Color.white);
        illustration.preserveAspect = true;
        RectTransform picture = illustration.rectTransform;
        picture.anchorMin = new Vector2(1f, 0f);
        picture.anchorMax = new Vector2(1f, 1f);
        picture.pivot = new Vector2(1f, 0.5f);
        picture.offsetMin = new Vector2(-padding - illustrationWidth, bottom);
        picture.offsetMax = new Vector2(-padding, -top);
        illustration.gameObject.SetActive(false);

        // Button row: [Don't show again]            [Skip] [Previous] [Next]
        float rowY = padding * 0.75f;

        nextButton = CreateButton(panel.transform, "Next", nextLabel, primaryButtonColor, OnNext);
        PlaceBottomRight(nextButton, 0, rowY);
        nextButtonText = nextButton.GetComponentInChildren<TextMeshProUGUI>();

        previousButton = CreateButton(panel.transform, "Previous", previousLabel, buttonColor, OnPrevious);
        PlaceBottomRight(previousButton, 1, rowY);

        Button skipButton = CreateButton(panel.transform, "Skip", skipLabel, buttonColor, OnSkip);
        PlaceBottomRight(skipButton, 2, rowY);

        dontShowAgainToggle = CreateToggle(panel.transform, dontShowAgainLabel, rowY);

        root.SetActive(false);
    }

    private Button CreateButton(Transform parent, string name, string label, Color color,
        UnityEngine.Events.UnityAction onClick)
    {
        Button button = RuntimeUi.CreateButton(name, parent, label, buttonFontSize, color, textColor, onClick);
        ApplySprite((Image)button.targetGraphic, buttonSprite);

        // Disabled Previous on the first page reads as faded.
        ColorBlock colors = button.colors;
        colors.disabledColor = new Color(1f, 1f, 1f, 0.35f);
        button.colors = colors;
        return button;
    }

    private void PlaceBottomRight(Button button, int indexFromRight, float rowY)
    {
        float x = -padding - indexFromRight * (buttonSize.x + buttonSpacing);
        RuntimeUi.Place((RectTransform)button.transform, new Vector2(1f, 0f), new Vector2(x, rowY), buttonSize);
    }

    private Toggle CreateToggle(Transform parent, string label, float rowY)
    {
        const float box = 30f;

        RectTransform rect = RuntimeUi.CreateRect("DontShowAgain", parent);
        RuntimeUi.Place(rect, new Vector2(0f, 0f), new Vector2(padding, rowY + (buttonSize.y - box) * 0.5f),
            new Vector2(320f, box));

        Image background = RuntimeUi.CreateImage("Box", rect, new Color(1f, 1f, 1f, 0.9f), raycastTarget: true);
        RuntimeUi.Place(background.rectTransform, new Vector2(0f, 0.5f), Vector2.zero, new Vector2(box, box));

        Image check = RuntimeUi.CreateImage("Check", background.transform, primaryButtonColor);
        RuntimeUi.Place(check.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(box - 10f, box - 10f));

        TextMeshProUGUI text = RuntimeUi.CreateText("Label", rect, label, buttonFontSize - 2f,
            textColor, FontStyles.Normal, TextAlignmentOptions.Left);
        RectTransform textRect = text.rectTransform;
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(box + 12f, 0f);
        textRect.offsetMax = Vector2.zero;

        Toggle toggle = rect.gameObject.AddComponent<Toggle>();
        toggle.targetGraphic = background;
        toggle.graphic = check;
        toggle.isOn = false; // 8.4: unchecked by default.
        toggle.onValueChanged.AddListener(OnDontShowAgainChanged);

        // The label is clickable too.
        text.raycastTarget = true;
        return toggle;
    }

    private static void ApplySprite(Image image, Sprite sprite)
    {
        if (sprite == null)
            return;

        image.sprite = sprite;
        image.type = sprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
        image.color = Color.white;
    }
}
