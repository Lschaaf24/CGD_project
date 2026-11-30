using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UI;

public class SeagullTask : Task
{
    [SerializeField] private Slider sliderUI;

    private bool interacting = false;
    private float savePercentage;
    [SerializeField] private float saveGain = 20f;


    protected override void BeginTask()
    {
        base.BeginTask();
        sliderUI.gameObject.SetActive(true);
        interacting = true;
    }

    protected override void EndTask()
    {
        base.EndTask();
        sliderUI.gameObject.SetActive(true);
        interacting = false;
    }

    public override void LeaveTask(PlayerController player)
    {
        base.LeaveTask(player);
        if (interacting)
        {
            interacting = false;
        }
    }

    public override void TaskAction()
    {
        if (!interacting) return;
        savePercentage += saveGain;
        //inputCount++;
        //lastInputTime = Time.time;

        if (savePercentage >= 100)
        {
            isCompleted = true;
            EndTask();

        }
    }

    protected override void Update()
    {
        base.Update();
    }
}
