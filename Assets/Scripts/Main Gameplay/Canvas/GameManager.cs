using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using Unity.Netcode;

public class GameManager : NetworkBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("UI Canvas Elements")]
    [SerializeField] private GameObject winPanel; // You Win Panel
    [SerializeField] private GameObject losePanel; // You Lose Panel


    [Header("Game State")]
    private int activeEnemyCount = 0; // variable for current Enemy count
    private int alivePlayers = 2; // total active players, set to 2 for 2 players
    private bool isGameOver = false; 

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }


    public override void OnNetworkSpawn()
    {
        SetWinLosePanel();
        if (IsServer) 
        {
            GetEnemyCount();
        }
        
        Time.timeScale = 1f; // set to 1f everytime the MainGameScene gets loaded
    }

    void SetWinLosePanel()
    {
        if (winPanel != null) winPanel.SetActive(false); 
        if (losePanel != null) losePanel.SetActive(false);
    }

    void GetEnemyCount()
    {
        // automatically count all pre-placed scene enemies via listing all Game Objects with tag "Enemy"
        GameObject[] enemies1 = GameObject.FindGameObjectsWithTag("Enemy1");
        GameObject[] enemies2 = GameObject.FindGameObjectsWithTag("Enemy2");
        GameObject[] enemies3 = GameObject.FindGameObjectsWithTag("Enemy3");
        GameObject[] enemies4 = GameObject.FindGameObjectsWithTag("Enemy4");
        GameObject[] bombs = GameObject.FindGameObjectsWithTag("Bomb");
        GameObject[] bosses = GameObject.FindGameObjectsWithTag("Boss");
        activeEnemyCount = enemies1.Length + enemies2.Length + enemies3.Length + enemies4.Length + bombs.Length + bosses.Length; // sets initial Enemy count via length gathered from the List
        Debug.Log(activeEnemyCount);
    }

    // method to decrease current enemy count and trigger Win
    public void UnregisterEnemy()
    {
        if (!IsServer) return;

        if (isGameOver) return;

        activeEnemyCount--;

        if (activeEnemyCount <= 0)
        {
            TriggerWin();
        }
    }

    // method to decrease player count and trigger Lose
    public void RegisterPlayerDeath()
    {
        if (!IsServer) return;
        
        if (isGameOver) return;

        alivePlayers--;

        if (alivePlayers <= 0)
        {
            TriggerLose();
        }
    }

    // trigger Player Win method
    public void TriggerWin()
    {
        if (!IsServer) return;

        if (isGameOver) return;
        isGameOver = true;

        // wait 0.7f before freezing so Enemy/Player explosions can finish playing
        StartCoroutine(ShowEndGameSequence(true, 0.7f));
    }

    // trigger Player Lose method
    public void TriggerLose()
    {
        if (!IsServer) return;

        if (isGameOver) return;
        isGameOver = true;

        // wait 0.7f before freezing so death explosion can finish playing
        StartCoroutine(ShowEndGameSequence(false, 0.7f));
    }

    // delay sequence allowing explosion animations to complete before setting timeScale = 0
    private IEnumerator ShowEndGameSequence(bool isWin, float delaySeconds)
    {
        yield return new WaitForSeconds(delaySeconds);

        ShowEndGameUIClientRpc(isWin);
    }

    [Rpc(SendTo.ClientsAndHost)]
    private void ShowEndGameUIClientRpc(bool isWin)
    {
        GameObject panelToShow = isWin ? winPanel : losePanel;

        if (panelToShow != null) panelToShow.SetActive(true);
        Time.timeScale = 0f; // freeze game after the explosion finishes
    }

    // Main Menu Button OnClick() event
    public void LoadMainMenu()
    {
        Time.timeScale = 1f; // unpauses gameplay time before switching scenes

        NetworkMainMenuController.IsReturningFromGame = true;

        if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening)
        {
            NetworkManager.Singleton.Shutdown();
        }

        // load the Main Menu scene directly
        SceneManager.LoadScene("MainMenuScene");
    }
}