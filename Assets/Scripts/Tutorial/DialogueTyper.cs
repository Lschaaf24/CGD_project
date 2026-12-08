using UnityEngine;
using System.Collections;
using TMPro;
using System;

public class DialogueTyper : MonoBehaviour
{
    float charactersPerSecond = 90f;    // Start is called once before the first execution of Update after the MonoBehaviour is created
  
    public TextMeshProUGUI dialogueText;

   private IEnumerator TypeTextUncapped(string line) 
    {
        float timer = 0;
        float interval = 1 / charactersPerSecond;
        string textBuffer = null;
        char[] chars = line.ToCharArray();
        int i = 0;
        while (i < chars.Length)
        {
        if(timer< Time.deltaTime)
        {
                textBuffer += chars[i];
                dialogueText.text = textBuffer;
                timer += interval;
                i++;
        }
        else 
        {
                timer-= interval;
               yield return null;
        }

        }
    }
    public void StartDialogue(string Dialogueline) 
    {
        StopAllCoroutines();
        StartCoroutine(TypeTextUncapped(Dialogueline));
    }
}
