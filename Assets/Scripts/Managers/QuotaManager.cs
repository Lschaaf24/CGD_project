using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using Random = UnityEngine.Random;

public class QuotaManager : MonoBehaviour
{
    public static QuotaManager instance;

    public event Action<QuotaDataSO> OnQuotaCompleted;
    public event Action<QuotaDataSO> OnQuotaFailed;
    public event Action<Quota> OnQuotaAdded;
    public event Action<Quota> OnQuotaRemoved;
    public event Action OnQuotaSDGFailed;
    public event Action OnQuotaSDGPassed;
    [Header("Refs")]
    //[SerializeField] private BasketTask basket;
    [SerializeField] private DeathBox deathbox;
    [SerializeField] private CanvasGroup captainUI;
    [SerializeField] private TMP_Text captainWeightTxt;
    [SerializeField] private TMP_Text captainProgressTxt;

    [Header("CargoBox")]
    [SerializeField] private CargoBox boxPrefab;
    [SerializeField] private Transform boxSpawnPoint; //STILL NEEDS TO RANDOMLY GENERATED OR HARDCODED

    [Header("Quota Settings")]
    [SerializeField] private List<QuotaDataSO> availableQuotas;
    [SerializeField] private Quota quotaPrefab;
    [SerializeField] private int maxQuotas = 5;

    [Header("Captain Speech")]
    [SerializeField] private float fadeInTime = 0.5f;
    [SerializeField] private float holdTime = 3f;
    [SerializeField] private float fadeOutTime = 0.5f;

    private bool captainBusy;

    private readonly List<Quota> activeQuotas = new();
    private readonly Dictionary<Quota, CargoBox> boxes = new();
    private bool acceptingQuotas = true;

    public int ActiveCount => activeQuotas.Count;


    private void Awake()
    {
        instance = this;
    }
    private void Start()
    {
        maxQuotas = GameManager.instance.GetLevelDataSO().getQuotaLimit();
        captainUI.alpha = 0f;
    }
    public bool TryRandomGenerateQuota() //Generates a quota from the start
    {
        if (!acceptingQuotas || captainBusy) return false;
        if (activeQuotas.Count >= maxQuotas) return false;

        var data = availableQuotas[Random.Range(0, availableQuotas.Count)];
        StartCoroutine(AnnounceThenAddQuota(data));
        return true;

    }
    private IEnumerator AnnounceThenAddQuota(QuotaDataSO data) // Makes the captain say the quota before the quotaUI is displayed
    {
        captainBusy = true;

        captainWeightTxt.text = $"{data.getWeightMin()} - {data.getWeightMax()}";
        captainProgressTxt.text = $"{data.getTargetNum()}x";

        yield return FadeCaptain(0f, 1f, fadeInTime);
        yield return new WaitForSeconds(holdTime);
        yield return FadeCaptain(1f, 0f, fadeOutTime);

        captainBusy = false;

        if (!acceptingQuotas) yield break;

        AddQuota(data);
    }
    private IEnumerator FadeCaptain(float from, float to, float duration)//UI for captain speech bubble
    {
        float t = 0f;
        while (t < duration)
        {
            t += Time.deltaTime;
            captainUI.alpha = Mathf.Lerp(from, to, t / duration);
            yield return null;
        }
        captainUI.alpha = to;
    }
    private void AddQuota(QuotaDataSO data) //Quota prefab is instantiated into the game so quota is added to the list of active quotas
    {
        var quota = Instantiate(quotaPrefab);
        quota.Init(data);

        var box = Instantiate(boxPrefab, boxSpawnPoint.position, boxSpawnPoint.rotation);
        box.init(quota);
        box.OnFishDeposited += HandleFishDeposited;

        boxes.Add(quota, box);

        quota.OnCompleted += HandleCompleted;
        quota.OnFailed += HandleFailed;
        quota.OnSDGPassed += HandleSDGPass;

        activeQuotas.Add(quota);
        OnQuotaAdded?.Invoke(quota);
    }


    private void HandleCompleted(Quota quota) //called by quota script when player completes a quota fully
    {
        Remove(quota);
        OnQuotaCompleted?.Invoke(quota.Data); // called into scorechecker and gamemanager
    }
    private void HandleFailed(Quota quota) //called by quota script if player fails to complete the quota via time running out
    {
        Remove(quota);
        OnQuotaFailed?.Invoke(quota.Data); // called into scorechecker and gamemanager
    }

    private void HandleSDGPass()
    {
        OnQuotaSDGPassed?.Invoke();
    }

    private void Remove(Quota quota) //when removing quotas it needs to disable all subscriptions for invoking functions and needs to removed from the active quotas list and then is
    {
        quota.OnCompleted -= HandleCompleted;
        quota.OnFailed -= HandleFailed;
        quota.OnSDGPassed -= HandleSDGPass;

        if (boxes.TryGetValue(quota, out var box))
        {
            boxes.Remove(quota);
            if (box != null)
            {
                box.OnFishDeposited -= HandleFishDeposited;
                Destroy(box.gameObject);
            }
        }
        activeQuotas.Remove(quota);
        OnQuotaRemoved?.Invoke(quota); //called into quota UI to remove itself
        Destroy(quota.gameObject);
    }
    public bool MatchesActiveQuotas(Item item) // checks all quotas to see if the item fish can be accepted
    {
        foreach(var quota in activeQuotas.ToArray())
        {
            if(quota.Accepts(item)) return true;
        }
        return false;
    }

    void OnEnable() // used for basket invokes and SDG scoring via fish and cargo going off the ship
    {
        //basket.OnFishCollected += HandleFishCollected;
        deathbox.OnFishEntered += HandleFishRelease;
        deathbox.OnCargoEntered += HandleCargoReleased;
    }

    void OnDisable() // used for when the quotamanager is ever removed so the subscriptions remove themselves
    {
        //basket.OnFishCollected -= HandleFishCollected;
        deathbox.OnFishEntered -= HandleFishRelease;
        deathbox.OnCargoEntered -= HandleCargoReleased;
    }
    public void HandleFishCollected(Item item) //handles fish being thrown into the basket
    {
        bool accepted = false;
        foreach (var quota in activeQuotas.ToArray())//goes through each quota
        {
            if (quota.TryAddProgress(item)) { accepted = true; break; } //checks if that quotas progress can be increased
        }

        if (!accepted) OnQuotaSDGFailed?.Invoke();//if the fish isnt accepted by any quotas then the sdg is called and the progess of any quotas is not increased
    }

    private void HandleFishRelease(Item fish)// handles fish being thrown off the boat
    {
        if (MatchesActiveQuotas(fish)) OnQuotaSDGFailed?.Invoke();//if fish is within the quota boundary the SDG score is decreased
        else OnQuotaSDGPassed?.Invoke(); //else SDG score is increased
    }
    private void HandleCargoReleased(CargoBox box) //handles when cargo box is colliding with deathbox which will lower SDG score
    {
        OnQuotaSDGFailed?.Invoke();

        if(box.Quota != null && boxes.ContainsKey(box.Quota))
        {
            var data = box.Quota.Data;
            Remove(box.Quota);
            OnQuotaFailed?.Invoke(data);
        }

    }

    private void HandleFishDeposited(CargoBox box,Item fish)
    {
        if (box.Quota == null || !boxes.ContainsKey(box.Quota)) return;

        Vector3 prevBoxPos = box.transform.position;
        bool accepted = box.Quota.TryAddProgress(fish);

        if (!accepted) OnQuotaSDGFailed?.Invoke();


        Destroy(fish);
    }

    public void ClearAll() //when all quotas need to be cleared or coroutines need to be stopped
    {
        acceptingQuotas = false;
        StopAllCoroutines();
        captainBusy = false;
        captainUI.alpha = 0f;

        for (int i = activeQuotas.Count - 1; i >= 0; i--)
            Remove(activeQuotas[i]);
    }


}
