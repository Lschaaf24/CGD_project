using System;
using System.Runtime.CompilerServices;
using UnityEngine;
using FMODUnity;

public enum SoundType
{
     FishStart,
     Basket, 
     FishPickup,
     Splash,
}

public struct SoundList
{
    [HideInInspector] public string name;
    public EventReference[] sounds;
}
public class SoundManager : MonoBehaviour
{
    public static SoundManager instance;

    [SerializeField] SoundList[] soundlist;

    private void OnEnable()
    {
        string[] audionames = Enum.GetNames(typeof(SoundType));

        if (soundlist == null || soundlist.Length != audionames.Length)
        {
            Array.Resize(ref soundlist, audionames.Length);
        }

        for (int i = 0; i < audionames.Length; i++)
        {
            soundlist[i].name = audionames[i];
        }
    }

    void Awake()
    {
        instance = this;
    }


<<<<<<< Updated upstream
   

    public static void PlaySound(SoundType sound, float volume = 1, int index = 0)
    {
       // int index = (int)sound;
       int typeIndex = (int)sound;

=======
    public static void PlaySound(SoundType sound, float volume = 1, int index = 0)
    {
       // int index = (int)sound;
       int typeIndex = (int)sound;

>>>>>>> Stashed changes
        EventReference[] events = instance.soundlist[typeIndex].sounds;
        index = Mathf.Clamp(index, 0, events.Length - 1);

        if (events[index].IsNull) { return; }

        if (events.Length == 0)
            return;

        FMOD.Studio.EventInstance inst = RuntimeManager.CreateInstance(events[index]);
        inst.setVolume(Mathf.Clamp01(volume));
        inst.start();
        inst.release();
<<<<<<< Updated upstream
     
=======
      //  RuntimeManager.PlayOneShot(events[index]);
>>>>>>> Stashed changes
    }
    //public static void PlaySound(SoundType sound, int soundIndex = 0)
    //{
    //    //int index = (int)sound;
    //    var event = instance.soundList [(int)sound].sounds;
    //if(event == null || event.length == 0){ return; }
    //if(soundIndex<0 || soundIndex >= event.length){ return; }

    //RuntimeManager.PlayOneShot(event[soundIndex]);

    //}
    //public static void PlaySound(SoundType sound, float volume = 1)
    //{
    //    int index = (int)sound;

    //    EventReference[] events = instance.soundlist[index].sounds;

    //    if (events.Length == 0)
    //        return;

    //    RuntimeManager.PlayOneShot(events[0]);
    //}
}
