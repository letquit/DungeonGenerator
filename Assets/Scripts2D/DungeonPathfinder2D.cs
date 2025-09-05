using System;
using System.Collections.Generic;
using UnityEngine;
using BlueRaja;

/// <summary>
/// 2D地牢寻路器，使用A*算法在二维网格中查找从起点到终点的最短路径。
/// </summary>
public class DungeonPathfinder2D {
    /// <summary>
    /// 表示寻路过程中的一个节点。
    /// </summary>
    public class Node {
        /// <summary>
        /// 节点在网格中的位置。
        /// </summary>
        public Vector2Int Position { get; private set; }

        /// <summary>
        /// 指向路径中前一个节点的引用。
        /// </summary>
        public Node Previous { get; set; }

        /// <summary>
        /// 从起点到当前节点的累计代价。
        /// </summary>
        public float Cost { get; set; }

        /// <summary>
        /// 初始化一个新的节点实例。
        /// </summary>
        /// <param name="position">节点在网格中的位置。</param>
        public Node(Vector2Int position) {
            Position = position;
        }
    }

    /// <summary>
    /// 表示两个相邻节点之间移动的代价和是否可通行。
    /// </summary>
    public struct PathCost {
        /// <summary>
        /// 表示该路径是否可以通行。
        /// </summary>
        public bool traversable;

        /// <summary>
        /// 移动到该节点的代价。
        /// </summary>
        public float cost;
    }

    // 四个方向的偏移量：上下左右
    static readonly Vector2Int[] neighbors = {
        new Vector2Int(1, 0),
        new Vector2Int(-1, 0),
        new Vector2Int(0, 1),
        new Vector2Int(0, -1),
    };

    Grid2D<Node> grid;                      // 网格数据结构，存储所有节点
    SimplePriorityQueue<Node, float> queue; // 优先队列，按代价排序待处理节点
    HashSet<Node> closed;                   // 已处理节点集合
    Stack<Vector2Int> stack;                // 用于路径回溯的栈


    /// <summary>
    /// 初始化一个新的DungeonPathfinder2D实例。
    /// </summary>
    /// <param name="size">网格的尺寸。</param>
    public DungeonPathfinder2D(Vector2Int size) {
        grid = new Grid2D<Node>(size, Vector2Int.zero);

        queue = new SimplePriorityQueue<Node, float>();
        closed = new HashSet<Node>();
        stack = new Stack<Vector2Int>();

        for (int x = 0; x < size.x; x++) {
            for (int y = 0; y < size.y; y++) {
                    grid[x, y] = new Node(new Vector2Int(x, y));
            }
        }
    }

    /// <summary>
    /// 重置所有节点的状态，将Previous设为null，Cost设为无穷大。
    /// </summary>
    void ResetNodes() {
        var size = grid.Size;

        for (int x = 0; x < size.x; x++) {
            for (int y = 0; y < size.y; y++) {
                var node = grid[x, y];
                node.Previous = null;
                node.Cost = float.PositiveInfinity;
            }
        }
    }

    /// <summary>
    /// 使用A*算法寻找从起点到终点的最短路径。
    /// </summary>
    /// <param name="start">路径的起始点。</param>
    /// <param name="end">路径的目标点。</param>
    /// <param name="costFunction">用于计算两个节点之间移动代价的函数。</param>
    /// <returns>如果找到路径，则返回路径上的点列表；否则返回null。</returns>
    public List<Vector2Int> FindPath(Vector2Int start, Vector2Int end, Func<Node, Node, PathCost> costFunction) {
        ResetNodes();                           // 重置所有节点
        queue.Clear();                          // 清空队列
        closed.Clear();                         // 清空已处理集合

        queue = new SimplePriorityQueue<Node, float>();  // 重新创建队列
        closed = new HashSet<Node>();                    // 重新创建已处理集合

        grid[start].Cost = 0;                   // 起点代价设为0
        queue.Enqueue(grid[start], 0);    // 将起点加入队列


        while (queue.Count > 0) {
            Node node = queue.Dequeue();        // 取出代价最小的节点
            closed.Add(node);                   // 标记为已处理

            if (node.Position == end) {         // 如果到达终点
                return ReconstructPath(node);   // 回溯并返回路径
            }

            foreach (var offset in neighbors) {
                // 检查边界
                if (!grid.InBounds(node.Position + offset)) continue;
    
                // 获取邻居节点
                var neighbor = grid[node.Position + offset];
    
                // 如果已处理过则跳过
                if (closed.Contains(neighbor)) continue;

                // 使用成本函数判断是否可通行及代价
                var pathCost = costFunction(node, neighbor);
                if (!pathCost.traversable) continue;

                // 计算新路径的总代价
                float newCost = node.Cost + pathCost.cost;

                // 如果新路径更优
                if (newCost < neighbor.Cost) {
                    // 更新节点信息
                    neighbor.Previous = node;       // 设置前驱节点
                    neighbor.Cost = newCost;        // 更新代价

                    // 将邻居节点加入队列或更新其优先级
                    if (queue.TryGetPriority(node, out float existingPriority)) {
                        queue.UpdatePriority(node, newCost);
                    } else {
                        queue.Enqueue(neighbor, neighbor.Cost);
                    }
                }
            }
        }

        return null;
    }

    /// <summary>
    /// 根据节点链表重构路径，并以列表形式返回。
    /// </summary>
    /// <param name="node">路径终点的节点。</param>
    /// <returns>路径上所有点的列表。</returns>
    List<Vector2Int> ReconstructPath(Node node) {
        List<Vector2Int> result = new List<Vector2Int>();

        // 从终点向前回溯到起点，将路径压入栈中
        while (node != null) {
            stack.Push(node.Position);
            node = node.Previous;
        }

        // 从栈中弹出路径，实现路径顺序的反转
        while (stack.Count > 0) {
            result.Add(stack.Pop());
        }

        return result;
    }
}
