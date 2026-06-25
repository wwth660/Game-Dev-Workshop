using System.Collections.Generic;
using UnityEngine;

// Builds a guaranteed-solvable maze at startup using the recursive backtracker
// algorithm. The result is a "perfect" maze: exactly one path between any two
// cells, with plenty of dead ends. Change columns/rows to scale it.
public class MazeGenerator : MonoBehaviour
{
    [Header("Maze size")]
    public int columns = 8;
    public int rows = 8;
    public float cellSize = 4f;

    [Header("Walls")]
    public float wallThickness = 0.5f;
    public float wallHeight = 2f;
    public Material wallMaterial;

    [Header("Generation")]
    public bool useFixedSeed = true;
    public int seed = 12345;

    [Header("Goal")]
    public Material goalMaterial;

    void Start()
    {
        Generate();
    }

    public void Generate()
    {
        var rng = useFixedSeed ? new System.Random(seed) : new System.Random();

        // Wall presence. vWalls[x, z] is the vertical wall on the west edge of
        // cell (x, z); hWalls[x, z] is the horizontal wall on its south edge.
        // The extra index (columns / rows) covers the far boundary edges.
        bool[,] vWalls = new bool[columns + 1, rows];
        bool[,] hWalls = new bool[columns, rows + 1];
        for (int x = 0; x <= columns; x++)
            for (int z = 0; z < rows; z++)
                vWalls[x, z] = true;
        for (int x = 0; x < columns; x++)
            for (int z = 0; z <= rows; z++)
                hWalls[x, z] = true;

        // Recursive backtracker: carve passages between cells.
        bool[,] visited = new bool[columns, rows];
        var stack = new Stack<Vector2Int>();
        visited[0, 0] = true;
        stack.Push(new Vector2Int(0, 0));

        while (stack.Count > 0)
        {
            Vector2Int current = stack.Peek();
            var neighbours = new List<Vector2Int>();
            if (current.x + 1 < columns && !visited[current.x + 1, current.y]) neighbours.Add(new Vector2Int(current.x + 1, current.y));
            if (current.x - 1 >= 0 && !visited[current.x - 1, current.y]) neighbours.Add(new Vector2Int(current.x - 1, current.y));
            if (current.y + 1 < rows && !visited[current.x, current.y + 1]) neighbours.Add(new Vector2Int(current.x, current.y + 1));
            if (current.y - 1 >= 0 && !visited[current.x, current.y - 1]) neighbours.Add(new Vector2Int(current.x, current.y - 1));

            if (neighbours.Count == 0)
            {
                stack.Pop();
                continue;
            }

            Vector2Int next = neighbours[rng.Next(neighbours.Count)];
            if (next.x == current.x + 1) vWalls[current.x + 1, current.y] = false;     // east
            else if (next.x == current.x - 1) vWalls[current.x, current.y] = false;     // west
            else if (next.y == current.y + 1) hWalls[current.x, current.y + 1] = false; // north
            else if (next.y == current.y - 1) hWalls[current.x, current.y] = false;     // south

            visited[next.x, next.y] = true;
            stack.Push(next);
        }

        // Build geometry, centred on this object's origin.
        float originX = -columns * cellSize / 2f;
        float originZ = -rows * cellSize / 2f;

        Transform root = new GameObject("Maze Walls").transform;
        root.SetParent(transform, false);

        for (int x = 0; x <= columns; x++)
            for (int z = 0; z < rows; z++)
                if (vWalls[x, z])
                    CreateWall(root,
                        new Vector3(originX + x * cellSize, wallHeight / 2f, originZ + (z + 0.5f) * cellSize),
                        new Vector3(wallThickness, wallHeight, cellSize + wallThickness),
                        $"V_{x}_{z}");

        for (int x = 0; x < columns; x++)
            for (int z = 0; z <= rows; z++)
                if (hWalls[x, z])
                    CreateWall(root,
                        new Vector3(originX + (x + 0.5f) * cellSize, wallHeight / 2f, originZ + z * cellSize),
                        new Vector3(cellSize + wallThickness, wallHeight, wallThickness),
                        $"H_{x}_{z}");

        // Drop the car at the start cell (0, 0) and clear any momentum.
        var car = FindFirstObjectByType<CarController>();
        if (car != null)
        {
            Vector3 start = CellCenter(0, 0, originX, originZ);
            car.transform.position = new Vector3(start.x, car.transform.position.y, start.z);
            car.transform.rotation = Quaternion.identity;
            var rb = car.GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
            }
        }

        // Mark the goal at the far corner cell.
        Vector3 goalPos = CellCenter(columns - 1, rows - 1, originX, originZ);
        var goal = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        goal.name = "Goal";
        goal.transform.SetParent(transform, false);
        goal.transform.position = new Vector3(goalPos.x, 0.1f, goalPos.z);
        goal.transform.localScale = new Vector3(cellSize * 0.4f, 0.1f, cellSize * 0.4f);
        Destroy(goal.GetComponent<Collider>());
        if (goalMaterial != null)
            goal.GetComponent<MeshRenderer>().material = goalMaterial;
    }

    Vector3 CellCenter(int x, int z, float originX, float originZ)
    {
        return new Vector3(originX + (x + 0.5f) * cellSize, 0f, originZ + (z + 0.5f) * cellSize);
    }

    void CreateWall(Transform parent, Vector3 position, Vector3 scale, string name)
    {
        var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
        wall.name = name;
        wall.transform.SetParent(parent, false);
        wall.transform.position = position;
        wall.transform.localScale = scale;
        if (wallMaterial != null)
            wall.GetComponent<MeshRenderer>().material = wallMaterial;
    }
}
