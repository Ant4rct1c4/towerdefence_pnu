using System.Collections.Generic;
using UnityEngine;

public class EnemyMover : MonoBehaviour
{
    private static readonly List<EnemyMover> active = new List<EnemyMover>();
    public static IReadOnlyList<EnemyMover> Active => active;

    [SerializeField] private Transform waypoints;
    [SerializeField] private float speed = 2f;
    [SerializeField] private int maxHealth = 30;

    private int health;
    private int nextPoint;
    private bool finished;
    public float DistanceTravelled { get; private set; }

    private void OnEnable()
    {
        health = maxHealth;
        finished = false;
        DistanceTravelled = 0f;
        active.Add(this);
    }

    private void OnDisable()
    {
        active.Remove(this);
    }

    public void SetRoute(Transform route)
    {
        waypoints = route;
        if (route != null && route.childCount > 0)
            transform.position = route.GetChild(0).position;
    }

    private void Start()
    {
        if (waypoints == null || waypoints.childCount == 0)
        {
            Debug.LogError("Assign Waypoints in EnemyMover.", this);
            enabled = false;
            return;
        }

        SetRoute(waypoints);
        nextPoint = 1;
    }

    private void Update()
    {
        if (finished || nextPoint >= waypoints.childCount)
            return;

        Vector3 before = transform.position;
        Vector3 target = waypoints.GetChild(nextPoint).position;
        transform.position = Vector3.MoveTowards(before, target, speed * Time.deltaTime);
        DistanceTravelled += Vector3.Distance(before, transform.position);

        if ((transform.position - target).sqrMagnitude < 0.000001f)
        {
            nextPoint++;
            if (nextPoint == waypoints.childCount)
            {
                BaseHealth.Instance?.TakeHit();
                Finish();
            }
        }
    }

    public void TakeDamage(int amount)
    {
        if (finished) return;
        health -= amount;
        if (health <= 0) Finish();
    }

    private void Finish()
    {
        finished = true;
        active.Remove(this);
        Destroy(gameObject);
    }
}