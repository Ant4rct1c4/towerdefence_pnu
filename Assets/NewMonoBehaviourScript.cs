using UnityEngine;

public class EnemyMover : MonoBehaviour
{
    [SerializeField] private Transform waypoints;
    [SerializeField] private float speed = 2f;
    private int nextPoint;

    private void Start()
    {
        if (waypoints == null || waypoints.childCount == 0)
        {
            Debug.LogError("Assign Waypoints in EnemyMover.", this);
            enabled = false;
            return;
        }

        transform.position = waypoints.GetChild(0).position;
        nextPoint = 1;
    }

    private void Update()
    {
        if (nextPoint >= waypoints.childCount)
            return;

        Vector3 target = waypoints.GetChild(nextPoint).position;
        transform.position = Vector3.MoveTowards(
            transform.position, target, speed * Time.deltaTime);

        if ((transform.position - target).sqrMagnitude < 0.000001f)
            nextPoint++;
    }

public void SetRoute(Transform route)
{
    waypoints = route;
}
}

