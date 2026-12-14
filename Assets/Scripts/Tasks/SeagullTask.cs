using UnityEngine;
using UnityEngine.UI;

public class SeagullTask : Task
{
    [SerializeField] private Slider sliderUI;

    private bool interacting = false;
    private float savePercentage;
    [SerializeField] private float saveGain = 20f;

    private SeagullBehavior seagullBehavior;

    private bool canStartTask = false;

    private void Start()
    {
        seagullBehavior = GetComponent<SeagullBehavior>();
    }

    protected override void BeginTask()
    {
        if (!canStartTask) return;
        base.BeginTask();
        sliderUI.gameObject.SetActive(true);
        sliderUI.value = savePercentage / 100f;
        interacting = true;
    }

    protected override void EndTask()
    {
        base.EndTask();
        sliderUI.gameObject.SetActive(false);
        savePercentage = 0f;
        interacting = false;
        seagullBehavior.DropItems(true);
    }

    public override void LeaveTask(PlayerController player)
    {
       
    }

    public override void TaskAction()
    {
        if (!interacting) return;
        
        savePercentage += saveGain;

        if (savePercentage >= 100)
        {
            isCompleted = true;
            EndTask();

        }
    }

    protected override void Update()
    {
        base.Update();

        if (seagullBehavior.startTask)
        {
            canStartTask = true;
        }

        if (interacting)
        {
            sliderUI.value = Mathf.Lerp(sliderUI.value, savePercentage / 100f, Time.deltaTime * 5f);
        }
    }
}
