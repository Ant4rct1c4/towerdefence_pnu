using UnityEngine;

public class TowerAttack : MonoBehaviour
{
    public enum TowerKind { Archer, Mage, Freezer, Cannon }
    [SerializeField] private TowerKind kind;
    [SerializeField] private float range = 2.5f;
    [SerializeField] private float cooldown = 0.55f;
    [SerializeField] private int damage = 10;
    private float nextShot;

    private void Update()
    {
        if (Time.time < nextShot) return;
        var enemies = EnemyMover.Active;
        EnemyMover target = null;
        float bestProgress = -1f;
        float rangeSquared = range * range;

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
        nextShot = Time.time + cooldown;
        ShotPool pool = ShotPool.Instance;
        if (pool == null || !pool.TryFire(transform.position, target, kind, damage))
            ShotPool.ResolveImpact(target, target.transform.position, kind, damage);
    }
}