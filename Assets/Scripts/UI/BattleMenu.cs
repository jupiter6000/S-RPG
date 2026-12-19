using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Battle Menu (Phase 1.5, 4.3.4; UI wireframe page 3_BATTLE_MENU).
// ESC or the HUD Menu button opens it; ESC again or Resume closes it.
// It has its own pause source, independent of Tactical Pause: closing the
// menu never cancels a Tactical Pause. While it is open, only the menu
// options can be used (the backdrop blocks the cards and the battlefield,
// and BattlePauseController.IsInputBlocked stops keys and orders).
public class BattleMenu : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private BattleEndController battleEnd;

    [Header("Input")]
    [SerializeField] private KeyCode menuKey = KeyCode.Escape;

    [Header("Layout (reference pixels)")]
    [Tooltip("Above the pause label (90), below the result screen (100).")]
    [SerializeField] private int canvasSortingOrder = 95;
    [SerializeField] private Color backdropColor = new(0f, 0f, 0f, 0.5f);
    [SerializeField] private Vector2 panelSize = new(480f, 440f);
    [SerializeField] private Color panelColor = new(0.12f, 0.12f, 0.15f, 0.95f);
    [SerializeField] private string title = "Battle Menu";
    [SerializeField] private float titleFontSize = 34f;
    [SerializeField] private Vector2 buttonSize = new(360f, 64f);
    [SerializeField] private float firstButtonTop = 120f;
    [SerializeField] private float buttonSpacing = 90f;
    [SerializeField] private float buttonFontSize = 24f;
    [SerializeField] private Color buttonColor = new(0.25f, 0.27f, 0.33f, 1f);
    [SerializeField] private Color textColor = Color.white;

    [Header("Labels")]
    [SerializeField] private string resumeLabel = "Resume";
    [SerializeField] private string restartLabel = "Restart Battle";
    [SerializeField] private string quitLabel = "Quit Game";

    private BattlePauseController pauseController;
    private GameObject menuRoot;

    public bool IsOpen => menuRoot != null && menuRoot.activeSelf;

    private void Start()
    {
        pauseController = FindAnyObjectByType<BattlePauseController>();

        if (battleEnd != null)
            battleEnd.BattleEnded += OnBattleEnded;
    }

    private void OnDestroy()
    {
        if (battleEnd != null)
            battleEnd.BattleEnded -= OnBattleEnded;
    }

    private void Update()
    {
        if (!Input.GetKeyDown(menuKey))
            return;

        if (IsOpen)
            Close();
        else
            Open();
    }

    public void Open()
    {
        // No menu over the result screen (it has its own Restart).
        if (IsOpen || BattleEndController.IsBattleOver)
            return;

        // The tutorial will own the screen while it is open (8.5).
        if ((BattlePauseController.ActiveSources & PauseSource.Tutorial) != 0)
            return;

        if (menuRoot == null)
            Build();

        menuRoot.SetActive(true);
        SetPause(true);
    }

    public void Close()
    {
        if (!IsOpen)
            return;

        menuRoot.SetActive(false);
        SetPause(false);
    }

    private void SetPause(bool open)
    {
        if (pauseController == null)
            pauseController = FindAnyObjectByType<BattlePauseController>();

        if (pauseController != null)
            pauseController.SetSource(PauseSource.Menu, open);
    }

    private void OnBattleEnded(BattleResult result)
    {
        Close();
    }

    private void OnResume() => Close();

    private void OnRestart()
    {
        if (battleEnd != null)
            battleEnd.RestartBattle();
    }

    private void OnQuit()
    {
        Debug.Log("Quit Game.");
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void Build()
    {
        menuRoot = RuntimeUi.CreateCanvas("BattleMenu", transform, canvasSortingOrder, receivesClicks: true);

        // MENU.BACKDROP: dims the battle and catches every click behind the panel.
        Image backdrop = RuntimeUi.CreateImage("Backdrop", menuRoot.transform, backdropColor, raycastTarget: true);
        RuntimeUi.Stretch(backdrop.rectTransform);

        // MENU.PANEL
        Image panel = RuntimeUi.CreateImage("Panel", menuRoot.transform, panelColor, raycastTarget: true);
        RuntimeUi.Place(panel.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, panelSize);

        // MENU.TITLE
        TextMeshProUGUI titleText = RuntimeUi.CreateText("Title", panel.transform, title, titleFontSize,
            textColor, FontStyles.Bold);
        RuntimeUi.Place(titleText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -30f),
            new Vector2(panelSize.x - 80f, 50f));

        // MENU.RESUME / MENU.RESTART / MENU.QUIT
        AddButton(panel.transform, "Resume", resumeLabel, 0, OnResume);
        AddButton(panel.transform, "Restart", restartLabel, 1, OnRestart);
        AddButton(panel.transform, "Quit", quitLabel, 2, OnQuit);

        menuRoot.SetActive(false);
    }

    private void AddButton(Transform panel, string name, string label, int index,
        UnityEngine.Events.UnityAction onClick)
    {
        Button button = RuntimeUi.CreateButton(name, panel, label, buttonFontSize, buttonColor, textColor, onClick);
        RuntimeUi.Place((RectTransform)button.transform, new Vector2(0.5f, 1f),
            new Vector2(0f, -(firstButtonTop + index * buttonSpacing)), buttonSize);
    }
}
