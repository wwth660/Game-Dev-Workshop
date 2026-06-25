using System.Collections.Generic;
using UnityEngine;

// Builds a guaranteed-solvable maze at startup using the recursive backtracker
// algorithm. The result is a "perfect" maze: exactly one path between any two
// cells, with plenty of dead ends. Change columns/rows to scale it. Also spawns
// roaming snakes and owns the win/lose/reset game state.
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
    public int extraRoutes = 12; // extra interior walls removed to create loops

    [Header("Goal")]
    public Material goalMaterial;

    [Header("Snakes")]
    public int snakeCount = 3;
    public float snakeSpeed = 3f;
    public Material snakeMaterial;

    [Header("View (resized to fit the maze)")]
    public Camera viewCamera;
    public Transform floor;

    // Maze state, kept after generation so snakes can navigate it.
    private bool[,] vWalls; // vWalls[x, z]: wall on the west edge of cell (x, z)
    private bool[,] hWalls; // hWalls[x, z]: wall on the south edge of cell (x, z)
    private float originX;
    private float originZ;

    // Game state.
    private readonly List<Snake> snakes = new List<Snake>();
    private CarController car;
    private Vector3 carStart;
    private bool gameOver;
    private float gameOverShownAt;
    private float safeUntil; // brief grace period after a reset
    private int level = 1;
    private bool showLevelMessage;
    private float levelMessageAt;

    public Transform Car => car != null ? car.transform : null;

    void Start()
    {
        Generate();
    }

    public void Generate()
    {
        // Clear walls, goal and snakes from any previous generation.
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            GameObject child = transform.GetChild(i).gameObject;
            child.SetActive(false);
            Destroy(child);
        }
        snakes.Clear();

        var rng = useFixedSeed ? new System.Random(seed) : new System.Random();

        // All walls present to begin with; the far index covers the boundary.
        vWalls = new bool[columns + 1, rows];
        hWalls = new bool[columns, rows + 1];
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

        // Braid the maze: remove some extra interior walls so there is more than
        // one route between cells (loops), which stops snakes from trapping the
        // player in a dead end.
        int removed = 0;
        int attempts = 0;
        while (removed < extraRoutes && attempts < extraRoutes * 20)
        {
            attempts++;
            if (rng.Next(2) == 0)
            {
                int x = 1 + rng.Next(columns - 1); // interior vertical walls only
                int z = rng.Next(rows);
                if (vWalls[x, z]) { vWalls[x, z] = false; removed++; }
            }
            else
            {
                int x = rng.Next(columns);
                int z = 1 + rng.Next(rows - 1); // interior horizontal walls only
                if (hWalls[x, z]) { hWalls[x, z] = false; removed++; }
            }
        }

        // Build geometry, centred on this object's origin.
        originX = -columns * cellSize / 2f;
        originZ = -rows * cellSize / 2f;

        // Resize the camera and floor so the (possibly larger) maze stays in view.
        // Fall back to finding them at runtime if the inspector references are unset.
        if (viewCamera == null) viewCamera = Camera.main;
        if (floor == null)
        {
            GameObject plane = GameObject.Find("Plane");
            if (plane != null) floor = plane.transform;
        }

        float span = Mathf.Max(columns, rows) * cellSize;
        if (viewCamera != null)
        {
            viewCamera.orthographic = true;
            viewCamera.orthographicSize = span * 0.5f + cellSize;
        }
        if (floor != null)
        {
            // Cover the whole visible area, not just the maze: on a widescreen the
            // camera shows more horizontally than the maze is wide.
            float halfHeight = viewCamera != null ? viewCamera.orthographicSize : span * 0.5f + cellSize;
            float aspect = viewCamera != null && viewCamera.aspect > 0f ? viewCamera.aspect : 1.78f;
            float halfExtent = Mathf.Max(halfHeight, halfHeight * aspect) + cellSize;
            float floorScale = halfExtent * 2f / 10f; // Unity's plane is 10 units wide
            floor.localScale = new Vector3(floorScale, 1f, floorScale);
        }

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

        // Drop the car at the start cell (0, 0) and remember it for resets.
        car = FindFirstObjectByType<CarController>();
        if (car != null)
        {
            Vector3 start = CellToWorld(new Vector2Int(0, 0));
            carStart = new Vector3(start.x, car.transform.position.y, start.z);
            car.transform.position = carStart;
            car.transform.rotation = Quaternion.identity;
            ResetCarBody();
        }

        // Mark the goal at the far corner cell.
        Vector3 goalPos = CellToWorld(new Vector2Int(columns - 1, rows - 1));
        var goal = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        goal.name = "Goal";
        goal.transform.SetParent(transform, false);
        goal.transform.position = new Vector3(goalPos.x, 0.1f, goalPos.z);
        goal.transform.localScale = new Vector3(cellSize * 0.4f, 0.1f, cellSize * 0.4f);
        Destroy(goal.GetComponent<Collider>());
        var trigger = goal.AddComponent<GoalTrigger>();
        trigger.reachRadius = cellSize * 0.45f;
        trigger.maze = this;
        if (goalMaterial != null)
            goal.GetComponent<MeshRenderer>().material = goalMaterial;

        SpawnSnakes(rng);
    }

    void SpawnSnakes(System.Random rng)
    {
        Material mat = snakeMaterial;
        if (mat == null)
        {
            mat = new Material(Shader.Find("Standard"));
            mat.color = new Color(0.04f, 0.25f, 0.08f);
        }

        var start = new Vector2Int(0, 0);
        var end = new Vector2Int(columns - 1, rows - 1);

        snakes.Clear();
        for (int i = 0; i < snakeCount; i++)
        {
            // Pick a random cell that isn't the start or the goal.
            Vector2Int cell;
            int guard = 0;
            do
            {
                cell = new Vector2Int(rng.Next(columns), rng.Next(rows));
                guard++;
            } while ((cell == start || cell == end) && guard < 50);

            var go = new GameObject($"Snake {i + 1}");
            go.transform.SetParent(transform, false);
            var snake = go.AddComponent<Snake>();
            snake.Init(this, cell, snakeSpeed, mat, rng.Next());
            snakes.Add(snake);
        }
    }

    // World-space centre of a cell.
    public Vector3 CellToWorld(Vector2Int cell)
    {
        return transform.TransformPoint(new Vector3(
            originX + (cell.x + 0.5f) * cellSize,
            0f,
            originZ + (cell.y + 0.5f) * cellSize));
    }

    // Neighbouring cells reachable from this one (no wall between them).
    public List<Vector2Int> OpenNeighbours(Vector2Int cell)
    {
        var list = new List<Vector2Int>();
        if (cell.x + 1 < columns && !vWalls[cell.x + 1, cell.y]) list.Add(new Vector2Int(cell.x + 1, cell.y));
        if (cell.x - 1 >= 0 && !vWalls[cell.x, cell.y]) list.Add(new Vector2Int(cell.x - 1, cell.y));
        if (cell.y + 1 < rows && !hWalls[cell.x, cell.y + 1]) list.Add(new Vector2Int(cell.x, cell.y + 1));
        if (cell.y - 1 >= 0 && !hWalls[cell.x, cell.y]) list.Add(new Vector2Int(cell.x, cell.y - 1));
        return list;
    }

    // Called by a snake when it touches the car: show "Game Over" and send the
    // car back to the very start of the maze.
    public void HitBySnake()
    {
        if (car == null || Time.time < safeUntil) return;

        gameOver = true;
        gameOverShownAt = Time.time;
        safeUntil = Time.time + 1.5f;

        car.transform.position = carStart;
        car.transform.rotation = Quaternion.identity;
        ResetCarBody();

        foreach (Snake snake in snakes)
            snake.ResetToStart();
    }

    void ResetCarBody()
    {
        if (car == null) return;
        var rb = car.GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }
    }

    // Completing the maze: teleport back to start, grow the maze and add another
    // snake. Generate() rebuilds everything and repositions the car at the start.
    public void NextLevel()
    {
        level++;
        columns = Mathf.Min(columns + 2, 30);
        rows = Mathf.Min(rows + 2, 30);
        snakeCount += 1;
        snakeSpeed += 0.3f;
        seed += 1; // a fresh layout each level

        showLevelMessage = true;
        levelMessageAt = Time.time;

        Generate();
    }

    void OnGUI()
    {
        if (gameOver && Time.time - gameOverShownAt <= 2f)
            DrawCentered("Game Over", Color.red);
        else if (showLevelMessage && Time.time - levelMessageAt <= 2f)
            DrawCentered("Congratulations! Level " + level, Color.yellow);
    }

    void DrawCentered(string text, Color color)
    {
        var style = new GUIStyle(GUI.skin.label)
        {
            fontSize = 48,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter
        };
        style.normal.textColor = color;
        GUI.Label(new Rect(0, 0, Screen.width, Screen.height), text, style);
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
