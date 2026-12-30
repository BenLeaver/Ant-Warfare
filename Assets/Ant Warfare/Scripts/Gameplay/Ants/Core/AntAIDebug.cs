using UnityEngine;

/// <summary>
/// Provides visual debugging for an ant's AI logic in scene view.
/// Draws gizmos representing the ant's local and ultimate targets,
/// the NavMesh path toward the local target, and the current AI state.
/// 
/// Yellow = Local Target
/// Cyan = Ultimate Target
/// Green = A* path segments
/// Magenta = Individual path waypoints
/// Red = current waypoint
/// </summary>
[RequireComponent(typeof(UnitMovement))]
public class AntAIDebug : MonoBehaviour
{
    public AntContext context;
    public AntStateManager manager;

    [Header("Debug Visualisation")]
    [SerializeField] private bool showTargets = true;
    [SerializeField] private bool showPath = true;
    [SerializeField] private bool showWaypoints = true;
    [SerializeField] private bool showState = true;

    [Header("Colours")]
    public Color localColor = Color.yellow;
    public Color ultimateColor = Color.cyan;

    private UnitMovement movement;

    private void Awake()
    {
        movement = GetComponent<UnitMovement>();
    }

    private void OnDrawGizmos()
    {
        if (!Application.isPlaying)
            return;

        if (context == null || context.World == null)
            return;

        if (movement == null)
            movement = GetComponent<UnitMovement>();

        Vector3 pos = context.World.Position;

        DrawTargets(pos);
        DrawPath();
        DrawState(pos);
    }

    private void DrawTargets(Vector3 pos)
    {
        if (!showTargets)
            return;

        // Local target
        Gizmos.color = localColor;

        Gizmos.DrawLine(pos, context.LocalTarget);
        Gizmos.DrawSphere(context.LocalTarget, 0.1f);

        // Ultimate target
        Gizmos.color = ultimateColor;

        Gizmos.DrawLine(pos, context.UltimateTarget);
        Gizmos.DrawSphere(context.UltimateTarget, 0.1f);
    }

    private void DrawPath()
    {
        if (movement == null || !showPath)
            return;

        var path = movement.CurrentPath;

        if (path == null || path.Count == 0)
            return;

        // Draw A* path
        Gizmos.color = Color.green;

        for (int i = 0; i < path.Count - 1; i++)
        {
            Gizmos.DrawLine(
                path[i],
                path[i + 1]
            );
        }

        if (!showWaypoints)
            return;

        // Draw waypoints
        Gizmos.color = Color.magenta;

        foreach (Vector2 waypoint in path)
        {
            Gizmos.DrawSphere(
                waypoint,
                0.15f
            );
        }

        // Highlight current waypoint
        int index = movement.CurrentWaypointIndex;

        if (index >= 0 && index < path.Count)
        {
            Gizmos.color = Color.red;

            Gizmos.DrawLine(
                transform.position,
                path[index]
            );

            Gizmos.DrawSphere(
                path[index],
                0.25f
            );
        }
    }

    private void DrawState(Vector3 pos)
    {
#if UNITY_EDITOR
        if (!showState || manager == null)
            return;

        UnityEditor.Handles.Label(
            pos + Vector3.up * 0.5f,
            $"State: {manager.CurrentStateType}"
        );
#endif
    }
}
