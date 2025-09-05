using System;
using System.Collections.Generic;
using UnityEngine;

namespace Graphs {
    /// <summary>
    /// 表示图中的一个顶点，包含位置信息
    /// </summary>
    public class Vertex : IEquatable<Vertex> {
        /// <summary>
        /// 获取顶点在三维空间中的位置
        /// </summary>
        public Vector3 Position { get; private set; }

        /// <summary>
        /// 初始化 Vertex 类的新实例
        /// </summary>
        public Vertex() {

        }

        /// <summary>
        /// 使用指定位置初始化 Vertex 类的新实例
        /// </summary>
        /// <param name="position">顶点在三维空间中的位置</param>
        public Vertex(Vector3 position) {
            Position = position;
        }

        /// <summary>
        /// 确定当前顶点是否等于指定对象
        /// </summary>
        /// <param name="obj">要比较的对象</param>
        /// <returns>如果对象是顶点且位置相同则返回true，否则返回false</returns>
        public override bool Equals(object obj) {
            if (obj is Vertex v) {
                return Position == v.Position;
            }

            return false;
        }

        /// <summary>
        /// 确定当前顶点是否等于指定顶点
        /// </summary>
        /// <param name="other">要比较的顶点</param>
        /// <returns>如果顶点位置相同则返回true，否则返回false</returns>
        public bool Equals(Vertex other) {
            return Position == other.Position;
        }

        /// <summary>
        /// 返回当前顶点的哈希代码
        /// </summary>
        /// <returns>基于顶点位置的哈希代码</returns>
        public override int GetHashCode() {
            return Position.GetHashCode();
        }
    }

    /// <summary>
    /// 表示带有附加数据的图顶点，继承自Vertex类
    /// </summary>
    /// <typeparam name="T">附加数据的类型</typeparam>
    public class Vertex<T> : Vertex {
        /// <summary>
        /// 获取顶点的附加数据
        /// </summary>
        public T Item { get; private set; }

        /// <summary>
        /// 使用指定数据初始化 Vertex{T} 类的新实例
        /// </summary>
        /// <param name="item">顶点的附加数据</param>
        public Vertex(T item) {
            Item = item;
        }

        /// <summary>
        /// 使用指定位置和数据初始化 Vertex{T} 类的新实例
        /// </summary>
        /// <param name="position">顶点在三维空间中的位置</param>
        /// <param name="item">顶点的附加数据</param>
        public Vertex(Vector3 position, T item) : base(position) {
            Item = item;
        }
    }

    /// <summary>
    /// 表示图中的一条边，连接两个顶点
    /// </summary>
    public class Edge : IEquatable<Edge> {
        /// <summary>
        /// 获取或设置边的第一个顶点
        /// </summary>
        public Vertex U { get; set; }
        
        /// <summary>
        /// 获取或设置边的第二个顶点
        /// </summary>
        public Vertex V { get; set; }

        /// <summary>
        /// 初始化 Edge 类的新实例
        /// </summary>
        public Edge() {

        }

        /// <summary>
        /// 使用指定的两个顶点初始化 Edge 类的新实例
        /// </summary>
        /// <param name="u">边的第一个顶点</param>
        /// <param name="v">边的第二个顶点</param>
        public Edge(Vertex u, Vertex v) {
            U = u;
            V = v;
        }

        /// <summary>
        /// 比较两条边是否相等（无向边比较）
        /// </summary>
        /// <param name="left">左边的边</param>
        /// <param name="right">右边的边</param>
        /// <returns>如果两条边连接相同的顶点则返回true，否则返回false</returns>
        public static bool operator ==(Edge left, Edge right) {
            return (left.U == right.U || left.U == right.V)
                && (left.V == right.U || left.V == right.V);
        }

        /// <summary>
        /// 比较两条边是否不相等
        /// </summary>
        /// <param name="left">左边的边</param>
        /// <param name="right">右边的边</param>
        /// <returns>如果两条边不相等则返回true，否则返回false</returns>
        public static bool operator !=(Edge left, Edge right) {
            return !(left == right);
        }

        /// <summary>
        /// 确定当前边是否等于指定对象
        /// </summary>
        /// <param name="obj">要比较的对象</param>
        /// <returns>如果对象是边且连接相同顶点则返回true，否则返回false</returns>
        public override bool Equals(object obj) {
            if (obj is Edge e) {
                return this == e;
            }

            return false;
        }

        /// <summary>
        /// 确定当前边是否等于指定边
        /// </summary>
        /// <param name="e">要比较的边</param>
        /// <returns>如果边连接相同顶点则返回true，否则返回false</returns>
        public bool Equals(Edge e) {
            return this == e;
        }

        /// <summary>
        /// 返回当前边的哈希代码
        /// </summary>
        /// <returns>基于两个顶点哈希代码异或的结果</returns>
        public override int GetHashCode() {
            return U.GetHashCode() ^ V.GetHashCode();
        }
    }
}
