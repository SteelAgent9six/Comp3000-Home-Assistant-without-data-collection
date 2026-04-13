using UnityEngine;
using Unity.MLAgents;
using Unity.MLAgents.Sensors;
using Unity.MLAgents.Actuators;
using System.Collections.Generic;

public class MazeExplorer : Agent
{
    [Header("Movement")]
    [SerializeField] private float moveSpeed = 3f;
    [SerializeField] private float turnSpeed = 120f;

    [Header("Raycast Settings")]
    [SerializeField] private float rayLength = 10f;
    [SerializeField] private LayerMask wallMask;
    [SerializeField] private int rayCount = 12;

    [Header("Rewards")]
    [SerializeField] private float timePenalty       = -0.0005f;
    [SerializeField] private float wallPenalty       = -0.05f;
    [SerializeField] private float exitReward        = 5f;
    [SerializeField] private float visitReward       = 0.02f;   // per new cell visited
    [SerializeField] private float revisitPenalty    = -0.001f; // per already-seen cell

    [Header("Exit")]
    [SerializeField] private Transform exitTransform; // assign the red dot object

    [Header("Grid Tracking")]
    [SerializeField] private float cellSize = 1.5f;  // tune to maze corridor width

    private Rigidbody rb;
    private Vector3 spawnPosition;
    private Quaternion spawnRotation;

    // Tracks which grid cells have been visited this episode
    private HashSet<Vector2Int> visitedCells = new HashSet<Vector2Int>();

    // ── Total observations ──────────────────────────────────────────────────
    // Speed (1) + angular vel (1) + dir to exit (3) + exit dist (1)
    // + exit dot forward (1) + exit dot right (1) + rays (12*2=24) = 32
    // Set Space Size = 32 in Behavior Parameters
    // ────────────────────────────────────────────────────────────────────────

    public override void Initialize()
    {
        rb            = GetComponent<Rigidbody>();
        spawnPosition = transform.position;
        spawnRotation = transform.rotation;
    }

    public override void OnEpisodeBegin()
    {
        transform.position = spawnPosition;
        transform.rotation = spawnRotation;

        rb.linearVelocity  = Vector3.zero;
        rb.angularVelocity = Vector3.zero;

        visitedCells.Clear();
        MarkCurrentCell(); // count spawn cell as visited
    }

    public override void CollectObservations(VectorSensor sensor)
    {
        // Speed & rotation (2)
        sensor.AddObservation(Mathf.Clamp01(rb.linearVelocity.magnitude / moveSpeed));
        sensor.AddObservation(rb.angularVelocity.y / 8f);

        // Direction to exit (6)
        if (exitTransform != null)
        {
            Vector3 dir     = exitTransform.position - transform.position;
            Vector3 dirNorm = dir.normalized;

            sensor.AddObservation(dirNorm);
            sensor.AddObservation(Mathf.Clamp01(dir.magnitude / 50f));
            sensor.AddObservation(Vector3.Dot(transform.forward, dirNorm));
            sensor.AddObservation(Vector3.Dot(transform.right,   dirNorm));
        }
        else
        {
            sensor.AddObservation(Vector3.zero);
            sensor.AddObservation(1f);
            sensor.AddObservation(0f);
            sensor.AddObservation(0f);
        }

        // 360° wall rays (24)
        AddRays(sensor);
    }

    private void AddRays(VectorSensor sensor)
    {
        Vector3 origin = transform.position + Vector3.up * 0.3f;
        for (int i = 0; i < rayCount; i++)
        {
            float   angle = (360f / rayCount) * i;
            Vector3 dir   = Quaternion.Euler(0, angle, 0) * transform.forward;

            if (Physics.Raycast(origin, dir, out RaycastHit hit, rayLength, wallMask))
            {
                sensor.AddObservation(hit.distance / rayLength);
                sensor.AddObservation(1f); // wall hit
            }
            else
            {
                sensor.AddObservation(1f);
                sensor.AddObservation(0f); // no wall
            }
        }
    }

    // Discrete branch 0 (throttle): 0 = coast, 1 = forward, 2 = reverse
    // Discrete branch 1 (steer):    0 = straight, 1 = left, 2 = right
    // Branch 0 size = 3, Branch 1 size = 3
    public override void OnActionReceived(ActionBuffers actions)
    {
        int throttle = actions.DiscreteActions[0];
        int steer    = actions.DiscreteActions[1];

        float turnDir     = steer    switch { 1 => -1f, 2 => 1f, _ => 0f };
        float throttleDir = throttle switch { 1 =>  1f, 2 => -0.5f, _ => 0f };

        transform.Rotate(0f, turnDir * turnSpeed * Time.fixedDeltaTime, 0f);

        Vector3 move = transform.forward * throttleDir * moveSpeed;
        rb.linearVelocity = new Vector3(move.x, rb.linearVelocity.y, move.z);

        // Cell visit reward
        if (MarkCurrentCell())
            AddReward(visitReward);    // new cell
        else
            AddReward(revisitPenalty); // seen before

        AddReward(timePenalty);
    }

    // Returns true if this is a newly visited cell
    private bool MarkCurrentCell()
    {
        Vector2Int cell = WorldToCell(transform.position);
        return visitedCells.Add(cell); // HashSet.Add returns false if already present
    }

    private Vector2Int WorldToCell(Vector3 pos)
    {
        return new Vector2Int(
            Mathf.FloorToInt(pos.x / cellSize),
            Mathf.FloorToInt(pos.z / cellSize)
        );
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Exit"))
        {
            AddReward(exitReward);
            EndEpisode();
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject.CompareTag("Wall"))
            AddReward(wallPenalty);
    }
}