using UnityEngine;
using Unity.MLAgents;
using Unity.MLAgents.Actuators;
using Unity.MLAgents.Sensors;
using UnityEngine.InputSystem;

public class CarAgent : Agent
{
    public enum RewardType
    { R1_Basic, R2_Survive, R3_Pass, R4_LanePenalty}

    [Header("Lane")]
    public int laneCount = 4;
    public float laneWidth = 3f;
    public float laneChangeSpeed = 8f;

    [Header("Observation")]
    public float maxDetectDistance = 30f;
    public LayerMask obstacleLayer;

    [Header("References")]
    public ObstacleSpawner spawner;
    
    [Header("Episode")]
    public float maxEpisodeTime = 60f;

    [Header("Reward Type")]
    public RewardType rewardType = RewardType.R3_Pass;

    private float surviveTime;
    private Rigidbody rb;
    private Vector3 startLocalPosition;
    private bool isChangingLane;
    private int currentLane;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        startLocalPosition = transform.localPosition;

    }

    private void FixedUpdate()
    {
        surviveTime += Time.fixedDeltaTime;

        if (surviveTime >= maxEpisodeTime)
        {
            AddReward(1f);

            Debug.Log("생존 성공 +1");

            EndEpisode();
        }
    }

    public override void OnEpisodeBegin()
    {
        currentLane = laneCount / 2;
        surviveTime = 0f;

        transform.localPosition = startLocalPosition;
        transform.localRotation = Quaternion.identity;

        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;

        if (spawner != null)
        {
            spawner.ResetSpawner();
        }
    }

    public override void CollectObservations(VectorSensor sensor)
    {
        sensor.AddObservation(currentLane / (float)(laneCount - 1));

        for (int i = 0; i < laneCount; i++)
        {
            sensor.AddObservation(
                GetObstacleDistance(i) / maxDetectDistance
            );
        }
    }

    public override void OnActionReceived(ActionBuffers actions)
    {
        int action = actions.DiscreteActions[0];

        if (!isChangingLane)
        {
            if (action == 1)
            {
                ChangeLane(-1); // Left
                isChangingLane = true;
            }
            else if (action == 2)
            {
                ChangeLane(1); // Right
                isChangingLane = true;
            }
        }

        MoveToLane();

        if (rewardType == RewardType.R2_Survive || rewardType == RewardType.R3_Pass || rewardType == RewardType.R4_LanePenalty)
        {
            AddReward(0.001f);
        }

        // R4: 차선 변경 패널티
        if (rewardType == RewardType.R4_LanePenalty)
        {
            if (action == 1 || action == 2)
            {
                AddReward(-0.01f);
            }
        }
    }

    private void ChangeLane(int direction)
    {
        currentLane += direction;
        currentLane = Mathf.Clamp(currentLane, 0, laneCount - 1);

        Debug.Log($"Current Lane : {currentLane}");
    }

    private void MoveToLane()
    {
        float targetX = GetLaneX(currentLane);

        Vector3 pos = transform.localPosition;
        Vector3 targetPos = new Vector3(targetX, pos.y, startLocalPosition.z);

        transform.localPosition = Vector3.MoveTowards(pos, targetPos, laneChangeSpeed * Time.fixedDeltaTime);

        if (Mathf.Abs(transform.localPosition.x - targetX) < 0.01f)
        {
            isChangingLane = false;
        }
    }

    private float GetLaneX(int lane)
    {
        float center = (laneCount - 1) / 2f;
        return (lane - center) * laneWidth;
    }

    private float GetObstacleDistance(int lane)
    {
        Vector3 localOrigin = new Vector3(GetLaneX(lane), 0.5f, transform.localPosition.z);
        Vector3 origin = transform.parent.TransformPoint(localOrigin);

        if (Physics.Raycast(origin, transform.forward, out RaycastHit hit, maxDetectDistance, obstacleLayer))
        {
            return hit.distance;
        }

        return maxDetectDistance;
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject.CompareTag("Obstacle"))
        {
            AddReward(-1f);
            Debug.Log("충돌: -1 보상, Episode 종료");
            EndEpisode();
        }
    }

    public void AddPassReward()
    {
        if (rewardType == RewardType.R3_Pass || rewardType == RewardType.R4_LanePenalty)
        {
            AddReward(0.2f);
        }
    }



    public override void Heuristic(in ActionBuffers actionsOut)
    {
        ActionSegment<int> actions = actionsOut.DiscreteActions;

        actions[0] = 0;
        
        if (Keyboard.current == null) return;

        if (Keyboard.current.aKey.isPressed)
        {
            actions[0] = 1;
        }
        else if (Keyboard.current.dKey.isPressed)
        {
            actions[0] = 2;
        }
    }
}