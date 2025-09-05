using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 二维网格数据结构，用于存储和访问二维数组数据
/// </summary>
/// <typeparam name="T">网格中存储的数据类型</typeparam>
public class Grid2D<T> {
    T[] data;

    /// <summary>
    /// 获取网格的尺寸大小
    /// </summary>
    public Vector2Int Size { get; private set; }
    
    /// <summary>
    /// 获取或设置网格的偏移量，用于坐标转换
    /// </summary>
    public Vector2Int Offset { get; set; }

    /// <summary>
    /// 创建一个新的二维网格
    /// </summary>
    /// <param name="size">网格的尺寸，x为宽度，y为高度</param>
    /// <param name="offset">网格的偏移量，用于坐标转换</param>
    public Grid2D(Vector2Int size, Vector2Int offset) {
        Size = size;
        Offset = offset;

        data = new T[size.x * size.y];
    }

    /// <summary>
    /// 将二维坐标转换为一维数组索引
    /// </summary>
    /// <param name="pos">二维坐标位置</param>
    /// <returns>对应的一维数组索引</returns>
    public int GetIndex(Vector2Int pos) {
        return pos.x + (Size.x * pos.y);
    }

    /// <summary>
    /// 检查指定位置是否在网格范围内
    /// </summary>
    /// <param name="pos">要检查的二维坐标位置</param>
    /// <returns>如果位置在网格范围内返回true，否则返回false</returns>
    public bool InBounds(Vector2Int pos) {
        return new RectInt(Vector2Int.zero, Size).Contains(pos + Offset);
    }

    /// <summary>
    /// 通过x,y坐标访问网格元素的索引器
    /// </summary>
    /// <param name="x">x坐标</param>
    /// <param name="y">y坐标</param>
    /// <returns>指定位置的元素值</returns>
    public T this[int x, int y] {
        get {
            return this[new Vector2Int(x, y)];
        }
        set {
            this[new Vector2Int(x, y)] = value;
        }
    }

    /// <summary>
    /// 通过二维坐标访问网格元素的索引器
    /// </summary>
    /// <param name="pos">二维坐标位置</param>
    /// <returns>指定位置的元素值</returns>
    public T this[Vector2Int pos] {
        get {
            // 应用偏移量后获取数据
            pos += Offset;
            return data[GetIndex(pos)];
        }
        set {
            // 应用偏移量后设置数据
            pos += Offset;
            data[GetIndex(pos)] = value;
        }
    }
}

