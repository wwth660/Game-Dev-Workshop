using System.Collections.Generic;
using UnityEngine;

// A dark-green squiggle that crawls through the maze. It moves cell-to-cell along
// the carved passages (so it never clips through walls) and trails body segments
// behind its head. Touching the car ends the run via MazeGenerator.HitBySnake().
public class Snake : MonoBehaviour
{
    private const int BodyCount = 6;
    private const int Gap = 6;      // trail frames between body segments
    private const float SnakeY = 0.5f;

    private MazeGenerator maze;
    private float speed = 3f;
    private float hitRadius = 1.0f;
    private System.Random rng;

    private Vector2Int startCell;
    private Vector2Int currentCell;
    private Vector2Int prevCell;
    private Vector3 targetPos;

    private Transform head;
    private readonly List<Transform> segments = new List<Transform>();
    private readonly List<Vector3> history = new List<Vector3>();

    public void Init(MazeGenerator maze, Vector2Int cell, float speed, Material material, int seed)
    {
        this.maze = maze;
        this.speed = speed;
        this.rng = new System.Random(seed);

        startCell = cell;
        currentCell = cell;
        prevCell = cell;

        Vector3 start = maze.CellToWorld(cell);
        start.y = SnakeY;
        targetPos = start;

        head = MakeSegment("Head", new Vector3(0.55f, 0.45f, 0.7f), material);
        head.position = start;
        for (int i = 0; i < BodyCount; i++)
        {
            float taper = 1f - i / (float)BodyCount;
            Transform seg = MakeSegment("Body" + i, Vector3.one * (0.45f * taper + 0.15f), material);
            seg.position = start;
            segments.Add(seg);
        }

        for (int i = 0; i < BodyCount * Gap + 1; i++)
            history.Add(start);

        PickNext();
    }

    // Send the snake back to where it spawned (used when the car is caught).
    public void ResetToStart()
    {
        currentCell = startCell;
        prevCell = startCell;

        Vector3 start = maze.CellToWorld(startCell);
        start.y = SnakeY;
        targetPos = start;

        if (head != null) head.position = start;
        foreach (Transform seg in segments)
            seg.position = start;

        history.Clear();
        for (int i = 0; i < BodyCount * Gap + 1; i++)
            history.Add(start);

        PickNext();
    }

    Transform MakeSegment(string name, Vector3 scale, Material material)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = name;
        Destroy(go.GetComponent<Collider>());
        go.transform.SetParent(transform, true);
        go.transform.localScale = scale;
        if (material != null)
            go.GetComponent<MeshRenderer>().material = material;
        return go.transform;
    }

    void PickNext()
    {
        List<Vector2Int> open = maze.OpenNeighbours(currentCell);
        if (open.Count == 0) return;

        // Prefer not to double back unless it's a dead end.
        var forward = open.FindAll(c => c != prevCell);
        var choices = forward.Count > 0 ? forward : open;

        Vector2Int next = choices[rng.Next(choices.Count)];
        prevCell = currentCell;
        currentCell = next;

        Vector3 p = maze.CellToWorld(next);
        p.y = SnakeY;
        targetPos = p;
    }

    void Update()
    {
        if (maze == null || head == null) return;

        head.position = Vector3.MoveTowards(head.position, targetPos, speed * Time.deltaTime);
        if ((head.position - targetPos).sqrMagnitude < 0.0004f)
            PickNext();

        // Record the head trail and lay the body out along it.
        history.Add(head.position);
        int cap = BodyCount * Gap + 1;
        while (history.Count > cap)
            history.RemoveAt(0);

        for (int i = 0; i < segments.Count; i++)
        {
            int idx = history.Count - 1 - (i + 1) * Gap;
            if (idx < 0) idx = 0;
            segments[i].position = history[idx];
        }

        CheckCarHit();
    }

    void CheckCarHit()
    {
        Transform car = maze.Car;
        if (car == null) return;

        if (WithinReach(head.position, car.position))
        {
            maze.HitBySnake();
            return;
        }
        for (int i = 0; i < segments.Count; i++)
        {
            if (WithinReach(segments[i].position, car.position))
            {
                maze.HitBySnake();
                return;
            }
        }
    }

    bool WithinReach(Vector3 a, Vector3 b)
    {
        float dx = a.x - b.x;
        float dz = a.z - b.z;
        return dx * dx + dz * dz < hitRadius * hitRadius;
    }
}
