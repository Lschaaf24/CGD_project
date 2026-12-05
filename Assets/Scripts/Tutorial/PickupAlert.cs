using UnityEngine;

public class PickupAlert : MonoBehaviour
{


    public enum ItemType { Fish, Bucket }
    [SerializeField] private ItemType itemType;

    //private QuotaManager quotaManager;

    private TutorialStep manager;
    // Start is called once before the first execution of Update after the MonoBehaviour is created



    private void Awake()
    {
        manager = FindFirstObjectByType<TutorialStep>();
        //FindFirstObjectByType<TutorialStep>().FishPickedUpTutorial();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        if (itemType == ItemType.Fish && manager != null )
        {
            
            

            manager.FishPickedUpTutorial();
        }
       
      

    }

    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
