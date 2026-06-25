using UnityEngine;

// Watches the car's position and tells the maze to advance to the next level once
// the car reaches the goal cell. Uses a flat distance check (X/Z only) so it does
// not depend on collider heights. The "level complete" message is drawn by
// MazeGenerator, since this goal object is destroyed when the maze regenerates.
public class GoalTrigger : MonoBehaviour
{
    public float reachRadius = 1.8f;
    public MazeGenerator maze;

    private Transform car;
    private bool reached;

    void Start()
    {
        var controller = FindFirstObjectByType<CarController>();
        if (controller != null)
            car = controller.transform;
    }

    void Update()
    {
        if (reached || car == null) return;

        float dx = transform.position.x - car.position.x;
        float dz = transform.position.z - car.position.z;
        if (dx * dx + dz * dz <= reachRadius * reachRadius)
        {
            reached = true;
            if (maze != null)
                maze.NextLevel();
        }
    }
}
