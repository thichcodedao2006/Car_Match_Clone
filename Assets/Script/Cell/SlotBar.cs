using System.Collections.Generic;
using UnityEngine;

/*
 * Hàng chờ m ô nằm dưới lưới.
 *  - Add(block): đặt xe vào hàng chờ (xếp cạnh xe cùng màu), rồi kiểm tra gộp 3.
 *  - Đủ 3 xe cùng màu -> xoá, dồn các xe còn lại.
 *  - Hàng chờ đầy sau khi kiểm tra gộp -> signal thua
 *
 * Logic dựa trên block.data (BlockData), view chỉ đặt vị trí theo sau.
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

    public event System.Action<BlockColor> OnMatched;
    public event System.Action OnFull;
    public event System.Action OnChanged;

    readonly List<Block> _slots = new List<Block>();
    int _capacity;
    float _cellSize = 1f;
    float _blockHeight = 1f;
    const string TILES_NAME = "SlotTiles";

    public int Capacity => _capacity > 0 ? _capacity : previewCapacity;
    public int Count => _slots.Count;
    public bool IsFull => Count >= Capacity;
    public bool IsEmpty => Count == 0;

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

        // Sinh tấm nền cho từng slot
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
        // Xoá tấm nền slot cũ
        var oldTiles = transform.Find(TILES_NAME);
        if (oldTiles != null)
        {
            if (Application.isPlaying) Destroy(oldTiles.gameObject);
            else DestroyImmediate(oldTiles.gameObject);
        }

        foreach (var b in _slots)
            if (b != null)
            {
                if (Application.isPlaying) Destroy(b.gameObject);
                else DestroyImmediate(b.gameObject);
            }
        _slots.Clear();
    }

    // ───────────────────────── Vị trí ─────────────────────────

    public Vector3 GetSlotPosition(int index)
    {
        float x = (index - (Capacity - 1) * 0.5f) * spacing;
        return transform.TransformPoint(new Vector3(x, 0f, 0f));
    }

    public Bounds GetBounds()
    {
        float width = (Capacity - 1) * spacing + _cellSize;
        var center = transform.position + Vector3.up * (_blockHeight * 0.5f);
        return new Bounds(center, new Vector3(width, _blockHeight, _cellSize));
    }

    // ───────────────────────── Logic ─────────────────────────

    public bool CanAdd => !IsFull;

    public bool Add(Block block)
    {
        if (block == null || IsFull) return false;

        int insertAt = _slots.Count;
        for (int i = _slots.Count - 1; i >= 0; i--)
        {
            if (_slots[i].data.color == block.data.color)
            {
                insertAt = i + 1;
                break;
            }
        }
        _slots.Insert(insertAt, block);
        block.transform.SetParent(transform, true);

        ResolveMatches();
        RefreshPositions();
        OnChanged?.Invoke();

        if (IsFull) OnFull?.Invoke();
        return true;
    }

    void ResolveMatches()
    {
        bool found = true;
        while (found)
        {
            found = false;
            var counts = new Dictionary<BlockColor, int>();
            foreach (var b in _slots)
            {
                var c = b.data.color;
                counts[c] = counts.TryGetValue(c, out var n) ? n + 1 : 1;
                if (counts[c] >= matchCount)
                {
                    RemoveColor(c, matchCount);
                    OnMatched?.Invoke(c);
                    found = true;
                    break;
                }
            }
        }
    }

    void RemoveColor(BlockColor color, int amount)
    {
        for (int i = 0; i < _slots.Count && amount > 0;)
        {
            if (_slots[i].data.color == color)
            {
                var b = _slots[i];
                _slots.RemoveAt(i);
                if (Application.isPlaying) Destroy(b.gameObject);
                else DestroyImmediate(b.gameObject);
                amount--;
            }
            else i++;
        }
    }

    void RefreshPositions()
    {
        for (int i = 0; i < _slots.Count; i++)
        {
            _slots[i].transform.position = GetSlotPosition(i);
            _slots[i].transform.rotation = transform.rotation;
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
