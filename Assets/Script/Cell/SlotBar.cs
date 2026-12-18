using System.Collections.Generic;
using UnityEngine;

/*
 * Hàng chờ m ô nằm dưới lưới.
 *
 * Luồng 2 bước:
 *  - Reserve(block): gọi NGAY khi bấm xe có đường đi. Xe được xếp vào ô trống
 *    cuối hàng (không gom theo màu) và giữ chỗ, dù vẫn đang chạy trên lưới.
 *  - Arrive(block): gọi khi xe chạy tới slot. Lúc này mới kiểm tra gộp 3
 *    (chỉ tính các xe đã tới).
 *
 * Thua khi: hàng chờ đầy, mọi xe đã tới và không gộp được nữa -> OnFull.
 * Xe đã tới sẽ tự trượt mượt về đúng vị trí khi danh sách thay đổi.
 */
public class SlotBar : MonoBehaviour
{
    [Header("Layout")]
    [Tooltip("Khoảng cách giữa tâm 2 slot")]
    public float spacing = 1.1f;
    [Tooltip("Khoảng trống giữa mép dưới lưới và slot bar")]
    public float gapBelowGrid = 1.0f;
    [Tooltip("Số slot khi chưa Setup, chỉ để vẽ gizmo")]
    public int previewCapacity = 7;
    [Tooltip("Tấm nền đặt dưới mỗi slot (chỉ để hiển thị, có thể để trống)")]
    public GameObject slotTilePrefab;

    [Header("Rules")]
    public int matchCount = 3;

    [Header("Animation")]
    [Tooltip("Tốc độ xe trong hàng chờ trượt sang chỗ mới")]
    public float shiftSpeed = 12f;

    public event System.Action OnFull;
    public event System.Action OnChanged;

    class Entry
    {
        public Block block;
        public bool arrived;
    }

    readonly List<Entry> _slots = new List<Entry>();
    int _capacity;
    float _cellSize = 1f;
    float _blockHeight = 1f;
    const string TILES_NAME = "SlotTiles";

    public int Capacity => _capacity > 0 ? _capacity : previewCapacity;
    public int Count => _slots.Count;              // tính cả xe đang chạy tới (đã giữ chỗ)
    public bool IsFull => Count >= Capacity;
    public bool IsEmpty => Count == 0;
    public bool CanReserve => !IsFull;

    public int ArrivedCount
    {
        get
        {
            int n = 0;
            foreach (var e in _slots) if (e.arrived) n++;
            return n;
        }
    }

    bool AllArrived => ArrivedCount == Count;

    // ───────────────────────── Setup ─────────────────────────

    public void Setup(int capacity, GridManager grid)
    {
        Clear();
        _capacity = Mathf.Max(matchCount, capacity);
        _cellSize = grid.cellSize;
        _blockHeight = grid.blockHeight;

        Bounds g = grid.GetGridBounds();
        transform.position = new Vector3(
            g.center.x,
            grid.transform.position.y,
            g.min.z - gapBelowGrid - _cellSize * 0.5f);
        transform.rotation = grid.transform.rotation;

        if (slotTilePrefab != null)
        {
            var tiles = new GameObject(TILES_NAME).transform;
            tiles.SetParent(transform, false);
            for (int i = 0; i < _capacity; i++)
            {
                var tile = Instantiate(slotTilePrefab, GetSlotPosition(i), transform.rotation, tiles);
                tile.name = $"SlotTile_{i}";
            }
        }
    }

    public void Clear()
    {
        var oldTiles = transform.Find(TILES_NAME);
        if (oldTiles != null) DestroyObj(oldTiles.gameObject);

        foreach (var e in _slots)
            if (e.block != null) DestroyObj(e.block.gameObject);
        _slots.Clear();
    }

    static void DestroyObj(GameObject go)
    {
        if (Application.isPlaying) Destroy(go);
        else DestroyImmediate(go);
    }

    // ───────────────────────── Vị trí ─────────────────────────

    public Vector3 GetSlotPosition(int index)
    {
        float x = (index - (Capacity - 1) * 0.5f) * spacing;
        return transform.TransformPoint(new Vector3(x, 0f, 0f));
    }

    /// Vị trí slot mà block đang giữ chỗ. Có thể thay đổi theo thời gian (gộp, chèn xe mới).
    public Vector3 GetReservedPosition(Block block)
    {
        int i = IndexOf(block);
        return i >= 0 ? GetSlotPosition(i) : block.transform.position;
    }

    public Bounds GetBounds()
    {
        float width = (Capacity - 1) * spacing + _cellSize;
        var center = transform.position + Vector3.up * (_blockHeight * 0.5f);
        return new Bounds(center, new Vector3(width, _blockHeight, _cellSize));
    }

    int IndexOf(Block block)
    {
        for (int i = 0; i < _slots.Count; i++)
            if (_slots[i].block == block) return i;
        return -1;
    }

    // ───────────────────────── Logic ─────────────────────────

    /// Giữ chỗ cho xe ngay khi bấm. Trả về false nếu hàng chờ đã kín chỗ.
    public bool Reserve(Block block)
    {
        if (block == null || IsFull || IndexOf(block) >= 0) return false;

        // Luôn xếp vào ô trống cuối hàng, không gom theo màu
        _slots.Add(new Entry { block = block, arrived = false });
        OnChanged?.Invoke();
        return true;
    }

    /// Xe đã chạy tới slot: chốt vị trí, kiểm tra gộp 3, kiểm tra thua.
    public void Arrive(Block block)
    {
        int i = IndexOf(block);
        if (i < 0) return;

        _slots[i].arrived = true;
        block.transform.SetParent(transform, true);
        block.transform.SetPositionAndRotation(GetSlotPosition(i), transform.rotation);

        ResolveMatches();
        OnChanged?.Invoke();

        // Chỉ thua khi mọi xe đã tới mà vẫn đầy (xe đang chạy có thể còn tạo ra bộ 3)
        if (IsFull && AllArrived) OnFull?.Invoke();
    }

    /// Giữ lại cho tiện test: giữ chỗ và tới nơi ngay lập tức.
    public bool Add(Block block)
    {
        if (!Reserve(block)) return false;
        Arrive(block);
        return true;
    }

    void ResolveMatches()
    {
        bool found = true;
        while (found)
        {
            found = false;
            var counts = new Dictionary<BlockColor, int>();
            foreach (var e in _slots)
            {
                if (!e.arrived) continue;          // xe đang chạy chưa được tính
                var c = e.block.data.color;
                counts[c] = counts.TryGetValue(c, out var n) ? n + 1 : 1;
                if (counts[c] >= matchCount)
                {
                    RemoveArrived(c, matchCount);
                    EventBus.RaiseMatched(c);
                    found = true;
                    break;
                }
            }
        }
    }

    void RemoveArrived(BlockColor color, int amount)
    {
        for (int i = 0; i < _slots.Count && amount > 0;)
        {
            var e = _slots[i];
            if (e.arrived && e.block.data.color == color)
            {
                _slots.RemoveAt(i);
                DestroyObj(e.block.gameObject);
                amount--;
            }
            else i++;
        }
    }

    // Xe đã tới trượt mượt về đúng vị trí khi danh sách thay đổi
    void Update()
    {
        for (int i = 0; i < _slots.Count; i++)
        {
            var e = _slots[i];
            if (!e.arrived || e.block == null) continue;
            var t = e.block.transform;
            t.position = Vector3.MoveTowards(t.position, GetSlotPosition(i), shiftSpeed * Time.deltaTime);
        }
    }

    // ───────────────────────── Gizmos ─────────────────────────

    void OnDrawGizmos()
    {
        Gizmos.color = new Color(1f, 0.8f, 0.2f, 0.6f);
        for (int i = 0; i < Capacity; i++)
            Gizmos.DrawWireCube(GetSlotPosition(i), new Vector3(spacing * 0.9f, 0.02f, _cellSize * 0.9f));
    }
}
