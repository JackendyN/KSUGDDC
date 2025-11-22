using System;
using UnityEngine;
using UnityEngine.SceneManagement;

public class PlayerMovement : MonoBehaviour {

    Rigidbody2D rb;
    BoxCollider2D bc;

    // [SerializeField] means it can be seen and changed in the editor without having to make the variable public. 
    [SerializeField] float speed = 0;
    [SerializeField] float defaultSpeed = 5; // Don't change at runtime.
    float trueDefault;
    [SerializeField] float accelerationRate;

    bool inSpeedDecline;
    [HideInInspector] public bool holdingRun;

    [HideInInspector] public int moveInput; // This variable is public, as the "PlayerInput" component needs to be able to change it.
    bool isMoving;

    [HideInInspector] public bool isJumping;
    [Space(15)] // This is for spacing within the Unity Editor, looks nicer
    [SerializeField] float jumpForce;
    [SerializeField] float initialJump;
    [SerializeField] Transform feetPos;
    [SerializeField] float feetRadius;
    [SerializeField] LayerMask groundLayer;
    bool onGround;
    float airTime;
    [SerializeField] float jumpTime = 0.45f;
    [SerializeField] float airDrag;

    [HideInInspector] public bool holdingUp;
    [HideInInspector] public bool holdingDown;
    bool isDashing;
    [Space(15)]
    [SerializeField] float dashSpeedIncrease;
    [SerializeField] float dashTime;
    float dTimer;
    [SerializeField] GameObject hand; // temporary dash indicator, will be removed when we have actual sprites.
    [SerializeField] Transform grabPosition;
    [SerializeField] float grabSpeedBoost;
    [SerializeField] float grabBoostTime;
    bool hasGrabbed;
    float timeSinceGrab;
    GameObject grabbedEnemy;
    [SerializeField] float throwForce;
    [SerializeField] float throwJumpForce;
    [SerializeField] float airGrabVelocity;

    bool hasBoost;
    float tempBoostLength;
    float tempBoostTimer;

    [Space(15)]
    [SerializeField] float kickSpeed;
    [SerializeField] float kickAir;
    [HideInInspector] public bool hasKicked;
    bool hasWallKicked;

    [HideInInspector] public bool isSliding;
    bool underCeiling;
    [SerializeField] float ceilingCheck;
    [SerializeField] SpriteRenderer slidingSprite;

    [HideInInspector] public bool slammingTowardsGround;
    [Space(15)]
    [SerializeField] float groundForce;
    [SerializeField] float slamJump;
    bool onBreakableGround;
    [SerializeField] LayerMask breakableGround;

    float previousVelocity;

    Vector2 respawnPoint;

    // Upon scene initialization
    void Start() {
        rb = GetComponent<Rigidbody2D>();
        bc = GetComponent<BoxCollider2D>();
        trueDefault = defaultSpeed;
        respawnPoint = transform.position;
    }

    // FixedUpdate is called at a fixed rate, regardless of FPS
    void FixedUpdate() {

        if((!inSpeedDecline || (inSpeedDecline && holdingRun)) && !isSliding && !slammingTowardsGround) {
            if (isMoving) { // Moving under normal conditions
                if (Mathf.Abs(speed) < defaultSpeed) { // Making sure the base speed is not surpassed normally. There will be times where it will be, but we're not there yet.
                    speed += (accelerationRate / 100) * moveInput;
                } else {
                    if (speed * moveInput < 0) { // In case the player reached top speed and wants to change direction
                        speed += (accelerationRate / 100) * moveInput;
                    }
                }

                if (moveInput * CurrentDirection() < 0) { // If the player is moving in a direction and starts pulling in the opposite direction
                    speed += (accelerationRate / 110) * moveInput;
                }

            } else {
                if (SpeedNearZero()) { // For coming to a stop when no direction is being held
                    speed = 0;
                } else {
                    speed -= (accelerationRate / 80) * CurrentDirection();
                }
            }

        } else if(isSliding && onGround) { // Sliding
            GetComponent<SpriteRenderer>().enabled = false; // temporary visual indicator
            slidingSprite.enabled = true;

            speed -= (accelerationRate / 200) * CurrentDirection();
            bc.offset = new(0, -0.63f); // Specifics from manual edits in editor, will be adjusted for actual size
            bc.size = new(1, 0.75f);
            if(SpeedNearZero()) {
                underCeiling = Physics2D.Raycast(transform.position, Vector2.up, ceilingCheck);
                if(underCeiling) {
                    AddSpeed(2.5f);
                } else {
                    StopSlide();
                }
            }

        } else if(slammingTowardsGround && (onGround || onBreakableGround)) { // Hitting the ground when slamming
            if(onBreakableGround) {
                Collider2D ground = Physics2D.OverlapCircle(feetPos.position, feetRadius, breakableGround);
                Destroy(ground.gameObject);
                slammingTowardsGround = false;
                rb.linearVelocityY /= 1.8f;
            } else {
                rb.linearVelocityY = 0;
                rb.AddForceY(slamJump);
                slammingTowardsGround = false;
            }
            // transform.localScale = new Vector2(transform.localScale.x * CurrentDirection(), transform.localScale.y);

        } else { // For deceleration in an instance of going above default speed
            speed -= (accelerationRate / 160) * CurrentDirection();

            if (!onGround && AtMaxSpeed()) {
                speed -= airDrag;
            }

            if (moveInput * CurrentDirection() < 0) { // Copy of a segment, just over here
                speed += (accelerationRate / 65) * moveInput;
            }

            if (Mathf.Abs(speed) <= trueDefault) {
                defaultSpeed = trueDefault;
                inSpeedDecline = false;
            }
        }

        if (isJumping && airTime <= jumpTime) { // Jumping
            rb.AddForce(jumpForce * Vector2.up);
            airTime += Time.deltaTime;
        } else if (onGround) {
            airTime = 0;
        }

        if(isDashing) { // While dashing
            timeSinceGrab += Time.deltaTime;
            if(dTimer <= 0) {
                StopDash();
            } else {
                dTimer -= Time.deltaTime;
            }

            if(CurrentDirection() != moveInput) {
                StopDash();
                tempBoostTimer = 100;
            }

        }

        if(hasBoost) { // Any kind of speed boost
            if(tempBoostTimer >= tempBoostLength) {
                EnterSpeedDecline();
            } else {
                tempBoostTimer += Time.deltaTime;
            }
        }

        if(hasKicked && OnGround()) {
            hasKicked = false;
            hasWallKicked = false;
        }

        if(previousVelocity != 0 && rb.linearVelocityX == 0 && !SpeedNearZero() && !isDashing && !hasWallKicked) { // Hitting a wall
            speed = 0;
        }

        if(speed > 40) { speed = 40; } // speed cap
        rb.linearVelocity = new Vector2(speed, rb.linearVelocityY); // Setting the velocity after manipulating speed
        previousVelocity = rb.linearVelocityX;

        if(!SpeedNearZero() && !slammingTowardsGround) {
            transform.localScale = new Vector2(CurrentDirection(), transform.localScale.y);
        } 

    }

    // Update is called once per frame
    void Update() {
        onGround = Physics2D.OverlapCircle(feetPos.position, feetRadius, groundLayer);
        onBreakableGround = Physics2D.OverlapCircle(feetPos.position, feetRadius, breakableGround);
        isMoving = (moveInput != 0); // Since this is related to input, this is called as much as the FPS allows, for the game to not feel unresponsive
    }

    public int CurrentDirection() {
        if(!SpeedNearZero()) {
            return (int)(Mathf.Abs(speed) / speed);
        } else {
            return 1;
        }
    }

    public bool SpeedNearZero() => (speed < 0.1 && speed > -0.1);
    bool AtMaxSpeed() => Mathf.Abs(speed) >= defaultSpeed;
    public bool OnGround() => onGround || onBreakableGround;

    public void JumpInitial() {
        rb.AddForceY(initialJump);
    }

    public void StartDash() {

        if(hasGrabbed) { 
            Throw();
            return;
        }

        if(!isDashing && !holdingRun) {
            if (isSliding && !onGround) {
                SpeedBoost(5.5f, 0.8f);
                rb.AddForceY(500);
                StopSlide();
            } else if(!isSliding) {
                timeSinceGrab = 0;
                SpeedBoost(dashSpeedIncrease, dashTime);
                dTimer = dashTime;
                hand.SetActive(true);
                hasKicked = false;
                isDashing = true;
            }
        } 
    }

    public void StopDash() {
        isDashing = false;
        hand.SetActive(false);
        timeSinceGrab = 0;
        inSpeedDecline = true;
    }

    void GrabEnemy(Collision2D col) {
        if (!hasGrabbed) {
            grabbedEnemy = col.gameObject;
            grabbedEnemy.transform.SetParent(this.transform);
            grabbedEnemy.transform.position = grabPosition.position;
            hasGrabbed = true;
            SpeedBoost(grabSpeedBoost, grabBoostTime);

            if (!onGround) {
                rb.linearVelocityY = airGrabVelocity;
            }

        } else {
            if (onGround && timeSinceGrab < 1) {
                GameObject hitEnemy = col.gameObject;
                Rigidbody2D hitRb = hitEnemy.GetComponent<Rigidbody2D>();
                hitEnemy.GetComponent<CircleCollider2D>().enabled = false;
                hitRb.bodyType = RigidbodyType2D.Dynamic;
                hitRb.AddForce(new Vector2(500 * CurrentDirection(), 200));
                SpeedBoost(2, 0.8f);
                dTimer += 0.6f;
                timeSinceGrab = 0;
            }
        }
    }

    void Throw() {
        Rigidbody2D enemyRB = grabbedEnemy.GetComponent<Rigidbody2D>();
        grabbedEnemy.GetComponent<CircleCollider2D>().enabled = false; // circle collider because thats what the current "enemy" has, changing to box later
        grabbedEnemy.transform.SetParent(null);
        hasGrabbed = false;
        enemyRB.bodyType = RigidbodyType2D.Dynamic; // not permanent, only until we have actual enemies
        if(holdingUp && onGround) {
            enemyRB.AddForceY(throwForce * 2);
        } else if(holdingDown && !onGround) {
            enemyRB.AddForceY(-throwForce * 2);
            rb.linearVelocityY = 0;
            rb.AddForceY(throwJumpForce);
        }

        if ((moveInput * CurrentDirection()) < 0) {
            enemyRB.AddForceX(throwForce * -CurrentDirection());
            SpeedBoost(5, 0.5f);
        } else if(moveInput != 0) {
            if(!(holdingDown && !onGround)) {
                enemyRB.AddForceX(throwForce * CurrentDirection());
            }
            AddSpeed(-3);
        } else {
            if (!(holdingDown && !onGround)) {
                enemyRB.AddForceX(throwForce * 1.5f * (Mathf.Abs(transform.localScale.x)) / transform.localScale.x);
            }
        }

    }

    public void SlideJump(float speed, float force) {
        underCeiling = Physics2D.Raycast(transform.position, Vector2.up, ceilingCheck);
        if (!underCeiling) {
            SpeedBoost(speed, 0.25f);
            rb.AddForceY(force);
            StopSlide();
        }
    }

    public void StopSlide() {
        bc.offset = Vector2.zero;
        bc.size = new(1, 2);
        GetComponent<SpriteRenderer>().enabled = true;
        slidingSprite.enabled = false;
        isSliding = false;
    }

    public void AirKick() {
        isJumping = false;
        rb.linearVelocityY = 0;
        if (moveInput != CurrentDirection() && !hasWallKicked) { 
            speed *= -1; // Instant redirection
            transform.localScale = new Vector2(transform.localScale.x * -1, transform.localScale.y);
        }
        SpeedBoost(kickSpeed, 0.5f);
        rb.linearVelocityY = 0;
        rb.AddForceY(kickAir);
        hasKicked = true;
    }

    public void GroundSlam() {
        if(!slammingTowardsGround && !onGround) {
            slammingTowardsGround = true;
            isJumping = false;
            speed = 0;
            rb.linearVelocityY = 0;
            rb.AddForceY(-groundForce);
        }
    }

    public void SpeedBoost(float boost, float time) {
        speed += boost * CurrentDirection();
        defaultSpeed += boost;
        tempBoostLength += time;
        hasBoost = true;
    }

    public void AddSpeed(float addedSpeed) { // For directly adding speed without the mechanics of a speed boost, be very careful when choosing to use this
        speed += addedSpeed * CurrentDirection();
    }

    void EnterSpeedDecline() {
        inSpeedDecline = true;
        defaultSpeed = trueDefault;
        tempBoostTimer = 0;
        tempBoostLength = 0;
        hasBoost = false;
    }

    void OnCollisionEnter2D(Collision2D collision) {
        if(collision.gameObject.CompareTag("Enemy") && isDashing) {  
            GrabEnemy(collision);

        } else if(collision.gameObject.CompareTag("Enemy") && isSliding) { // Launching an enemy when sliding
            GameObject hitEnemy = collision.gameObject;
            Rigidbody2D hitRb = hitEnemy.GetComponent<Rigidbody2D>();
            hitRb.bodyType = RigidbodyType2D.Dynamic;
            hitRb.AddForce(new Vector2(250 * CurrentDirection(), 500));
            dTimer += 0.6f;

        } else if(collision.gameObject.CompareTag("Wall") && hasKicked) {
            speed *= -1;
            EnterSpeedDecline();
            if (Mathf.Abs(speed) < defaultSpeed) {
                speed = defaultSpeed * CurrentDirection();
            } else if(Mathf.Abs(speed) > 9) {
                speed *= 0.6f;
            }
            rb.linearVelocityY = 0;
            rb.AddForceY(kickAir * 1.2f);
            transform.localScale = new Vector2(transform.localScale.x * -1, transform.localScale.y);
            hasWallKicked = true;
            hasKicked = false;

        } else if(collision.gameObject.CompareTag("Enemy") && (hasGrabbed || isDashing) && !onGround) {
            Throw();
            GrabEnemy(collision);
        }
    }

    void OnTriggerEnter2D(Collider2D collision) {
        if(collision.CompareTag("DeathPlane")) {
            transform.position = respawnPoint;
            speed = 0;
        } else if(collision.CompareTag("Checkpoint")) {
            respawnPoint = collision.transform.position;
        } else if(collision.CompareTag("Restart")) {
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }
    }

    void OnDrawGizmosSelected() {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(feetPos.position, feetRadius);
        Gizmos.DrawRay(transform.position, Vector2.up * ceilingCheck);
    }

}
