using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class PlayerInput : MonoBehaviour {

    [SerializeField] InputActionAsset inputAsset;
    InputAction moveInput;
    int moveValue;
    PlayerMovement playerMovement;

    InputAction jumpInput;
    InputAction upInput;
    InputAction downInput;
    InputAction runInput;

    [SerializeField] float slideJumpForce;
    [SerializeField] float slideJumpSpeed;

    void Start() {
        playerMovement = GetComponent<PlayerMovement>();
        moveInput = inputAsset.FindActionMap("Player").FindAction("Movement");
        jumpInput = inputAsset.FindActionMap("Player").FindAction("Jump");
        upInput = inputAsset.FindActionMap("Player").FindAction("Up");
        downInput = inputAsset.FindActionMap("Player").FindAction("Down");
        runInput = inputAsset.FindActionMap("Player").FindAction("Run");
    }

    // Update is called once per frame
    void Update() {

        if(!playerMovement.slammingTowardsGround) {
            if (moveInput.ReadValue<Vector2>().magnitude < 0.1f) {
                moveValue = 0;
            }

            playerMovement.moveInput = moveValue;
        }

        jumpInput.started += context => {
            if (playerMovement.OnGround() && !playerMovement.isSliding && !playerMovement.slammingTowardsGround) {
                playerMovement.isJumping = true;
                playerMovement.JumpInitial();
                playerMovement.hasKicked = false;
            } else if(playerMovement.isSliding) {
                playerMovement.SlideJump(slideJumpSpeed, slideJumpForce);
            } else if(!playerMovement.OnGround() && playerMovement.moveInput != 0 && !playerMovement.hasKicked && !playerMovement.slammingTowardsGround) {
                playerMovement.AirKick();
            }
        };

        jumpInput.canceled += context => {
            playerMovement.isJumping = false;
        };

        upInput.started += context => {
            playerMovement.holdingUp = true;
        };

        upInput.canceled += context => {
            playerMovement.holdingUp = false;
        };

        downInput.started += context => {
            playerMovement.holdingDown = true;
        };

        downInput.canceled += context => {
            playerMovement.holdingDown = false;
        };

        runInput.started += context => {
            playerMovement.holdingRun = true;
        };

        runInput.canceled += context => {
            playerMovement.holdingRun = false;
        };

    }

    // Called when directional movement is detected
    public void OnMovement(InputValue value) {
        moveValue = (int)value.Get<Vector2>().x;
    }

    public void OnDash() {
        playerMovement.StartDash();
    }

    public void OnSlide() {
        if(playerMovement.OnGround() && !playerMovement.isSliding) {
            playerMovement.StopDash();
            playerMovement.isSliding = true;
            if (playerMovement.SpeedNearZero()) {
                playerMovement.AddSpeed(2);
            }
        }
    }

    public void OnSlam() {
        playerMovement.GroundSlam();
    }

    public void OnRestart() {
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void OnStartGame() {
        if(SceneManager.GetActiveScene().name.Equals("Title")) {
            SceneManager.LoadScene("Tutorial");
        }
    }

}
