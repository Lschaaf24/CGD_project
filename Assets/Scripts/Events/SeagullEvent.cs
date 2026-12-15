using UnityEngine;
using System.Collections.Generic;

public class SeagullEvent : GameEvent
{
    [SerializeField] private GameObject seagullPrefab;
    [SerializeField] private List<Transform> seagullSpawnPoints;

    public override void StartEvent()
    {
        isActive = true;

        GameObject[] fish = GameObject.FindGameObjectsWithTag("Fish");

        if(fish.Length > 0)
        {
            GameObject seagull = Instantiate(seagullPrefab);
            int i = Random.Range(0, seagullSpawnPoints.Count - 1);
            Transform spawnPoint = seagullSpawnPoints[i];
            seagull.transform.position = spawnPoint.position;

        }

    }
    public override void EndEvent()
    {
        isActive = false;
    }

}
