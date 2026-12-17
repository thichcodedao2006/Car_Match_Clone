using System.Collections.Generic;
using UnityEngine;

/*
 * Dữ liệu của 1 màn chơi.
 * Mỗi chuỗi trong "rows" là 1 hàng của lưới, hàng 0 nằm trên cùng (xa camera nhất),
 * hàng cuối cùng là hàng gần slot bar (lối ra).
 *
 *  '.' = ô trống (EMPTY)
 *  'x' = ô không tồn tại (VOID) - ngoài bàn chơi, sau này sinh tường ở ranh giới
 *  ký tự khác = xe, màu tra theo ColorPalette (vd 'R', 'B', 'Y')
 *
 * Hàng ngắn hơn hàng dài nhất sẽ được coi là VOID ở phần thiếu.
 */
[CreateAssetMenu(menuName = "CarMatch/Level")]
public class LevelData : ScriptableObject
{
    public const char EMPTY_SYMBOL = '.';
    public const char VOID_SYMBOL = 'x';

    [Min(3)] public int slotCount = 7;

    [Tooltip("Mỗi dòng là 1 hàng, từ trên xuống. '.' = trống, 'x' = ngoài bàn chơi, chữ cái = màu xe")]
    public string[] rows =
    {
        "RRB.",
        "BYY.",
        "RBY.",
    };

    public int Height => rows == null ? 0 : rows.Length;

    public int Width
    {
        get
        {
            int w = 0;
            if (rows != null)
                foreach (var r in rows)
                    if (r != null && r.Length > w) w = r.Length;
            return w;
        }
    }

    public char GetSymbol(int x, int y)
    {
        if (y < 0 || y >= Height) return VOID_SYMBOL;
        string row = rows[y];
        if (row == null || x < 0 || x >= row.Length) return VOID_SYMBOL;
        return row[x];
    }

    public bool Validate(ColorPalette palette, out string error)
    {
        var counts = new Dictionary<BlockColor, int>();
        var problems = new List<string>();

        if (Height == 0 || Width == 0) problems.Add("Level không có hàng nào.");

        for (int y = 0; y < Height; y++)
            for (int x = 0; x < Width; x++)
            {
                char c = GetSymbol(x, y);
                if (c == EMPTY_SYMBOL || c == VOID_SYMBOL || c == ' ') continue;

                if (palette != null && palette.TryParse(c, out var color))
                    counts[color] = counts.TryGetValue(color, out var n) ? n + 1 : 1;
                else
                    problems.Add($"Ký tự '{c}' tại ({x},{y}) không có trong ColorPalette.");
            }

        foreach (var kv in counts)
            if (kv.Value % 3 != 0)
                problems.Add($"Màu {kv.Key} có {kv.Value} xe, không chia hết cho 3.");

        error = string.Join("\n", problems);
        return problems.Count == 0;
    }
}