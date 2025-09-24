using UnityEngine;
using Unity.MLAgents;
using Unity.MLAgents.Actuators;         // classes related to the agent actions
using Unity.MLAgents.Sensors;
using Unity.Mathematics;
using NUnit.Framework.Internal;
using UnityEngine.UIElements;
using Unity.VisualScripting;           // allows agent to collect observations from the environment
using UnityEngine.InputSystem;
using System.Collections;         // allows agent to use keyboard input for heuristic mode


public class TurtleAgent : Agent        // inherit from ML Agents Agent class
{
    // private variables begin with underscore by convention
    // SerializeField attribute makes private variables visible in the Unity Inspector
    [SerializeField] private Transform _goal;
    [SerializeField] private Renderer _groundRenderer;
    [SerializeField] private float _moveSpeed = 1.5f;
    [SerializeField] private float _rotationSpeed = 180;

    private Renderer _renderer;     // stores a reference to the turtle's renderer component
    private Color _defaultGroundColor; // stores the default color of the ground
    private Coroutine _flashGroundCoroutine; // reference to the coroutine that resets the ground color
    [HideInInspector] public int CurrentEpisode = 0;   // keep track of the how many episodes have been run]

    public float CumulativeReward = 0f; // keep track of the cumulative reward for the current episode

    public override void Initialize()
    {
        Debug.Log("Turtle Agent Initialize()");
        _renderer = GetComponent<Renderer>();
        CurrentEpisode = 0;
        CumulativeReward = 0f;

        if( _groundRenderer != null)
        {
            _defaultGroundColor = _groundRenderer.material.color;
        }   
    }

    public override void OnEpisodeBegin()
    {
        Debug.Log("Turtle Agent OnEpisodeBegin()");

        // flash the ground color to indicate whether the last episode was a success or failure
        if (_groundRenderer && CumulativeReward != 0f)
        {
            Color flashColor = CumulativeReward > 0f ? Color.green : Color.red;

            // stop any existing FlashGround coroutine
            if (_flashGroundCoroutine != null)
            {
                StopCoroutine(_flashGroundCoroutine);
            }
            _flashGroundCoroutine = StartCoroutine(FlashGround(flashColor, 1.5f));
        }

        CurrentEpisode++;  // increment episode count
        CumulativeReward = 0f; // reset cumulative reward
        _renderer.material.color = Color.blue; // reset color to blue

        SpawnObjects();     // reposition the agent and goal

    }

    private IEnumerator FlashGround(Color targetColor, float duration)
    {
        float elapsedTime = 0f;

        _groundRenderer.material.color = targetColor;

        while (elapsedTime < duration)
        {
            elapsedTime += Time.deltaTime;
            _groundRenderer.material.color = Color.Lerp(targetColor, _defaultGroundColor, elapsedTime / duration);
            yield return null; // wait for the next frame
        }
    }

    private void SpawnObjects()
    {
        Debug.Log("Turtle Agent SpawnObjects()");
        // reset the agent and randomize the direction and distance of the goal
        // reset the agent's position and rotation so that it is at the origin facing forward
        transform.localPosition = new Vector3(0f, 0.15f, 0f);
        transform.localRotation = Quaternion.identity;

        // randomize the direction on the Y axis (angle in degrees)
        float randomAngle = UnityEngine.Random.Range(0f, 360f);
        Vector3 randomDirection = Quaternion.Euler(0f, randomAngle, 0f) * Vector3.forward;

        // randomize the distance in the range of 1 to 2.5 units
        float randomDistance = UnityEngine.Random.Range(1f, 2.5f);

        // place the goal at the random position
        // calculate the goal position
        Vector3 goalPosition = transform.localPosition + randomDirection * randomDistance;

        // apply the new position to the goal
        _goal.localPosition = new Vector3(goalPosition.x, 0.3f, goalPosition.z);
    }


    public override void CollectObservations(VectorSensor sensor)
    {
        // Debug.Log("Turtle Agent CollectObservations()");

        // VectorSensor object servves as a container for the observations
        // VectorSensor is an array of floating point numbers (not a Vector3)

        // we note that the observations must be normalized to the range -1 to 1
        // we do this because the neural network that will be used to train the agent
        // works best with inputs in this range

        // The goal's position
        // use localPosition because the turtle and goal are children of the same parent object
        // when we have multiple agents, we want each agent to observe its own local coordinates relative to the environment
        float goalPosX_normalized = _goal.localPosition.x / 5f; // normalize to range -1 to 1 since game is 5x5
        float goalPosZ_normalized = _goal.localPosition.z / 5f; // normalize to range -1 to 1 since game is 5x5

        // the agent's position
        float turtlePosX_normalized = transform.localPosition.x / 5f; // normalize to range -1 to 1 since game is 5x5
        float turtlePosZ_normalized = transform.localPosition.z / 5f; // normalize to range -1 to 1 since game is 5x5

        // the turtle's direction (on the Y axis)
        float turtleRotation_normalized = transform.localEulerAngles.y / 360f; // normalize to range -1 to 1

        // add the observations to the sensor
        sensor.AddObservation(goalPosX_normalized);      // 1. goal x position
        sensor.AddObservation(goalPosZ_normalized);      // 2. goal z position
        sensor.AddObservation(turtlePosX_normalized);    // 3. turtle x position
        sensor.AddObservation(turtlePosZ_normalized);    // 4. turtle z position
        sensor.AddObservation(turtleRotation_normalized); // 5. turtle rotation
    }

public override void Heuristic(in ActionBuffers actionsOut)
{
    var discrete = actionsOut.DiscreteActions;
    int act = 0; // 0 = do nothing, 1 = forward, 2 = left, 3 = right

    var kb = Keyboard.current;
    if (kb != null)
    {
        if (kb.wKey.isPressed || kb.upArrowKey.isPressed)        act = 1;
        else if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) act = 2;
        else if (kb.dKey.isPressed || kb.rightArrowKey.isPressed)act = 3;
    }

    discrete[0] = act;
}

    public override void OnActionReceived(ActionBuffers actions)
    {
        // Perform actions based on the received action buffers
        // Debug.Log("Turtle Agent OnActionReceived()");

        // Move the turtle based on the actions
        MoveAgent(actions.DiscreteActions);

        // Penalty given each step to encourage the agent to find the goal quickly
        AddReward(-2f / MaxStep);       // -2 divided by the max steps per episode

        // update cumulative reward after adding the step penalty
        CumulativeReward = GetCumulativeReward();
    }

    public void MoveAgent(ActionSegment<int> act)
    {
        // discrete action with 4 possible values (0, 1, 2, 3)
        // the integer value is produced by the neural network
        var action = act[0]; // get the first action from the segment

        // Perform movement based on the action
        // case 0 = do nothing
        switch (action)
        {
            case 1: // Move forward
                transform.localPosition += transform.forward * _moveSpeed * Time.deltaTime;
                break;
            case 2: // Turn left
                transform.Rotate(0f, -_rotationSpeed * Time.deltaTime, 0f);
                break;
            case 3: // Turn right
                transform.Rotate(0f, _rotationSpeed * Time.deltaTime, 0f);
                break;
        }
    }

    // the goal has a collider with "Is Trigger" enabled
    private void OnTriggerEnter(Collider other)
    {
        // this method will run when the turtle enters a trigger collider
        // the method takes a single parameter 'other' of type Collider

        // check if the other object has the tag "Goal"
        if (other.gameObject.CompareTag("Goal"))
        {
            GoalReached();
        }

    }

    private void GoalReached()
    {
        Debug.Log("Turtle Agent GoalReached()");

        AddReward(1.0f);    // give a large reward of +1 for reaching the goal
        CumulativeReward = GetCumulativeReward(); // update cumulative reward

        EndEpisode();   // end the episode
    }

    private void OnCollisionEnter(Collision collision)
    {
        // this method will run when the turtle collides with another object
        // the method takes a single parameter 'collision' of type Collision

        // check if the other object has the tag "Wall"
        if (collision.gameObject.CompareTag("Wall"))
        {
            AddReward(-0.05f);   // give a small penalty for hitting a wall

            // change color to red for a brief moment to indicate a collision
            if (_renderer != null)
            {
                _renderer.material.color = Color.red;
            }
        }
    }

    private void OnCollisionStay(Collision collision)
    {
        if (collision.gameObject.CompareTag("Wall"))
        {
            // continually penalize for staying in contact with a wall
            AddReward(-0.01f * Time.fixedDeltaTime);
        }
    }
    
    private void OnCollisionExit(Collision collision)
    {
        if (collision.gameObject.CompareTag("Wall"))
        {
            // reset color back to blue when no longer in contact with a wall
            if (_renderer != null)
            {
                _renderer.material.color = Color.blue;
            }
        }
    }
}
