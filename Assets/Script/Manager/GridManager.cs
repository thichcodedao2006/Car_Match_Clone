using System.Runtime.InteropServices.WindowsRuntime;
using UnityEngine;

/*
 * Quản lý lưới: đọc LevelData -> tạo ma trận CellData -> sinh Block lên scene.
 *
 * Quy ước tọa độ:
 *  - Cell (x, y): x tăng sang phải, y tăng xuống dưới (hàng 0 ở xa camera).
 *  - Lưới được căn giữa quanh vị trí của GameObject GridManager (đặt ở 0,0,0).
 *  - Pivot của prefab xe nên nằm ở ĐÁY khối để xe đứng trên mặt đất (y = 0).
 *
 * Dùng chuột phải lên component -> "Build Preview" để xem lưới trong Edit mode.
 */
public class GridManager : MonoBehaviour
{
    [Header("Data")]
    public LevelData level;
    public ColorPalette palette;
    public Block blockPrefab;
    [Tooltip("Tấm sàn đặt dưới mỗi ô hợp lệ (chỉ để hiển thị, có thể để trống)")]
    public GameObject floorTilePrefab;
    [Tooltip("Khối tường đặt ở ô VOID (chỉ để hiển thị, có thể để trống)")]
    public GameObject wallPrefab;

    [Header("Layout")]
    [Min(0.1f)] public float cellSize = 1f;
    [Tooltip("Chiều cao xe, dùng để tính bounds cho camera")]
    public float blockHeight = 1f;

    [Header("References (optional)")]
    public SlotBar slotBar;

    public CellData[,] Cells { get; private set; }
    public int Width { get; private set; }
    public int Height { get; private set; }

    public int BuildVersion { get; private set; }

    // Signal phat khi du lieu cua Grid thay doi, thay vi de tung Block kiem tra con duong
    public event System.Action OnGridChanged;

    Block[,] _views;
    Transform _container;
    const string CONTAINER_NAME = "Blocks";

    void Reset() => FindReferences();      // gắn component trong Editor là tự điền sẵn
    void Awake() => FindReferences();

    void FindReferences()
    {
        if (slotBar == null) slotBar = FindFirstObjectByType<SlotBar>();
    }

    void OnEnable()
    {
        EventBus.LevelChanged += LoadLevel;
    }

    void OnDisable()
    {
        EventBus.LevelChanged -= LoadLevel;
    }

    void Start()
    {
        // Có GameManager thì đợi signal EventBus.LevelChanged.
        // Không có (test riêng lưới) thì tự build level đang gán.
        if (FindFirstObjectByType<GameManager>() == null) Build();
    }

    /// Nhận signal đổi level từ GameManager: gán level mới rồi build lại.
    public void LoadLevel(LevelData newLevel)
    {
        if (newLevel == null) return;
        level = newLevel;
        Build();
    }

    // ───────────────────────── Build ─────────────────────────

    [ContextMenu("Build Preview")]
    public void Build()
    {
        Clear();
        if (level == null || palette == null || blockPrefab == null)
        {
            Debug.LogWarning("[GridManager] Thiếu level / palette / blockPrefab.", this);
            return;
        }

        if (!level.Validate(palette, out var error))
            Debug.LogWarning($"[GridManager] Level '{level.name}' có vấn đề:\n{error}", level);

        Width = level.Width;
        Height = level.Height;
        Cells = new CellData[Width, Height];
        _views = new Block[Width, Height];

        for (int y = 0; y < Height; y++)
            for (int x = 0; x < Width; x++)
            {
                char c = level.GetSymbol(x, y);
                var cell = new CellData();
                Cells[x, y] = cell;

                if (c == LevelData.VOID_SYMBOL || c == ' ')
                {
                    cell.cellType = Type.VOID;

                    if (wallPrefab != null)
                    {
                        var wall = Instantiate(wallPrefab, GridToWorld(x, y), transform.rotation, GetContainer());
                        wall.name = $"Wall_{x}_{y}";
                    }
                    continue;
                }

                // Ô hợp lệ nào cũng có sàn, kể cả ô đang có xe
                if (floorTilePrefab != null)
                {
                    var tile = Instantiate(floorTilePrefab, GridToWorld(x, y), transform.rotation, GetContainer());
                    tile.name = $"Floor_{x}_{y}";
                }

                // Tạm thời: mọi ô hợp lệ ở hàng cuối là lối ra
                cell.isExit = (y == Height - 1);

                if (c == LevelData.EMPTY_SYMBOL || !palette.TryParse(c, out var color))
                {
                    cell.cellType = Type.EMPTY;
                    continue;
                }

                var data = new BlockData { color = color, moveable = true };
                cell.cellType = Type.BLOCK;
                cell.occupant = data;

                var block = Instantiate(blockPrefab, GridToWorld(x, y), transform.rotation, GetContainer());
                block.name = $"Block_{x}_{y}_{color}";
                block.Init(data, new Vector2Int(x, y), palette);
                _views[x, y] = block;
            }

        if (slotBar != null) slotBar.Setup(level.slotCount, this);

        BuildVersion++;
        OnGridChanged?.Invoke();
    }

    [ContextMenu("Clear")]
    public void Clear()
    {
        var container = transform.Find(CONTAINER_NAME);
        if (container != null)
        {
            if (Application.isPlaying) Destroy(container.gameObject);
            else DestroyImmediate(container.gameObject);
        }
        _container = null;
        Cells = null;
        _views = null;
        Width = Height = 0;
        if (slotBar != null) slotBar.Clear();
    }

    Transform GetContainer()
    {
        if (_container == null)
        {
            _container = new GameObject(CONTAINER_NAME).transform;
            _container.SetParent(transform, false);
        }
        return _container;
    }

    // ───────────────────────── Tọa độ ─────────────────────────

    public Vector3 GridToLocal(int x, int y)
    {
        float ox = -(Width - 1) * cellSize * 0.5f;
        float oz = (Height - 1) * cellSize * 0.5f;
        return new Vector3(ox + x * cellSize, 0f, oz - y * cellSize);
    }

    public Vector3 GridToWorld(int x, int y) => transform.TransformPoint(GridToLocal(x, y));
    public Vector3 GridToWorld(Vector2Int p) => GridToWorld(p.x, p.y);

    public Bounds GetGridBounds()
    {
        if (Width == 0 || Height == 0) return new Bounds(transform.position, Vector3.zero);

        float half = cellSize * 0.5f;
        Vector3 a = GridToLocal(0, 0) + new Vector3(-half, 0f, half);
        Vector3 b = GridToLocal(Width - 1, Height - 1) + new Vector3(half, blockHeight, -half);

        var bounds = new Bounds(transform.TransformPoint(a), Vector3.zero);
        // Encapsulate đủ 8 góc để vẫn đúng nếu GridManager bị xoay
        for (int i = 0; i < 8; i++)
        {
            var corner = new Vector3(
                (i & 1) == 0 ? a.x : b.x,
                (i & 2) == 0 ? a.y : b.y,
                (i & 4) == 0 ? a.z : b.z);
            bounds.Encapsulate(transform.TransformPoint(corner));
        }
        return bounds;
    }

    // ───────────────────────── Truy vấn ─────────────────────────

    public bool InBounds(int x, int y) => x >= 0 && y >= 0 && x < Width && y < Height;
    public bool InBounds(Vector2Int p) => InBounds(p.x, p.y);

    public CellData GetCell(Vector2Int p) => InBounds(p) ? Cells[p.x, p.y] : null;

    public Block GetBlockView(Vector2Int p) => InBounds(p) ? _views[p.x, p.y] : null;

    public Block[,] GetBlocks() => _views;

    public bool IsWalkable(Vector2Int p)
    {
        var cell = GetCell(p);
        return cell != null && cell.cellType == Type.EMPTY && cell.occupant == null;
    }

    public Block RemoveBlock(Vector2Int p)
    {
        var cell = GetCell(p);
        if (cell == null || cell.occupant == null) return null;

        cell.occupant = null;
        cell.cellType = Type.EMPTY;

        var view = _views[p.x, p.y];
        _views[p.x, p.y] = null;
        if (view != null) view.currentPosition = new Vector2Int(-1, -1); 
        OnGridChanged?.Invoke();
        return view;
    }

    public bool IsCleared()
    {
        if (Cells == null) return true;
        foreach (var cell in Cells)
            if (cell != null && cell.occupant != null) return false;
        return true;
    }

    // ───────────────────────── Gizmos ─────────────────────────

    void OnDrawGizmos()
    {
        if (Cells == null) return;
        for (int y = 0; y < Height; y++)
            for (int x = 0; x < Width; x++)
            {
                var cell = Cells[x, y];
                if (cell == null || cell.cellType == Type.VOID) continue;
                Gizmos.color = cell.isExit ? new Color(0f, 1f, 0f, 0.6f) : new Color(1f, 1f, 1f, 0.25f);
                Gizmos.DrawWireCube(GridToWorld(x, y), new Vector3(cellSize * 0.95f, 0.02f, cellSize * 0.95f));
            }
    }
}