using UnityEngine;
using System.Collections;
using TMPro;
using System;

public class TutorialStep : MonoBehaviour
{

    [SerializeField] private GameObject fishLight;
    [SerializeField] private GameObject fishText;
    [SerializeField] private Color matchColor = Color.green;
    [SerializeField] private Color noMatchColor = Color.red;
   
    [SerializeField] private DialogueTyper dialogue;
   
    private Light lightComponent;

    // [SerializeField] private GameObject bucketLight;
    //[SerializeField] private GameObject bucketText;


    [SerializeField] private float textDuration = 8f;
    [SerializeField] private float lightDuration = 4f;

    private void Awake()
    {
        lightComponent = fishLight.GetComponentInChildren<Light>(true);
    }
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    public void Start()
    {
        fishLight.SetActive(false);
        fishText.SetActive(false);
        string dialoguet = "Well done";
        dialogue.StartDialogue(dialoguet);
        fishText.SetActive(false);

        //bucketLight.SetActive(false);
        //bucketText.SetActive(false);
    }
    public void FishPickedUpTutorial() 
    {
        StopAllCoroutines();
        //fishLight.SetActive(true);
      //  StartCoroutine(ShowText(fishText));
        StartCoroutine(RunFishStep());

    }
    private IEnumerator RunFishStep()
    {
        fishLight.SetActive(true);
        fishText.SetActive(true);

        yield return new WaitForSeconds(textDuration);
        dialogue.StartDialogue("Well Done");


        fishText.SetActive(false);
        fishLight.SetActive(false);
    }

    private IEnumerator ShowText(GameObject text)
    {
        text.SetActive(true);
        yield return new WaitForSeconds(textDuration);
        text.SetActive(false);
    }
    // Update is called once per frame
    void Update()
    {
        
    }
    
}
