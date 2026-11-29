using UnityEngine;
using System.Collections.Generic;

public class SeagullEvent : GameEvent
{
    [SerializeField] private GameObject seagullPrefab;
    [SerializeField] private List<Transform> seagullSpawnPoints;

    public override void StartEvent()
    {
        isActive = true;
    }
    public override void EndEvent()
    {
        isActive = false;
    }

}
