using System.Collections;
using UnityEngine;

/*
 * View của một chiếc xe.
 *  - data: dữ liệu xe (màu, moveable), đi theo xe từ lưới xuống slot bar.
 *  - currentPosition: toạ độ trên lưới, (-1, -1) khi đã rời lưới.
 *  - SetHighlight(on): nhấp nháy sáng khi xe bấm được. Chỉ được gọi khi trạng thái
 *    thay đổi (BlockHighlighter lo việc này), không kiểm tra trong Update.
 *
 * Màu sáng dùng MaterialPropertyBlock: không tạo bản sao material, không rò rỉ.
 */
public class Block : MonoBehaviour
{
    public BlockData data;
    public Vector2Int currentPosition;

    [Header("Highlight")]
    public Color highlightColor = Color.white;
    [Range(0f, 1f)] public float highlightStrength = 0.45f;
    [Tooltip("Tốc độ nhấp nháy (rad/giây)")]
    public float pulseSpeed = 5f;

    static readonly int BaseColorId = Shader.PropertyToID("_BaseColor"); // URP Lit
    static readonly int ColorId = Shader.PropertyToID("_Color");         // Built-in

    Renderer _renderer;
    MaterialPropertyBlock _mpb;
    int _colorProp;
    Color _baseColor = Color.white;
    Coroutine _pulse;

    public bool IsHighlighted { get; private set; }

    public void Init(BlockData data, Vector2Int pos, ColorPalette palette)
    {
        this.data = data;
        this.currentPosition = pos;

        _renderer = GetComponentInChildren<Renderer>();
        _renderer.sharedMaterial = palette.Get(data.color);   // sharedMaterial: không rò rỉ material trong Edit mode
        CacheBaseColor();
    }

    void CacheBaseColor()
    {
        var mat = _renderer != null ? _renderer.sharedMaterial : null;
        if (mat == null) return;
        _colorProp = mat.HasProperty(BaseColorId) ? BaseColorId : ColorId;
        if (mat.HasProperty(_colorProp)) _baseColor = mat.GetColor(_colorProp);
    }

    // ───────────────────────── Highlight ─────────────────────────

    public void SetHighlight(bool on)
    {
        if (IsHighlighted == on) return;   // không đổi thì không làm gì
        IsHighlighted = on;
        if (_renderer == null) return;

        if (_pulse != null)
        {
            StopCoroutine(_pulse);
            _pulse = null;
        }

        if (on && isActiveAndEnabled)
            _pulse = StartCoroutine(Pulse());
        else
            _renderer.SetPropertyBlock(null);   // trả về đúng màu của material
    }

    IEnumerator Pulse()
    {
        float start = Time.time;
        while (true)
        {
            // Bắt đầu từ 0 (màu gốc), sáng dần lên rồi tắt dần
            float k = (1f - Mathf.Cos((Time.time - start) * pulseSpeed)) * 0.5f * highlightStrength;
            ApplyColor(Color.Lerp(_baseColor, highlightColor, k));
            yield return null;
        }
    }

    void ApplyColor(Color c)
    {
        if (_mpb == null) _mpb = new MaterialPropertyBlock();
        _renderer.GetPropertyBlock(_mpb);
        _mpb.SetColor(_colorProp, c);
        _renderer.SetPropertyBlock(_mpb);
    }
}
