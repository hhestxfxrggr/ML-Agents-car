using UnityEngine;

public class ObstacleCar : MonoBehaviour
{
    [Header("Move")]
    public float moveSpeed = 8f;

    private CarAgent agent;
    private bool rewardGiven;

    public void Initialize(CarAgent targetAgent, float speed)
    {
        agent = targetAgent;
        moveSpeed = speed;
        rewardGiven = false;
    }

    private void FixedUpdate()
    {
        MoveObstacle();
        CheckPassedAgent();
    }

    private void MoveObstacle()
    {
        transform.Translate(Vector3.back * moveSpeed * Time.fixedDeltaTime, Space.Self);
    }

    private void CheckPassedAgent()
    {
        if (agent == null) return;
        if (rewardGiven) return;

        if (transform.localPosition.z < agent.transform.localPosition.z )
        {
            rewardGiven = true;
            agent.AddPassReward();
        }
    }
}
