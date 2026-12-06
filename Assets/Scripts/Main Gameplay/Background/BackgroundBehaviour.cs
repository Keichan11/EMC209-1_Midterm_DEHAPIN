using UnityEngine;

public class BackgroundBehaviour : MonoBehaviour
{
    public static BackgroundBehaviour Instance { get; private set; }

    [Header("Movement")]
    private float scrollSpeed = 0.25f; // scroll speed for the background
    private bool isScrolling = true; // reference bool variable for indication if the background is still scrolling 

    private float bgAnimSpeed = 0.5f;

    [SerializeField] private Transform[] backgroundPanels; // backgrounds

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
    
    void Start()
    {
        // automatically grab children if the array is empty
        if (backgroundPanels == null || backgroundPanels.Length == 0)
        {
            int childCount = transform.childCount;
            backgroundPanels = new Transform[childCount];
            for (int i = 0; i < childCount; i++)
            {
                backgroundPanels[i] = transform.GetChild(i);
            }
        }

        BackgroundAnimationSpeed();
    }

    void Update()
    {
        if (!isScrolling) return; 

        foreach (Transform panel in backgroundPanels)
        {
            // move left continuously
            panel.position += Vector3.left * scrollSpeed * Time.deltaTime;
        }
    }

    private void BackgroundAnimationSpeed()
    {
        if (backgroundPanels == null) return;

        foreach (Transform panel in backgroundPanels)
        {
            if (panel == null) continue;

            Animator anim = panel.GetComponent<Animator>();
            
            anim.speed = bgAnimSpeed;
        }
    }

    public void StopScrolling()
    {
        isScrolling = false;
    }
}