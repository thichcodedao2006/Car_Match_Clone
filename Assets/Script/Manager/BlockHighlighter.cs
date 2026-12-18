using System.Collections.Generic;
using UnityEngine;

/*
 * Làm sáng các xe đang bấm được (có đường ra lối thoát).
 *
 * Không kiểm tra trong Update. Chỉ tính lại khi có sự kiện làm kết quả thay đổi:
 *  - grid.OnGridChanged             : Build, RemoveBlock (có xe rời lưới -> đường mới mở ra)
 *  - slotBar.OnChanged              : hàng chờ kín chỗ thì không xe nào bấm được
 *  - EventBus.GameStateChanged      : hết ván thì tắt hết
 *
 * Mỗi lần tính lại chỉ chạy 1 lượt loang ngược cho cả bàn (PathFinder.FindMovableBlocks),
 * và chỉ gọi SetHighlight cho xe đổi trạng thái.
 */
public class BlockHighlighter : MonoBehaviour
{
    [Header("References (để trống sẽ tự tìm trong scene)")]
    public GridManager grid;
    public SlotBar slotBar;

    readonly HashSet<Block> _lit = new HashSet<Block>();
    GameState _state = GameState.Playing;

    void Reset() => FindReferences();      // gắn component trong Editor là tự điền sẵn
    void Awake() => FindReferences();      // phòng khi chưa điền: tìm trước OnEnable

    void FindReferences()
    {
        if (grid == null) grid = FindFirstObjectByType<GridManager>();
        if (slotBar == null) slotBar = FindFirstObjectByType<SlotBar>();
    }

    void OnEnable()
    {
        if (grid != null) grid.OnGridChanged += Refresh;
        if (slotBar != null) slotBar.OnChanged += Refresh;
        EventBus.GameStateChanged += HandleStateChanged;
    }

    void OnDisable()
    {
        if (grid != null) grid.OnGridChanged -= Refresh;
        if (slotBar != null) slotBar.OnChanged -= Refresh;
        EventBus.GameStateChanged -= HandleStateChanged;
    }

    void Start()
    {
        Refresh();   // phòng khi lưới đã Build trước khi script này đăng ký sự kiện
    }

    void HandleStateChanged(GameState state)
    {
        _state = state;
        Refresh();
    }

    public void Refresh()
    {
        if (grid == null || grid.Cells == null) return;

        bool canPlay = (slotBar == null || slotBar.CanReserve) && _state == GameState.Playing;

        var now = new HashSet<Block>();
        if (canPlay)
        {
            foreach (var p in PathFinder.FindMovableBlocks(grid))
            {
                var b = grid.GetBlockView(p);
                if (b != null && b.data != null && b.data.moveable) now.Add(b);
            }
        }

        // Tắt xe không còn bấm được (kể cả xe vừa rời lưới), bật xe mới bấm được
        foreach (var b in _lit)
            if (b != null && !now.Contains(b)) b.SetHighlight(false);
        foreach (var b in now)
            b.SetHighlight(true);

        _lit.Clear();
        _lit.UnionWith(now);
    }
}
