using UnityEngine;

/*
 * Tự chỉnh camera Orthographic (nghiêng) để lưới + slot bar luôn vừa theo tỉ lệ kích thước màn hình
 *
 * Gắn lên Main Camera. Chạy cả trong Edit mode: đổi độ phân giải Game view,
 * kéo tilt/zone là thấy ngay. Nếu Game view không tự cập nhật, chuột phải
 * lên component -> "Fit Now".
 */
[ExecuteAlways]
[RequireComponent(typeof(Camera))]
public class CameraFitter : MonoBehaviour
{
    [Header("References")]
    public GridManager grid;
    public SlotBar slotBar;

    [Header("Angle")]
    [Range(30f, 90f)] public float tilt = 60f;   
    public float distance = 30f;                  

    [Header("Screen zone (% chiều dọc màn hình)")]
    [Range(0f, 1f)] public float zoneBottom = 0.05f;
    [Range(0f, 1f)] public float zoneTop = 0.88f; // dành cho hiển thị HUD
    public float padding = 0.5f;

    Camera _cam;
    float _lastAspect = -1f;
    int _lastBuildVersion = -1;
    bool _dirty = true;

    Camera Cam => _cam != null ? _cam : (_cam = GetComponent<Camera>());

    void OnValidate()
    {
        if (zoneTop < zoneBottom + 0.1f) zoneTop = Mathf.Min(1f, zoneBottom + 0.1f);
        _dirty = true;
    }

    void LateUpdate()
    {
        if (grid == null) return;

        bool changed = _dirty
                       || !Mathf.Approximately(Cam.aspect, _lastAspect)
                       || grid.BuildVersion != _lastBuildVersion;
        if (!changed) return;

        FitNow();
    }

    [ContextMenu("Fit Now")]
    public void FitNow()
    {
        if (grid == null) return;
        _lastAspect = Cam.aspect;
        _lastBuildVersion = grid.BuildVersion;
        _dirty = false;

        Bounds content = grid.GetGridBounds();
        if (slotBar != null) content.Encapsulate(slotBar.GetBounds());
        if (content.size == Vector3.zero) return;

        Fit(content);
    }

    public void Fit(Bounds content)
    {
        var cam = Cam;
        cam.orthographic = true;

        Quaternion rot = Quaternion.Euler(tilt, 0f, 0f);
        Vector3 right = rot * Vector3.right;
        Vector3 up = rot * Vector3.up;
        Vector3 fwd = rot * Vector3.forward;

        // 1. Chiếu 8 góc của bounds lên mặt phẳng màn hình của camera
        Vector3 c = content.center, e = content.extents;
        float minX = float.MaxValue, maxX = float.MinValue;
        float minY = float.MaxValue, maxY = float.MinValue;
        for (int i = 0; i < 8; i++)
        {
            Vector3 corner = c + new Vector3(
                (i & 1) == 0 ? -e.x : e.x,
                (i & 2) == 0 ? -e.y : e.y,
                (i & 4) == 0 ? -e.z : e.z);
            float px = Vector3.Dot(corner - c, right);
            float py = Vector3.Dot(corner - c, up);
            minX = Mathf.Min(minX, px); maxX = Mathf.Max(maxX, px);
            minY = Mathf.Min(minY, py); maxY = Mathf.Max(maxY, py);
        }
        float w = (maxX - minX) + padding * 2f;
        float h = (maxY - minY) + padding * 2f;

        // 2. Zoom đủ để vừa chiều dọc (trong vùng zone) và chiều ngang (toàn màn hình)
        float zone = Mathf.Max(0.1f, zoneTop - zoneBottom);
        float size = Mathf.Max(h / (2f * zone), w / (2f * cam.aspect));
        cam.orthographicSize = size;

        // 3. Lùi camera theo hướng nhìn, rồi dời để nội dung nằm giữa vùng zone
        Vector3 projCenter = c + right * ((minX + maxX) * 0.5f) + up * ((minY + maxY) * 0.5f);
        float mid = (zoneTop + zoneBottom) * 0.5f;
        Vector3 pos = projCenter - fwd * distance - up * ((mid - 0.5f) * 2f * size);
        transform.SetPositionAndRotation(pos, rot);

        // Đảm bảo không bị cắt mất nội dung
        float needFar = distance + content.size.magnitude + 5f;
        if (cam.farClipPlane < needFar) cam.farClipPlane = needFar;
        if (cam.nearClipPlane > 0.3f) cam.nearClipPlane = 0.3f;
    }
}