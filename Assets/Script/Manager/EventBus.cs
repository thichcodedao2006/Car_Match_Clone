using UnityEngine;

/*
 * Kênh sự kiện toàn game (static). Dùng cho các signal mà nhiều hệ thống
 * độc lập cùng cần nghe (UI, âm thanh, VFX...), để không phải tham chiếu chéo.
 *
 *  - LevelChanged     : GameManager phát khi chuyển level -> GridManager build lại.
 *  - GameStateChanged : Playing / Win / Lose.
 *  - Matched          : SlotBar gộp được 1 bộ 3 (dùng cho hiệu ứng, âm thanh, điểm).
 *
 * Sự kiện nội bộ của một object cụ thể (Grid.OnGridChanged, SlotBar.OnFull, OnChanged)
 * vẫn giữ là event riêng của object đó.
 *
 * Quy tắc: đăng ký trong OnEnable, HỦY đăng ký trong OnDisable. Bus là static nên
 * quên hủy sẽ giữ tham chiếu tới object đã bị Destroy.
 */
public static class EventBus
{
    public static event System.Action<LevelData> LevelChanged;
    public static event System.Action<GameState> GameStateChanged;
    public static event System.Action<BlockColor> Matched;

    public static void RaiseLevelChanged(LevelData level) => LevelChanged?.Invoke(level);
    public static void RaiseGameStateChanged(GameState state) => GameStateChanged?.Invoke(state);
    public static void RaiseMatched(BlockColor color) => Matched?.Invoke(color);

    // Xoá mọi subscriber khi bắt đầu Play, phòng khi Enter Play Mode Options tắt domain reload
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetAll()
    {
        LevelChanged = null;
        GameStateChanged = null;
        Matched = null;
    }
}
