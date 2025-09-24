using UnityEngine;

public class NewMonoBehaviourScript : MonoBehaviour
{
    [SerializeField] private TurtleAgent _turtleAgent;

    private GUIStyle _defaultStyle = new GUIStyle(); // default style for GUI labels
    private GUIStyle _positiveStyle = new GUIStyle(); // style for highlighted GUI labels
    private GUIStyle _negativeStyle = new GUIStyle(); // style for negative GUI labels

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        // define GUI styles
        _defaultStyle.fontSize = 40;
        _defaultStyle.normal.textColor = Color.yellow;

        _positiveStyle.fontSize = 40;
        _positiveStyle.normal.textColor = Color.green;

        _negativeStyle.fontSize = 40;
        _negativeStyle.normal.textColor = Color.red;
    }

    private void OnGUI()
    {
        string debugEpisode = "Episode: " + _turtleAgent.CurrentEpisode + " - Steps: " + _turtleAgent.StepCount;
        string debugReward = "Reward: " + _turtleAgent.CumulativeReward.ToString("F2");

        // select style based on reward value
        GUIStyle rewardStyle = _turtleAgent.CumulativeReward >= 0 ? _positiveStyle : _negativeStyle;

        // display the debug text on the screen
        GUI.Label(new Rect(200, 50, 500, 30), debugEpisode, _defaultStyle);
        GUI.Label(new Rect(200, 90, 500, 30), debugReward, rewardStyle);
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
