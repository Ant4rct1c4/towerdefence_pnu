using System.Collections.Generic;
using UnityEngine;

public class EnemyMover : MonoBehaviour
{
    private static readonly List<EnemyMover> active = new List<EnemyMover>();
    public static IReadOnlyList<EnemyMover> Active => active;

    [SerializeField] private Transform waypoints;
    [SerializeField] private float speed = 2f;
    [SerializeField] private int maxHealth = 30;
    [SerializeField] private int killReward = 35;
    [SerializeField] private bool immuneToSlow;

    private int health;
    private int nextPoint;
    private bool finished;
    private float slowUntil;
    private System.Action<EnemyMover> returnToPool;
    public float DistanceTravelled { get; private set; }
    public int SpawnVersion { get; private set; }
    public bool IsAlive => isActiveAndEnabled && !finished;

    private void OnEnable()
    {
        health = maxHealth;
        finished = false;
        slowUntil = 0f;
        DistanceTravelled = 0f;
        SpawnVersion++;
        active.Add(this);
    }

    private void OnDisable() { active.Remove(this); }

    public void SetRoute(Transform route)
    {
        waypoints = route;
        if (route != null && route.childCount > 0)
            transform.position = route.GetChild(0).position;
        nextPoint = 1;
    }

    public void PrepareForSpawn(Transform route, System.Action<EnemyMover> recycle)
    {
        SetRoute(route);
        returnToPool = recycle;
    }

    private void Start()
    {
        if (waypoints == null || waypoints.childCount < 2)
        {
            Debug.LogError("Assign Waypoints in EnemyMover.", this);
            enabled = false;
            return;
        }
        SetRoute(waypoints);
    }

    private void Update()
    {
        if (finished || nextPoint >= waypoints.childCount) return;
        Vector3 before = transform.position;
        Vector3 target = waypoints.GetChild(nextPoint).position;
        float movement = speed * (Time.time < slowUntil ? 0.5f : 1f);
        transform.position = Vector3.MoveTowards(before, target, movement * Time.deltaTime);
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

    public void ApplySlow(float duration)
    {
        if (IsAlive && !immuneToSlow)
            slowUntil = Mathf.Max(slowUntil, Time.time + duration);
    }

    public void TakeDamage(int amount)
    {
        if (!IsAlive) return;
        health -= amount;
        if (health > 0) return;
        TowerPlacement builder = FindFirstObjectByType<TowerPlacement>();
        if (builder != null) builder.AddGold(killReward);
        Finish();
    }

    private void Finish()
    {
        finished = true;
        active.Remove(this);
        if (returnToPool != null) returnToPool(this);
        else Destroy(gameObject);
    }
}