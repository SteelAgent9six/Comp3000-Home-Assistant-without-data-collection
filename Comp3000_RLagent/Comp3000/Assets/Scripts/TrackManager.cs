using UnityEngine;

public class TrackManager : MonoBehaviour
{
    public Transform[] checkpoints;

    public Transform GetCheckpoint(int index)
    {
        if (checkpoints == null || checkpoints.Length == 0)
        {
            Debug.LogError("TrackManager: No checkpoints assigned.");
            return null;
        }

        return checkpoints[index % checkpoints.Length];
    }

    public int TotalCheckpoints()
    {
        return checkpoints != null ? checkpoints.Length : 0;
    }
}
