using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using TMPro;

/*
 * Quản lý UI trong PlayScene.
 *
 *   HUD   : chữ "Level N" (cập nhật khi EventBus.LevelChanged), nút Pause.
 *   Pause : BlackPanel (chứa BoxPanel), Time.timeScale = 0, khoá input.
 *           Resume -> chơi tiếp, Replay -> chơi lại màn hiện tại, Home -> về HomeScene.
 *   Win   : WinPanel hiện sau khi hiệu ứng gộp cuối cùng diễn xong (+ resultDelay).
 *           Next -> màn tiếp, Replay -> chơi lại màn vừa thắng.
 *   Lose  : LosePanel. Replay -> chơi lại màn hiện tại, Home -> về HomeScene.
 *
 * Tất cả panel nghe EventBus.GameStateChanged: về Playing (Replay / Next / phím R, N)
 * thì mọi panel tự tắt.
 *
 * Các nút tự nối bằng code trong Awake, KHÔNG kéo OnClick trong Inspector
 * (nếu đã kéo tay thì xoá đi để không bị gọi 2 lần). Ô nào để trống thì bỏ qua.
 *
 * Chuyển scene đợi sceneLoadDelay giây (thời gian thật) để tiếng click kịp phát.
 */
public class UIManager : MonoBehaviour
{
    [Header("References (để trống sẽ tự tìm)")]
    public GameManager gameManager;

    [Header("HUD")]
    public TMP_Text levelText;
    [Tooltip("{0} = số màn, bắt đầu từ 1")]
    public string levelFormat = "Level {0}";
    public Button pauseButton;

    [Header("Pause")]
    [Tooltip("Lớp nền đen phủ màn hình, BoxPanel là con của nó")]
    public GameObject blackPanel;
    public Button homeButton;
    public Button replayButton;
    public Button resumeButton;

    [Header("Win")]
    public GameObject winPanel;
    public Button winNextButton;
    public Button winReplayButton;
    public Button winHomeButton;

    [Header("Lose")]
    public GameObject losePanel;
    public Button loseReplayButton;
    public Button loseHomeButton;

    [Header("Timing")]
    [Tooltip("Đợi thêm bao lâu (giây) sau khi thắng/thua mới hiện panel")]
    public float resultDelay = 0.4f;
    [Tooltip("Đợi bao lâu (giây, thời gian thật) trước khi chuyển scene, để tiếng click kịp phát")]
    public float sceneLoadDelay = 0.15f;

    [Header("Scene")]
    [Tooltip("Tên scene Home (phải có trong Build Profiles > Scene List)")]
    public string homeSceneName = "HomeScene";

    [Header("Phím tắt")]
    public bool escapeTogglesPause = true;

    public bool IsPaused { get; private set; }

    Coroutine _resultRoutine;
    bool _loadingScene;

    // ───────────────────────── Vòng đời ─────────────────────────

    void Reset() => FindReferences();

    void Awake()
    {
        FindReferences();

        Bind(pauseButton, Pause);
        Bind(resumeButton, Resume);
        Bind(replayButton, Replay);
        Bind(homeButton, GoHome);

        Bind(winNextButton, NextLevel);
        Bind(winReplayButton, Replay);
        Bind(winHomeButton, GoHome);

        Bind(loseReplayButton, Replay);
        Bind(loseHomeButton, GoHome);

        HideAllPanels();
    }

    void FindReferences()
    {
        if (gameManager == null) gameManager = FindFirstObjectByType<GameManager>();
    }

    void OnEnable()
    {
        EventBus.LevelChanged += HandleLevelChanged;
        EventBus.GameStateChanged += HandleStateChanged;
    }

    void OnDisable()
    {
        EventBus.LevelChanged -= HandleLevelChanged;
        EventBus.GameStateChanged -= HandleStateChanged;
    }

    void Start() => RefreshLevelText();

    void OnDestroy()
    {
        // timeScale là giá trị toàn cục: rời scene khi đang dừng thì phải trả lại 1
        if (IsPaused) Time.timeScale = 1f;
    }

    void Update()
    {
        if (!escapeTogglesPause) return;
        var kb = Keyboard.current;
        if (kb != null && kb.escapeKey.wasPressedThisFrame)
        {
            if (IsPaused) Resume();
            else Pause();
        }
    }

    static void Bind(Button button, UnityAction action)
    {
        if (button == null) return;
        button.onClick.RemoveListener(action);   // tránh gắn 2 lần
        button.onClick.AddListener(action);
    }

    // ───────────────────────── Nút bấm ─────────────────────────

    public void Pause()
    {
        if (IsPaused || _loadingScene) return;
        if (gameManager != null && gameManager.State != GameState.Playing) return;   // chỉ dừng khi đang chơi

        IsPaused = true;
        Time.timeScale = 0f;
        SetInput(false);
        SetActive(blackPanel, true);
        if (pauseButton != null) pauseButton.interactable = false;
    }

    public void Resume()
    {
        if (!IsPaused) return;
        ClosePause();
    }

    /// Chơi lại màn hiện tại (dùng chung cho Pause, Win, Lose).
    public void Replay()
    {
        if (_loadingScene) return;
        ClosePause();                       // trả timeScale trước khi build lại
        if (gameManager != null) gameManager.Restart();
    }

    public void NextLevel()
    {
        if (_loadingScene) return;
        if (gameManager != null) gameManager.NextLevel();
    }

    public void GoHome()
    {
        if (_loadingScene) return;
        ClosePause();
        StartCoroutine(LoadSceneAfterDelay(homeSceneName));
    }

    IEnumerator LoadSceneAfterDelay(string sceneName)
    {
        if (!Application.CanStreamedLevelBeLoaded(sceneName))
        {
            Debug.LogError($"[UIManager] Scene '{sceneName}' chưa có trong Build Profiles > Scene List.", this);
            yield break;
        }

        _loadingScene = true;
        SetInput(false);
        yield return new WaitForSecondsRealtime(sceneLoadDelay);
        Time.timeScale = 1f;
        SceneManager.LoadScene(sceneName);
    }

    // ───────────────────────── Sự kiện ─────────────────────────

    void HandleLevelChanged(LevelData level)
    {
        // GameManager gán CurrentLevelIndex trước khi phát LevelChanged nên đọc được ngay
        RefreshLevelText();
    }

    void HandleStateChanged(GameState state)
    {
        if (IsPaused) ClosePause();

        if (_resultRoutine != null)
        {
            StopCoroutine(_resultRoutine);
            _resultRoutine = null;
        }
        SetActive(winPanel, false);
        SetActive(losePanel, false);

        if (pauseButton != null) pauseButton.interactable = state == GameState.Playing;

        if (state == GameState.Win) _resultRoutine = StartCoroutine(ShowResult(winPanel));
        else if (state == GameState.Lose) _resultRoutine = StartCoroutine(ShowResult(losePanel));
    }

    IEnumerator ShowResult(GameObject panel)
    {
        // Đợi bộ 3 cuối cùng gộp xong rồi mới hiện bảng kết quả
        var slotBar = gameManager != null ? gameManager.slotBar : null;
        if (slotBar != null) yield return new WaitUntil(() => !slotBar.IsMerging);
        if (resultDelay > 0f) yield return new WaitForSeconds(resultDelay);

        SetActive(panel, true);
        _resultRoutine = null;
    }

    // ───────────────────────── Nội bộ ─────────────────────────

    void ClosePause()
    {
        IsPaused = false;
        Time.timeScale = 1f;
        SetActive(blackPanel, false);

        bool playing = gameManager == null || gameManager.State == GameState.Playing;
        if (pauseButton != null) pauseButton.interactable = playing;
        SetInput(playing);
    }

    void HideAllPanels()
    {
        SetActive(blackPanel, false);
        SetActive(winPanel, false);
        SetActive(losePanel, false);
    }

    static void SetActive(GameObject go, bool on)
    {
        if (go != null) go.SetActive(on);
    }

    void SetInput(bool enabled)
    {
        if (gameManager != null && gameManager.input != null)
            gameManager.input.inputEnabled = enabled;
    }

    void RefreshLevelText()
    {
        if (levelText == null || gameManager == null) return;
        levelText.text = string.Format(levelFormat, gameManager.CurrentLevelIndex + 1);
    }
}
