using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public enum GameState { Playing, Win, Lose }

/*
 * Điều phối một ván chơi:
 *   InputController -> HandleBlockClicked -> PathFinder -> grid.RemoveBlock
 *   -> xe chạy theo đường đi -> ra làn chờ -> slotBar.Add -> kiểm tra thắng/thua.
 *
 * Giữ chỗ (_incoming): xe vừa bấm được tính là đã chiếm 1 slot ngay lúc bấm,
 * để người chơi bấm nhanh nhiều xe liên tiếp cũng không vượt quá số slot.
 *
 * Phím R: chơi lại màn hiện tại.
 */
public class GameManager : MonoBehaviour
{
    [Header("References")]
    public GridManager grid;
    public SlotBar slotBar;
    public InputController input;

    [Header("Movement")]
    public float moveSpeed = 10f;      
    public float turnSpeed = 900f;     

    [Header("Debug")]
    public bool showDebugGUI = true;

    public GameState State { get; private set; } = GameState.Playing;
    public event System.Action<GameState> OnStateChanged;

    int _incoming;   

    // ───────────────────────── Vòng đời ─────────────────────────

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
        SetState(GameState.Playing);
    }

    void Update()
    {
        var kb = Keyboard.current;
        if (kb != null && kb.rKey.wasPressedThisFrame) Restart();
    }

    public void Restart()
    {
        StopAllCoroutines();   
        _incoming = 0;
        grid.Build();          
        SetState(GameState.Playing);
    }

    // ───────────────────────── Bấm xe ─────────────────────────

    void HandleBlockClicked(Block block)
    {
        if (State != GameState.Playing || block == null || block.data == null) return;
        if (!block.data.moveable) return;

        Vector2Int pos = Vector2Int.RoundToInt(block.currentPosition);

        if (grid.GetBlockView(pos) != block) return;

        if (slotBar.Count + _incoming >= slotBar.Capacity) return;

        List<Vector2Int> path = PathFinder.FindPathToExit(grid, pos);
        if (path == null || path.Count == 0)
        {
            StartCoroutine(Shake(block.transform));   
            return;
        }

        grid.RemoveBlock(pos);   
        _incoming++;
        StartCoroutine(DriveToSlot(block, path));
    }

    IEnumerator DriveToSlot(Block block, List<Vector2Int> path)
    {
        Transform t = block.transform;

        for (int i = 1; i < path.Count; i++)
            yield return MoveTo(t, grid.GridToWorld(path[i]));

        Vector2Int exit = path[path.Count - 1];
        Vector3 lanePoint = grid.GridToWorld(exit.x, exit.y + 1);
        yield return MoveTo(t, lanePoint);

        int targetIndex = Mathf.Min(slotBar.Count, slotBar.Capacity - 1);
        Vector3 slotPos = slotBar.GetSlotPosition(targetIndex);
        yield return MoveTo(t, new Vector3(slotPos.x, lanePoint.y, lanePoint.z));
        yield return MoveTo(t, slotPos);

        _incoming--;
        slotBar.Add(block);     

        CheckWin();
    }

    IEnumerator MoveTo(Transform t, Vector3 target)
    {
        if (t == null) yield break;

        Vector3 dir = target - t.position;
        dir.y = 0f;
        bool hasDir = dir.sqrMagnitude > 0.0001f;
        Quaternion look = hasDir ? Quaternion.LookRotation(dir, Vector3.up) : t.rotation;

        while (t != null && (t.position - target).sqrMagnitude > 0.0001f)
        {
            t.position = Vector3.MoveTowards(t.position, target, moveSpeed * Time.deltaTime);
            if (hasDir)
                t.rotation = Quaternion.RotateTowards(t.rotation, look, turnSpeed * Time.deltaTime);
            yield return null;
        }
        if (t != null) t.position = target;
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
        if (_incoming == 0 && slotBar.IsEmpty && grid.IsCleared())
            SetState(GameState.Win);
    }

    void SetState(GameState s)
    {
        State = s;
        if (input != null) input.inputEnabled = (s == GameState.Playing);
        Debug.Log($"[GameManager] State = {s}");
        OnStateChanged?.Invoke(s);
    }

    // ───────────────────────── Debug GUI (tạm, thay bằng UI sau) ─────────────────────────

    void OnGUI()
    {
        if (!showDebugGUI) return;
        var style = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(Screen.height * 0.025f) };
        string text = $"State: {State}   Slot: {slotBar.Count}/{slotBar.Capacity} (+{_incoming})   [R] chơi lại";
        GUI.Label(new Rect(20, 20, Screen.width - 40, Screen.height * 0.05f), text, style);
    }
}