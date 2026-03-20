using UnityEngine;

public class GUI_Agents : MonoBehaviour
{
    [SerializeField] private Chaser_Agent _chaserAgent;
    [SerializeField] private Runner_Agent _runnerAgent;

    private GUIStyle _defaultStyle = new GUIStyle();
    private GUIStyle _chaserPosStyle = new GUIStyle();
    private GUIStyle _chaserNegStyle = new GUIStyle();
    private GUIStyle _runnerPosStyle = new GUIStyle();
    private GUIStyle _runnerNegStyle = new GUIStyle();

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        _defaultStyle.fontSize = 20;
        _chaserPosStyle.fontSize = 20;
        _chaserNegStyle.fontSize = 20;
        _runnerPosStyle.fontSize = 20;
        _runnerNegStyle.fontSize = 20;

        _defaultStyle.normal.textColor = Color.white;
        _chaserPosStyle.normal.textColor = Color.green;
        _chaserNegStyle.normal.textColor = Color.red;
        _runnerPosStyle.normal.textColor = Color.green;
        _runnerNegStyle.normal.textColor = Color.red;

    }

    private void OnGUI()
    {
        string debugEpisode = "Episode: " + _chaserAgent.CurrentEpisode + " - step: " + _chaserAgent.StepCount;
        string debugChaserReward = "Chaser Reward: " + _chaserAgent.GetCumulativeReward() ;
        string debugRunnerReward = "Runner Reward: " + _runnerAgent.GetCumulativeReward() ;
        GUIStyle chaseRewardStyle = _chaserAgent.GetCumulativeReward() >= 0 ? _chaserPosStyle : _chaserNegStyle;
        GUIStyle runnerRewardStyle = _runnerAgent.GetCumulativeReward() >= 0 ? _runnerPosStyle : _runnerNegStyle;

        GUI.Label(new Rect(20, 20, 500, 30 ), debugEpisode, _defaultStyle);
        GUI.Label(new Rect(20, 60, 500, 30), debugChaserReward, chaseRewardStyle);
        GUI.Label(new Rect(20, 100, 500, 30), debugRunnerReward, runnerRewardStyle);
    // Update is called once per frame
    }

    void Update()
    {
        
    }
}
