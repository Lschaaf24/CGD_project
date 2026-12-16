using System;
using UnityEngine;

public class CargoBox : MonoBehaviour
{
    public event Action<CargoBox, Item> OnFishDeposited;

    public Quota Quota { get; private set; }

    public void init(Quota quota)
    {
        Quota = quota;
    }

    public void DepositFish(CargoBox box, Item item) 
    {
        OnFishDeposited?.Invoke(box, item);
    }


}
