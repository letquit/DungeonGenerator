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
/// 实现三维Delaunay三角剖分算法的类。
/// </summary>
public class Delaunay3D {
    /// <summary>
    /// 表示一个四面体（Tetrahedron）的类，用于三维Delaunay三角剖分。
    /// </summary>
    public class Tetrahedron : IEquatable<Tetrahedron> {
        /// <summary>
        /// 四面体的四个顶点。
        /// </summary>
        public Vertex A { get; set; }
        public Vertex B { get; set; }
        public Vertex C { get; set; }
        public Vertex D { get; set; }

        /// <summary>
        /// 标记该四面体是否无效。
        /// </summary>
        public bool IsBad { get; set; }

        /// <summary>
        /// 外接球球心。
        /// </summary>
        Vector3 Circumcenter { get; set; }
        
        /// <summary>
        /// 外接球半径的平方。
        /// </summary>
        float CircumradiusSquared { get; set; }

        /// <summary>
        /// 构造一个新的四面体实例。
        /// </summary>
        /// <param name="a">第一个顶点。</param>
        /// <param name="b">第二个顶点。</param>
        /// <param name="c">第三个顶点。</param>
        /// <param name="d">第四个顶点。</param>
        public Tetrahedron(Vertex a, Vertex b, Vertex c, Vertex d) {
            A = a;
            B = b;
            C = c;
            D = d;
            CalculateCircumsphere();
        }

        /// <summary>
        /// 计算四面体的外接球球心和半径平方。
        /// </summary>
        void CalculateCircumsphere() {
            //calculate the circumsphere of a tetrahedron
            //http://mathworld.wolfram.com/Circumsphere.html

            float a = new Matrix4x4(
                new Vector4(A.Position.x, B.Position.x, C.Position.x, D.Position.x),
                new Vector4(A.Position.y, B.Position.y, C.Position.y, D.Position.y),
                new Vector4(A.Position.z, B.Position.z, C.Position.z, D.Position.z),
                new Vector4(1, 1, 1, 1)
            ).determinant;

            float aPosSqr = A.Position.sqrMagnitude;
            float bPosSqr = B.Position.sqrMagnitude;
            float cPosSqr = C.Position.sqrMagnitude;
            float dPosSqr = D.Position.sqrMagnitude;

            float Dx = new Matrix4x4(
                new Vector4(aPosSqr, bPosSqr, cPosSqr, dPosSqr),
                new Vector4(A.Position.y, B.Position.y, C.Position.y, D.Position.y),
                new Vector4(A.Position.z, B.Position.z, C.Position.z, D.Position.z),
                new Vector4(1, 1, 1, 1)
            ).determinant;

            float Dy = -(new Matrix4x4(
                new Vector4(aPosSqr, bPosSqr, cPosSqr, dPosSqr),
                new Vector4(A.Position.x, B.Position.x, C.Position.x, D.Position.x),
                new Vector4(A.Position.z, B.Position.z, C.Position.z, D.Position.z),
                new Vector4(1, 1, 1, 1)
            ).determinant);

            float Dz = new Matrix4x4(
                new Vector4(aPosSqr, bPosSqr, cPosSqr, dPosSqr),
                new Vector4(A.Position.x, B.Position.x, C.Position.x, D.Position.x),
                new Vector4(A.Position.y, B.Position.y, C.Position.y, D.Position.y),
                new Vector4(1, 1, 1, 1)
            ).determinant;

            float c = new Matrix4x4(
                new Vector4(aPosSqr, bPosSqr, cPosSqr, dPosSqr),
                new Vector4(A.Position.x, B.Position.x, C.Position.x, D.Position.x),
                new Vector4(A.Position.y, B.Position.y, C.Position.y, D.Position.y),
                new Vector4(A.Position.z, B.Position.z, C.Position.z, D.Position.z)
            ).determinant;

            Circumcenter = new Vector3(
                Dx / (2 * a),
                Dy / (2 * a),
                Dz / (2 * a)
            );

            CircumradiusSquared = ((Dx * Dx) + (Dy * Dy) + (Dz * Dz) - (4 * a * c)) / (4 * a * a);
        }

        /// <summary>
        /// 判断给定顶点是否是该四面体的顶点之一。
        /// </summary>
        /// <param name="v">要判断的顶点。</param>
        /// <returns>如果顶点属于该四面体，则返回true；否则返回false。</returns>
        public bool ContainsVertex(Vertex v) {
            return AlmostEqual(v, A)
                || AlmostEqual(v, B)
                || AlmostEqual(v, C)
                || AlmostEqual(v, D);
        }

        /// <summary>
        /// 判断给定点是否在该四面体的外接球内。
        /// </summary>
        /// <param name="v">要判断的点。</param>
        /// <returns>如果点在该四面体的外接球内，则返回true；否则返回false。</returns>
        public bool CircumCircleContains(Vector3 v) {
            Vector3 dist = v - Circumcenter;
            return dist.sqrMagnitude <= CircumradiusSquared;
        }

        /// <summary>
        /// 重载相等运算符，判断两个四面体是否相同。
        /// </summary>
        /// <param name="left">左侧四面体。</param>
        /// <param name="right">右侧四面体。</param>
        /// <returns>如果两个四面体相同，则返回true；否则返回false。</returns>
        public static bool operator ==(Tetrahedron left, Tetrahedron right) {
            return (left.A == right.A || left.A == right.B || left.A == right.C || left.A == right.D)
                && (left.B == right.A || left.B == right.B || left.B == right.C || left.B == right.D)
                && (left.C == right.A || left.C == right.B || left.C == right.C || left.C == right.D)
                && (left.D == right.A || left.D == right.B || left.D == right.C || left.D == right.D);
        }

        /// <summary>
        /// 重载不等运算符，判断两个四面体是否不同。
        /// </summary>
        /// <param name="left">左侧四面体。</param>
        /// <param name="right">右侧四面体。</param>
        /// <returns>如果两个四面体不同，则返回true；否则返回false。</returns>
        public static bool operator !=(Tetrahedron left, Tetrahedron right) {
            return !(left == right);
        }

        /// <summary>
        /// 覆盖Object.Equals方法，判断当前对象是否与指定对象相等。
        /// </summary>
        /// <param name="obj">要比较的对象。</param>
        /// <returns>如果对象相等，则返回true；否则返回false。</returns>
        public override bool Equals(object obj) {
            if (obj is Tetrahedron t) {
                return this == t;
            }

            return false;
        }

        /// <summary>
        /// 实现IEquatable接口的Equals方法，判断当前对象是否与另一个四面体相等。
        /// </summary>
        /// <param name="t">要比较的四面体。</param>
        /// <returns>如果对象相等，则返回true；否则返回false。</returns>
        public bool Equals(Tetrahedron t) {
            return this == t;
        }

        /// <summary>
        /// 覆盖Object.GetHashCode方法，获取对象的哈希码。
        /// </summary>
        /// <returns>对象的哈希码。</returns>
        public override int GetHashCode() {
            return A.GetHashCode() ^ B.GetHashCode() ^ C.GetHashCode() ^ D.GetHashCode();
        }
    }

    /// <summary>
    /// 表示一个三角形的类。
    /// </summary>
    public class Triangle {
        /// <summary>
        /// 三角形的三个顶点。
        /// </summary>
        public Vertex U { get; set; }
        public Vertex V { get; set; }
        public Vertex W { get; set; }

        /// <summary>
        /// 标记该三角形是否无效。
        /// </summary>
        public bool IsBad { get; set; }

        /// <summary>
        /// 默认构造函数。
        /// </summary>
        public Triangle() {

        }

        /// <summary>
        /// 构造一个新的三角形实例。
        /// </summary>
        /// <param name="u">第一个顶点。</param>
        /// <param name="v">第二个顶点。</param>
        /// <param name="w">第三个顶点。</param>
        public Triangle(Vertex u, Vertex v, Vertex w) {
            U = u;
            V = v;
            W = w;
        }

        /// <summary>
        /// 重载相等运算符，判断两个三角形是否相同。
        /// </summary>
        /// <param name="left">左侧三角形。</param>
        /// <param name="right">右侧三角形。</param>
        /// <returns>如果两个三角形相同，则返回true；否则返回false。</returns>
        public static bool operator ==(Triangle left, Triangle right) {
            return (left.U == right.U || left.U == right.V || left.U == right.W)
                && (left.V == right.U || left.V == right.V || left.V == right.W)
                && (left.W == right.U || left.W == right.V || left.W == right.W);
        }

        /// <summary>
        /// 重载不等运算符，判断两个三角形是否不同。
        /// </summary>
        /// <param name="left">左侧三角形。</param>
        /// <param name="right">右侧三角形。</param>
        /// <returns>如果两个三角形不同，则返回true；否则返回false。</returns>
        public static bool operator !=(Triangle left, Triangle right) {
            return !(left == right);
        }

        /// <summary>
        /// 覆盖Object.Equals方法，判断当前对象是否与指定对象相等。
        /// </summary>
        /// <param name="obj">要比较的对象。</param>
        /// <returns>如果对象相等，则返回true；否则返回false。</returns>
        public override bool Equals(object obj) {
            if (obj is Triangle e) {
                return this == e;
            }

            return false;
        }

        /// <summary>
        /// 实现IEquatable接口的Equals方法，判断当前对象是否与另一个三角形相等。
        /// </summary>
        /// <param name="e">要比较的三角形。</param>
        /// <returns>如果对象相等，则返回true；否则返回false。</returns>
        public bool Equals(Triangle e) {
            return this == e;
        }

        /// <summary>
        /// 覆盖Object.GetHashCode方法，获取对象的哈希码。
        /// </summary>
        /// <returns>对象的哈希码。</returns>
        public override int GetHashCode() {
            return U.GetHashCode() ^ V.GetHashCode() ^ W.GetHashCode();
        }

        /// <summary>
        /// 判断两个三角形是否近似相等。
        /// </summary>
        /// <param name="left">左侧三角形。</param>
        /// <param name="right">右侧三角形。</param>
        /// <returns>如果两个三角形近似相等，则返回true；否则返回false。</returns>
        public static bool AlmostEqual(Triangle left, Triangle right) {
            return (Delaunay3D.AlmostEqual(left.U, right.U) || Delaunay3D.AlmostEqual(left.U, right.V) || Delaunay3D.AlmostEqual(left.U, right.W))
                && (Delaunay3D.AlmostEqual(left.V, right.U) || Delaunay3D.AlmostEqual(left.V, right.V) || Delaunay3D.AlmostEqual(left.V, right.W))
                && (Delaunay3D.AlmostEqual(left.W, right.U) || Delaunay3D.AlmostEqual(left.W, right.V) || Delaunay3D.AlmostEqual(left.W, right.W));
        }
    }

    /// <summary>
    /// 表示一条边的类。
    /// </summary>
    public class Edge {
        /// <summary>
        /// 边的两个端点。
        /// </summary>
        public Vertex U { get; set; }
        public Vertex V { get; set; }

        /// <summary>
        /// 标记该边是否无效。
        /// </summary>
        public bool IsBad { get; set; }

        /// <summary>
        /// 默认构造函数。
        /// </summary>
        public Edge() {

        }

        /// <summary>
        /// 构造一个新的边实例。
        /// </summary>
        /// <param name="u">第一个顶点。</param>
        /// <param name="v">第二个顶点。</param>
        public Edge(Vertex u, Vertex v) {
            U = u;
            V = v;
        }

        /// <summary>
        /// 重载相等运算符，判断两条边是否相同。
        /// </summary>
        /// <param name="left">左侧边。</param>
        /// <param name="right">右侧边。</param>
        /// <returns>如果两条边相同，则返回true；否则返回false。</returns>
        public static bool operator ==(Edge left, Edge right) {
            return (left.U == right.U || left.U == right.V)
                && (left.V == right.U || left.V == right.V);
        }

        /// <summary>
        /// 重载不等运算符，判断两条边是否不同。
        /// </summary>
        /// <param name="left">左侧边。</param>
        /// <param name="right">右侧边。</param>
        /// <returns>如果两条边不同，则返回true；否则返回false。</returns>
        public static bool operator !=(Edge left, Edge right) {
            return !(left == right);
        }

        /// <summary>
        /// 覆盖Object.Equals方法，判断当前对象是否与指定对象相等。
        /// </summary>
        /// <param name="obj">要比较的对象。</param>
        /// <returns>如果对象相等，则返回true；否则返回false。</returns>
        public override bool Equals(object obj) {
            if (obj is Edge e) {
                return this == e;
            }

            return false;
        }

        /// <summary>
        /// 实现IEquatable接口的Equals方法，判断当前对象是否与另一条边相等。
        /// </summary>
        /// <param name="e">要比较的边。</param>
        /// <returns>如果对象相等，则返回true；否则返回false。</returns>
        public bool Equals(Edge e) {
            return this == e;
        }

        /// <summary>
        /// 覆盖Object.GetHashCode方法，获取对象的哈希码。
        /// </summary>
        /// <returns>对象的哈希码。</returns>
        public override int GetHashCode() {
            return U.GetHashCode() ^ V.GetHashCode();
        }

        /// <summary>
        /// 判断两条边是否近似相等。
        /// </summary>
        /// <param name="left">左侧边。</param>
        /// <param name="right">右侧边。</param>
        /// <returns>如果两条边近似相等，则返回true；否则返回false。</returns>
        public static bool AlmostEqual(Edge left, Edge right) {
            return (Delaunay3D.AlmostEqual(left.U, right.U) || Delaunay3D.AlmostEqual(left.V, right.U))
                && (Delaunay3D.AlmostEqual(left.U, right.V) || Delaunay3D.AlmostEqual(left.V, right.U));
        }
    }

    /// <summary>
    /// 判断两个顶点是否近似相等。
    /// </summary>
    /// <param name="left">左侧顶点。</param>
    /// <param name="right">右侧顶点。</param>
    /// <returns>如果两个顶点近似相等，则返回true；否则返回false。</returns>
    static bool AlmostEqual(Vertex left, Vertex right) {
        return (left.Position - right.Position).sqrMagnitude < 0.01f;
    }

    /// <summary>
    /// 所有顶点列表。
    /// </summary>
    public List<Vertex> Vertices { get; private set; }
    
    /// <summary>
    /// 所有边列表。
    /// </summary>
    public List<Edge> Edges { get; private set; }
    
    /// <summary>
    /// 所有三角形列表。
    /// </summary>
    public List<Triangle> Triangles { get; private set; }
    
    /// <summary>
    /// 所有四面体列表。
    /// </summary>
    public List<Tetrahedron> Tetrahedra { get; private set; }

    /// <summary>
    /// 默认构造函数。
    /// </summary>
    Delaunay3D() {
        Edges = new List<Edge>();
        Triangles = new List<Triangle>();
        Tetrahedra = new List<Tetrahedron>();
    }

    /// <summary>
    /// 对给定的顶点列表执行Delaunay三角剖分。
    /// </summary>
    /// <param name="vertices">要进行三角剖分的顶点列表。</param>
    /// <returns>生成的Delaunay3D对象。</returns>
    public static Delaunay3D Triangulate(List<Vertex> vertices) {
        Delaunay3D delaunay = new Delaunay3D();
        delaunay.Vertices = new List<Vertex>(vertices);
        delaunay.Triangulate();

        return delaunay;
    }

    /// <summary>
    /// 执行Delaunay三角剖分的核心算法。
    /// </summary>
    void Triangulate() {
        // 计算所有输入顶点的边界框
        float minX = Vertices[0].Position.x;
        float minY = Vertices[0].Position.y;
        float minZ = Vertices[0].Position.z;
        float maxX = minX;
        float maxY = minY;
        float maxZ = minZ;

        foreach (var vertex in Vertices) {
            if (vertex.Position.x < minX) minX = vertex.Position.x;
            if (vertex.Position.x > maxX) maxX = vertex.Position.x;
            if (vertex.Position.y < minY) minY = vertex.Position.y;
            if (vertex.Position.y > maxY) maxY = vertex.Position.y;
            if (vertex.Position.z < minZ) minZ = vertex.Position.z;
            if (vertex.Position.z > maxZ) maxZ = vertex.Position.z;
        }

        // 构造一个足够大的超级四面体，包含所有输入顶点
        float dx = maxX - minX;
        float dy = maxY - minY;
        float dz = maxZ - minZ;
        float deltaMax = Mathf.Max(dx, dy, dz) * 2;

        Vertex p1 = new Vertex(new Vector3(minX - 1         , minY - 1          , minZ - 1          ));
        Vertex p2 = new Vertex(new Vector3(maxX + deltaMax  , minY - 1          , minZ - 1          ));
        Vertex p3 = new Vertex(new Vector3(minX - 1         , maxY + deltaMax   , minZ - 1          ));
        Vertex p4 = new Vertex(new Vector3(minX - 1         , minY - 1          , maxZ + deltaMax   ));

        Tetrahedra.Add(new Tetrahedron(p1, p2, p3, p4));

        // 对每个输入顶点执行插入操作
        foreach (var vertex in Vertices) {
            List<Triangle> triangles = new List<Triangle>();

            // 查找所有外接球包含当前顶点的四面体，并将其分解为三角形
            foreach (var t in Tetrahedra) {
                if (t.CircumCircleContains(vertex.Position)) {
                    t.IsBad = true;
                    triangles.Add(new Triangle(t.A, t.B, t.C));
                    triangles.Add(new Triangle(t.A, t.B, t.D));
                    triangles.Add(new Triangle(t.A, t.C, t.D));
                    triangles.Add(new Triangle(t.B, t.C, t.D));
                }
            }

            // 移除重复的三角形
            for (int i = 0; i < triangles.Count; i++) {
                for (int j = i + 1; j < triangles.Count; j++) {
                    if (Triangle.AlmostEqual(triangles[i], triangles[j])) {
                        triangles[i].IsBad = true;
                        triangles[j].IsBad = true;
                    }
                }
            }

            Tetrahedra.RemoveAll((Tetrahedron t) => t.IsBad);
            triangles.RemoveAll((Triangle t) => t.IsBad);

            // 使用当前顶点和每个三角形构建新的四面体
            foreach (var triangle in triangles) {
                Tetrahedra.Add(new Tetrahedron(triangle.U, triangle.V, triangle.W, vertex));
            }
        }

        // 移除包含超级四面体顶点的四面体
        Tetrahedra.RemoveAll((Tetrahedron t) => t.ContainsVertex(p1) || t.ContainsVertex(p2) || t.ContainsVertex(p3) || t.ContainsVertex(p4));

        // 提取所有四面体的三角形和边
        HashSet<Triangle> triangleSet = new HashSet<Triangle>();
        HashSet<Edge> edgeSet = new HashSet<Edge>();

        foreach (var t in Tetrahedra) {
            var abc = new Triangle(t.A, t.B, t.C);
            var abd = new Triangle(t.A, t.B, t.D);
            var acd = new Triangle(t.A, t.C, t.D);
            var bcd = new Triangle(t.B, t.C, t.D);

            if (triangleSet.Add(abc)) {
                Triangles.Add(abc);
            }

            if (triangleSet.Add(abd)) {
                Triangles.Add(abd);
            }

            if (triangleSet.Add(acd)) {
                Triangles.Add(acd);
            }

            if (triangleSet.Add(bcd)) {
                Triangles.Add(bcd);
            }

            var ab = new Edge(t.A, t.B);
            var bc = new Edge(t.B, t.C);
            var ca = new Edge(t.C, t.A);
            var da = new Edge(t.D, t.A);
            var db = new Edge(t.D, t.B);
            var dc = new Edge(t.D, t.C);

            if (edgeSet.Add(ab)) {
                Edges.Add(ab);
            }

            if (edgeSet.Add(bc)) {
                Edges.Add(bc);
            }

            if (edgeSet.Add(ca)) {
                Edges.Add(ca);
            }

            if (edgeSet.Add(da)) {
                Edges.Add(da);
            }

            if (edgeSet.Add(db)) {
                Edges.Add(db);
            }

            if (edgeSet.Add(dc)) {
                Edges.Add(dc);
            }
        }
    }
}
