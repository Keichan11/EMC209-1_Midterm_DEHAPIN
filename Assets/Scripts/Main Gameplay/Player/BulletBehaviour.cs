using UnityEngine;
using Unity.Netcode;
using System.Collections;

public interface IEnemyDamageable
{
    void TakeDamage(int damageAmount);
}



public class BulletBehaviour : NetworkBehaviour
{
    private int damage = 1; // how much damage the bullet gives to enemies
    private bool hasHit = false;

    private float lifeTime = 0.8f;
    private Coroutine lifetimeCoroutine;

    public override void OnNetworkSpawn()
    {
        if (!IsServer) return;

        lifetimeCoroutine = StartCoroutine(BulletLifetimeRoutine());
    }

    private IEnumerator BulletLifetimeRoutine()
    {
        yield return new WaitForSeconds(lifeTime);

        if (hasHit) yield break;
        hasHit = true;

        DespawnOrDestroyBullet();
    }

    void OnTriggerEnter2D(Collider2D collision)
    {
        if (hasHit) return;
        if (!IsServer) return;

        if (collision.CompareTag("Enemy1") || collision.CompareTag("Enemy2") || collision.CompareTag("Enemy3") || collision.CompareTag("Enemy4") || collision.CompareTag("Bomb") || collision.CompareTag("EnemyBullet") || collision.CompareTag("Boss") || collision.CompareTag("InvisibleWall"))
        {
            hasHit = true;

            if (lifetimeCoroutine != null)
            {
                StopCoroutine(lifetimeCoroutine);
                lifetimeCoroutine = null;
            }

            IEnemyDamageable damageable = collision.GetComponent<IEnemyDamageable>();
            
            if (damageable != null)
            {
                damageable.TakeDamage(damage);
            }

            DespawnOrDestroyBullet();
        }
    }

    private void DespawnOrDestroyBullet()
    {
        if (!IsServer) return;

        NetworkObject netObj = GetComponent<NetworkObject>();

        if (netObj != null)
        {
            if (netObj.IsSpawned)
            {
                netObj.Despawn(true);
            }
        }
        else
        {
            Destroy(gameObject);
        }
    }
}