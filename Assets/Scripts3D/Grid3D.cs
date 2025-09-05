using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 三维网格数据结构，用于存储和访问三维空间中的泛型数据
/// </summary>
/// <typeparam name="T">网格中存储的数据类型</typeparam>
public class Grid3D<T> {
    T[] data;                           // 底层一维数组存储所有数据

    /// <summary>
    /// 获取网格的尺寸大小
    /// </summary>
    public Vector3Int Size { get; private set; }
    
    /// <summary>
    /// 获取或设置网格的偏移量，用于调整网格在世界坐标系中的位置
    /// </summary>
    public Vector3Int Offset { get; set; }

    /// <summary>
    /// 创建一个新的三维网格实例
    /// </summary>
    /// <param name="size">网格的尺寸，指定每个维度上的元素数量</param>
    /// <param name="offset">网格的偏移量，用于调整网格在世界坐标系中的位置</param>
    public Grid3D(Vector3Int size, Vector3Int offset) {
        Size = size;
        Offset = offset;

        data = new T[size.x * size.y * size.z];
    }

    /// <summary>
    /// 将三维坐标转换为一维数组索引
    /// 使用行优先的索引计算方式：index = x + width * y + width * height * z
    /// </summary>
    /// <param name="pos">要转换的三维坐标位置</param>
    /// <returns>对应的一维数组索引值</returns>
    public int GetIndex(Vector3Int pos) {
        return pos.x + (Size.x * pos.y) + (Size.x * Size.y * pos.z);
    }

    /// <summary>
    /// 检查指定位置是否在网格边界内
    /// </summary>
    /// <param name="pos">要检查的三维坐标位置</param>
    /// <returns>如果位置在网格边界内返回true，否则返回false</returns>
    public bool InBounds(Vector3Int pos) {
        return new BoundsInt(Vector3Int.zero, Size).Contains(pos + Offset);
    }

    /// <summary>
    /// 通过xyz坐标访问网格元素的索引器
    /// </summary>
    /// <param name="x">X轴坐标</param>
    /// <param name="y">Y轴坐标</param>
    /// <param name="z">Z轴坐标</param>
    /// <returns>指定位置的元素值</returns>
    public T this[int x, int y, int z] {
        get {
            return this[new Vector3Int(x, y, z)];
        }
        set {
            this[new Vector3Int(x, y, z)] = value;
        }
    }

    /// <summary>
    /// 通过Vector3Int坐标访问网格元素的索引器
    /// 自动应用偏移量并进行边界检查
    /// </summary>
    /// <param name="pos">三维坐标位置</param>
    /// <returns>指定位置的元素值</returns>
    public T this[Vector3Int pos] {
        get {
            pos += Offset;
            return data[GetIndex(pos)];
        }
        set {
            pos += Offset;
            data[GetIndex(pos)] = value;
        }
    }
}

