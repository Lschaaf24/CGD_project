using System.Collections;
using TMPro;
using Unity.IO.LowLevel.Unsafe;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.DualShock;
using UnityEngine.UI;

public class PlayerController : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float moveSpeed = 1f;
    [SerializeField] private float hopForce = 0.5f;
    [SerializeField] private float dashForce = 1f;
    [SerializeField] private float slideSpeed = 2f;
    [SerializeField] private float slideDuration = 1.0f;
    [SerializeField] private float slideCooldown = 0.5f;
    [SerializeField] private float slipForce = 1f;
    [SerializeField] private float stunDuration = 2f;

    [Range(0,20)]
    [SerializeField] private float pullForce = 10.0f;

    [Header("Item Interaction")]
    [SerializeField] private LayerMask interactionLayers;
    [SerializeField] private float interactionRadius = 0.1f;
    [SerializeField] private float extendedInteractionRadius = 0.5f;
    [SerializeField] private float itemThrowHeight = 1f;
    [SerializeField] private float itemThrowSpeed = 10f;

    [Header("Visuals")]
    [SerializeField] private GameObject stunParticlePrefab;
    [SerializeField] private GameObject slideParticleEffect;
    [SerializeField] private GameObject hat;
    [SerializeField] private ScreenSpaceIcon playstationInputIcon;
    [SerializeField] private ScreenSpaceIcon xboxInputIcon;
    [SerializeField] private GameObject weightDisplay;
    
    private ScreenSpaceIcon inputIcon;
    private ThrowIndication throwIndication;

    private float slideTimer;
    private bool inTask = false;
    private bool isSliding = false;
    private bool isStunned = false;

    private Item heldItem = null;

    private PlayerInput playerInput;
    private InputAction throwAction;

    private Vector2 movementInput = Vector2.zero;
    private Vector3 moveDirection;
    private Vector3 lastMoveDirection;
    private Vector3 throwDirection;
    private Rigidbody rb;

    private GameObject closestObject = null;
    private GameObject interactedObject = null;
    private GameObject grabbedBox = null;


    private bool isChargingThrow;


    [SerializeField] private Animator animator;

    [SerializeField] private Transform fishSocket;


    [SerializeField] private Transform spawnPoint;
   

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        playerInput = GetComponent<PlayerInput>();
        throwIndication = GetComponentInChildren<ThrowIndication>();
    }
    private void OnEnable()
    {
        throwAction = playerInput.actions["Throw"];
        throwAction.started += OnThrowStarted;
        throwAction.canceled += OnThrowCanceled;
    }

    private void OnDisable()
    {
        throwAction.started -= OnThrowStarted;
        throwAction.canceled -= OnThrowCanceled;
        
    }
    
    //Item throwing handled in item script, this input calls the charge throw to start
    private void OnThrowStarted(InputAction.CallbackContext context)
    {
        if (heldItem == null) return;

        isChargingThrow = true;
        heldItem.BeginCharge();
    }

    //When the input is released the item gets the throw direction and forces from the player and is called to throw
    private void OnThrowCanceled(InputAction.CallbackContext context)
    {
        if (heldItem == null || !isChargingThrow) return;

        isChargingThrow = false;
        if (throwDirection.sqrMagnitude < 0.01f)
        {
            throwDirection = throwIndication.GetCurrentDirection();
        }

        BucketItem bucket = heldItem.GetComponent<BucketItem>();
        bool keepHeldItem = (bucket != null && bucket.GetIsFull());

        if (!keepHeldItem)
        {
            heldItem.GetComponent<Collider>().enabled = true;

   

        }

        heldItem.SetThrower(this);
        heldItem.ReleaseCharge(throwDirection, itemThrowHeight, itemThrowSpeed);

        if (!keepHeldItem)
        {
            heldItem = null;
        }
        
    }

    //Basic get movement input and direction
    public void OnMove(InputValue value)
    {
        movementInput = value.Get<Vector2>();

        //lastMoveDirection is used to keep last input direction when player is sliding or slipping
        lastMoveDirection = moveDirection;
    }

    public void OnGrab(InputValue value) 
    {
        if(closestObject ==  null) return;
        if(interactedObject == null) 
        {
            ObstacleMove slidingBox = closestObject.GetComponent<ObstacleMove>();
            if (slidingBox && heldItem == null) 
            {
                if (value.isPressed) 
                {
                    grabbedBox = slidingBox.gameObject;
                    //slidingBox.ResetSlide();
                }

            }
            if (!value.isPressed)
            {
                grabbedBox = null;
            }
        }
    }

    //Interaction input for the closest object/ interactable to the player
    public void OnInteract(InputValue value)
    {
        if (closestObject == null) return;
        Task task;
        Item item;
        CargoBox box;
        if (interactedObject == null) 
        {
            task = closestObject.GetComponent<Task>();
            item = closestObject.GetComponent<Item>();
            box = closestObject.GetComponent<CargoBox>();
            
            if (box && heldItem != null && heldItem.isFish) 
            {
                box.DepositFish(box, heldItem);
                heldItem = null;
            }
            else if(item)
            {
                ReceiveItem(item);
            }
            else if (task && !inTask)
            {
                if (task.EnterTask(this)) 
                {
                    //Player is now occupied by task so inTask must be set to true
                    inTask = true;
                    interactedObject = closestObject;

                }
            }
            inputIcon.targetObject = null;
            inputIcon.gameObject.SetActive(false);

            return;
        }
      
        task = interactedObject.GetComponent<Task>();
        if (task != null) 
        {
            task.TaskAction();
        }
    }

    //slide input
    public void OnSlide(InputValue value)
    {
        if (!isSliding && moveDirection.magnitude > 0.1f && !isChargingThrow && grabbedBox == null)
        {
            StartCoroutine(StartSlide());
        }
    }
    
    //Slide coroutine adds an initial force then continues that velocity for duration of slide then waits for colldown before another slide
    private IEnumerator StartSlide()
    { 
        isSliding = true;

        GameObject slideEffect = Instantiate(slideParticleEffect, transform.position, Quaternion.LookRotation(-moveDirection.normalized), transform);

        rb.AddForce(moveDirection * dashForce + Vector3.up * hopForce, ForceMode.Impulse);

        yield return new WaitForSeconds(0.2f);

        slideTimer = 0.0f;
        while (slideTimer < slideDuration)
        {
            Vector3 slideDirection = lastMoveDirection * slideSpeed;
            Vector3 velocity = rb.linearVelocity;
            velocity = new Vector3(Mathf.Lerp(velocity.x, slideDirection.x, 12f * Time.fixedDeltaTime), velocity.y, Mathf.Lerp(velocity.z, slideDirection.z, 12f * Time.fixedDeltaTime));
            rb.linearVelocity = velocity;

            slideTimer += Time.deltaTime;

            yield return null;
        }

        
        yield return new WaitForSeconds(slideCooldown);

        Destroy(slideEffect);

        isSliding = false;
    }

    //slip when collision with water and player is not
    public void slip()
    {
        if (!isSliding && !isStunned)
        {
            rb.AddForce(moveDirection * dashForce, ForceMode.Impulse);
        }
    }

    
    private void FixedUpdate()
    {
        // updates the animator speed using horizontal movement 
        if (animator != null)
        {
            float horizontalSpeed = new Vector3(rb.linearVelocity.x, 0.0f, rb.linearVelocity.z).magnitude;
            animator.SetFloat("Speed", horizontalSpeed);
            animator.SetBool("Throwing", isChargingThrow);
            animator.SetBool("HasFish", heldItem != null);
        }

        InteractionDetection();
        if (isSliding || isStunned) return;

        if (isChargingThrow)
        {
            //update throw indications when charging throw and get the throw direction
            throwIndication.gameObject.SetActive(true);
            throwIndication.UpdateChargeMeter(heldItem.GetChargeRatio());
            throwIndication.UpdateArrowDirection(new Vector3(movementInput.x, 0, movementInput.y));
            throwDirection = new Vector3(movementInput.x, 0, movementInput.y);
            return;
        }
        else
        {
            throwIndication.gameObject.SetActive(false);
            throwIndication.UpdateChargeMeter(0f);
        }

        //handles movement input and moves the player

        moveDirection = new Vector3(movementInput.x, 0.0f, movementInput.y);
        Vector3 walkingDirection = moveDirection * moveSpeed;

        Vector3 velocity = rb.linearVelocity;

        velocity = new Vector3(Mathf.Lerp(velocity.x, walkingDirection.x, 12f * Time.fixedDeltaTime), velocity.y , Mathf.Lerp(velocity.z, walkingDirection.z, 12f * Time.fixedDeltaTime));

        rb.linearVelocity = velocity;

        if (grabbedBox) 
        {
            ObstacleMove box = grabbedBox.GetComponent<ObstacleMove>();
            box.ApplyForce(walkingDirection * pullForce );
            Vector3 boxVelocity = box.GetVelocity();
            rb.linearVelocity = new Vector3(boxVelocity.x, rb.linearVelocity.y, boxVelocity.z);

        }

        

        // Rotate the player to face the movement direction
        if (moveDirection.sqrMagnitude > 0.001f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(moveDirection, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, 15f * Time.fixedDeltaTime);
        }

    }

    //Detects the closest interactable object to the player and sets the input icon to that object
    private void InteractionDetection()
    {
        Collider[] colliders = Physics.OverlapSphere(transform.position, interactionRadius, interactionLayers);

        Collider[] extendedColliders = Physics.OverlapSphere(transform.position, extendedInteractionRadius, interactionLayers);

        GameObject newClosest = null;
        float shortestDistancesSqr = float.MaxValue;
        int highestPriority = -1;

        foreach(Collider collider in colliders) 
        {
            GameObject obj = collider.gameObject;
            float sqrDist = (obj.transform.position - transform.position).sqrMagnitude;

            int priority = 0;

            //if (obj.GetComponent<ObstacleMove>() != null  && !(obj.GetComponent<ObstacleMove>().IsPaused())) 
            //{
            //    priority = 2;
            //}

            if(obj.GetComponent<CargoBox>() != null) 
            {
                priority = 2;
            }
            else if(obj.GetComponent<Item>()!= null) 
            {
                priority = 1;
            }
            else if(obj.GetComponent<Task>() != null) 
            {
                priority = 0;
            }

            CheckInteraction(obj, priority, sqrDist, ref newClosest, ref shortestDistancesSqr, ref highestPriority);


            //if (priority > highestPriority) 
            //{
            //    highestPriority = priority;
            //    shortestDistancesSqr = sqrDist;
            //    newClosest = obj;
            //}
            //else if(priority == highestPriority) 
            //{
            //    if(sqrDist < shortestDistancesSqr) 
            //    {
            //        shortestDistancesSqr = sqrDist;
            //        newClosest = obj;
            //    }
            //}
        }

        foreach (Collider collider in extendedColliders)
        {
            GameObject obj = collider.gameObject;
            if(obj.GetComponent<SeagullTask>() == null) continue;

            float sqrDist = (obj.transform.position - transform.position).sqrMagnitude;

            int priority = 3;

            CheckInteraction(obj, priority, sqrDist, ref newClosest, ref shortestDistancesSqr, ref highestPriority);
        }

        closestObject = newClosest;

        if (closestObject != null)
        {
            if (closestObject.GetComponent<Task>()) 
            {
                if (!closestObject.GetComponent<Task>().IsReady()) return;

                BucketItem bucket = GetHeldItem()?.GetComponent<BucketItem>();
                if (closestObject.GetComponent<RepairTask>() && !bucket) return;
                if (!closestObject.GetComponent<RepairTask>() && 
                !closestObject.GetComponent<FishingTask>() && GetHeldItem()) return; 

            }
            if (closestObject.GetComponent<CargoBox>() && (heldItem == null || (heldItem != null && !heldItem.isFish))) return; 
        
            inputIcon.targetObject = closestObject.transform;
            inputIcon.gameObject.SetActive(true);
            inputIcon.transform.SetAsLastSibling();
        }
        else 
        {
            inputIcon.targetObject = null;
            inputIcon.gameObject.SetActive(false);
        }

        if(closestObject == null && inTask && interactedObject != null) 
        {
            interactedObject.GetComponent<Task>()?.LeaveTask(this);
        }
    }

    private void CheckInteraction(GameObject obj, int priority, float sqrDist, ref GameObject newClosest, ref float shortestDistancesSqr, ref int highestPriority)
    {
        if (priority > highestPriority)
        {
            highestPriority = priority;
            shortestDistancesSqr = sqrDist;
            newClosest = obj;
        }
        else if (priority == highestPriority && sqrDist < shortestDistancesSqr)
        {
            shortestDistancesSqr = sqrDist;
            newClosest = obj;
        }
    }

    private void OnDrawGizmos()
    {
        Gizmos.DrawWireSphere(transform.position, interactionRadius);
        Gizmos.DrawWireSphere(transform.position, extendedInteractionRadius);
    }

    public void TaskEject() 
    {
        inTask = false;
        interactedObject = null;
    }

    //Receives an item and sets it as the held item, disables its collider and sets its parent to the player
    public void ReceiveItem(Item item)
    {
        if (heldItem != null) 
        {
            heldItem.transform.SetParent(null);
            heldItem.GetComponent<Collider>().enabled = true;
        }

        item.ResetThrowerCollision();

        // sets the fish item to the empty hand of the parent object

        /*item.transform.SetParent(transform, false);*/
        item.transform.SetParent(fishSocket, false);
        /*item.transform.localPosition = Vector3.zero;
        item.transform.localRotation = Quaternion.identity;*/
        heldItem = item;
        heldItem.GetComponent<Collider>().enabled = false;

        if (heldItem.isFish)
        {

            weightDisplay.SetActive(true);
            int weight = (int)heldItem.GetWeight();
            weightDisplay.GetComponentInChildren<TMP_Text>().text = weight.ToString("0");
            StartCoroutine(WeightIconTimer(1));
        }

    }

    public Item SwapItem(Item item, Transform senderTransform) 
    {
        isChargingThrow = false; // to cancel the throw charing event when bait is handed to rod -> limit game errors

        if (throwIndication != null)
        {
            throwIndication.UpdateChargeMeter(0f);
            throwIndication.gameObject.SetActive(false);
        }
        
        
        if (item != null) 
        {
            item.transform.SetParent(transform, false);
            item.GetComponent<Collider>().enabled = false;
        }
        if (heldItem != null) 
        {
            heldItem.transform.SetParent(senderTransform, false);
            heldItem.GetComponent<Collider>().enabled = true;
        }

        Item temp = heldItem;
        heldItem = item;

        return temp;

    }   


    
    public void stunPlayer()
    {
        if (!isStunned)
        {
            StartCoroutine(StunCoroutine(stunDuration));
        }
    }

    //stun disables player movement and actions for duration
    private IEnumerator StunCoroutine(float duration)
    {
        Instantiate(stunParticlePrefab, transform.position + Vector3.up * 1.5f, Quaternion.LookRotation(Vector3.up), transform);
        float timer = 0f;
        while (timer < duration)
        {
            isStunned = true;
            timer += Time.deltaTime;
            yield return null;
        }
        isStunned = false;
    }

    public Item GetHeldItem() 
    {
        return heldItem;
    }

    public Item TakeItem() 
    {
        Item item = heldItem;
        heldItem = null;
        return item;
    }

    public bool GetIsStunned() 
    {
        return isStunned;
    }

    public MeshRenderer GetHatRenderer() 
    {
        if (hat == null) return null;
        return hat.GetComponent<MeshRenderer>();
    }

    IEnumerator WeightIconTimer(float duration)
    {
        yield return new WaitForSeconds(duration);
        weightDisplay.SetActive(false);       
    }

    public void AssignControllerType(Gamepad gamepad) 
    {
        if (Gamepad.current is DualSenseGamepadHID dualSense || Gamepad.current is DualShockGamepad) 
        {
            inputIcon = playstationInputIcon;
            return;
        }

            inputIcon = xboxInputIcon;
        
    }

    public Transform GetPlayerSpawnPoint()
    {
        return spawnPoint;
    }

    public void SetPlayerSpawnPoint(Transform spawn)
    {
        spawnPoint = spawn;
    }

}
