using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = System.Random;
using Graphs;

/// <summary>
/// 3D迷宫生成器类，用于在Unity中生成包含房间、走廊和楼梯的3D迷宫结构。
/// 使用Delaunay三角剖分和最小生成树算法来连接房间，并通过A*寻路算法创建路径。
/// </summary>
public class Generator3D : MonoBehaviour {
    /// <summary>
    /// 定义网格单元格的类型枚举
    /// </summary>
    enum CellType {
        None,       // 空白区域
        Room,       // 房间
        Hallway,    // 走廊
        Stairs      // 楼梯
    }

    /// <summary>
    /// 表示一个房间的数据结构
    /// </summary>
    class Room {
        /// <summary>
        /// 房间的边界信息（位置和大小）
        /// </summary>
        public BoundsInt bounds;

        /// <summary>
        /// 构造函数，初始化房间的位置和大小
        /// </summary>
        /// <param name="location">房间的起始位置</param>
        /// <param name="size">房间的尺寸</param>
        public Room(Vector3Int location, Vector3Int size) {
            bounds = new BoundsInt(location, size);
        }

        /// <summary>
        /// 检查两个房间是否相交
        /// </summary>
        /// <param name="a">第一个房间</param>
        /// <param name="b">第二个房间</param>
        /// <returns>如果两个房间相交返回true，否则返回false</returns>
        public static bool Intersect(Room a, Room b) {
            return !((a.bounds.position.x >= (b.bounds.position.x + b.bounds.size.x)) || ((a.bounds.position.x + a.bounds.size.x) <= b.bounds.position.x)
                || (a.bounds.position.y >= (b.bounds.position.y + b.bounds.size.y)) || ((a.bounds.position.y + a.bounds.size.y) <= b.bounds.position.y)
                || (a.bounds.position.z >= (b.bounds.position.z + b.bounds.size.z)) || ((a.bounds.position.z + a.bounds.size.z) <= b.bounds.position.z));
        }
    }

    /// <summary>
    /// 整个迷宫的尺寸（以网格为单位）
    /// </summary>
    [SerializeField]
    Vector3Int size;
    
    /// <summary>
    /// 要生成的房间数量
    /// </summary>
    [SerializeField]
    int roomCount;
    
    /// <summary>
    /// 房间的最大尺寸
    /// </summary>
    [SerializeField]
    Vector3Int roomMaxSize;
    
    /// <summary>
    /// 用于实例化迷宫元素的立方体预制体
    /// </summary>
    [SerializeField]
    GameObject cubePrefab;
    
    /// <summary>
    /// 用于房间渲染的红色材质
    /// </summary>
    [SerializeField]
    Material redMaterial;
    
    /// <summary>
    /// 用于走廊渲染的蓝色材质
    /// </summary>
    [SerializeField]
    Material blueMaterial;
    
    /// <summary>
    /// 用于楼梯渲染的绿色材质
    /// </summary>
    [SerializeField]
    Material greenMaterial;

    /// <summary>
    /// 随机数生成器
    /// </summary>
    Random random;
    
    /// <summary>
    /// 3D网格，用于存储每个单元格的类型
    /// </summary>
    Grid3D<CellType> grid;
    
    /// <summary>
    /// 存储所有已生成房间的列表
    /// </summary>
    List<Room> rooms;
    
    /// <summary>
    /// Delaunay三角剖分结果
    /// </summary>
    Delaunay3D delaunay;
    
    /// <summary>
    /// 选中的边集合，用于连接房间
    /// </summary>
    HashSet<Prim.Edge> selectedEdges;

    /// <summary>
    /// Unity生命周期方法，在游戏对象启用时调用。初始化随机数生成器、网格和房间列表，
    /// 然后依次执行房间放置、三角剖分、走廊创建和路径查找等步骤。
    /// </summary>
    void Start() {
        // random = new Random(0);  // 假随机
        
        random = new Random(System.DateTime.Now.Millisecond);
        
        grid = new Grid3D<CellType>(size, Vector3Int.zero);
        rooms = new List<Room>();

        PlaceRooms();           // 放置房间
        Triangulate();          // 三角剖分
        CreateHallways();       // 创建走廊连接
        PathfindHallways();     // 寻路生成走廊
    }

    /// <summary>
    /// 在迷宫中随机放置房间，确保房间之间不重叠且在边界内
    /// </summary>
    void PlaceRooms() {
        for (int i = 0; i < roomCount; i++) {
            // 随机生成房间的位置
            Vector3Int location = new Vector3Int(
                random.Next(0, size.x),
                random.Next(0, size.y),
                random.Next(0, size.z)
            );

            // 随机生成房间的尺寸
            Vector3Int roomSize = new Vector3Int(
                random.Next(1, roomMaxSize.x + 1),
                random.Next(1, roomMaxSize.y + 1),
                random.Next(1, roomMaxSize.z + 1)
            );

            bool add = true;
            Room newRoom = new Room(location, roomSize);
            // 创建缓冲区以确保房间之间有间隔（只在X和Z方向有缓冲）
            Room buffer = new Room(location + new Vector3Int(-1, 0, -1), roomSize + new Vector3Int(2, 0, 2));

            // 检查新房间是否与现有房间重叠
            foreach (var room in rooms) {
                if (Room.Intersect(room, buffer)) {
                    add = false;
                    break;
                }
            }

            // 检查新房间是否超出边界
            if (newRoom.bounds.xMin < 0 || newRoom.bounds.xMax >= size.x
                || newRoom.bounds.yMin < 0 || newRoom.bounds.yMax >= size.y
                || newRoom.bounds.zMin < 0 || newRoom.bounds.zMax >= size.z) {
                add = false;
            }

            // 如果房间有效，则添加到列表中并在场景中创建可视化对象
            if (add) {
                rooms.Add(newRoom);
                PlaceRoom(newRoom.bounds.position, newRoom.bounds.size);

                // 将房间区域标记为房间类型
                foreach (var pos in newRoom.bounds.allPositionsWithin) {
                    grid[pos] = CellType.Room;
                }
            }
        }
    }

    /// <summary>
    /// 对所有房间进行Delaunay三角剖分，为后续创建走廊提供连接图
    /// </summary>
    void Triangulate() {
        List<Vertex> vertices = new List<Vertex>();

        // 将每个房间的中心点作为顶点添加到列表中
        foreach (var room in rooms) {
            vertices.Add(new Vertex<Room>((Vector3)room.bounds.position + ((Vector3)room.bounds.size) / 2, room));
        }

        // 执行Delaunay三角剖分
        delaunay = Delaunay3D.Triangulate(vertices);
    }

    /// <summary>
    /// 使用Prim算法创建最小生成树，并随机添加一些额外边来增加连接性
    /// </summary>
    void CreateHallways() {
        List<Prim.Edge> edges = new List<Prim.Edge>();

        // 将Delaunay三角剖分的边转换为Prim算法所需的边格式
        foreach (var edge in delaunay.Edges) {
            edges.Add(new Prim.Edge(edge.U, edge.V));
        }

        // 使用Prim算法计算最小生成树
        List<Prim.Edge> minimumSpanningTree = Prim.MinimumSpanningTree(edges, edges[0].U);

        // 初始化选中的边集合
        // 将MST中的边加入选中边集合
        selectedEdges = new HashSet<Prim.Edge>(minimumSpanningTree);
        // 计算剩余边（不在MST中的边）
        var remainingEdges = new HashSet<Prim.Edge>(edges);
        remainingEdges.ExceptWith(selectedEdges);

        // 随机选择一些剩余边添加到选中集合中，以增加迷宫的复杂度
        foreach (var edge in remainingEdges) {
            if (random.NextDouble() < 0.125) {
                selectedEdges.Add(edge);
            }
        }
    }

    /// <summary>
    /// 使用A*寻路算法为选中的边创建走廊和楼梯路径
    /// </summary>
    void PathfindHallways() {
        // 创建3D迷宫寻路器实例
        DungeonPathfinder3D aStar = new DungeonPathfinder3D(size);

        // 为每条选中的边创建路径
        foreach (var edge in selectedEdges) {
            // 获取边连接的两个房间
            var startRoom = (edge.U as Vertex<Room>).Item;
            var endRoom = (edge.V as Vertex<Room>).Item;

            // 计算两个房间的中心点位置
            var startPosf = startRoom.bounds.center;
            var endPosf = endRoom.bounds.center;
            var startPos = new Vector3Int((int)startPosf.x, (int)startPosf.y, (int)startPosf.z);
            var endPos = new Vector3Int((int)endPosf.x, (int)endPosf.y, (int)endPosf.z);

            // 使用3D A*算法查找路径
            var path = aStar.FindPath(startPos, endPos, (DungeonPathfinder3D.Node a, DungeonPathfinder3D.Node b) => {
                var pathCost = new DungeonPathfinder3D.PathCost();

                // 计算移动方向
                var delta = b.Position - a.Position;

                // 水平移动（同一层）
                if (delta.y == 0) {
                    // 启发式函数：到终点的欧几里得距离
                    pathCost.cost = Vector3Int.Distance(b.Position, endPos);    // 启发式函数

                    // 根据目标单元格类型设置不同的移动成本
                    if (grid[b.Position] == CellType.Stairs) {
                        return pathCost;  // 楼梯上不能继续移动
                    } else if (grid[b.Position] == CellType.Room) {
                        pathCost.cost += 5;  // 房间内移动代价较高
                    } else if (grid[b.Position] == CellType.None) {
                        pathCost.cost += 1;  // 空白区域移动代价较低
                    }

                    pathCost.traversable = true;
                } else {
                    // 处理垂直移动（楼梯）
                    // 检查当前位置是否允许建造楼梯
                    if ((grid[a.Position] != CellType.None && grid[a.Position] != CellType.Hallway)
                        || (grid[b.Position] != CellType.None && grid[b.Position] != CellType.Hallway)) return pathCost;

                    // 楼梯的基础代价较高加上启发式函数
                    pathCost.cost = 100 + Vector3Int.Distance(b.Position, endPos);    // 基础成本 + 启发式函数

                    // 计算移动方向
                    int xDir = Mathf.Clamp(delta.x, -1, 1);
                    int zDir = Mathf.Clamp(delta.z, -1, 1);
                    Vector3Int verticalOffset = new Vector3Int(0, delta.y, 0);
                    Vector3Int horizontalOffset = new Vector3Int(xDir, 0, zDir);

                    // 检查楼梯建造区域是否在边界内
                    if (!grid.InBounds(a.Position + verticalOffset)
                        || !grid.InBounds(a.Position + horizontalOffset)
                        || !grid.InBounds(a.Position + verticalOffset + horizontalOffset)) {
                        return pathCost;
                    }

                    // 检查楼梯建造区域是否为空
                    if (grid[a.Position + horizontalOffset] != CellType.None
                        || grid[a.Position + horizontalOffset * 2] != CellType.None
                        || grid[a.Position + verticalOffset + horizontalOffset] != CellType.None
                        || grid[a.Position + verticalOffset + horizontalOffset * 2] != CellType.None) {
                        return pathCost;
                    }

                    pathCost.traversable = true;
                    pathCost.isStairs = true;
                }

                return pathCost;
            });

            // 如果找到了有效路径，则更新网格并创建可视化对象
            if (path != null) {
                for (int i = 0; i < path.Count; i++) {
                    var current = path[i];

                    // 将空单元格标记为走廊
                    if (grid[current] == CellType.None) {
                        grid[current] = CellType.Hallway;
                    }

                    // 处理相邻节点之间的连接
                    if (i > 0) {
                        var prev = path[i - 1];

                        var delta = current - prev;

                        // 如果是垂直移动，创建楼梯结构
                        if (delta.y != 0) {
                            int xDir = Mathf.Clamp(delta.x, -1, 1);
                            int zDir = Mathf.Clamp(delta.z, -1, 1);
                            Vector3Int verticalOffset = new Vector3Int(0, delta.y, 0);
                            Vector3Int horizontalOffset = new Vector3Int(xDir, 0, zDir);
                            
                            // 标记楼梯单元格并创建可视化对象
                            grid[prev + horizontalOffset] = CellType.Stairs;
                            grid[prev + horizontalOffset * 2] = CellType.Stairs;
                            grid[prev + verticalOffset + horizontalOffset] = CellType.Stairs;
                            grid[prev + verticalOffset + horizontalOffset * 2] = CellType.Stairs;

                            // 可视化楼梯
                            PlaceStairs(prev + horizontalOffset);
                            PlaceStairs(prev + horizontalOffset * 2);
                            PlaceStairs(prev + verticalOffset + horizontalOffset);
                            PlaceStairs(prev + verticalOffset + horizontalOffset * 2);
                        }

                        // 在场景中绘制路径调试线
                        Debug.DrawLine(prev + new Vector3(0.5f, 0.5f, 0.5f), current + new Vector3(0.5f, 0.5f, 0.5f), Color.blue, 100, false);
                    }
                }

                // 为走廊路径创建可视化对象
                foreach (var pos in path) {
                    if (grid[pos] == CellType.Hallway) {
                        PlaceHallway(pos);
                    }
                }
            }
        }
    }

    /// <summary>
    /// 在指定位置创建立方体对象
    /// </summary>
    /// <param name="location">立方体的位置</param>
    /// <param name="size">立方体的尺寸</param>
    /// <param name="material">立方体使用的材质</param>
    void PlaceCube(Vector3Int location, Vector3Int size, Material material) {
        GameObject go = Instantiate(cubePrefab, location, Quaternion.identity);
        go.GetComponent<Transform>().localScale = size;
        go.GetComponent<MeshRenderer>().material = material;
    }

    /// <summary>
    /// 在指定位置创建房间可视化对象
    /// </summary>
    /// <param name="location">房间的位置</param>
    /// <param name="size">房间的尺寸</param>
    void PlaceRoom(Vector3Int location, Vector3Int size) {
        PlaceCube(location, size, redMaterial);
    }

    /// <summary>
    /// 在指定位置创建走廊可视化对象
    /// </summary>
    /// <param name="location">走廊单元格的位置</param>
    void PlaceHallway(Vector3Int location) {
        PlaceCube(location, new Vector3Int(1, 1, 1), blueMaterial);
    }

    /// <summary>
    /// 在指定位置创建楼梯可视化对象
    /// </summary>
    /// <param name="location">楼梯单元格的位置</param>
    void PlaceStairs(Vector3Int location) {
        PlaceCube(location, new Vector3Int(1, 1, 1), greenMaterial);
    }
}
