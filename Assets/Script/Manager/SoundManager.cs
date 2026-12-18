using System.Collections;
using UnityEngine;
using UnityEngine.UI;
#if UNITY_EDITOR
using UnityEditor;
#endif

/*
 * Quản lý âm thanh hiệu ứng (SFX).
 *
 *   - Bấm xe đi được      -> retro_click     (GameManager.OnBlockLaunched)
 *   - Bấm xe không đi được -> wrong           (GameManager.OnBlockBlocked: không có đường,
 *                                              hàng chờ kín chỗ, xe không di chuyển được)
 *   - Gộp 3 xe            -> slime_squish    (EventBus.Matched, lúc 2 xe bên chạm xe giữa)
 *   - Thắng               -> victory         (EventBus.GameStateChanged = Win)
 *   - Thua                -> losing          (EventBus.GameStateChanged = Lose)
 *     Signal Win phát ngay lúc xe cuối tới slot, trước khi bộ 3 cuối kịp gộp.
 *     Bật winAfterMerge thì đợi hiệu ứng gộp xong (sau tiếng slime_squish) mới phát victory.
 *   - Mọi nút UI          -> interface_click (tự gắn vào mọi Button trong scene lúc Start,
 *                                              kể cả nút đang ẩn như trong BlackPanel)
 *
 * Không dùng Singleton: SoundManager tự nghe sự kiện, các hệ thống khác không cần biết nó.
 * Nút nào không muốn có tiếng thì kéo vào danh sách "Silent Buttons".
 * Nút sinh ra sau lúc Start (vd từ prefab) thì gọi RegisterButton(button).
 *
 * Gắn component lên một object trong scene (vd GameManager). Trong Editor, lúc gắn
 * component sẽ tự điền clip theo tên file trong project và tự tìm GameManager.
 */
public class SoundManager : MonoBehaviour
{
    [Header("References (để trống sẽ tự tìm)")]
    public GameManager gameManager;
    public AudioSource sfxSource;

    [Header("Clips")]
    public AudioClip clickClip;     // retro_click
    public AudioClip wrongClip;     // wrong
    public AudioClip mergeClip;     // slime_squish
    public AudioClip uiClickClip;   // interface_click
    public AudioClip winClip;       // victory
    public AudioClip loseClip;      // losing

    [Header("Volume")]
    [Range(0f, 1f)] public float masterVolume = 1f;
    [Range(0f, 1f)] public float clickVolume = 0.8f;
    [Range(0f, 1f)] public float wrongVolume = 0.8f;
    [Range(0f, 1f)] public float mergeVolume = 1f;
    [Range(0f, 1f)] public float uiClickVolume = 0.8f;
    [Range(0f, 1f)] public float winVolume = 1f;
    [Range(0f, 1f)] public float loseVolume = 1f;

    [Header("Win / Lose")]
    [Tooltip("Đợi hiệu ứng gộp cuối cùng xong mới phát tiếng thắng (tránh đè lên tiếng gộp)")]
    public bool winAfterMerge = true;

    [Header("Variation")]
    [Tooltip("Lệch cao độ ngẫu nhiên cho tiếng trong game (click, gộp) cho đỡ nhàm. 0 = tắt")]
    [Range(0f, 0.3f)] public float pitchJitter = 0.06f;

    [Header("UI Buttons")]
    [Tooltip("Tự gắn tiếng interface_click vào mọi Button trong scene")]
    public bool autoHookButtons = true;
    [Tooltip("Các nút KHÔNG phát tiếng")]
    public Button[] silentButtons;

    const string MUTE_KEY = "Sound_Muted";

    public bool Muted { get; private set; }

    // ───────────────────────── Vòng đời ─────────────────────────

    void Reset()
    {
        FindReferences();
#if UNITY_EDITOR
        if (clickClip == null) clickClip = FindClip("retro_click");
        if (wrongClip == null) wrongClip = FindClip("wrong");
        if (mergeClip == null) mergeClip = FindClip("slime_squish");
        if (uiClickClip == null) uiClickClip = FindClip("interface_click");
        if (winClip == null) winClip = FindClip("victory");
        if (loseClip == null) loseClip = FindClip("losing");
#endif
    }

    void Awake()
    {
        FindReferences();
        if (sfxSource == null) sfxSource = gameObject.AddComponent<AudioSource>();
        sfxSource.playOnAwake = false;
        sfxSource.loop = false;
        sfxSource.spatialBlend = 0f;   // âm 2D, không phụ thuộc vị trí camera

        Muted = PlayerPrefs.GetInt(MUTE_KEY, 0) == 1;
    }

    void FindReferences()
    {
        if (gameManager == null) gameManager = FindFirstObjectByType<GameManager>();
        if (sfxSource == null) sfxSource = GetComponent<AudioSource>();
    }

    void OnEnable()
    {
        if (gameManager != null)
        {
            gameManager.OnBlockLaunched += HandleBlockLaunched;
            gameManager.OnBlockBlocked += HandleBlockBlocked;
        }
        EventBus.Matched += HandleMatched;
        EventBus.GameStateChanged += HandleStateChanged;
    }

    void OnDisable()
    {
        if (gameManager != null)
        {
            gameManager.OnBlockLaunched -= HandleBlockLaunched;
            gameManager.OnBlockBlocked -= HandleBlockBlocked;
        }
        EventBus.Matched -= HandleMatched;
        EventBus.GameStateChanged -= HandleStateChanged;
    }

    void Start()
    {
        if (!autoHookButtons) return;
        var buttons = FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var b in buttons) RegisterButton(b);
    }

    // ───────────────────────── Sự kiện ─────────────────────────

    void HandleBlockLaunched(Block block) => Play(clickClip, clickVolume);

    void HandleBlockBlocked(Block block) => Play(wrongClip, wrongVolume, jitter: false);

    void HandleMatched(BlockColor color) => Play(mergeClip, mergeVolume);

    void PlayUIClick() => Play(uiClickClip, uiClickVolume, jitter: false);

    Coroutine _winRoutine;

    void HandleStateChanged(GameState state)
    {
        // Chơi lại / qua màn trước khi tiếng thắng kịp phát thì huỷ
        if (_winRoutine != null)
        {
            StopCoroutine(_winRoutine);
            _winRoutine = null;
        }

        if (state == GameState.Win) _winRoutine = StartCoroutine(PlayWin());
        else if (state == GameState.Lose) Play(loseClip, loseVolume, jitter: false);
    }

    IEnumerator PlayWin()
    {
        var slotBar = gameManager != null ? gameManager.slotBar : null;
        if (winAfterMerge && slotBar != null)
            yield return new WaitUntil(() => !slotBar.IsMerging);

        Play(winClip, winVolume, jitter: false);
        _winRoutine = null;
    }

    // ───────────────────────── API ─────────────────────────

    /// Gắn tiếng interface_click cho một nút (dùng cho nút sinh ra sau lúc Start).
    public void RegisterButton(Button button)
    {
        if (button == null || System.Array.IndexOf(silentButtons ?? new Button[0], button) >= 0) return;
        button.onClick.RemoveListener(PlayUIClick);   // tránh gắn 2 lần
        button.onClick.AddListener(PlayUIClick);
    }

    public void Play(AudioClip clip, float volume = 1f, bool jitter = true)
    {
        if (Muted || clip == null || sfxSource == null) return;

        // PlayOneShot dùng chung pitch của AudioSource: đổi pitch ngay trước khi phát
        sfxSource.pitch = jitter ? 1f + Random.Range(-pitchJitter, pitchJitter) : 1f;
        sfxSource.PlayOneShot(clip, volume * masterVolume);
    }

    public void SetMuted(bool muted)
    {
        Muted = muted;
        PlayerPrefs.SetInt(MUTE_KEY, muted ? 1 : 0);
        if (muted && sfxSource != null) sfxSource.Stop();
    }

    public void ToggleMute() => SetMuted(!Muted);

#if UNITY_EDITOR
    static AudioClip FindClip(string name)
    {
        foreach (var guid in AssetDatabase.FindAssets($"{name} t:AudioClip"))
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            if (System.IO.Path.GetFileNameWithoutExtension(path) == name)
                return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        }
        return null;
    }
#endif
}
