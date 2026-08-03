using UnityEngine;
using BhopGame.Core;
using BhopGame.Audio;
using BhopGame.Player;
using BhopGame.UI;

namespace BhopGame.Maps
{
    public class FinishZone : MonoBehaviour
    {
        public string mapId = "bhop_aztec_classic";

        private void OnTriggerEnter(Collider other)
        {
            BhopPlayerController player = other.GetComponentInParent<BhopPlayerController>();
            if (player != null) GameManager.Instance?.CompleteMap(mapId);
        }
    }

    public class KillZone : MonoBehaviour
    {
        private void OnTriggerEnter(Collider other)
        {
            BhopPlayerController player = other.GetComponentInParent<BhopPlayerController>();
            if (player == null) return;

            GameManager.Instance?.RegisterFall();
            player.RespawnAtCheckpoint();
        }
    }

    public class Checkpoint : MonoBehaviour
    {
        public int stageIndex = 1;
        private bool isActivated;

        private void OnTriggerEnter(Collider other)
        {
            BhopPlayerController player = other.GetComponentInParent<BhopPlayerController>();
            if (player == null) return;

            if (isActivated) return;
            if (GameManager.Instance != null && !GameManager.Instance.ReachCheckpoint(stageIndex)) return;

            isActivated = true;
            player.SetCheckpoint(transform.position + Vector3.up * 1.1f, Quaternion.identity);
            ProceduralAudio.Instance?.PlaySound("checkpoint", 0.72f);
        }
    }

    public class SpeedBoostPad : MonoBehaviour
    {
        public float forwardImpulse = 8f;
        public float upwardImpulse = 1.2f;
        private float nextActivationTime;

        private void OnTriggerEnter(Collider other)
        {
            if (Time.time < nextActivationTime) return;
            BhopPlayerController player = other.GetComponentInParent<BhopPlayerController>();
            if (player == null) return;

            Vector3 direction = transform.forward;
            direction.y = 0f;
            direction.Normalize();
            player.AddImpulse(direction * forwardImpulse + Vector3.up * upwardImpulse);
            nextActivationTime = Time.time + 0.35f;
            ProceduralAudio.Instance?.PlaySound("boost", 0.72f);
            HUDController.Instance?.ShowNotification("SPEED BOOST", 0.75f);
        }
    }

    public class BouncePad : MonoBehaviour
    {
        public float verticalSpeed = 10.5f;
        public float forwardSpeed = 6f;
        private float nextActivationTime;

        private void OnTriggerEnter(Collider other)
        {
            if (Time.time < nextActivationTime) return;
            BhopPlayerController player = other.GetComponentInParent<BhopPlayerController>();
            if (player == null) return;

            player.Launch(transform.forward, verticalSpeed, forwardSpeed);
            nextActivationTime = Time.time + 0.4f;
            ProceduralAudio.Instance?.PlaySound("bounce", 0.8f);
        }
    }

    public class OscillatingPlatform : MonoBehaviour
    {
        public Vector3 localTravel = new Vector3(4f, 0f, 0f);
        public float cycleSpeed = 1.2f;
        public float phase;
        public Vector3 FrameDelta { get; private set; }
        private Vector3 startPosition;
        private Vector3 previousWorldPosition;
        private float startTime;

        private void Start()
        {
            startPosition = transform.localPosition;
            previousWorldPosition = transform.position;
            startTime = Time.time;
        }

        private void Update()
        {
            float movement = Mathf.Sin((Time.time - startTime) * cycleSpeed + phase) * 0.5f -
                Mathf.Sin(phase) * 0.5f;
            transform.localPosition = startPosition + localTravel * movement;
            FrameDelta = transform.position - previousWorldPosition;
            previousWorldPosition = transform.position;
        }
    }

    public class RotatingObstacle : MonoBehaviour
    {
        public Vector3 axis = Vector3.up;
        public float degreesPerSecond = 85f;

        private void Update()
        {
            transform.Rotate(axis, degreesPerSecond * Time.deltaTime, Space.Self);
        }
    }

    public class HazardVolume : MonoBehaviour
    {
        private void OnTriggerEnter(Collider other)
        {
            BhopPlayerController player = other.GetComponentInParent<BhopPlayerController>();
            if (player == null) return;

            ProceduralAudio.Instance?.PlaySound("hazard", 0.75f);
            GameManager.Instance?.RegisterFall();
            player.RespawnAtCheckpoint();
        }
    }

    public class BhopCollectible : MonoBehaviour
    {
        public int coinValue = 25;
        private bool collected;
        private Vector3 baseLocalPosition;
        private float bobPhase;

        private void Start()
        {
            baseLocalPosition = transform.localPosition;
            bobPhase = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
        }

        private void Update()
        {
            transform.Rotate(0f, 110f * Time.deltaTime, 0f, Space.World);
            transform.localPosition = baseLocalPosition + Vector3.up * Mathf.Sin(Time.time * 3f + bobPhase) * 0.08f;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (collected) return;
            BhopPlayerController player = other.GetComponentInParent<BhopPlayerController>();
            if (player == null) return;

            collected = true;
            PlayerDataManager.Instance?.AddCoins(coinValue);
            ProceduralAudio.Instance?.PlaySound("click", 0.65f);
            HUDController.Instance?.ShowNotification("+$" + coinValue + " ROUTE COIN", 0.9f);
            Destroy(gameObject);
        }
    }
}
