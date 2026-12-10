using System;
using System.Collections;
using UnityEngine;


public class ObstacleMove : MonoBehaviour
{
    [SerializeField] private LayerMask cargoLayer;


    Vector3 direction;

    float netAcceleration;
    float gravityAcceleration;


    float angle = 0.0f;

    [Range(0, 10)]
    [SerializeField] float gravity = 9.81f;

    [SerializeField] float frictionCoefficient = 0.03f;

    float currentSpeed = 0.0f;

    [SerializeField] bool canFall = false;

    [SerializeField] bool slidePaused = false;

    private float blockedDirection = 0f;

    float externalForce = 0.0f;



    void Start()
    {
        direction = Vector3.right;
       // direction = (endTrans.position - startTrans.position).normalized;
    }

    void FixedUpdate()
    {
        float rawAngle = Camera.main.transform.eulerAngles.z;
        if (rawAngle > 180f) rawAngle -= 360f;
        angle = rawAngle;
        float rad = angle * Mathf.Deg2Rad;

        gravityAcceleration = Mathf.Sin(rad) * gravity;

        float maxFrictionAcceleration = Mathf.Abs(Mathf.Cos(rad)) * gravity * frictionCoefficient;

        float drivingAcceleration = gravityAcceleration + externalForce;


        if (Mathf.Abs(currentSpeed) > 0.01f)
        {
            netAcceleration = drivingAcceleration - (Mathf.Sign(currentSpeed) * maxFrictionAcceleration);
        }
        else
        {
            if (Mathf.Abs(drivingAcceleration) > maxFrictionAcceleration)
            {
                netAcceleration = drivingAcceleration - (Mathf.Sign(drivingAcceleration) * maxFrictionAcceleration);
            }
            else
            {
                currentSpeed = 0f;
                netAcceleration = 0f;
            }
        }

        if (slidePaused)
        {
            if (drivingAcceleration * blockedDirection < -0.05f)
            {
                slidePaused = false;
                blockedDirection = 0f;
            }
            else
            {
                return;
            }
        }

        bool fightingMomentum = (externalForce != 0f) && (Mathf.Sign(externalForce) != Mathf.Sign(currentSpeed));
        float effectivePull = fightingMomentum ? externalForce * 1.75f : externalForce;

        currentSpeed += netAcceleration * Time.fixedDeltaTime;

        currentSpeed = Mathf.Clamp(currentSpeed, -2.5f, 2.5f); 
        externalForce = 0;


        transform.position += direction * currentSpeed  * Time.fixedDeltaTime;

   

    }

    private void HandleCollision(Collision collision) 
    {
        if((cargoLayer.value & (1 << collision.gameObject.layer)) != 0)
        {
            if(collision.contactCount > 0)
            {
                ContactPoint contact = collision.GetContact(0);
                float normalAlongPath = Vector3.Dot(contact.normal, direction);
 
                if(Mathf.Abs(normalAlongPath) > 0.5f) 
                {
                    float intoObstacleDir = -Mathf.Sign(normalAlongPath);

                    if(contact.separation < 0f) 
                    {
                        transform.position += contact.normal * (-contact.separation + 0.005f);
                    }

                    bool pushingInto = (currentSpeed * intoObstacleDir > 0.001f) || (netAcceleration * intoObstacleDir > 0.001f);

                    if(!slidePaused && pushingInto) 
                    {
                        blockedDirection = intoObstacleDir;
                        slidePaused = true;
                        currentSpeed = 0f;
                    }
                }
            }            
            return;
        }

        if (slidePaused) return;

        PlayerController player = collision.gameObject.GetComponent<PlayerController>();
        if (player == null) return;
        if (player.GetIsStunned()) return;

        Vector3 displacement = player.transform.position - transform.position;
        float dot = Vector3.Dot(displacement.normalized, direction * Mathf.Sign(currentSpeed));
        if (dot > 0.7071f && MathF.Abs(currentSpeed) > 0.75f)
        {
            //player.stunPlayer();
        }
    }
    private void OnCollisionEnter(Collision collision)
    {
        HandleCollision(collision);
    }

    private void OnCollisionStay(Collision collision)
    {
        HandleCollision(collision);
    }


    public void PauseSlide() 
    {
        slidePaused = true;

        if (Mathf.Abs(currentSpeed) > 0.001f)
            blockedDirection = Mathf.Sign(currentSpeed);
        else if (Mathf.Abs(netAcceleration) > 0.001f)
            blockedDirection = Mathf.Sign(netAcceleration);
        else
            blockedDirection = 1f;

        currentSpeed = 0;
        return;
    }

    public void ResetSlide() 
    {
        netAcceleration = 0;
        currentSpeed = 0;
        slidePaused = false;
    }

    public bool IsPaused() { return slidePaused; }

    public Vector3 GetVelocity() {  return currentSpeed * direction; }

    public void ApplyForce(Vector3 force) 
    {
        externalForce = Vector3.Dot(force, direction) / (direction.magnitude);
    }
}
