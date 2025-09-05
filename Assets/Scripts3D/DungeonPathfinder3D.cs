using System;
using System.Collections.Generic;
using UnityEngine;
using BlueRaja;

/// <summary>
/// 3D地牢寻路器，基于A*算法并针对楼梯进行了特殊优化。
/// </summary>
public class DungeonPathfinder3D {
    /// <summary>
    /// 寻路节点类，表示三维空间中的一个位置点。
    /// </summary>
    public class Node {
        /// <summary>
        /// 节点在三维网格中的位置。
        /// </summary>
        public Vector3Int Position { get; private set; }

        /// <summary>
        /// 指向前一个节点的引用，用于路径回溯。
        /// </summary>
        public Node Previous { get; set; }

        /// <summary>
        /// 存储从起点到当前节点路径上所有已访问位置的集合，用于避免循环路径。
        /// </summary>
        public HashSet<Vector3Int> PreviousSet { get; private set; }

        /// <summary>
        /// 从起点到该节点的实际代价。
        /// </summary>
        public float Cost { get; set; }

        /// <summary>
        /// 初始化一个新的节点实例。
        /// </summary>
        /// <param name="position">节点在三维空间中的坐标。</param>
        public Node(Vector3Int position) {
            Position = position;
            PreviousSet = new HashSet<Vector3Int>();
        }
    }

    /// <summary>
    /// 路径代价结构体，包含移动到相邻节点所需的信息。
    /// </summary>
    public struct PathCost {
        /// <summary>
        /// 表示该路径是否可通行。
        /// </summary>
        public bool traversable;

        /// <summary>
        /// 移动到该节点的代价。
        /// </summary>
        public float cost;

        /// <summary>
        /// 标记该移动是否涉及楼梯。
        /// </summary>
        public bool isStairs;
    }

    // 预定义的邻居偏移量，包括水平移动、上下楼梯等方向
    static readonly Vector3Int[] neighbors = {
        new Vector3Int(1, 0, 0),    // 右
        new Vector3Int(-1, 0, 0),   // 左
        new Vector3Int(0, 0, 1),    // 前
        new Vector3Int(0, 0, -1),   // 后

        new Vector3Int(3, 1, 0),    // 上楼梯：X方向3格，上1层
        new Vector3Int(-3, 1, 0),   // 上楼梯：-X方向3格，上1层
        new Vector3Int(0, 1, 3),    // 上楼梯：Z方向3格，上1层
        new Vector3Int(0, 1, -3),   // 上楼梯：-Z方向3格，上1层

        new Vector3Int(3, -1, 0),   // 下楼梯：X方向3格，下1层
        new Vector3Int(-3, -1, 0),  // 下楼梯：-X方向3格，下1层
        new Vector3Int(0, -1, 3),   // 下楼梯：Z方向3格，下1层
        new Vector3Int(0, -1, -3),  // 下楼梯：-Z方向3格，下1层
    };

    Grid3D<Node> grid;                      // 3D网格，存储所有节点
    SimplePriorityQueue<Node, float> queue; // 优先队列，按代价排序待处理节点
    HashSet<Node> closed;                   // 已处理节点集合
    Stack<Vector3Int> stack;                // 用于路径回溯的栈

    /// <summary>
    /// 初始化一个新的3D地牢寻路器实例。
    /// </summary>
    /// <param name="size">三维网格的尺寸。</param>
    public DungeonPathfinder3D(Vector3Int size) {
        grid = new Grid3D<Node>(size, Vector3Int.zero);

        queue = new SimplePriorityQueue<Node, float>();
        closed = new HashSet<Node>();
        stack = new Stack<Vector3Int>();

        for (int x = 0; x < size.x; x++) {
            for (int y = 0; y < size.y; y++) {
                for (int z = 0; z < size.z; z++) {
                    grid[x, y, z] = new Node(new Vector3Int(x, y, z));
                }
            }
        }
    }

    /// <summary>
    /// 重置所有节点的状态，为下一次寻路做准备。
    /// </summary>
    void ResetNodes() {
        var size = grid.Size;

        for (int x = 0; x < size.x; x++) {
            for (int y = 0; y < size.y; y++) {
                for (int z = 0; z < size.z; z++) {
                    var node = grid[x, y, z];
                    node.Previous = null;
                    node.Cost = float.PositiveInfinity;
                    node.PreviousSet.Clear();
                }
            }
        }
    }

    /// <summary>
    /// 在三维网格中查找从起点到终点的最短路径。
    /// </summary>
    /// <param name="start">起始位置。</param>
    /// <param name="end">目标位置。</param>
    /// <param name="costFunction">计算两个节点之间移动代价的函数。</param>
    /// <returns>如果找到路径则返回路径点列表，否则返回null。</returns>
    public List<Vector3Int> FindPath(Vector3Int start, Vector3Int end, Func<Node, Node, PathCost> costFunction) {
        ResetNodes();                           // 重置所有节点
        queue.Clear();                          // 清空队列
        closed.Clear();                         // 清空已处理集合

        queue = new SimplePriorityQueue<Node, float>();
        closed = new HashSet<Node>();

        grid[start].Cost = 0;                   // 起点代价设为0
        queue.Enqueue(grid[start], 0);          // 将起点加入队列

        while (queue.Count > 0) {
            Node node = queue.Dequeue();        // 取出代价最小的节点
            closed.Add(node);                   // 标记为已处理

            if (node.Position == end) {         // 如果到达终点
                return ReconstructPath(node);   // 回溯并返回路径
            }

            foreach (var offset in neighbors) {
                // 边界检查
                if (!grid.InBounds(node.Position + offset)) continue;
    
                // 获取邻居节点
                var neighbor = grid[node.Position + offset];
    
                // 已处理节点检查
                if (closed.Contains(neighbor)) continue;

                // 循环检查：避免回到已访问的节点
                if (node.PreviousSet.Contains(neighbor.Position)) {
                    continue;
                }

                // 使用成本函数判断是否可通行及代价
                var pathCost = costFunction(node, neighbor);
                if (!pathCost.traversable) continue;

                // 对于楼梯移动，需要额外检查以防止非法路径
                if (pathCost.isStairs) {
                    // 计算楼梯移动的方向分量
                    int xDir = Mathf.Clamp(offset.x, -1, 1);
                    int zDir = Mathf.Clamp(offset.z, -1, 1);
                    Vector3Int verticalOffset = new Vector3Int(0, offset.y, 0);
                    Vector3Int horizontalOffset = new Vector3Int(xDir, 0, zDir);

                    // 检查楼梯路径上是否有已访问的节点（避免复杂路径交叉）
                    if (node.PreviousSet.Contains(node.Position + horizontalOffset)
                        || node.PreviousSet.Contains(node.Position + horizontalOffset * 2)
                        || node.PreviousSet.Contains(node.Position + verticalOffset + horizontalOffset)
                        || node.PreviousSet.Contains(node.Position + verticalOffset + horizontalOffset * 2)) {
                        continue;
                    }
                }

                float newCost = node.Cost + pathCost.cost;

                if (newCost < neighbor.Cost) {
                    neighbor.Previous = node;       // 设置前驱节点
                    neighbor.Cost = newCost;        // 更新代价

                    // 更新队列中的节点优先级
                    if (queue.TryGetPriority(node, out float existingPriority)) {
                        queue.UpdatePriority(node, newCost);
                    } else {
                        queue.Enqueue(neighbor, neighbor.Cost);
                    }

                    // 更新PreviousSet
                    neighbor.PreviousSet.Clear();
                    neighbor.PreviousSet.UnionWith(node.PreviousSet);
                    neighbor.PreviousSet.Add(node.Position);

                    // 如果是楼梯移动，则记录相关的中间位置以避免后续重复访问
                    if (pathCost.isStairs){
                        int xDir = Mathf.Clamp(offset.x, -1, 1);
                        int zDir = Mathf.Clamp(offset.z, -1, 1);
                        Vector3Int verticalOffset = new Vector3Int(0, offset.y, 0);
                        Vector3Int horizontalOffset = new Vector3Int(xDir, 0, zDir);

                        neighbor.PreviousSet.Add(node.Position + horizontalOffset);
                        neighbor.PreviousSet.Add(node.Position + horizontalOffset * 2);
                        neighbor.PreviousSet.Add(node.Position + verticalOffset + horizontalOffset);
                        neighbor.PreviousSet.Add(node.Position + verticalOffset + horizontalOffset * 2);
                    }
                }
            }
        }

        return null;
    }

    /// <summary>
    /// 通过回溯节点链来重建完整路径。
    /// </summary>
    /// <param name="node">路径终点节点。</param>
    /// <returns>完整的路径点列表。</returns>
    List<Vector3Int> ReconstructPath(Node node) {
        List<Vector3Int> result = new List<Vector3Int>();
        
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
