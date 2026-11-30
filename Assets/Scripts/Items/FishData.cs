using UnityEngine;

[CreateAssetMenu(fileName = "FishData", menuName = "Scriptable Objects/FishData")]
public class FishData : ItemData
{
    [SerializeField] private int minWeight = 1;
    [SerializeField] private int maxWeight = 12;
    [SerializeField] private bool isFish = true;

    [Header("size based on weight")]
    [SerializeField, Min(0.01f)] private float minimunScale = 0.75f;
    [SerializeField, Min(0.01f)] private float maximumScale = 3f;

    override public int GenerateWeight()
    {
        return Random.Range(minWeight, maxWeight);
    }

    public override int GetWeight()
    {
        return base.GetWeight();
    }

    public float GetScaleForWeight(int weight)
    {
        int largestWeight = Mathf.Max(minWeight, maxWeight - 1);

        float ratio = Mathf.InverseLerp(minWeight, largestWeight, weight);

        return Mathf.Lerp(minimunScale, maximumScale, ratio);
    }
        




}
