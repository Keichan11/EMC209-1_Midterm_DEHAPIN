using UnityEngine;
using Unity.Netcode;

public class PlayerCollisionRelay : NetworkBehaviour
{
    private PlayerBehaviour playerBehaviour;

    void Awake()
    {
        playerBehaviour = GetComponentInParent<PlayerBehaviour>();
    }

    void OnTriggerEnter2D(Collider2D collision)
    {
        if (!IsServer || playerBehaviour == null) return;

        switch (collision.tag)
        {
            case "Boss":
                playerBehaviour.KillInstantly();
                break;
            case "Enemy1":
                playerBehaviour.TakeDamage(2);
                break;
            case "Enemy2":
                playerBehaviour.TakeDamage(4);
                break;
            case "Enemy3":
                playerBehaviour.TakeDamage(4);
                break;
            case "Enemy4":
                playerBehaviour.TakeDamage(1);
                break;
            case "Bomb":
                playerBehaviour.TakeDamage(5);
                break;
            default:
                break;
        }
    }
}