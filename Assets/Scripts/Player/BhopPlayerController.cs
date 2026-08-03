using System;
using UnityEngine;
using BhopGame.Audio;
using BhopGame.Utils;
using BhopGame.UI;
using BhopGame.Core;
using BhopGame.Maps;

namespace BhopGame.Player
{
    [RequireComponent(typeof(CharacterController))]
    public class BhopPlayerController : MonoBehaviour
    {
        public static BhopPlayerController Instance { get; private set; }

        [Header("Source Engine Physics Parameters")]
        public float maxGroundSpeed = 6.5f;       // ~240 u/s walk
        public float groundAccelerate = 14.0f;    // Ground acceleration
        public float groundFriction = 5.0f;       // Ground friction
        public float airAccelerate = 30.0f;       // Strong KZ-style response at every frame rate
        public float airWishSpeedCap = 1.45f;     // Base Source-style air wish-speed cap
        [Range(0f, 0.75f)]
        public float airStrafeForgiveness = 0.42f; // Wider gain angle at speed; keeps bhop accessible
        public float jumpForce = 7.0f;           // Crisp jump impulse
        public float gravity = 20.0f;            // World gravity

        [Header("Crouch Settings")]
        public float standingHeight = 2.0f;
        public float crouchingHeight = 1.2f;
        public float crouchSpeedMult = 0.5f;

        [Header("Auto Bhop Settings")]
        public bool autoBhop = true;

        [Header("High-Speed Stability")]
        public float softHorizontalSpeedLimit = 32f;
        public float excessSpeedDamping = 0.35f;

        [Header("Audio FX")]
        public float stepInterval = 0.4f;

        [Header("Fall Recovery")]
        public float automaticRespawnHeight = -8f;

        // Velocity & State
        private CharacterController controller;
        private Vector3 playerVelocity;
        private bool isGrounded;
        private bool wishJump;
        private bool isCrouching;
        private float stepTimer;
        private bool wasGroundedLastFrame;
        private bool landedThisFrame;
        private float landingGraceTimer;
        private float airborneTime;
        private Vector3 pendingPlatformDelta;

        // Checkpoints
        private Vector3 checkpointPosition;
        private Quaternion checkpointRotation;

        // Stats
        public float CurrentSpeedUnitsPerSec => new Vector3(playerVelocity.x, 0, playerVelocity.z).magnitude * 35.7f;
        public bool IsGrounded => isGrounded;
        public bool IsCrouching => isCrouching;
        public float VerticalVelocity => playerVelocity.y;
        public float StrafeEfficiency { get; private set; }
        public float AirSpeedGain { get; private set; }
        public int PerfectHopChain { get; private set; }
        public int JumpCount { get; private set; }

        public event Action OnJumped;
        public event Action<float> OnLanded;
        public event Action OnRespawned;

        private void Awake()
        {
            Instance = this;
            controller = GetComponent<CharacterController>();
            checkpointPosition = transform.position;
            checkpointRotation = transform.rotation;
            wasGroundedLastFrame = controller.isGrounded;
        }

        private void Start()
        {
            controller.height = standingHeight;
            controller.center = new Vector3(0, standingHeight / 2f, 0);
        }

        private void Update()
        {
            if (MainMenuUI.Instance != null && MainMenuUI.Instance.IsMenuOpen) return;

            isGrounded = controller.isGrounded;
            if (pendingPlatformDelta.sqrMagnitude > 0f)
            {
                controller.Move(pendingPlatformDelta);
                pendingPlatformDelta = Vector3.zero;
            }
            landedThisFrame = isGrounded && !wasGroundedLastFrame;
            if (landedThisFrame)
            {
                float impactSpeed = Mathf.Abs(Mathf.Min(0f, playerVelocity.y));
                landingGraceTimer = 0.12f;
                OnLanded?.Invoke(impactSpeed);
                ProceduralAudio.Instance?.PlaySound(impactSpeed > 8f ? "land_hard" : "land", Mathf.Lerp(0.35f, 0.8f, Mathf.Clamp01(impactSpeed / 12f)));
            }

            if (isGrounded)
            {
                airborneTime = 0f;
                landingGraceTimer = Mathf.Max(0f, landingGraceTimer - Time.deltaTime);
                if (landingGraceTimer <= 0f && !wishJump) PerfectHopChain = 0;
            }
            else
            {
                airborneTime += Time.deltaTime;
            }

            HandleInput();
            HandleCrouch();

            if (isGrounded)
            {
                AirSpeedGain = Mathf.MoveTowards(AirSpeedGain, 0f, Time.deltaTime * 180f);
                GroundMove();
            }
            else
            {
                AirMove();
            }

            controller.Move(playerVelocity * Time.deltaTime);
            wasGroundedLastFrame = controller.isGrounded;

            if (transform.position.y < automaticRespawnHeight)
            {
                GameManager.Instance?.RegisterFall();
                RespawnAtCheckpoint();
                return;
            }

            HandleFootsteps();

            if (BhopInput.GetKeyRDown())
            {
                GameManager.Instance?.RegisterFall();
                RespawnAtCheckpoint();
            }
        }

        private void HandleInput()
        {
            if (autoBhop)
            {
                wishJump = BhopInput.GetJumpPressed();
            }
            else
            {
                if (BhopInput.GetJumpDown()) wishJump = true;
                if (BhopInput.GetJumpUp()) wishJump = false;
            }
        }

        private void HandleCrouch()
        {
            bool wantCrouch = BhopInput.GetCrouchHeld();
            if (wantCrouch != isCrouching)
            {
                isCrouching = wantCrouch;
                controller.height = isCrouching ? crouchingHeight : standingHeight;
                controller.center = new Vector3(0, controller.height / 2f, 0);
            }
        }

        private void GroundMove()
        {
            Vector3 wishdir = GetWishDirection();
            wishdir.Normalize();
            float wishspeed = wishdir.magnitude * maxGroundSpeed;
            if (isCrouching) wishspeed *= crouchSpeedMult;

            if (!wishJump)
            {
                ApplyFriction(1.0f);
                Accelerate(wishdir, wishspeed, groundAccelerate);
            }

            playerVelocity.y = -gravity * Time.deltaTime;

            if (wishJump)
            {
                if (landedThisFrame || landingGraceTimer > 0f)
                    PerfectHopChain++;
                else if (airborneTime <= 0.01f)
                    PerfectHopChain = 0;

                playerVelocity.y = jumpForce;
                wishJump = false;
                JumpCount++;
                landingGraceTimer = 0f;
                OnJumped?.Invoke();

                if (ProceduralAudio.Instance != null)
                    ProceduralAudio.Instance.PlaySound("jump", 0.5f);

                if (PerfectHopChain == 3 || (PerfectHopChain >= 5 && PerfectHopChain % 5 == 0))
                {
                    HUDController.Instance?.ShowNotification(
                        string.Format("PERFECT BHOP  x{0}", PerfectHopChain), 0.9f);
                    ProceduralAudio.Instance?.PlaySound("checkpoint", 0.28f);
                }
            }
        }

        private void AirMove()
        {
            Vector3 wishdir = GetWishDirection();
            float wishspeed = wishdir.magnitude * maxGroundSpeed;
            wishdir.Normalize();
            float speedBefore = new Vector3(playerVelocity.x, 0f, playerVelocity.z).magnitude;

            if (wishdir.sqrMagnitude > 0.01f)
            {
                Vector3 horizontalBefore = new Vector3(playerVelocity.x, 0f, playerVelocity.z);
                StrafeEfficiency = horizontalBefore.sqrMagnitude > 0.01f
                    ? Mathf.Clamp01(1f - Mathf.Abs(Vector3.Dot(horizontalBefore.normalized, wishdir)))
                    : 0f;

                AirAccelerate(wishdir, wishspeed, airAccelerate);
            }
            else
            {
                StrafeEfficiency = Mathf.MoveTowards(StrafeEfficiency, 0f, Time.deltaTime * 2f);
            }

            float speedAfter = new Vector3(playerVelocity.x, 0f, playerVelocity.z).magnitude;
            float frameGainUnits = Mathf.Max(0f, speedAfter - speedBefore) * 35.7f;
            AirSpeedGain = Mathf.Lerp(AirSpeedGain, frameGainUnits, 1f - Mathf.Exp(-14f * Time.deltaTime));
            ApplyHighSpeedStability();
            playerVelocity.y -= gravity * Time.deltaTime;
        }

        private void ApplyHighSpeedStability()
        {
            Vector3 horizontal = new Vector3(playerVelocity.x, 0f, playerVelocity.z);
            float speed = horizontal.magnitude;
            if (speed <= softHorizontalSpeedLimit) return;

            float excessRatio = Mathf.Clamp01((speed - softHorizontalSpeedLimit) / softHorizontalSpeedLimit);
            float retainedSpeed = speed * (1f - excessSpeedDamping * excessRatio * Time.deltaTime);
            horizontal = horizontal.normalized * retainedSpeed;
            playerVelocity.x = horizontal.x;
            playerVelocity.z = horizontal.z;
        }

        private void ApplyFriction(float t)
        {
            Vector3 vec = playerVelocity;
            vec.y = 0;
            float speed = vec.magnitude;
            if (speed < 0.0001f) return;

            float drop = speed * groundFriction * Time.deltaTime * t;
            float newspeed = Mathf.Max(0, speed - drop);
            newspeed /= speed;

            playerVelocity.x *= newspeed;
            playerVelocity.z *= newspeed;
        }

        private void Accelerate(Vector3 wishdir, float wishspeed, float accel)
        {
            float currentspeed = Vector3.Dot(playerVelocity, wishdir);
            float addspeed = wishspeed - currentspeed;
            if (addspeed <= 0) return;

            float accelspeed = accel * Time.deltaTime * wishspeed;
            if (accelspeed > addspeed) accelspeed = addspeed;

            playerVelocity.x += accelspeed * wishdir.x;
            playerVelocity.z += accelspeed * wishdir.z;
        }

        private void AirAccelerate(Vector3 wishdir, float wishspeed, float accel)
        {
            // Keep the Source projection rule, but widen its valid angle as speed grows.
            // This lets new players build momentum without removing mouse-strafe skill.
            float horizontalSpeed = new Vector3(playerVelocity.x, 0f, playerVelocity.z).magnitude;
            float assistedWishSpeedCap = airWishSpeedCap + horizontalSpeed * airStrafeForgiveness;
            float cappedWishSpeed = Mathf.Min(wishspeed, assistedWishSpeedCap);
            float currentspeed = Vector3.Dot(playerVelocity, wishdir);
            float addspeed = cappedWishSpeed - currentspeed;
            if (addspeed <= 0) return;

            float accelspeed = accel * wishspeed * Time.deltaTime;
            if (accelspeed > addspeed) accelspeed = addspeed;

            playerVelocity.x += accelspeed * wishdir.x;
            playerVelocity.z += accelspeed * wishdir.z;
        }

        private Vector3 GetWishDirection()
        {
            float inputX = BhopInput.GetAxisRawHorizontal();
            float inputZ = BhopInput.GetAxisRawVertical();

            Vector3 forward = transform.forward;
            Vector3 right = transform.right;
            forward.y = 0;
            right.y = 0;
            forward.Normalize();
            right.Normalize();

            return forward * inputZ + right * inputX;
        }

        private void HandleFootsteps()
        {
            if (isGrounded && new Vector2(playerVelocity.x, playerVelocity.z).sqrMagnitude > 2f)
            {
                stepTimer -= Time.deltaTime;
                if (stepTimer <= 0)
                {
                    stepTimer = stepInterval;
                    if (ProceduralAudio.Instance != null)
                        ProceduralAudio.Instance.PlaySound("footstep", 0.28f);
                }
            }
            else
            {
                stepTimer = 0;
            }
        }

        public void SetCheckpoint(Vector3 pos, Quaternion rot)
        {
            checkpointPosition = pos;
            checkpointRotation = rot;
        }

        public void RespawnAtCheckpoint()
        {
            controller.enabled = false;
            transform.position = checkpointPosition;
            transform.rotation = checkpointRotation;
            playerVelocity = Vector3.zero;
            controller.enabled = true;
            PerfectHopChain = 0;
            airborneTime = 0f;
            wasGroundedLastFrame = false;
            OnRespawned?.Invoke();

            if (ProceduralAudio.Instance != null)
                ProceduralAudio.Instance.PlaySound("respawn", 0.55f);
        }

        public void AddImpulse(Vector3 worldImpulse)
        {
            playerVelocity += worldImpulse;
        }

        public void Launch(float verticalSpeed, float forwardSpeed)
        {
            Launch(transform.forward, verticalSpeed, forwardSpeed);
        }

        public void Launch(Vector3 worldDirection, float verticalSpeed, float forwardSpeed)
        {
            worldDirection.y = 0f;
            worldDirection.Normalize();
            Vector3 horizontal = worldDirection * forwardSpeed;
            playerVelocity.x = horizontal.x;
            playerVelocity.z = horizontal.z;
            playerVelocity.y = verticalSpeed;
            isGrounded = false;
        }

        private void OnControllerColliderHit(ControllerColliderHit hit)
        {
            if (hit.normal.y < 0.35f) return;
            OscillatingPlatform movingPlatform = hit.collider.GetComponentInParent<OscillatingPlatform>();
            if (movingPlatform != null)
            {
                pendingPlatformDelta = movingPlatform.FrameDelta;
            }
        }

        public void ResetJumps()
        {
            JumpCount = 0;
            PerfectHopChain = 0;
            AirSpeedGain = 0f;
            StrafeEfficiency = 0f;
        }
    }
}
