using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;
using UnityEngine.InputSystem.iOS;
using UnityEngine.Rendering;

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

        if (grid.GetCell(start).isExit)
        {
            return new List<Vector2Int> { start };
        }
        bool[,] visited = new bool[grid.Width, grid.Height];
        Queue<Vector2Int> queue = new Queue<Vector2Int>();
        queue.Enqueue(start);
        visited[start.x, start.y] = true;
        Dictionary<Vector2Int, Vector2Int> cameFrom = new Dictionary<Vector2Int, Vector2Int>();
        while (queue.Count > 0)
        {
            Vector2Int first = queue.Dequeue();
            foreach (Vector2Int dir in Dirs)
            {
                Vector2Int next = dir + first;
                if (grid.InBounds(next) && !visited[next.x, next.y] && grid.IsWalkable(next))
                {
                    visited[next.x, next.y] = true;
                    cameFrom[next] = first;
                    if (grid.GetCell(next).isExit)
                        return BuildPath(cameFrom, start, next);
                    queue.Enqueue(next);
                    if (!cameFrom.ContainsKey(next)) // da ghi gia tri vao
                    {
                        cameFrom[next] = first;
                    }

                }
            }
        }
        return null;
    }

    public static HashSet<Vector2Int> FindMovableBlocks(GridManager grid)
    {
        var movable = new HashSet<Vector2Int>();
        if (grid == null || grid.Cells == null) return movable;

        Queue<Vector2Int> queue = new Queue<Vector2Int>();
        bool[,] visited = new bool[grid.Width, grid.Height];

        // Điểm xuất phát: các ô lối ra đang trống. Duyệt theo Ô (không theo xe),
        // vì ô trống không có xe nên duyệt theo xe sẽ không bao giờ gặp được.
        for (int x = 0; x < grid.Width; x++)
        {
            for (int y = 0; y < grid.Height; y++)
            {
                Vector2Int p = new Vector2Int(x, y);
                CellData cell = grid.GetCell(p);
                if (!cell.isExit) continue;

                if (cell.occupant != null)          // xe đứng ngay lối ra
                    movable.Add(p);
                else if (grid.IsWalkable(p))        // lối ra đang trống -> điểm xuất phát
                {
                    visited[x, y] = true;
                    queue.Enqueue(p);
                }
            }
        }
        while (queue.Count > 0)
        {
            Vector2Int block = queue.Dequeue();
            foreach (Vector2Int dir in Dirs)
            {
                Vector2Int next = block + dir;
                if (grid.InBounds(next) && !visited[next.x, next.y])
                {
                    if (grid.IsWalkable(next))
                    {
                        visited[next.x, next.y] = true;
                        queue.Enqueue(next);
                    } else if (grid.GetCell(next).occupant != null)   // xe chặn đường: thêm vào kết quả, không loang tiếp
                    {
                        movable.Add(next);
                    }
                }
            }
        }
        return movable;
    }

    static List<Vector2Int> BuildPath(Dictionary<Vector2Int, Vector2Int> cameFrom, Vector2Int start, Vector2Int end)
    {
        List<Vector2Int> path = new List<Vector2Int>();
        Vector2Int current = end;
        while (current != start)
        {
            path.Add(current);
            current = cameFrom[current];
        }
        path.Add(start);
        path.Reverse();
        return path;
    }
}