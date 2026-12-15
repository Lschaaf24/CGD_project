using System;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UIElements;

public class SeagullBehavior : MonoBehaviour
{
    [Header("Detection")]
    [SerializeField] private float diveDistance = 2f;
    [SerializeField] private float pickupDistance = 1f;
    [SerializeField] private Transform holdItemPoint;

    [Header("Flight")]
    [SerializeField] private float moveSpeed = 5f;
    [SerializeField] private float diveSpeed = 5f;
    [SerializeField] private float acceleration = 2f;
    [SerializeField] private float rotationSpeed = 3f;

    [Header("Dive")]
    [SerializeField] private float diveHeight = 3f;
    [SerializeField] private float diveArc = 2f;

    [Header("Organic Movement")]
    [SerializeField] private float bobAmount = 0.2f;
    [SerializeField] private float bobSpeed = 2f;
    [SerializeField] private float bankingAmount = 25f;

    [Header("Pre-Dive Circling")]
    [SerializeField] private float preDiveDuration = 3f;
    [SerializeField] private float preDiveRadius = 3f;

    [Header("Collected Flight")]
    [SerializeField] private float collectedCircleHeight = 2f;
    [SerializeField] private float escapeHeight = 3f;
    [SerializeField] private float collectedWaitTime = 2f;
    [SerializeField] private float collectedRadius = 2.5f;

    [Header("Escape")]
    [SerializeField] private float escapeDuration = 2.5f;
    [SerializeField] private float escapeDistance = 8f;
    [SerializeField] private float escapeArcHeight = 2f;

    [Header("Orbit")]
    [SerializeField] private int orbitLoops = 2;
    //[SerializeField] private Transform centerMap;

    private float stateTimer;
    private Vector3 orbitCenter;


    private float orbitRadius;
    private float orbitHeight;
    private float orbitDuration;
    private float orbitStartAngle;

    private Vector3 curveP0;
    private Vector3 curveP1;
    private Vector3 curveP2;
    private Vector3 curveP3;


    private GameObject closestFish;
    private GameObject heldFish;

    private Transform player;

    public bool startTask;

    private Vector3 velocity;
    private float flightTime;

    private SeagullState currentState = SeagullState.chasing;

    public enum SeagullState
    {
        chasing,
        circling,
        diving,
        collected,
        escaping,

    }

    private void Start()
    {

    }


    public void Update()
    {
        flightTime += Time.deltaTime;

        if(currentState != SeagullState.collected && currentState != SeagullState.escaping)
        {
            FishDetection();
        }

        SeagullMovement();

    }

    private void FishDetection()
    {
        float closestDistance = float.MaxValue;
        closestFish = null;

        foreach (GameObject fish in GameObject.FindGameObjectsWithTag("Fish"))
        {
            float distanceToFish = Vector3.Distance(transform.position, fish.transform.position);

            if (distanceToFish < closestDistance)
            {
                closestDistance = distanceToFish;
                closestFish = fish;
            }

        }

        if (closestFish == null) return;
            
        orbitCenter = closestFish.transform.position;

        if(currentState == SeagullState.chasing && closestDistance <= diveDistance)
        {

            StartPreDive();

        }
        if(currentState == SeagullState.diving && closestDistance <= pickupDistance)
        {
            CollectFish();
        }
    }

    private void CollectFish()
    {
        if(closestFish == null) return;

        heldFish = closestFish;

        DropItems(false);

        currentState = SeagullState.collected;
        startTask = true;

        stateTimer = 0f;

        orbitRadius = collectedRadius;

        //Vector3 radialDirection = transform.right;
        //radialDirection.y = 0f;
        //radialDirection.Normalize();

        orbitCenter = orbitCenter + new Vector3(0, collectedCircleHeight, 0);

        //orbitStartAngle = Mathf.Atan2(radialDirection.z, radialDirection.x);
        orbitHeight = 0f;
        orbitDuration = collectedWaitTime;

        closestFish = null;
    }

    private void StartPreDive()
    {
        currentState = SeagullState.circling;
        stateTimer = 0f;

        orbitCenter = closestFish.transform.position;
        
        Vector3 offset = transform.position - orbitCenter;
        offset.y = 0;

        orbitRadius = Mathf.Max(offset.magnitude,preDiveRadius);
        orbitStartAngle = Mathf.Atan2(offset.z, preDiveRadius);
        orbitHeight = transform.position.y - orbitCenter.y;
        orbitDuration = preDiveDuration;
    }

    private void SeagullMovement()
    {
        switch (currentState)
        {
            case SeagullState.chasing:
                
                ChaseMovement();

                break;

            case SeagullState.circling:
                CircleBeforeDive();
                break;

            case SeagullState.diving:

                DiveMovement();
                
                break;

            case SeagullState.collected:
                
                CollectedMovement();

                break;

            case SeagullState.escaping:

                EscapeBezierMovement();

                break;

        }

    }

    private void CircleBeforeDive()
    {
        stateTimer += Time.deltaTime;

        float progress = Mathf.Clamp01(stateTimer / orbitDuration);

        progress *= orbitLoops;
        progress = Mathf.Repeat(progress, 1f);

        Vector3 target = EvaluateOrbit(progress);

        Vector3 direction = target - transform.position;

        transform.position = Vector3.Lerp(transform.position, target, Time.deltaTime);

        if (direction.sqrMagnitude > 0.001f)
        {
            Quaternion rotation = Quaternion.LookRotation(direction);

            transform.rotation = Quaternion.Slerp(transform.rotation, rotation, Time.deltaTime * rotationSpeed);
        }

        if (stateTimer >= orbitDuration)
        {
            currentState = SeagullState.diving;
        }
    }

    private void ChaseMovement()
    {
        if (closestFish == null) return;

        Vector3 target = closestFish.transform.position + Vector3.up * diveHeight;

        float bob = Mathf.Sin(flightTime * bobSpeed) * bobAmount;

        target.y += bob;

        MoveTowardsTarget(target, moveSpeed);
    }

    private void DiveMovement()
    {
        Vector3 fishPosition = closestFish.transform.position;

        Vector3 approachPosition = fishPosition + Vector3.up * diveHeight;

        Vector3 target = Vector3.Lerp(approachPosition, fishPosition, 0.65f);

        float swoop = Mathf.Sin(flightTime * 3f) * diveArc;
        target.y += swoop * 0.2f;

        MoveTowardsTarget(target, diveSpeed);
    }

    private void CollectedMovement()
    {
        stateTimer += Time.deltaTime;

        float progress = Mathf.Clamp01(stateTimer / orbitDuration);
        progress *= orbitLoops;
        progress = Mathf.Repeat(progress, 1f);

        Vector3 target = EvaluateOrbit(progress);

        Vector3 direction = target - transform.position;

        transform.position = Vector3.Lerp(transform.position, target, Time.deltaTime);

        if (direction.sqrMagnitude > 0.001f)
        {
            Quaternion rotation = Quaternion.LookRotation(direction);

            transform.rotation = Quaternion.Slerp(transform.rotation,rotation,Time.deltaTime * rotationSpeed);
        }

        if (stateTimer >= orbitDuration)
        {
            StartEscapeCurve();
        }
    }

    private void StartEscapeCurve()
    {
        currentState = SeagullState.escaping;

        stateTimer = 0f;

        curveP0 = transform.position;

        Vector3 forward = transform.forward;
        forward.y = 0f;
        forward.Normalize();

        curveP3 = curveP0 + forward * escapeDistance;
        curveP3.y = escapeHeight;
        curveP1 = curveP0 + forward * (escapeDistance * 0.3f);
        curveP1.y += escapeArcHeight;
        curveP2 = curveP3 - forward * (escapeDistance * 0.3f);
        curveP2.y += escapeArcHeight;

    }
    private void EscapeBezierMovement()
    {
        stateTimer += Time.deltaTime;

        float progress = Mathf.Clamp01(stateTimer / escapeDuration);

        float smoothProgress = Mathf.SmoothStep(0f, 1f, progress);

        Vector3 target = CalculateBezier(curveP0,curveP1,curveP2,curveP3,smoothProgress);

        Vector3 movement = target - transform.position;

        transform.position = target;

        if (movement.sqrMagnitude > 0.001f)
        {
            Quaternion rotation = Quaternion.LookRotation(movement);

            transform.rotation = Quaternion.Slerp(transform.rotation, rotation, Time.deltaTime * rotationSpeed);
        }

        if(progress >= 1f)
        {

            Destroy(heldFish);
            DropItems(true);
            Destroy(gameObject);

        } 
    }

    public void DropItems(bool drop)
    {
        if (drop)
        {
            if(player != null)
            {
                player.SetParent(null);
                player.GetComponent<PlayerController>().enabled = true;
                player.GetComponent<Rigidbody>().useGravity = true;
                player = null;
            }
            if(heldFish != null)
            {
                heldFish.transform.SetParent(null);
                heldFish.GetComponent<Collider>().enabled = true;
                heldFish = null;
            }
        }
        else
        {
            if (heldFish.transform.parent != null)
            {
                Transform playerTransform = heldFish.transform.parent;
                player = playerTransform;
                player.position = holdItemPoint.position;
                player.SetParent(holdItemPoint);
                player.GetComponent<PlayerController>().enabled = false;
                player.GetComponent<Rigidbody>().useGravity = false;
            }
            heldFish.transform.SetParent(transform);
            heldFish.transform.position = holdItemPoint.position;
            heldFish.GetComponent<Collider>().enabled = false;
        }
    }

    private void MoveTowardsTarget(Vector3 target, float speed)
    {
        Vector3 direction = (target - transform.position).normalized;

        Vector3 desiredVelocity = direction * speed;

        velocity = Vector3.Lerp(velocity, desiredVelocity, Time.deltaTime * acceleration);

        transform.position += velocity * Time.deltaTime;

        if (velocity.sqrMagnitude > 0.01f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(velocity.normalized,Vector3.up);

            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, Time.deltaTime * rotationSpeed);
        }

        // Bank the bird when turning.
        float turnAmount = Vector3.Cross(transform.forward, velocity.normalized).y;

        Quaternion bankRotation = Quaternion.Euler(0f, transform.eulerAngles.y, -turnAmount * bankingAmount);

        transform.rotation = Quaternion.Slerp(transform.rotation, bankRotation, Time.deltaTime * rotationSpeed);
    }

    //approximating a circular orbit with bezier curves for flight path
    private Vector3 EvaluateOrbit(float progress)
    {
        // Four Bezier segments make one complete circle.
        float segmentProgress = progress * 4f;

        int segment = Mathf.Min(Mathf.FloorToInt(segmentProgress), 3);

        float t = segmentProgress - segment;

        float angleStart = orbitStartAngle + segment * Mathf.PI / 2f;
        float angleEnd = orbitStartAngle + (segment + 1) * Mathf.PI / 2f;

        float k = 0.5522848f * orbitRadius;

        Vector3 p0 = OrbitPoint(angleStart);
        Vector3 p3 = OrbitPoint(angleEnd);

        Vector3 tangentStart = new Vector3(-Mathf.Sin(angleStart), 0,Mathf.Cos(angleStart));

        Vector3 tangentEnd = new Vector3(-Mathf.Sin(angleEnd), 0,Mathf.Cos(angleEnd));

        Vector3 p1 = p0 + tangentStart * k;
        Vector3 p2 = p3 - tangentEnd * k;

        return CalculateBezier(p0, p1, p2, p3, t);
    }

    private Vector3 OrbitPoint(float angle)
    {
        return orbitCenter + new Vector3(Mathf.Cos(angle) * orbitRadius, orbitHeight, Mathf.Sin(angle) * orbitRadius);
    }

    private Vector3 CalculateBezier(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
    {
        float u = 1f - t;

        return u * u * u * p0 +
               3f * u * u * t * p1 +
               3f * u * t * t * p2 +
               t * t * t * p3;
    }

    private void OnDrawGizmos()
    {
        Gizmos.DrawWireSphere(transform.position, diveDistance);
    }
}
