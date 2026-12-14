using UnityEngine;
using System.Collections;
using TMPro;
using System;

public class TutorialStep : MonoBehaviour
{

    [System.Serializable]
    public class StepUI 
    {
        public GameObject text;
        public GameObject light;
        public void Set(bool on) 
        {
        if(text!=null) text.SetActive(on);
        if(light!=null) light.SetActive(on);
        
        
        }
    
    }

    // Different steps in the tutorial
    [SerializeField] private StepUI RodReady;
    [SerializeField] private StepUI reeling;
    [SerializeField] private StepUI caught;      
    [SerializeField] private StepUI fishPickup;    
    [SerializeField] private StepUI bucketPickup;

    [SerializeField] private float caughtDuration = 6f;
    [SerializeField] private float pickupDuration = 8f;

    // Tracks which tutorial steps have been done
    private bool rodReadyDone, reelingDone, caughtDone, fishDone, bucketDone;
    private StepUI current; // stores whichever tutorial is active
    private Coroutine hideRoutine;

    private void OnEnable()
    {
        FishingTask.OnRodReady += HandleRodReady;
        FishingTask.OnReelStarted += HandleReelStarted;
        FishingTask.OnFishCaught += HandleFishCaught;

    }

    private void OnDisable()
    {
        FishingTask.OnRodReady -= HandleRodReady;
        FishingTask.OnReelStarted -= HandleReelStarted;
        FishingTask.OnFishCaught -= HandleFishCaught;
    }
    private void Start()
    {
        RodReady.Set(false);
        reeling.Set(false);
        caught.Set(false);
        fishPickup.Set(false);
        bucketPickup.Set(false);
    }
    private void HandleRodReady()
    {
        if (rodReadyDone) return;
        rodReadyDone = true;
        Show(RodReady);
    }
    private void HandleReelStarted()
    {
        if (reelingDone) return;
        reelingDone = true;
        Show(reeling);
    }

    private void HandleFishCaught()
    {
        if (caughtDone) return;
        caughtDone = true;
        Show(caught, caughtDuration);
    }
    public void ItemPickedUp(PickupAlert.ItemType type)
    {
        switch (type)
        {
            case PickupAlert.ItemType.Fish:
                if (fishDone) return;
                fishDone = true;
                Show(fishPickup, pickupDuration);
                break;

            case PickupAlert.ItemType.Bucket:
                if (bucketDone) return;
                bucketDone = true;
                Show(bucketPickup, pickupDuration);
                break;
        }
    }
    private void Show(StepUI step, float duration = 0f)
    {
        if (hideRoutine != null) StopCoroutine(hideRoutine);
        if (current != null) current.Set(false);

        current = step;
        current.Set(true);

        if (duration > 0f) hideRoutine = StartCoroutine(HideAfter(step, duration));
    }
    private IEnumerator HideAfter(StepUI step, float duration)
    {
        yield return new WaitForSeconds(duration);
        step.Set(false);
        if (current == step) current = null;
        hideRoutine = null;
    }


}
