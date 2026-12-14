using UnityEngine;

public class PickupAlert : MonoBehaviour
{
    public enum ItemType { Fish, Bucket }
    [SerializeField] private ItemType itemType;
    
    private TutorialStep manager;
   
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
          //  manager.FishPickedUpTutorial();
            manager.ItemPickedUp(itemType);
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
