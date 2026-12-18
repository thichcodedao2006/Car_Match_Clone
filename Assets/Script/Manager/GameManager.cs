using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public enum GameState { Playing, Win, Lose }

/*
 * Điều phối một ván chơi:
 *   InputController -> HandleBlockClicked -> PathFinder -> grid.RemoveBlock
 *   -> slotBar.Reserve (giữ chỗ ngay) -> xe chạy tới slot đã giữ
 *   -> slotBar.Arrive (gộp 3) -> kiểm tra thắng/thua.
 *
 * Level: GameManager giữ danh sách LevelData. NextLevel() / LoadLevel()
 * -> phát EventBus.LevelChanged(level mới) -> GridManager nhận signal và build lại.
 * Thắng: mặc định đứng ở trạng thái Win, UIManager hiện WinPanel (nút Next gọi NextLevel).
 * Bật autoNextLevel thì tự chuyển màn sau nextLevelDelay giây như trước.
 * Trạng thái ván (Playing/Win/Lose) phát qua EventBus.GameStateChanged.
 *
 * Đích của xe được đọc lại mỗi frame, vì slot đã giữ có thể dịch
 * khi xe khác chen vào hoặc khi có bộ 3 bị gộp.
 *
 * Phím R: chơi lại màn hiện tại. Phím N: qua màn tiếp (để test).
 */
public class GameManager : MonoBehaviour
{
    [Header("References (để trống sẽ tự tìm trong scene)")]
    public GridManager grid;
    public SlotBar slotBar;
    public InputController input;

    [Header("Levels")]
    public List<LevelData> levels = new List<LevelData>();
    [Tooltip("Màn bắt đầu khi bấm Play (để test nhanh một màn)")]
    public int startLevelIndex = 0;
    [Tooltip("Thắng thì tự chuyển màn. Tắt khi dùng WinPanel có nút Next")]
    public bool autoNextLevel = false;
    [Tooltip("Thời gian chờ sau khi thắng trước khi tự chuyển màn (chỉ khi bật autoNextLevel)")]
    public float nextLevelDelay = 1.2f;
    [Tooltip("Hết danh sách thì quay lại màn đầu")]
    public bool loopLevels = true;

    [Header("Movement")]
    public float moveSpeed = 10f;
    public float turnSpeed = 900f;

    [Header("Debug")]
    public bool showDebugGUI = true;

    public GameState State { get; private set; } = GameState.Playing;

    /// Xe bấm hợp lệ, đã giữ chỗ và bắt đầu chạy (âm thanh click, rung nhẹ...).
    public event System.Action<Block> OnBlockLaunched;
    /// Bấm vào xe nhưng không đi được: không có đường, hàng chờ kín chỗ, hoặc xe không di chuyển được.
    public event System.Action<Block> OnBlockBlocked;

    public int CurrentLevelIndex { get; private set; }
    public LevelData CurrentLevel =>
        CurrentLevelIndex >= 0 && CurrentLevelIndex < levels.Count ? levels[CurrentLevelIndex] : null;

    // ───────────────────────── Vòng đời ─────────────────────────

    void Reset() => FindReferences();      // gắn component trong Editor là tự điền sẵn
    void Awake() => FindReferences();      // phòng khi chưa điền: tìm trước OnEnable

    void FindReferences()
    {
        if (grid == null) grid = FindFirstObjectByType<GridManager>();
        if (slotBar == null) slotBar = FindFirstObjectByType<SlotBar>();
        if (input == null) input = FindFirstObjectByType<InputController>();
    }

    void OnEnable()
    {
        if (input != null) input.OnBlockClicked += HandleBlockClicked;
        if (slotBar != null) slotBar.OnFull += HandleSlotFull;
    }

    void OnDisable()
    {
        if (input != null) input.OnBlockClicked -= HandleBlockClicked;
        if (slotBar != null) slotBar.OnFull -= HandleSlotFull;
    }

    void Start()
    {
        if (levels.Count > 0)
        {
            LoadLevel(startLevelIndex);
        }
        else
        {
            Debug.LogWarning("[GameManager] Danh sách levels trống, build level đang gán trong GridManager.", this);
            grid.Build();
            SetState(GameState.Playing);
        }
    }

    void Update()
    {
        var kb = Keyboard.current;
        if (kb == null) return;
        if (kb.rKey.wasPressedThisFrame) Restart();
        if (kb.nKey.wasPressedThisFrame) NextLevel();
    }

    // ───────────────────────── Level ─────────────────────────

    public void LoadLevel(int index)
    {
        if (levels.Count == 0) return;

        StopAllCoroutines();   // dừng xe đang chạy / đếm giờ chuyển màn
        CurrentLevelIndex = Mathf.Clamp(index, 0, levels.Count - 1);
        var level = levels[CurrentLevelIndex];

        if (level == null)
        {
            Debug.LogError($"[GameManager] levels[{CurrentLevelIndex}] đang trống.", this);
            return;
        }

        Debug.Log($"[GameManager] Load level {CurrentLevelIndex + 1}/{levels.Count}: {level.name}");
        EventBus.RaiseLevelChanged(level);   // GridManager nhận và build lại
        SetState(GameState.Playing);
    }

    public void NextLevel()
    {
        if (levels.Count == 0) return;

        int next = CurrentLevelIndex + 1;
        if (next >= levels.Count)
        {
            if (!loopLevels)
            {
                Debug.Log("[GameManager] Đã qua hết các màn.");
                return;
            }
            next = 0;
        }
        LoadLevel(next);
    }

    IEnumerator NextLevelAfterDelay()
    {
        // Đợi hiệu ứng gộp 3 cuối cùng diễn xong rồi mới đếm giờ chuyển màn
        if (slotBar != null) yield return new WaitUntil(() => !slotBar.IsMerging);
        yield return new WaitForSeconds(nextLevelDelay);
        NextLevel();
    }

    public void Restart()
    {
        StopAllCoroutines();
        grid.Build();
        SetState(GameState.Playing);
    }

    // ───────────────────────── Bấm xe ─────────────────────────

    void HandleBlockClicked(Block block)
    {
        if (State != GameState.Playing || block == null || block.data == null) return;
        Vector2Int pos = block.currentPosition;
        if (grid.GetBlockView(pos) != block) return;   // xe đã rời lưới

        if (!block.data.moveable || !slotBar.CanReserve)   // xe đứng yên / hàng chờ đã kín chỗ (tính cả xe đang chạy)
        {
            OnBlockBlocked?.Invoke(block);
            return;
        }

        List<Vector2Int> path = PathFinder.FindPathToExit(grid, pos);
        if (path == null || path.Count == 0)
        {
            OnBlockBlocked?.Invoke(block);
            StartCoroutine(Shake(block.transform));
            return;
        }

        grid.RemoveBlock(pos);
        slotBar.Reserve(block);                        // giữ chỗ ngay lúc bấm
        StartCoroutine(DriveToSlot(block, path));
        OnBlockLaunched?.Invoke(block);
    }

    IEnumerator DriveToSlot(Block block, List<Vector2Int> path)
    {
        Transform t = block.transform;

        // 1. Chạy theo đường BFS
        for (int i = 1; i < path.Count; i++)
        {
            Vector3 p = grid.GridToWorld(path[i]);
            yield return MoveTo(t, () => p);
        }

        // 2. Ra khỏi lưới, xuống làn trống giữa lưới và slot bar
        Vector2Int exit = path[path.Count - 1];
        Vector3 lane = grid.GridToWorld(exit.x, exit.y + 1);
        yield return MoveTo(t, () => lane);

        // 3. Chạy ngang theo làn tới cột của slot đã giữ, rồi vào slot.
        //    Đích đọc lại mỗi frame vì slot có thể dịch.
        yield return MoveTo(t, () =>
        {
            Vector3 s = slotBar.GetReservedPosition(block);
            return new Vector3(s.x, lane.y, lane.z);
        });
        yield return MoveTo(t, () => slotBar.GetReservedPosition(block));

        // 4. Tới nơi: SlotBar gộp 3 / báo đầy
        slotBar.Arrive(block);
        CheckWin();
    }

    IEnumerator MoveTo(Transform t, System.Func<Vector3> target)
    {
        while (t != null)
        {
            Vector3 goal = target();
            Vector3 dir = goal - t.position;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.0001f)
            {
                t.position = goal;
                yield break;
            }

            t.position = Vector3.MoveTowards(t.position, goal, moveSpeed * Time.deltaTime);
            t.rotation = Quaternion.RotateTowards(t.rotation,
                Quaternion.LookRotation(dir, Vector3.up), turnSpeed * Time.deltaTime);
            yield return null;
        }
    }

    IEnumerator Shake(Transform t, float duration = 0.25f, float strength = 0.08f)
    {
        Vector3 origin = t.position;
        float time = 0f;
        while (time < duration && t != null)
        {
            time += Time.deltaTime;
            float offset = Mathf.Sin(time * 60f) * strength * (1f - time / duration);
            t.position = origin + t.right * offset;
            yield return null;
        }
        if (t != null) t.position = origin;
    }

    // ───────────────────────── Thắng / thua ─────────────────────────

    void HandleSlotFull()
    {
        if (State == GameState.Playing) SetState(GameState.Lose);
    }

    void CheckWin()
    {
        if (State != GameState.Playing) return;
        if (slotBar.IsEmpty && grid.IsCleared())
        {
            SetState(GameState.Win);
            if (autoNextLevel) StartCoroutine(NextLevelAfterDelay());
        }
    }

    void SetState(GameState s)
    {
        State = s;
        if (input != null) input.inputEnabled = (s == GameState.Playing);
        Debug.Log($"[GameManager] State = {s}");
        EventBus.RaiseGameStateChanged(s);
    }

    // ───────────────────────── Debug GUI ─────────────────────────

    void OnGUI()
    {
        if (!showDebugGUI || slotBar == null) return;
        var style = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(Screen.height * 0.025f) };
        string lv = levels.Count > 0 ? $"Level {CurrentLevelIndex + 1}/{levels.Count}   " : "";
        string text = $"{lv}State: {State}   Slot: {slotBar.ArrivedCount} tới / {slotBar.Count} giữ / {slotBar.Capacity}   [R] chơi lại  [N] màn tiếp";
        GUI.Label(new Rect(20, 20, Screen.width - 40, Screen.height * 0.05f), text, style);
    }
}
