using UnityEngine;
using UnityEngine.Playables;

public class TutorialCutsceneController : MonoBehaviour
{
    public PlayableDirector director;
    public MonoBehaviour[] scriptsToDisable; 
    public GameObject[] uiToHide;            

    void OnEnable()
    {
        director.played += OnCutsceneStart; //Timeline starts playing
        director.stopped += OnCutsceneEnd;  // Timeline ends
    }

    void OnDisable()
    {
        director.played -= OnCutsceneStart;
        director.stopped -= OnCutsceneEnd;
    }

    void OnCutsceneStart(PlayableDirector d)
    {
        foreach (var s in scriptsToDisable) s.enabled = false; //Disables scripts
        foreach (var u in uiToHide) u.SetActive(false); // Disables UI
    }

    void OnCutsceneEnd(PlayableDirector d)
    {
        foreach (var s in scriptsToDisable) s.enabled = true; // Enables any scripts that were disabled
        foreach (var u in uiToHide) u.SetActive(true); // Enables any UI that was disabled
    }
}

