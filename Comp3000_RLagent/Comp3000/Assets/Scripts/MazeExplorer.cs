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
    [SerializeField] private float timePenalty    = -0.0005f;
    [SerializeField] private float wallPenalty    = -0.05f;
    [SerializeField] private float exitReward     = 5f;
    [SerializeField] private float visitReward    = 0.02f;
    [SerializeField] private float revisitPenalty = -0.005f;

    [Header("Exit")]
    [SerializeField] private Transform exitTransform;

    [Header("Grid Tracking")]
    [SerializeField] private float cellSize = 1.5f;

    private Rigidbody rb;
    private Vector3 spawnPosition;
    private Quaternion spawnRotation;
    private HashSet<Vector2Int> visitedCells = new HashSet<Vector2Int>();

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
        MarkCurrentCell();
    }
    
//Observations:
    public override void CollectObservations(VectorSensor sensor)
    {
        sensor.AddObservation(Mathf.Clamp01(rb.linearVelocity.magnitude / moveSpeed));
        sensor.AddObservation(rb.angularVelocity.y / 8f);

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
                sensor.AddObservation(1f);
            }
            else
            {
                sensor.AddObservation(1f);
                sensor.AddObservation(0f);
            }
        }
    }

//Actions:
    public override void OnActionReceived(ActionBuffers actions)
    {
        int throttle = actions.DiscreteActions[0];
        int steer    = actions.DiscreteActions[1];

        float turnDir     = steer    switch { 1 => -1f, 2 => 1f, _ => 0f };
        float throttleDir = throttle switch { 1 =>  1f, 2 => -0.5f, _ => 0f };

        transform.Rotate(0f, turnDir * turnSpeed * Time.fixedDeltaTime, 0f);

        Vector3 move = transform.forward * throttleDir * moveSpeed;
        rb.linearVelocity = new Vector3(move.x, rb.linearVelocity.y, move.z);

        if (MarkCurrentCell())
            AddReward(visitReward);
        else
            AddReward(revisitPenalty);

        AddReward(timePenalty);
    }

//Cell Tracking:
    private bool MarkCurrentCell()
    {
        Vector2Int cell = WorldToCell(transform.position);
        return visitedCells.Add(cell);
    }

    private Vector2Int WorldToCell(Vector3 pos)
    {
        return new Vector2Int(
            Mathf.FloorToInt(pos.x / cellSize),
            Mathf.FloorToInt(pos.z / cellSize)
        );
    }

//Collisions:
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