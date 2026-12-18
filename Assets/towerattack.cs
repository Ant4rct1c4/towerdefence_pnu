using UnityEngine;

public class TowerAttack : MonoBehaviour
{
    [SerializeField] private float range = 2.5f;
    [SerializeField] private float cooldown = 0.55f;
    [SerializeField] private int damage = 10;
    private float nextShot;

    private void Update()
    {
        if (Time.time < nextShot) return;

        EnemyMover target = null;
        float bestProgress = -1f;
        float rangeSquared = range * range;
        var enemies = EnemyMover.Active;

        for (int i = 0; i < enemies.Count; i++)
        {
            EnemyMover enemy = enemies[i];
            if (enemy == null) continue;
            Vector2 offset = enemy.transform.position - transform.position;
            if (offset.sqrMagnitude > rangeSquared) continue;
            if (enemy.DistanceTravelled <= bestProgress) continue;
            target = enemy;
            bestProgress = enemy.DistanceTravelled;
        }

        if (target == null) return;
        target.TakeDamage(damage);
        nextShot = Time.time + cooldown;
    }
}