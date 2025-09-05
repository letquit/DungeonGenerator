using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = System.Random;
using Graphs;

/// <summary>
/// 2D地牢生成器，用于生成随机房间和连接它们的走廊。
/// </summary>
public class Generator2D : MonoBehaviour {
    /// <summary>
    /// 表示网格中每个单元格的类型。
    /// </summary>
    enum CellType {
        None,       // 空白区域
        Room,       // 房间区域
        Hallway     // 走廊区域
    }

    /// <summary>
    /// 表示一个房间，包含位置和大小信息。
    /// </summary>
    class Room {
        /// <summary>
        /// 房间的边界矩形。
        /// </summary>
        public RectInt bounds;

        /// <summary>
        /// 构造函数，初始化房间的位置和大小。
        /// </summary>
        /// <param name="location">房间的左下角坐标。</param>
        /// <param name="size">房间的尺寸。</param>
        public Room(Vector2Int location, Vector2Int size) {
            bounds = new RectInt(location, size);
        }

        /// <summary>
        /// 判断两个房间是否相交。
        /// </summary>
        /// <param name="a">第一个房间。</param>
        /// <param name="b">第二个房间。</param>
        /// <returns>如果两个房间相交则返回true，否则返回false。</returns>
        public static bool Intersect(Room a, Room b) {
            return !((a.bounds.position.x >= (b.bounds.position.x + b.bounds.size.x)) || ((a.bounds.position.x + a.bounds.size.x) <= b.bounds.position.x)
                || (a.bounds.position.y >= (b.bounds.position.y + b.bounds.size.y)) || ((a.bounds.position.y + a.bounds.size.y) <= b.bounds.position.y));
        }
    }

    /// <summary>
    /// 地牢的总尺寸。
    /// </summary>
    [SerializeField]
    Vector2Int size;

    /// <summary>
    /// 要生成的房间数量。
    /// </summary>
    [SerializeField]
    int roomCount;

    /// <summary>
    /// 每个房间的最大尺寸。
    /// </summary>
    [SerializeField]
    Vector2Int roomMaxSize;

    /// <summary>
    /// 用于实例化房间和走廊的立方体预制件。
    /// </summary>
    [SerializeField]
    GameObject cubePrefab;

    /// <summary>
    /// 房间的材质。
    /// </summary>
    [SerializeField]
    Material redMaterial;

    /// <summary>
    /// 走廊的材质。
    /// </summary>
    [SerializeField]
    Material blueMaterial;

    /// <summary>
    /// 随机数生成器。
    /// </summary>
    Random random;

    /// <summary>
    /// 存储地牢中每个单元格类型的二维网格。
    /// </summary>
    Grid2D<CellType> grid;

    /// <summary>
    /// 存储所有已生成的房间列表。
    /// </summary>
    List<Room> rooms;

    /// <summary>
    /// Delaunay三角剖分结果，用于连接房间。
    /// </summary>
    Delaunay2D delaunay;

    /// <summary>
    /// 选中的边集合，用于创建走廊。
    /// </summary>
    HashSet<Prim.Edge> selectedEdges;

    /// <summary>
    /// Unity生命周期函数，在对象启用时调用。
    /// </summary>
    void Start() {
        Generate();
    }

    /// <summary>
    /// 启动地牢生成流程。
    /// </summary>
    void Generate() {
        // random = new Random(0);  // 这里使用了固定种子 0
        
        random = new Random(System.DateTime.Now.Millisecond);  // 使用毫秒数作为种子
        
        grid = new Grid2D<CellType>(size, Vector2Int.zero);
        rooms = new List<Room>();

        PlaceRooms();           // 放置房间
        Triangulate();          // 对房间进行三角剖分
        CreateHallways();       // 创建走廊连接
        PathfindHallways();     // 使用寻路算法生成走廊路径
    }

    /// <summary>
    /// 在地图上随机放置房间，确保房间之间不重叠且在边界内。
    /// </summary>
    void PlaceRooms() {
        for (int i = 0; i < roomCount; i++) {
            // 随机生成房间位置
            Vector2Int location = new Vector2Int(
                random.Next(0, size.x),
                random.Next(0, size.y)
            );

            // 随机生成房间尺寸
            Vector2Int roomSize = new Vector2Int(
                random.Next(1, roomMaxSize.x + 1),
                random.Next(1, roomMaxSize.y + 1)
            );

            bool add = true;
            Room newRoom = new Room(location, roomSize);
            // 创建一个带缓冲区的房间用于碰撞检测
            Room buffer = new Room(location + new Vector2Int(-1, -1), roomSize + new Vector2Int(2, 2));

            // 检查新房间是否与现有房间重叠
            foreach (var room in rooms) {
                if (Room.Intersect(room, buffer)) {
                    add = false;
                    break;
                }
            }

            // 检查房间是否超出地图边界
            if (newRoom.bounds.xMin < 0 || newRoom.bounds.xMax >= size.x
                || newRoom.bounds.yMin < 0 || newRoom.bounds.yMax >= size.y) {
                add = false;
            }

            // 如果房间有效，则添加到地图中
            if (add) {
                rooms.Add(newRoom);
                PlaceRoom(newRoom.bounds.position, newRoom.bounds.size);

                foreach (var pos in newRoom.bounds.allPositionsWithin) {
                    grid[pos] = CellType.Room;
                }
            }
        }
    }

    /// <summary>
    /// 对所有房间的中心点进行Delaunay三角剖分，为后续走廊连接做准备。
    /// </summary>
    void Triangulate() {
        List<Vertex> vertices = new List<Vertex>();

        // 将每个房间的中心点作为顶点添加到列表中
        foreach (var room in rooms) {
            vertices.Add(new Vertex<Room>((Vector2)room.bounds.position + ((Vector2)room.bounds.size) / 2, room));
        }

        // 执行三角剖分
        delaunay = Delaunay2D.Triangulate(vertices);
    }

    /// <summary>
    /// 使用最小生成树算法选择房间之间的连接边，并随机添加一些额外边以增加连通性。
    /// </summary>
    void CreateHallways() {
        List<Prim.Edge> edges = new List<Prim.Edge>();

        // 将Delaunay三角剖分的结果转换为Prim算法可用的边格式
        foreach (var edge in delaunay.Edges) {
            edges.Add(new Prim.Edge(edge.U, edge.V));
        }

        // 使用Prim算法生成最小生成树
        List<Prim.Edge> mst = Prim.MinimumSpanningTree(edges, edges[0].U);
        
        // 将MST中的边加入选中边集合
        selectedEdges = new HashSet<Prim.Edge>(mst);
        
        // 计算剩余边（不在MST中的边）
        var remainingEdges = new HashSet<Prim.Edge>(edges);
        remainingEdges.ExceptWith(selectedEdges);

        // 以12.5%的概率添加额外边，增加连接的多样性
        foreach (var edge in remainingEdges) {
            if (random.NextDouble() < 0.125) {
                selectedEdges.Add(edge);
            }
        }
    }

    /// <summary>
    /// 使用A*寻路算法为选定的房间连接创建走廊路径。
    /// </summary>
    void PathfindHallways() {
        DungeonPathfinder2D aStar = new DungeonPathfinder2D(size);

        // 为每条选中的边创建走廊
        foreach (var edge in selectedEdges) {
            // 获取边连接的两个房间
            var startRoom = (edge.U as Vertex<Room>).Item;
            var endRoom = (edge.V as Vertex<Room>).Item;

            // 计算两个房间的中心点
            var startPosf = startRoom.bounds.center;
            var endPosf = endRoom.bounds.center;
            var startPos = new Vector2Int((int)startPosf.x, (int)startPosf.y);
            var endPos = new Vector2Int((int)endPosf.x, (int)endPosf.y);

            // 使用A*算法寻找路径
            var path = aStar.FindPath(startPos, endPos, (DungeonPathfinder2D.Node a, DungeonPathfinder2D.Node b) => {
                var pathCost = new DungeonPathfinder2D.PathCost();
                
                // 启发式函数：到终点的欧几里得距离
                pathCost.cost = Vector2Int.Distance(b.Position, endPos);    // 启发式函数

                // 根据单元格类型设置不同的移动代价
                if (grid[b.Position] == CellType.Room) {
                    pathCost.cost += 10;  // 房间内移动代价较高
                } else if (grid[b.Position] == CellType.None) {
                    pathCost.cost += 5;   // 空白区域移动代价中等
                } else if (grid[b.Position] == CellType.Hallway) {
                    pathCost.cost += 1;   // 走廊内移动代价较低
                }

                pathCost.traversable = true;  // 所有单元格都可通行

                return pathCost;
            });

            // 如果找到路径，则更新网格并放置走廊
            if (path != null) {
                for (int i = 0; i < path.Count; i++) {
                    var current = path[i];

                    // 将空白区域标记为走廊
                    if (grid[current] == CellType.None) {
                        grid[current] = CellType.Hallway;
                    }

                    if (i > 0) {
                        var prev = path[i - 1];
                        var delta = current - prev;
                        
                        // 这里可以用于处理方向变化等逻辑
                    }
                }

                // 可视化走廊
                foreach (var pos in path) {
                    if (grid[pos] == CellType.Hallway) {
                        PlaceHallway(pos);
                    }
                }
            }
        }
    }

    /// <summary>
    /// 在指定位置实例化一个立方体。
    /// </summary>
    /// <param name="location">立方体的位置。</param>
    /// <param name="size">立方体的尺寸。</param>
    /// <param name="material">立方体的材质。</param>
    void PlaceCube(Vector2Int location, Vector2Int size, Material material) {
        GameObject go = Instantiate(cubePrefab, new Vector3(location.x, 0, location.y), Quaternion.identity);
        go.GetComponent<Transform>().localScale = new Vector3(size.x, 1, size.y);
        go.GetComponent<MeshRenderer>().material = material;
    }

    /// <summary>
    /// 在指定位置放置一个房间。
    /// </summary>
    /// <param name="location">房间的位置。</param>
    /// <param name="size">房间的尺寸。</param>
    void PlaceRoom(Vector2Int location, Vector2Int size) {
        PlaceCube(location, size, redMaterial);
    }

    /// <summary>
    /// 在指定位置放置一个走廊单元格。
    /// </summary>
    /// <param name="location">走廊单元格的位置。</param>
    void PlaceHallway(Vector2Int location) {
        PlaceCube(location, new Vector2Int(1, 1), blueMaterial);
    }
}
