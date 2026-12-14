using System;
using System.Collections;
using UnityEngine;

public class DeathBox : MonoBehaviour
{
    private Transform objectToRespawn;
    [SerializeField] private GameObject respawnPos;
    public event Action<Item> OnFishEntered;
    public event Action<CargoBox> OnCargoEntered;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    private void OnTriggerEnter(Collider other)
    {
        other.GetComponent<ObstacleMove>()?.ResetSlide();

        if (other.TryGetComponent<BucketItem>(out _))
        {
            StartCoroutine(RespawnObject(other.transform,respawnPos.transform));
            return;
        }

        if (other.CompareTag("Player"))
        {
            StartCoroutine(RespawnObject(other.transform,other.GetComponent<PlayerController>().GetPlayerSpawnPoint()));
            return;
        }

        if (other.TryGetComponent(out Item item) && item.GetItemData() is FishData)
        {
            OnFishEntered?.Invoke(item);
            Destroy(other.gameObject);
            return;
        }

        var cargo = other.GetComponentInParent<CargoBox>();
        if (cargo != null)
        {
            OnCargoEntered?.Invoke(cargo);
            //StartCoroutine(RespawnObject(other.transform));

            Destroy(cargo.gameObject);
            return;
        }

        Destroy(other.gameObject);
    }

    

    private IEnumerator RespawnObject(Transform go,Transform respawn)
    {
        yield return new WaitForSeconds(1);

        if (go == null)
            yield return null;

        go.position = respawn.position;
        if (go.GetComponent<Rigidbody>() != null)
        {
            go.GetComponent<Rigidbody>().linearVelocity = Vector3.zero;
        }


        yield return null;

    }


}

