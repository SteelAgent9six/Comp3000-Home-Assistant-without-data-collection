using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public class CheckpointSingle : MonoBehaviour
{
    private TrackCheckpoints trackCheckpoints;
    private MeshRenderer meshRenderer;
    private BoxCollider boxCollider;
    
    [SerializeField] private Material defaultMaterial;
    [SerializeField] private Material targetMaterial;
    [SerializeField] private float checkpointRadius = 2f;
    
    private void Start()
    {
        meshRenderer = GetComponent<MeshRenderer>();
        boxCollider = GetComponent<BoxCollider>();
        
        // Configure collider as trigger
        if (boxCollider != null)
        {
            boxCollider.isTrigger = true;
            // Scale collider to appropriate size
            boxCollider.size = new Vector3(checkpointRadius, checkpointRadius, checkpointRadius);
        }
        else
        {
            Debug.LogError($"Checkpoint {gameObject.name} needs a BoxCollider component!");
        }
        
        // Set up materials
        if (defaultMaterial == null)
        {
            defaultMaterial = new Material(Shader.Find("Standard"));
            defaultMaterial.color = Color.green;
        }
        
        if (targetMaterial == null)
        {
            targetMaterial = new Material(Shader.Find("Standard"));
            targetMaterial.color = Color.red;
            targetMaterial.EnableKeyword("_EMISSION");
            targetMaterial.SetColor("_EmissionColor", Color.red * 0.5f);
        }
        
        if (meshRenderer != null)
        {
            meshRenderer.material = defaultMaterial;
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        // Check for car by component
        RaceCar raceCar = other.GetComponent<RaceCar>();
        if (raceCar != null)
        {
            trackCheckpoints.ChaserThroughCheckpoint(this, other.transform);
        }
    }

    public void SetTrackCheckpoints(TrackCheckpoints trackCheckpoints)
    {
        this.trackCheckpoints = trackCheckpoints;
    }
    
    public void SetAsTarget()
    {
        if (meshRenderer != null && targetMaterial != null)
        {
            meshRenderer.material = targetMaterial;
        }
    }
    
    public void SetAsNotTarget()
    {
        if (meshRenderer != null && defaultMaterial != null)
        {
            meshRenderer.material = defaultMaterial;
        }
    }
    
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, checkpointRadius);
    }
}