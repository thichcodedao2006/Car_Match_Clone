using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/*
 * Hàng chờ m ô nằm dưới lưới.
 *
 * Luồng 2 bước:
 *  - Reserve(block): gọi NGAY khi bấm xe có đường đi và giữ chỗ, dù xe vẫn đang
 *    chạy trên lưới. Xe được chèn NGAY SAU xe cùng màu gần nhất (tìm từ cuối hàng
 *    sang trái), các xe phía sau bị đẩy lùi 1 ô. Chưa có xe cùng màu thì xếp cuối hàng.
 *    Vì luôn chèn như vậy nên xe cùng màu luôn nằm liền nhau thành 1 cụm.
 *    Màu tính cả xe đang chạy tới (đã giữ chỗ), không chỉ xe đã tới.
 *  - Arrive(block): gọi khi xe chạy tới slot. Lúc này mới kiểm tra gộp 3
 *    (chỉ tính các xe đã tới).
 *
 * Thua khi: hàng chờ đầy, mọi xe đã tới và không gộp được nữa -> OnFull.
 * Xe đã tới sẽ tự trượt mượt về đúng vị trí khi danh sách thay đổi.
 *
 * Hiệu ứng gộp 3 (MergeEffect): 3 xe được gỡ khỏi danh sách NGAY khi khớp
 * (logic thắng/thua, xe khác trượt vào chỗ trống không phải đợi), rồi mới diễn:
 *   1. Cả 3 xe nâng lên cao (liftHeight).
 *   2. 2 xe bên bay vào xe ở giữa (theo thứ tự slot), vừa bay vừa thu nhỏ.
 *   3. Xe giữa kéo dãn trục dọc (stretchY), pivot ở đáy nên dãn lên trên.
 *   4. Xe giữa thu về 0 rồi biến mất. EventBus.Matched phát lúc 2 xe bên chạm xe giữa.
 * Dùng Time.deltaTime nên Pause (timeScale = 0) cũng dừng hiệu ứng.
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

    [Header("Merge Effect")]
    [Tooltip("Độ cao nâng 3 xe lên trước khi gộp")]
    public float liftHeight = 0.8f;
    public float liftDuration = 0.15f;
    [Tooltip("Thời gian 2 xe bên bay vào xe giữa")]
    public float gatherDuration = 0.18f;
    [Tooltip("Tỉ lệ thu nhỏ của 2 xe bên khi chạm xe giữa")]
    [Range(0.1f, 1f)] public float gatherScale = 0.6f;
    [Tooltip("Hệ số kéo dãn trục dọc của xe giữa")]
    public float stretchY = 1.35f;
    public float stretchDuration = 0.12f;
    public float vanishDuration = 0.15f;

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

    readonly List<Block> _merging = new List<Block>();   // xe đang diễn hiệu ứng gộp (đã rời _slots)
    int _activeMerges;

    /// Còn hiệu ứng gộp đang chạy (GameManager đợi xong mới chuyển màn).
    public bool IsMerging => _activeMerges > 0;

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

        // Dừng hiệu ứng gộp dở dang (chơi lại / chuyển màn giữa chừng)
        if (Application.isPlaying) StopAllCoroutines();
        foreach (var b in _merging)
            if (b != null) DestroyObj(b.gameObject);
        _merging.Clear();
        _activeMerges = 0;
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

        // Tìm từ cuối hàng sang trái xe cùng màu gần nhất, chèn ngay sau nó.
        // Các xe phía sau tự lùi 1 ô (xe đã tới trượt trong Update, xe đang chạy đọc lại đích mỗi frame).
        int insertAt = _slots.Count;
        for (int i = _slots.Count - 1; i >= 0; i--)
        {
            var b = _slots[i].block;
            if (b != null && b.data.color == block.data.color)
            {
                insertAt = i + 1;
                break;
            }
        }
        _slots.Insert(insertAt, new Entry { block = block, arrived = false });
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
                    var group = TakeArrived(c, matchCount);
                    if (Application.isPlaying)
                    {
                        StartCoroutine(MergeEffect(group, c));
                    }
                    else
                    {
                        foreach (var b in group) DestroyObj(b.gameObject);
                        EventBus.RaiseMatched(c);
                    }
                    found = true;
                    break;
                }
            }
        }
    }

    /// Gỡ các xe đã tới cùng màu khỏi hàng chờ (không Destroy), trả về theo thứ tự slot trái -> phải.
    List<Block> TakeArrived(BlockColor color, int amount)
    {
        var taken = new List<Block>(amount);
        for (int i = 0; i < _slots.Count && amount > 0;)
        {
            var e = _slots[i];
            if (e.arrived && e.block.data.color == color)
            {
                _slots.RemoveAt(i);
                taken.Add(e.block);
                amount--;
            }
            else i++;
        }
        return taken;
    }

    // ───────────────────────── Hiệu ứng gộp ─────────────────────────

    IEnumerator MergeEffect(List<Block> group, BlockColor color)
    {
        _activeMerges++;
        _merging.AddRange(group);

        int n = group.Count;
        int mid = n / 2;                              // xe ở giữa theo thứ tự slot
        Vector3 lift = transform.up * liftHeight;

        var start = new Vector3[n];
        var lifted = new Vector3[n];
        var scale0 = new Vector3[n];
        for (int i = 0; i < n; i++)
        {
            start[i] = group[i].transform.position;
            lifted[i] = start[i] + lift;
            scale0[i] = group[i].transform.localScale;
        }

        // 1. Nâng cả 3 xe lên
        yield return Tween(liftDuration, k =>
        {
            float e = EaseOut(k);
            for (int i = 0; i < n; i++)
                group[i].transform.position = Vector3.LerpUnclamped(start[i], lifted[i], e);
        });

        // 2. 2 xe bên bay vào xe giữa, thu nhỏ dần
        Vector3 target = lifted[mid];
        yield return Tween(gatherDuration, k =>
        {
            float e = EaseIn(k);
            for (int i = 0; i < n; i++)
            {
                if (i == mid) continue;
                var t = group[i].transform;
                t.position = Vector3.LerpUnclamped(lifted[i], target, e);
                t.localScale = Vector3.LerpUnclamped(scale0[i], scale0[i] * gatherScale, e);
            }
        });

        for (int i = 0; i < n; i++)
        {
            if (i == mid) continue;
            _merging.Remove(group[i]);
            Destroy(group[i].gameObject);
        }
        EventBus.RaiseMatched(color);                 // khoảnh khắc gộp: âm thanh / hạt / điểm nghe ở đây

        // 3. Xe giữa kéo dãn trục dọc
        Transform center = group[mid].transform;
        Vector3 s0 = scale0[mid];
        yield return Tween(stretchDuration, k =>
        {
            float y = Mathf.Lerp(1f, stretchY, EaseOut(k));
            center.localScale = new Vector3(s0.x, s0.y * y, s0.z);
        });

        // 4. Thu về 0 rồi biến mất
        Vector3 s1 = center.localScale;
        yield return Tween(vanishDuration, k =>
            center.localScale = Vector3.LerpUnclamped(s1, Vector3.zero, EaseIn(k)));

        _merging.Remove(group[mid]);
        Destroy(center.gameObject);
        _activeMerges--;
    }

    static IEnumerator Tween(float duration, System.Action<float> step)
    {
        if (duration > 0f)
        {
            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                step(t / duration);
                yield return null;
            }
        }
        step(1f);
    }

    static float EaseOut(float k) => 1f - (1f - k) * (1f - k);
    static float EaseIn(float k) => k * k;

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
