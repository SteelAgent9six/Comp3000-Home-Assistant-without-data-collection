using System;
using System.Collections.Generic;
using UnityEngine;

public class TrackCheckpoints : MonoBehaviour
{
    public class CheckpointEventArgs : EventArgs
    {
        public Transform carTransform;
        public CheckpointSingle checkpointSingle;
        public int checkpointIndex;
    }

    public event EventHandler<CheckpointEventArgs> OnCorrectCheckpointPassed;
    public event EventHandler<CheckpointEventArgs> OnWrongCheckpointPassed;

    private List<CheckpointSingle> checkpointsList;
    private int nextCheckpointIndex;
    private Dictionary<CheckpointSingle, int> checkpointIndices;
    
    [SerializeField] private bool visualizeCheckpoints = true;
    [SerializeField] private Color checkpointColor = Color.green;
    [SerializeField] private Color targetCheckpointColor = Color.red;

    private void Awake()
    {
        InitializeCheckpoints();
    }
    
    private void InitializeCheckpoints()
    {
        checkpointsList = new List<CheckpointSingle>();
        checkpointIndices = new Dictionary<CheckpointSingle, int>();
        
        // Find checkpoints in children
        foreach (Transform child in transform)
        {
            var checkpointSingle = child.GetComponent<CheckpointSingle>();
            if (checkpointSingle != null)
            {
                checkpointSingle.SetTrackCheckpoints(this);
                checkpointsList.Add(checkpointSingle);
                checkpointIndices[checkpointSingle] = checkpointsList.Count - 1;
            }
        }
        
        if (checkpointsList.Count == 0)
        {
            Debug.LogError("No checkpoints found! Please add CheckpointSingle components to child objects of TrackCheckpoints.");
        }
        else
        {
            Debug.Log($"Initialized {checkpointsList.Count} checkpoints");
            nextCheckpointIndex = 0;
            
            if (visualizeCheckpoints)
            {
                UpdateCheckpointVisuals();
            }
        }
    }

    public void ChaserThroughCheckpoint(CheckpointSingle checkpointSingle, Transform carTransform)
    {
        if (checkpointsList.Count == 0)
        {
            Debug.LogError("No checkpoints initialized!");
            return;
        }
        
        int passedIndex = GetCheckpointIndex(checkpointSingle);
        
        if (nextCheckpointIndex == passedIndex)
        {
            // Correct checkpoint passed
            nextCheckpointIndex = (nextCheckpointIndex + 1) % checkpointsList.Count;
            
            if (visualizeCheckpoints)
            {
                UpdateCheckpointVisuals();
            }
            
            OnCorrectCheckpointPassed?.Invoke(
                this,
                new CheckpointEventArgs 
                { 
                    carTransform = carTransform,
                    checkpointSingle = checkpointSingle,
                    checkpointIndex = passedIndex
                }
            );
        }
        else
        {
            // Wrong checkpoint passed
            OnWrongCheckpointPassed?.Invoke(
                this,
                new CheckpointEventArgs 
                { 
                    carTransform = carTransform,
                    checkpointSingle = checkpointSingle,
                    checkpointIndex = passedIndex
                }
            );
        }
    }

    private void UpdateCheckpointVisuals()
    {
        for (int i = 0; i < checkpointsList.Count; i++)
        {
            if (i == nextCheckpointIndex)
            {
                checkpointsList[i].SetAsTarget();
            }
            else
            {
                checkpointsList[i].SetAsNotTarget();
            }
        }
    }

    public void ResetCheckpoints()
    {
        nextCheckpointIndex = 0;
        
        if (visualizeCheckpoints)
        {
            UpdateCheckpointVisuals();
        }
        
        Debug.Log("Checkpoints reset to start");
    }
    
    public Transform GetNextCheckpoint(Transform carTransform)
    {
        if (checkpointsList == null || checkpointsList.Count == 0)
            return null;
            
        return checkpointsList[nextCheckpointIndex].transform;
    }
    
    public int GetCheckpointIndex(CheckpointSingle checkpoint)
    {
        if (checkpointIndices.TryGetValue(checkpoint, out int index))
        {
            return index;
        }
        return -1;
    }
    
    public float GetProgressThroughLap(Transform carTransform)
    {
        if (checkpointsList.Count == 0)
            return 0f;
            
        return (float)nextCheckpointIndex / checkpointsList.Count;
    }
    
    public Vector3 GetTrackDirection()
    {
        if (checkpointsList.Count < 2)
            return Vector3.forward;
            
        int nextIndex = (nextCheckpointIndex + 1) % checkpointsList.Count;
        Vector3 direction = checkpointsList[nextIndex].transform.position - checkpointsList[nextCheckpointIndex].transform.position;
        return direction.normalized;
    }
    
    public int GetTotalCheckpoints()
    {
        return checkpointsList.Count;
    }
    
    private void OnDrawGizmos()
    {
        if (!visualizeCheckpoints || checkpointsList == null)
            return;
            
        // Draw checkpoint connections
        for (int i = 0; i < checkpointsList.Count; i++)
        {
            if (checkpointsList[i] != null)
            {
                // Draw sphere at checkpoint
                Gizmos.color = (i == nextCheckpointIndex) ? targetCheckpointColor : checkpointColor;
                Gizmos.DrawWireSphere(checkpointsList[i].transform.position, 0.8f);
                
                // Draw line to next checkpoint
                int nextIndex = (i + 1) % checkpointsList.Count;
                if (checkpointsList[nextIndex] != null)
                {
                    Gizmos.color = Color.yellow;
                    Gizmos.DrawLine(checkpointsList[i].transform.position, checkpointsList[nextIndex].transform.position);
                }
            }
        }
    }
}