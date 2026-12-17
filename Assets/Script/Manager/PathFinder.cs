using System.Collections.Generic;
using UnityEngine;

/*
 * Tìm đường từ ô của xe tới một ô lối ra bằng BFS (4 hướng).
 *
 * Kết quả trả về:
 *   - List<Vector2Int>: path[0] = start, phần tử cuối là ô isExit.
 *   - null nếu không có đường.
 *
 * Lưu ý: chính ô start đang có xe nên KHÔNG walkable. Đừng dùng IsWalkable để kiểm tra start.
 * Toạ độ: y tăng xuống dưới (về phía slot bar).
 */
public static class PathFinder
{
    // Ưu tiên đi xuống trước để khi có nhiều đường ngắn như nhau, xe chọn đường hướng về lối ra
    static readonly Vector2Int[] Dirs =
    {
        new Vector2Int(0, 1),   // xuống
        new Vector2Int(-1, 0),  // trái
        new Vector2Int(1, 0),   // phải
        new Vector2Int(0, -1),  // lên
    };

    public static List<Vector2Int> FindPathToExit(GridManager grid, Vector2Int start)
    {
        if (grid == null || !grid.InBounds(start)) return null;

        // TODO 1: Nếu ô start đã là lối ra (grid.GetCell(start).isExit)
        //         thì trả về list chỉ chứa start.

        // TODO 2: Khởi tạo cấu trúc BFS:
        //         - Queue<Vector2Int> hàng đợi, đưa start vào.
        //         - Dictionary<Vector2Int, Vector2Int> cameFrom (lưu ô cha), hoặc mảng bool visited[grid.Width, grid.Height].
        //         - Đánh dấu start đã thăm.

        // TODO 3: Vòng lặp khi queue còn phần tử:
        //         - Lấy ô hiện tại ra.
        //         - Duyệt 4 hướng trong Dirs:
        //             + Bỏ qua ô ngoài lưới / đã thăm / !grid.IsWalkable(next).
        //             + Đánh dấu đã thăm, ghi cameFrom[next] = current.
        //             + Nếu grid.GetCell(next).isExit -> return BuildPath(cameFrom, start, next).
        //             + Ngược lại đưa next vào queue.

        // TODO 4: Hết queue mà chưa tới lối ra -> return null.
        return null;
    }

    static List<Vector2Int> BuildPath(Dictionary<Vector2Int, Vector2Int> cameFrom, Vector2Int start, Vector2Int end)
    {
        // TODO 5: Lần ngược từ end về start qua cameFrom, thêm từng ô vào list,
        //         thêm cả start, rồi Reverse() để có thứ tự start -> end.
        return null;
    }
}