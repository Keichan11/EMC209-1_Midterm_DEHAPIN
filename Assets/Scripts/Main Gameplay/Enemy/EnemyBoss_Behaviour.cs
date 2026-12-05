using System.Collections;
using UnityEngine;
using Unity.Netcode;

public class EnemyBoss_Behaviour : NetworkBehaviour, IEnemyDamageable
{
    public enum ExhaustDirection
    {
        None,
        Top,
        Bottom,
        Left,
        Right
    }

    [Header("References")]
    [SerializeField] private GameObject bossSpaceshipVisuals; // visuals of enemy boss
    [SerializeField] private GameObject bossExplosion; // GameObject with explosion animation
    [SerializeField] private GameObject incomingTextObject; // Incoming Text

    [Header("Enemy Boss Exhausts")]
    [SerializeField] private GameObject exhaustTop;    // top exhaust of enemy boss (active when moving down)
    [SerializeField] private GameObject exhaustBottom; // bottom exhaust of enemy boss (active when moving up)
    [SerializeField] private GameObject exhaustLeft;   // left exhaust of enemy boss (active when moving right)
    [SerializeField] private GameObject exhaustRight;  // right exhaust of enemy boss (active when moving left)

    [Header("Enemy Boss Movement")]
    private float moveLeftSpeed = 0.5f;

    private float shiftDistance = 2f; // set shift distance for enemy boss movement
    private float shiftDashDistance = 11.5f; // set dash shift distance
    private float shiftSpeed = 2.5f; // set shift speed for enemy boss movement
    private float shiftDashSpeed = 11f; // set dash speed
    private float pauseBetweenShifts = 0.2f; // set pause between enemy boss movement shifts

    [Header("Enemy Boss Combat Stats")]
    private int bossMaxHealth = 200; // maximum health of enemy boss
    private int bossCurrentHealth; // current health holder variable
    private bool isDeadBoss = false; // bool variable for when enemy boss is dead or not
    private bool hasUnregistered = false;
    private int lastDamageFrame = -1;

    [Header("Boss Death Settings")]
    private float explosionDuration = 0.3f; // duration in seconds to wait for the explosion animation to finish before destroying the enemy boss

    private bool isMovingLeft = false; // bool variable for enemy boss normal movement to left
    private Coroutine bossPatternCoroutine;

    private bool hasStartedEnemyRoutine = false; // bool variable for when enemy boss starts routine

    private Vector3 anchorPosition; // variable for enemy boss recorded transform position

    private float incomingTextDuration = 2.8f; // duration in seconds for the incoming text to stay active
    private bool hasTriggeredIncomingText = false; // reference variable to determine if trigger for Incoming text to be active

    public override void OnNetworkSpawn()
    {   
        if (bossExplosion != null)
        {
            bossExplosion.SetActive(false);
        }

        if (!IsServer) return;

        SetEnemyBossHealth();
        
        SetExhaustStateLocal(ExhaustDirection.None);
        
        isMovingLeft = true;
        SetExhaustRpc(ExhaustDirection.Right);
    }

    void Update()
    {
        if (!IsServer) return;

        MoveEnemyBoss();
    }

    void OnTriggerEnter2D(Collider2D collision)
    {
        if (!IsServer || isDeadBoss) return;

        HandleCollisionBoss(collision);
    }

    void SetEnemyBossHealth()
    {
        bossCurrentHealth = bossMaxHealth; // sets enemy boss health

        if (bossExplosion != null)
        {
            bossExplosion.SetActive(false);
        }
    }

    private void StartBossRoutine()
    {
        if (hasStartedEnemyRoutine || isDeadBoss) return;
        hasStartedEnemyRoutine = true;

        isMovingLeft = false;
        anchorPosition = transform.position;
        SetExhaustRpc(ExhaustDirection.None);

        StopBackgroundClientRpc(); // stop scrolling background call to host and client

        bossPatternCoroutine = StartCoroutine(BossMovementLoop());
    }

    [Rpc(SendTo.ClientsAndHost)]
    private void StopBackgroundClientRpc()
    {
        if (BackgroundBehaviour.Instance != null)
        {
            BackgroundBehaviour.Instance.StopScrolling();
        }
    }

    private void MoveEnemyBoss()
    {
        if (isDeadBoss || !IsSpawned) return;

        if (isMovingLeft)
        {
            transform.Translate(Vector2.left * (moveLeftSpeed * Time.deltaTime), Space.World);
        }
    }

    // method for enemy boss pattern:
    // up > down > back to original y position > dash left > dash right back to original x position
    private IEnumerator BossMovementLoop()
    {
        while (!isDeadBoss && IsSpawned) // loops until the enemy boss is dead
        {
            // UP: enemy boss upward movement, bottom exhaust visible
            Vector3 upPos = new Vector3(anchorPosition.x, anchorPosition.y + shiftDistance, anchorPosition.z);
            SafeSetExhaustRpc(ExhaustDirection.Bottom); // tells server set only the bottom exhaust active as the enemy boss moves upward
            yield return StartCoroutine(MoveToPosition(upPos, shiftSpeed)); // waits upward movement before continuing
            if (isDeadBoss || !IsSpawned) yield break; // makes sure to break loop when enemy boss is dead

            SafeSetExhaustRpc(ExhaustDirection.None); // no exhaust is active
            if (pauseBetweenShifts > 0f) yield return new WaitForSeconds(pauseBetweenShifts); // makes sure to only pause when shift is not instant (pauseBetweenShifts = 0)
            if (isDeadBoss || !IsSpawned) yield break; // makes sure to break loop when enemy boss is dead

            // DOWN: enemy boss downward movement, top exhaust visible
            Vector3 downPos = new Vector3(anchorPosition.x, anchorPosition.y - shiftDistance, anchorPosition.z);
            SafeSetExhaustRpc(ExhaustDirection.Top); // tells server set only the top exhaust active as the enemy boss moves downward
            yield return StartCoroutine(MoveToPosition(downPos, shiftSpeed)); // waits downward movement before continuing
            if (isDeadBoss || !IsSpawned) yield break; // makes sure to break loop when enemy boss is dead

            SafeSetExhaustRpc(ExhaustDirection.None); // no exhaust is active
            if (pauseBetweenShifts > 0f) yield return new WaitForSeconds(pauseBetweenShifts); // makes sure to only pause when shift is not instant (pauseBetweenShifts = 0)
            if (isDeadBoss || !IsSpawned) yield break; // makes sure to break loop when enemy boss is dead

            // BACK TO ORIGINAL Y: moves from bottom back to anchor Y, bottom exhaust visible while moving up
            Vector3 anchorYPos = new Vector3(anchorPosition.x, anchorPosition.y, anchorPosition.z);
            SafeSetExhaustRpc(ExhaustDirection.Bottom);
            yield return StartCoroutine(MoveToPosition(anchorYPos, shiftSpeed));
            if (isDeadBoss || !IsSpawned) yield break; // makes sure to break loop when enemy boss is dead

            SafeSetExhaustRpc(ExhaustDirection.None); // no exhaust is active
            if (pauseBetweenShifts > 0f) yield return new WaitForSeconds(pauseBetweenShifts); // makes sure to only pause when shift is not instant (pauseBetweenShifts = 0)
            if (isDeadBoss || !IsSpawned) yield break; // makes sure to break loop when enemy boss is dead

            // DASH LEFT: enemy boss dash left movement a bit far, right exhaust visible
            Vector3 dashLeftPos = new Vector3(anchorPosition.x - shiftDashDistance, anchorPosition.y, anchorPosition.z);
            SafeSetExhaustRpc(ExhaustDirection.Right); // tells server set only the right exhaust active as the enemy boss moves left
            yield return StartCoroutine(MoveToPosition(dashLeftPos, shiftDashSpeed)); // waits left movement before continuing
            if (isDeadBoss || !IsSpawned) yield break; // makes sure to break loop when enemy boss is dead

            SafeSetExhaustRpc(ExhaustDirection.None); // no exhaust is active
            if (pauseBetweenShifts > 0f) yield return new WaitForSeconds(pauseBetweenShifts); // makes sure to only pause when shift is not instant (pauseBetweenShifts = 0)
            if (isDeadBoss || !IsSpawned) yield break; // makes sure to break loop when enemy boss is dead

            // DASH RIGHT: enemy boss dash right movement back to original x position, left exhaust visible
            SafeSetExhaustRpc(ExhaustDirection.Left); // tells server set only the left exhaust active as the enemy boss moves right
            yield return StartCoroutine(MoveToPosition(anchorPosition, shiftDashSpeed)); // waits right movement before continuing
            if (isDeadBoss || !IsSpawned) yield break; // makes sure to break loop when enemy boss is dead

            SafeSetExhaustRpc(ExhaustDirection.None);
            if (pauseBetweenShifts > 0f) yield return new WaitForSeconds(pauseBetweenShifts); // makes sure to only pause when shift is not instant (pauseBetweenShifts = 0)
        }
    }

    // shift movement method
    private IEnumerator MoveToPosition(Vector3 targetPos, float speed)
    {
        while (Vector3.Distance(transform.position, targetPos) > 0.01f) // loops so long as the distance between current position and target position is > 0.01f
        {
            if (isDeadBoss) yield break; // makes sure to break loop when enemy boss is dead

            // moves transform.position to targetPos at speed * Time.deltaTime
            transform.position = Vector3.MoveTowards(
                transform.position, // current boss enemy position
                targetPos, // target position
                speed * Time.deltaTime
            );

            yield return null; // frame wait
        }

        transform.position = targetPos; // snap to precise target position
    }

    private void SafeSetExhaustRpc(ExhaustDirection activeExhaust)
    {
        if (!IsSpawned || isDeadBoss) return;
        SetExhaustRpc(activeExhaust);
    }

    // set active exhaust method
    [Rpc(SendTo.ClientsAndHost)]
    private void SetExhaustRpc(ExhaustDirection activeExhaust)
    {
        // deactivates all exhaust if enemy boss is dead
        if (isDeadBoss)
        {
            SetExhaustStateLocal(ExhaustDirection.None);
            return;
        }

        SetExhaustStateLocal(activeExhaust); // pass activeExhaust to toggle which exhaust to set active
    }

    // set active exhaust state method
    private void SetExhaustStateLocal(ExhaustDirection activeExhaust)
    {
        if (exhaustTop != null)    exhaustTop.SetActive(activeExhaust == ExhaustDirection.Top); // sets true if activeExhaust is equal to ExhaustDirection.Top, otherwise false
        if (exhaustBottom != null) exhaustBottom.SetActive(activeExhaust == ExhaustDirection.Bottom); // sets true if activeExhaust is equal to ExhaustDirection.Bottom, otherwise false
        if (exhaustLeft != null)   exhaustLeft.SetActive(activeExhaust == ExhaustDirection.Left); // sets true if activeExhaust is equal to ExhaustDirection.Left, otherwise false
        if (exhaustRight != null)  exhaustRight.SetActive(activeExhaust == ExhaustDirection.Right); // sets true if activeExhaust is equal to ExhaustDirection.Right, otherwise false
    }

    // method called in player bullet script upon collision
    public void TakeDamage(int damageAmount)
    {
        if (!IsServer || isDeadBoss || !hasStartedEnemyRoutine) return;

        // ignore duplicate hits occurring in the exact same frame tick
        if (Time.frameCount == lastDamageFrame) return;
        lastDamageFrame = Time.frameCount;

        bossCurrentHealth -= damageAmount; // deduct damage from the bomb's current health

        if (bossCurrentHealth <= 0)
        {
            BossDeath();
        }
    }

    private void HandleCollisionBoss(Collider2D collision)
    {
        switch (collision.tag)
        {
            case "StartEnemyBossRoutine": // enemy boss starts its routine after hitting an invisible wall with this tag
                StartBossRoutine(); 
                break;
            case "IncomingTextTrigger":
                TriggerIncomingText();
                break;
            case "Player":
                // enemy boss stays active on player contact until defeated or hitting InvisibleWall2
                break;
            default:
                break;
        }
    }

    private void TriggerIncomingText()
    {
        if (!IsServer || hasTriggeredIncomingText || isDeadBoss) return;
        hasTriggeredIncomingText = true;

        StartCoroutine(ShowIncomingTextRoutine());
    }

    private IEnumerator ShowIncomingTextRoutine()
    {
        SetIncomingTextActiveRpc(true);

        yield return new WaitForSeconds(incomingTextDuration);

        SetIncomingTextActiveRpc(false);
    }

    [Rpc(SendTo.ClientsAndHost)]
    private void SetIncomingTextActiveRpc(bool isActive)
    {
        if (incomingTextObject != null)
        {
            incomingTextObject.SetActive(isActive);
        }
    }

    // calls a method under GameManager to decrease recorded enemy length
    public void NotifyManagerOnDeath()
    {
        if (!IsServer || hasUnregistered) return;
        hasUnregistered = true;

        if (GameManager.Instance != null)
        {
            GameManager.Instance.UnregisterEnemy();
        }
    }

    private void BossDeath()
    {
        if (isDeadBoss) return;
        isDeadBoss = true;
        isMovingLeft = false;

        NotifyManagerOnDeath();

        Collider2D[] colliders = GetComponentsInChildren<Collider2D>(); // gets all colliders in the GameObject and its children
        foreach (Collider2D col in colliders)
        {
            col.enabled = false; // enable false so colliders won't stay active when explosion animation is on
        }

        if (bossPatternCoroutine != null) StopCoroutine(bossPatternCoroutine);

        ShowBossDeathVisualsRpc();
        StartCoroutine(DestroySequence()); // waits for the explosion animation to finish, then destroy the entire enemy boss parent object (which includes everything in EnemyBoss)
    }

    // enemy boss death visuals method
    [Rpc(SendTo.ClientsAndHost)]
    private void ShowBossDeathVisualsRpc()
    {
        SetExhaustStateLocal(ExhaustDirection.None); // no active exhaust

        // hides the spaceship visuals (sprite, exhausts) so it won't be seen after the explosion animation started
        if (bossSpaceshipVisuals != null)
        {
            bossSpaceshipVisuals.SetActive(false);
        }

        // enables the explosion animation gameObject
        if (bossExplosion != null)
        {
            bossExplosion.SetActive(true);
        }
    }

    [Rpc(SendTo.ClientsAndHost)]
    private void HideDeathVisualsClientRpc()
    {
        if (bossExplosion != null)
        {
            bossExplosion.SetActive(false);
        }
    }

    private IEnumerator DestroySequence()
    {
        yield return new WaitForSeconds(explosionDuration); // given duration for the Enemy Explosion set to Active before destroying the main parent enemy boss GameObject

        NetworkObject netObj = GetComponent<NetworkObject>();
        if (netObj != null && netObj.IsSpawned)
        {
            HideDeathVisualsClientRpc();
            netObj.Despawn(true);
        }
        else
        {
            Destroy(gameObject);
        }
    }
}