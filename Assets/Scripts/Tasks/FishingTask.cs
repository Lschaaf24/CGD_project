using System;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using FMODUnity;
using System.Collections;


public class FishingTask: Task
{
    float reelPercentage = 20;
    [SerializeField] float startReelPercentage = 20;
    [SerializeField] float reelGain = 7.5f;
    [SerializeField] float minInterval = 1.0f;
    [SerializeField] float maxInterval = 9.0f;
    [SerializeField] float minLossRate = 8.0f;
    [SerializeField] float maxLossRate = 12.0f;
    [SerializeField] float pulseSpeed = 500.0f;
    [SerializeField] GameObject waitingIcon;
    float lossRate = 10.0f;

    [SerializeField] Slider reelUI;
    

    bool reeling = false;

    [Header ("fishing opportunity timer")]
    [SerializeField, Min(1f)] private float opportunityDuration = 10f;

    private float opportunityElapsed = 0f;

    [Header("Fishing urgency warning")]
    [SerializeField, Min(0f)] private float warningDuration = 3f;
    [SerializeField] private Sprite warningSprite;
    [SerializeField, Min(0f)] private float shakeAngle = 8f;
    [SerializeField, Min(0f)] private float shakeFrequency = 6f;

    private Image readyIconImage;
    private Sprite normalReadySprite;
    private Quaternion normalReadyRotation;
    private bool warningActive;
    [Header ("Bait required prompt")]
    [SerializeField] private GameObject baitRequiredIcon;
    [SerializeField, Min(0.1f)] private float baitPromptDuration = 1.5f;
    private float baitPromptHideTime;


    float difference = 0;

    float lastInputTime = 0;
    float startTime = 0;

    int inputCount = 0;

    private void Awake()
    {
        HideBaitPrompt();

        reelUI.value = reelPercentage/100;
        interval += UnityEngine.Random.Range(-4, 4);
    }
    protected override void Update()
    {
        if (baitRequiredIcon != null && baitRequiredIcon.activeSelf &&
         (!taskReady || reeling || Time.time>= baitPromptHideTime))
         {
            HideBaitPrompt();
         }

        if (taskReady == false && persistentTask && isCompleted == true)
        {
            elapsed_time += Time.deltaTime;
            if (elapsed_time >= interval)
            {
                elapsed_time = 0.0f;
                taskReady = true;
                if (readyIcon) 
                {
                    readyIcon.SetActive(true);
                    waitingIcon.SetActive(false);
                }
                EventManager.Instance.ChangeCounter(EventManager.SceneCounter.ReadyRods, 1);
            }
        }

        // Count down only while nobody is interacting with the rod.
        if (taskReady && !reeling && engagedPlayers.Count == 0)
            {
            opportunityElapsed += Time.deltaTime;

            if (opportunityElapsed >= opportunityDuration)
                {
                ExpireFishingOpportunity();
                return;
                }
            }
        else
        {
            opportunityElapsed = 0f;
        }

        if (!reeling) return;

        float inputsPerSecond = inputCount / (Time.time - startTime);
        Debug.Log(inputsPerSecond);
        float lossValue = lossRate * Mathf.Lerp(2f, 0.8f, inputsPerSecond / 6) * playersRequired * Time.deltaTime; //The faster the player presses, the easier it is to reel
        if (reelPercentage >= lossValue) 
        {
            reelPercentage -= lossValue;
        }
        difference =  (reelPercentage / 100) - reelUI.value;
        reelUI.value = reelPercentage/100;
    }

    protected override void EndTask() 
    {
        base.EndTask();
        EventManager.Instance.ChangeCounter(EventManager.SceneCounter.ReadyRods, -1);
        EventManager.Instance.ChangeCounter(EventManager.SceneCounter.WeighingRequired, 1);
        reelUI.gameObject.SetActive(false);
        reelPercentage = startReelPercentage;
        reeling = false;
        inputCount = 0;
        interval = UnityEngine.Random.Range(minInterval, maxInterval);
        waitingIcon.SetActive(true);
        particleSystem.Play();
    }

    private void ExpireFishingOpportunity()
    {
        HideBaitPrompt();

        opportunityElapsed = 0f;
        elapsed_time = 0f;

        taskReady = false;
        isCompleted = true;

        interval = UnityEngine.Random.Range(minInterval, maxInterval);

        if (readyIcon != null)
            readyIcon.SetActive(false);

        if (waitingIcon != null)
            waitingIcon.SetActive(true);

        EventManager.Instance.ChangeCounter(
            EventManager.SceneCounter.ReadyRods, -1);
    }


    protected override void BeginTask() 
    {
        base.BeginTask();
        HideBaitPrompt();

        if (currentItem != null)
        {
            currentItem.gameObject.SetActive(false);
            Destroy(currentItem.gameObject);
            currentItem = null;
        }
        opportunityElapsed = 0f;
        ResetFishingWarning();

        reeling = true;
        reelUI.gameObject.SetActive(true);
        lossRate = UnityEngine.Random.Range(minLossRate, maxLossRate);
        startTime = Time.time; 
         
        SoundManager.PlaySound(SoundType.FishStart);
        
    }

    public override void TaskAction() 
    {
        if (!reeling) return;
        reelPercentage += reelGain;
        inputCount++;
        lastInputTime = Time.time;
        if(reelPercentage >= 100) 
        {
            isCompleted = true;
            EndTask();
           
            SoundManager.PlaySound(SoundType.Splash);
            
        }
    }

    public override void LeaveTask(PlayerController player)
    {
        base.LeaveTask(player);
        if (reeling) 
        {
            inputCount = 0;
            reeling = false;
            reelUI.gameObject.SetActive(false);
            if (readyIcon) 
            {
                readyIcon.gameObject.SetActive(true);
            }

            reelPercentage = startReelPercentage;
        }

    }

    public void PulseIconScale(GameObject handle) 
    {
        if (!reeling) return;

        float frameError = Time.deltaTime * pulseSpeed;
        if(handle.transform.localScale.x > 2) 
        {
            handle.transform.localScale -= (Vector3.one / 20) * frameError;
        }
        else if (difference > 0) 
        {
            handle.transform.localScale += (Vector3.one / 1.6f) * frameError;
        }
        else
        {
            Debug.Log("Error: " + frameError);
            float smooth = Mathf.Lerp(0, 1, (Time.time - lastInputTime) / 0.8f);

            float offsetX = Mathf.Sin(reelPercentage * 180f * Mathf.Deg2Rad) * smooth;
            float angleZ = Mathf.Sin(reelPercentage * 90f * Mathf.Deg2Rad) * 10f * smooth;

            RectTransform rect = handle.GetComponent<RectTransform>();
            rect.anchoredPosition = new Vector2(offsetX, rect.anchoredPosition.y);
            handle.transform.eulerAngles = new Vector3(0f, 0f, angleZ);
        }
        handle.transform.localScale = Vector3.one * Mathf.Clamp(handle.transform.localScale.x, 2, 3);
    }

    protected override void OnRequiredItemMissing()
    {
       // Debug.Log("Bait prompt on " + name + ". Icon assigned: " + (baitRequiredIcon != null));

        if (baitRequiredIcon == null) return;
        baitPromptHideTime = Time.time + baitPromptDuration;
        baitRequiredIcon.SetActive(true);
    
    }
    private void HideBaitPrompt()
    {
        if (baitRequiredIcon != null)
        {
            baitRequiredIcon.SetActive(false);
        }
        baitPromptHideTime = 0f;
    }




    private void LateUpdate()
        {
            if (readyIcon == null)
            return;

            if (readyIconImage == null)
            {
                readyIconImage = readyIcon.GetComponent<Image>();

                if (readyIconImage == null)
                return;

                normalReadySprite = readyIconImage.sprite;
                normalReadyRotation = readyIcon.transform.localRotation;
            }

            float timeRemaining = opportunityDuration - opportunityElapsed;

            bool shouldWarn = 
            taskReady &&
            !reeling &&
            engagedPlayers.Count == 0 &&
            readyIcon.activeInHierarchy &&
            timeRemaining > 0f &&
            timeRemaining <= warningDuration;

             if (!shouldWarn)
            {
                ResetFishingWarning();
                return;
            }

            if (!warningActive)
            {
                warningActive = true;

                if (warningSprite != null)
                    readyIconImage.sprite = warningSprite;
            }

            // Rotate slightly from side to side.
            // ScreenSpaceIcon continues handling the position.
            float angle = Mathf.Sin(opportunityElapsed * shakeFrequency * 2f * Mathf.PI ) * shakeAngle;

            readyIcon.transform.localRotation =
                normalReadyRotation * Quaternion.Euler(0f, 0f, angle);

         }

    private void ResetFishingWarning()
    {
        if (!warningActive)
            return;

        if (readyIconImage != null)
            readyIconImage.sprite = normalReadySprite;

        if (readyIcon != null)
            readyIcon.transform.localRotation = normalReadyRotation;
        
        warningActive = false;

    }

    private void OnDisable()
    {   
        HideBaitPrompt();
        ResetFishingWarning();
    }

}
