/* Adapted from https://github.com/Bl4ckb0ne/delaunay-triangulation

Copyright (c) 2015-2019 Simon Zeni (simonzeni@gmail.com)


Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:


The above copyright notice and this permission notice shall be included in
all copies or substantial portions of the Software.


THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT.  IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN
THE SOFTWARE.*/

using System;
using System.Collections.Generic;
using UnityEngine;
using Graphs;

/// <summary>
/// 实现二维 Delaunay 三角剖分算法的类。
/// </summary>
public class Delaunay2D {
    /// <summary>
    /// 表示一个三角形，包含三个顶点。
    /// </summary>
    public class Triangle : IEquatable<Triangle> {
        /// <summary>
        /// 三角形的第一个顶点。
        /// </summary>
        public Vertex A { get; set; }

        /// <summary>
        /// 三角形的第二个顶点。
        /// </summary>
        public Vertex B { get; set; }

        /// <summary>
        /// 三角形的第三个顶点。
        /// </summary>
        public Vertex C { get; set; }

        /// <summary>
        /// 标记该三角形是否为无效三角形。
        /// </summary>
        public bool IsBad { get; set; }

        /// <summary>
        /// 默认构造函数。
        /// </summary>
        public Triangle() {

        }

        /// <summary>
        /// 使用三个顶点初始化三角形。
        /// </summary>
        /// <param name="a">第一个顶点。</param>
        /// <param name="b">第二个顶点。</param>
        /// <param name="c">第三个顶点。</param>
        public Triangle(Vertex a, Vertex b, Vertex c) {
            A = a;
            B = b;
            C = c;
        }

        /// <summary>
        /// 判断给定的点是否与三角形的某个顶点重合。
        /// </summary>
        /// <param name="v">要检测的点。</param>
        /// <returns>如果点与三角形的任一顶点距离小于 0.01，则返回 true；否则返回 false。</returns>
        public bool ContainsVertex(Vector3 v) {
            return Vector3.Distance(v, A.Position) < 0.01f
                || Vector3.Distance(v, B.Position) < 0.01f
                || Vector3.Distance(v, C.Position) < 0.01f;
        }

        /// <summary>
        /// 判断给定的点是否在三角形的外接圆内。
        /// </summary>
        /// <param name="v">要检测的点。</param>
        /// <returns>如果点在外接圆内或边界上，则返回 true；否则返回 false。</returns>
        public bool CircumCircleContains(Vector3 v) {
            Vector3 a = A.Position;
            Vector3 b = B.Position;
            Vector3 c = C.Position;

            float ab = a.sqrMagnitude;
            float cd = b.sqrMagnitude;
            float ef = c.sqrMagnitude;

            float circumX = (ab * (c.y - b.y) + cd * (a.y - c.y) + ef * (b.y - a.y)) / (a.x * (c.y - b.y) + b.x * (a.y - c.y) + c.x * (b.y - a.y));
            float circumY = (ab * (c.x - b.x) + cd * (a.x - c.x) + ef * (b.x - a.x)) / (a.y * (c.x - b.x) + b.y * (a.x - c.x) + c.y * (b.x - a.x));

            Vector3 circum = new Vector3(circumX / 2, circumY / 2);
            float circumRadius = Vector3.SqrMagnitude(a - circum);
            float dist = Vector3.SqrMagnitude(v - circum);
            return dist <= circumRadius;
        }

        /// <summary>
        /// 判断两个三角形是否相等（顶点相同但顺序可能不同）。
        /// </summary>
        /// <param name="left">左侧三角形。</param>
        /// <param name="right">右侧三角形。</param>
        /// <returns>如果两个三角形顶点相同，则返回 true；否则返回 false。</returns>
        public static bool operator ==(Triangle left, Triangle right) {
            return (left.A == right.A || left.A == right.B || left.A == right.C)
                && (left.B == right.A || left.B == right.B || left.B == right.C)
                && (left.C == right.A || left.C == right.B || left.C == right.C);
        }

        /// <summary>
        /// 判断两个三角形是否不相等。
        /// </summary>
        /// <param name="left">左侧三角形。</param>
        /// <param name="right">右侧三角形。</param>
        /// <returns>如果两个三角形不相等，则返回 true；否则返回 false。</returns>
        public static bool operator !=(Triangle left, Triangle right) {
            return !(left == right);
        }

        /// <summary>
        /// 覆盖 Equals 方法，用于判断对象是否与当前三角形相等。
        /// </summary>
        /// <param name="obj">要比较的对象。</param>
        /// <returns>如果对象是三角形且与当前三角形相等，则返回 true；否则返回 false。</returns>
        public override bool Equals(object obj) {
            if (obj is Triangle t) {
                return this == t;
            }

            return false;
        }

        /// <summary>
        /// 判断另一个三角形是否与当前三角形相等。
        /// </summary>
        /// <param name="t">要比较的三角形。</param>
        /// <returns>如果两个三角形相等，则返回 true；否则返回 false。</returns>
        public bool Equals(Triangle t) {
            return this == t;
        }

        /// <summary>
        /// 获取当前三角形的哈希码。
        /// </summary>
        /// <returns>由三个顶点的哈希码异或得到的哈希值。</returns>
        public override int GetHashCode() {
            return A.GetHashCode() ^ B.GetHashCode() ^ C.GetHashCode();
        }
    }

    /// <summary>
    /// 表示一条边，连接两个顶点。
    /// </summary>
    public class Edge {
        /// <summary>
        /// 边的第一个顶点。
        /// </summary>
        public Vertex U { get; set; }

        /// <summary>
        /// 边的第二个顶点。
        /// </summary>
        public Vertex V { get; set; }

        /// <summary>
        /// 标记该边是否为无效边。
        /// </summary>
        public bool IsBad { get; set; }

        /// <summary>
        /// 默认构造函数。
        /// </summary>
        public Edge() {

        }

        /// <summary>
        /// 使用两个顶点初始化边。
        /// </summary>
        /// <param name="u">第一个顶点。</param>
        /// <param name="v">第二个顶点。</param>
        public Edge(Vertex u, Vertex v) {
            U = u;
            V = v;
        }

        /// <summary>
        /// 判断两条边是否相等（顶点相同但顺序可能不同）。
        /// </summary>
        /// <param name="left">左侧边。</param>
        /// <param name="right">右侧边。</param>
        /// <returns>如果两条边顶点相同，则返回 true；否则返回 false。</returns>
        public static bool operator ==(Edge left, Edge right) {
            return (left.U == right.U || left.U == right.V)
                && (left.V == right.U || left.V == right.V);
        }

        /// <summary>
        /// 判断两条边是否不相等。
        /// </summary>
        /// <param name="left">左侧边。</param>
        /// <param name="right">右侧边。</param>
        /// <returns>如果两条边不相等，则返回 true；否则返回 false。</returns>
        public static bool operator !=(Edge left, Edge right) {
            return !(left == right);
        }

        /// <summary>
        /// 覆盖 Equals 方法，用于判断对象是否与当前边相等。
        /// </summary>
        /// <param name="obj">要比较的对象。</param>
        /// <returns>如果对象是边且与当前边相等，则返回 true；否则返回 false。</returns>
        public override bool Equals(object obj) {
            if (obj is Edge e) {
                return this == e;
            }

            return false;
        }

        /// <summary>
        /// 判断另一个边是否与当前边相等。
        /// </summary>
        /// <param name="e">要比较的边。</param>
        /// <returns>如果两个边相等，则返回 true；否则返回 false。</returns>
        public bool Equals(Edge e) {
            return this == e;
        }

        /// <summary>
        /// 获取当前边的哈希码。
        /// </summary>
        /// <returns>由两个顶点的哈希码异或得到的哈希值。</returns>
        public override int GetHashCode() {
            return U.GetHashCode() ^ V.GetHashCode();
        }

        /// <summary>
        /// 判断两条边是否近似相等（考虑浮点误差）。
        /// </summary>
        /// <param name="left">左侧边。</param>
        /// <param name="right">右侧边。</param>
        /// <returns>如果两条边顶点近似相等，则返回 true；否则返回 false。</returns>
        public static bool AlmostEqual(Edge left, Edge right) {
            return Delaunay2D.AlmostEqual(left.U, right.U) && Delaunay2D.AlmostEqual(left.V, right.V)
                || Delaunay2D.AlmostEqual(left.U, right.V) && Delaunay2D.AlmostEqual(left.V, right.U);
        }
    }

    /// <summary>
    /// 判断两个浮点数是否近似相等（考虑浮点误差）。
    /// </summary>
    /// <param name="x">第一个浮点数。</param>
    /// <param name="y">第二个浮点数。</param>
    /// <returns>如果两个浮点数近似相等，则返回 true；否则返回 false。</returns>
    static bool AlmostEqual(float x, float y) {
        return Mathf.Abs(x - y) <= float.Epsilon * Mathf.Abs(x + y) * 2
            || Mathf.Abs(x - y) < float.MinValue;
    }

    /// <summary>
    /// 判断两个顶点是否近似相等（考虑浮点误差）。
    /// </summary>
    /// <param name="left">左侧顶点。</param>
    /// <param name="right">右侧顶点。</param>
    /// <returns>如果两个顶点位置近似相等，则返回 true；否则返回 false。</returns>
    static bool AlmostEqual(Vertex left, Vertex right) {
        return AlmostEqual(left.Position.x, right.Position.x) && AlmostEqual(left.Position.y, right.Position.y);
    }

    /// <summary>
    /// 所有输入的顶点列表。
    /// </summary>
    public List<Vertex> Vertices { get; private set; }

    /// <summary>
    /// 生成的所有边的列表。
    /// </summary>
    public List<Edge> Edges { get; private set; }

    /// <summary>
    /// 生成的所有三角形的列表。
    /// </summary>
    public List<Triangle> Triangles { get; private set; }

    /// <summary>
    /// 初始化 Delaunay2D 实例，创建空的边和三角形列表。
    /// </summary>
    Delaunay2D() {
        Edges = new List<Edge>();
        Triangles = new List<Triangle>();
    }

    /// <summary>
    /// 对给定的顶点列表执行 Delaunay 三角剖分。
    /// </summary>
    /// <param name="vertices">要进行三角剖分的顶点列表。</param>
    /// <returns>包含剖分结果的 Delaunay2D 实例。</returns>
    public static Delaunay2D Triangulate(List<Vertex> vertices) {
        Delaunay2D delaunay = new Delaunay2D();
        delaunay.Vertices = new List<Vertex>(vertices);
        delaunay.Triangulate();

        return delaunay;
    }

    /// <summary>
    /// 执行 Delaunay 三角剖分算法。
    /// </summary>
    void Triangulate() {
        // 计算所有顶点的边界框
        float minX = Vertices[0].Position.x;
        float minY = Vertices[0].Position.y;
        float maxX = minX;
        float maxY = minY;

        foreach (var vertex in Vertices) {
            if (vertex.Position.x < minX) minX = vertex.Position.x;
            if (vertex.Position.x > maxX) maxX = vertex.Position.x;
            if (vertex.Position.y < minY) minY = vertex.Position.y;
            if (vertex.Position.y > maxY) maxY = vertex.Position.y;
        }

        // 创建一个足够大的超级三角形，包含所有输入点
        float dx = maxX - minX;
        float dy = maxY - minY;
        float deltaMax = Mathf.Max(dx, dy) * 2;

        Vertex p1 = new Vertex(new Vector2(minX - 1         , minY - 1          ));
        Vertex p2 = new Vertex(new Vector2(minX - 1         , maxY + deltaMax   ));
        Vertex p3 = new Vertex(new Vector2(maxX + deltaMax  , minY - 1          ));

        Triangles.Add(new Triangle(p1, p2, p3));

        // 遍历每个输入顶点，更新三角剖分
        foreach (var vertex in Vertices) {
            List<Edge> polygon = new List<Edge>();

            // 查找所有外接圆包含当前顶点的三角形，并记录它们的边
            foreach (var t in Triangles) {
                if (t.CircumCircleContains(vertex.Position)) {
                    t.IsBad = true;
                    polygon.Add(new Edge(t.A, t.B));
                    polygon.Add(new Edge(t.B, t.C));
                    polygon.Add(new Edge(t.C, t.A));
                }
            }

            // 移除标记为无效的三角形
            Triangles.RemoveAll((Triangle t) => t.IsBad);

            // 移除重复的边（即共享边）
            for (int i = 0; i < polygon.Count; i++) {
                for (int j = i + 1; j < polygon.Count; j++) {
                    if (Edge.AlmostEqual(polygon[i], polygon[j])) {
                        polygon[i].IsBad = true;
                        polygon[j].IsBad = true;
                    }
                }
            }

            polygon.RemoveAll((Edge e) => e.IsBad);

            // 用当前顶点与多边形的每条边组成新的三角形
            foreach (var edge in polygon) {
                Triangles.Add(new Triangle(edge.U, edge.V, vertex));
            }
        }

        // 移除包含超级三角形顶点的三角形
        Triangles.RemoveAll((Triangle t) => t.ContainsVertex(p1.Position) || t.ContainsVertex(p2.Position) || t.ContainsVertex(p3.Position));

        // 构建最终的边集合，避免重复
        HashSet<Edge> edgeSet = new HashSet<Edge>();

        foreach (var t in Triangles) {
            var ab = new Edge(t.A, t.B);
            var bc = new Edge(t.B, t.C);
            var ca = new Edge(t.C, t.A);

            if (edgeSet.Add(ab)) {
                Edges.Add(ab);
            }

            if (edgeSet.Add(bc)) {
                Edges.Add(bc);
            }

            if (edgeSet.Add(ca)) {
                Edges.Add(ca);
            }
        }
    }
}
