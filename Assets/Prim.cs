using System;
using System.Collections.Generic;
using UnityEngine;
using Graphs;

public static class Prim {
    /// <summary>
    /// 表示图中的一条边，继承自 Graphs.Edge，并包含计算得到的顶点之间的距离。
    /// </summary>
    public class Edge : Graphs.Edge {
        /// <summary>
        /// 获取边的长度（即两个顶点之间的欧几里得距离）。
        /// </summary>
        public float Distance { get; private set; }

        /// <summary>
        /// 初始化 Edge 类的新实例，并根据两个顶点的位置计算距离。
        /// </summary>
        /// <param name="u">边的一个端点。</param>
        /// <param name="v">边的另一个端点。</param>
        public Edge(Vertex u, Vertex v) : base(u, v) {
            Distance = Vector3.Distance(u.Position, v.Position);
        }

        /// <summary>
        /// 判断两条边是否相等（不考虑方向）。
        /// </summary>
        /// <param name="left">左边的边。</param>
        /// <param name="right">右边的边。</param>
        /// <returns>如果两条边连接相同的顶点，则返回 true；否则返回 false。</returns>
        public static bool operator ==(Edge left, Edge right) {
            return (left.U == right.U && left.V == right.V)
                || (left.U == right.V && left.V == right.U);
        }

        /// <summary>
        /// 判断两条边是否不相等。
        /// </summary>
        /// <param name="left">左边的边。</param>
        /// <param name="right">右边的边。</param>
        /// <returns>如果两条边不相等，则返回 true；否则返回 false。</returns>
        public static bool operator !=(Edge left, Edge right) {
            return !(left == right);
        }

        /// <summary>
        /// 确定指定对象是否等于当前边。
        /// </summary>
        /// <param name="obj">要与当前对象进行比较的对象。</param>
        /// <returns>如果对象是 Edge 且与当前边相等，则返回 true；否则返回 false。</returns>
        public override bool Equals(object obj) {
            if (obj is Edge e) {
                return this == e;
            }

            return false;
        }

        /// <summary>
        /// 确定指定的边是否等于当前边。
        /// </summary>
        /// <param name="e">要与当前边进行比较的边。</param>
        /// <returns>如果指定的边与当前边相等，则返回 true；否则返回 false。</returns>
        public bool Equals(Edge e) {
            return this == e;
        }

        /// <summary>
        /// 返回当前边的哈希代码。
        /// </summary>
        /// <returns>表示当前边的哈希代码。</returns>
        public override int GetHashCode() {
            return U.GetHashCode() ^ V.GetHashCode();
        }
    }

    /// <summary>
    /// 使用 Prim 算法从给定的边集合中构造最小生成树。
    /// </summary>
    /// <param name="edges">图中的所有边。</param>
    /// <param name="start">生成树的起始顶点。</param>
    /// <returns>构成最小生成树的边列表。</returns>
    public static List<Edge> MinimumSpanningTree(List<Edge> edges, Vertex start) {
        // 初始化开放集合和闭合集合
        HashSet<Vertex> openSet = new HashSet<Vertex>();    // 未处理的顶点集合
        HashSet<Vertex> closedSet = new HashSet<Vertex>();  // 已处理的顶点集合

        // 将所有边涉及的顶点加入开放集合
        foreach (var edge in edges) {
            openSet.Add(edge.U);
            openSet.Add(edge.V);
        }

        // 起始节点加入闭合集合
        closedSet.Add(start);

        List<Edge> results = new List<Edge>();

        // 当还有未处理的顶点时继续循环
        while (openSet.Count > 0) {
            bool chosen = false;           // 标记是否找到合适的边
            Edge chosenEdge = null;        // 当前选择的边
            float minWeight = float.PositiveInfinity;  // 当前最小权重

            // 遍历所有边，寻找连接已选顶点集合和未选顶点集合的最短边
            foreach (var edge in edges) {
                // 计算边两端顶点中有多少个在closedSet中
                int closedVertices = 0;
                if (!closedSet.Contains(edge.U)) closedVertices++;
                if (!closedSet.Contains(edge.V)) closedVertices++;
            
                // 只考虑连接已选节点和未选节点的边（即跨越割的边）
                if (closedVertices != 1) continue;

                // 如果当前边的权重更小，则选择它
                if (edge.Distance < minWeight) {
                    chosenEdge = edge;
                    chosen = true;
                    minWeight = edge.Distance;
                }
            }

            // 如果没有找到合适的边则退出循环
            if (!chosen) break;

            // 将选中的边添加到结果中，并更新集合状态
            results.Add(chosenEdge);              // 将边加入MST
            
            // 将边两端的顶点从未处理集合移除并加入已处理集合
            openSet.Remove(chosenEdge.U);         // 将顶点从未处理集合移除
            openSet.Remove(chosenEdge.V);
            closedSet.Add(chosenEdge.U);          // 将顶点加入已处理集合
            closedSet.Add(chosenEdge.V);
        }

        return results;
    }
}
