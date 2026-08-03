using UnityEngine;
using BhopGame.Core;
using BhopGame.Data;
using BhopGame.Audio;
using BhopGame.Utils;
using BhopGame.UI;
using BhopGame.Player;

namespace BhopGame.Weapons
{
    public class KnifeViewModel : MonoBehaviour
    {
        public static KnifeViewModel Instance { get; private set; }

        [Header("Hierarchy & Inspector Direct Control")]
        [Tooltip("When enabled, KnifeViewModel will NOT override position or rotation in code, allowing 100% manual control in Hierarchy window.")]
        public bool allowManualHierarchyControl = false;

        [Header("User Viewmodel Offsets")]
        public Vector3 customUserPositionOffset = Vector3.zero;
        public Vector3 customUserRotationOffset = Vector3.zero;
        [Range(0.2f, 3f)] public float customUserScale = 1f;

        [Header("Sway & Bob Settings")]
        public bool enableSway = true;
        public float swayAmount = 0.02f;
        public float maxSwayAmount = 0.05f;
        public float swaySmoothness = 6.0f;
        public float bobSpeed = 12.0f;
        public float bobAmount = 0.01f;

        private GameObject currentKnifeModel;
        private KnifeDataInfo currentKnifeInfo;

        private Vector3 initialHierarchyPosition;
        private Quaternion initialHierarchyRotation;
        private enum ViewmodelAction { Idle, Draw, Slash, Stab, Inspect }
        private ViewmodelAction currentAction = ViewmodelAction.Idle;
        private float animTimer = 0f;
        private Vector3 presetModelPosition;
        private Quaternion presetModelRotation = Quaternion.identity;
        private float presetModelScale = 1f;
        private Vector2 smoothedLookDelta;
        private float locomotionTime;
        private float landingKick;
        private float jumpKick;
        private bool wasGrounded = true;
        private int observedJumpCount;
        private int slashVariant;

        private void Awake()
        {
            Instance = this;
            initialHierarchyPosition = transform.localPosition;
            initialHierarchyRotation = transform.localRotation;
            LoadUserOffsets();
        }

        private void Start()
        {
            if (PlayerDataManager.Instance != null)
            {
                PlayerDataManager.Instance.OnDataUpdated += RefreshKnifeModel;
            }
            RefreshKnifeModel();
        }

        private void OnEnable()
        {
            // Remove the old procedural placeholder hand after a hot script reload.
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                Transform child = transform.GetChild(i);
                if (child.name.StartsWith("FPS_RightHand_"))
                {
                    Destroy(child.gameObject);
                }
            }
        }

        private void OnDestroy()
        {
            if (PlayerDataManager.Instance != null)
            {
                PlayerDataManager.Instance.OnDataUpdated -= RefreshKnifeModel;
            }
        }

        public void RefreshKnifeModel()
        {
            KnifeDataInfo equippedKnife = null;
            if (PlayerDataManager.Instance != null)
            {
                equippedKnife = PlayerDataManager.Instance.GetEquippedKnife();
            }

            if (equippedKnife == null)
            {
                equippedKnife = new KnifeDataInfo { id = "knife_classic_default", name = "Classic Knife", knifeType = KnifeType.Classic, skin = KnifeSkin.Default };
            }

            if (currentKnifeModel != null && currentKnifeInfo != null &&
                currentKnifeInfo.id == equippedKnife.id)
            {
                ApplyCurrentTransform();
                return;
            }

            if (currentKnifeModel != null) Destroy(currentKnifeModel);
            currentKnifeInfo = equippedKnife;

            if (ProceduralKnifeBuilder.Instance != null)
            {
                currentKnifeModel = ProceduralKnifeBuilder.Instance.BuildKnifeObject(equippedKnife);
                currentKnifeModel.transform.SetParent(transform, false);
                ApplyKnifeTypePreset(equippedKnife.knifeType);
                ApplyCurrentTransform();
                StartDrawAnimation();
            }
        }

        private void ApplyKnifeTypePreset(KnifeType knifeType)
        {
            presetModelPosition = Vector3.zero;
            presetModelRotation =
                Quaternion.AngleAxis(55f, Vector3.forward) *
                Quaternion.AngleAxis(6f, Vector3.right);
            presetModelScale = 0.82f;

            string sourceItemId = currentKnifeInfo != null
                ? ProceduralKnifeBuilder.GetSourcePrefabItemId(currentKnifeInfo.id)
                : string.Empty;
            bool isImportedDagger = sourceItemId.StartsWith("knife_special_dagger_");
            bool isBattleKnife = sourceItemId.StartsWith("knife_battle_knife_");

            if (isImportedDagger)
            {
                // Dagger Pack models point down their local Y axis. Rotate the
                // handle to the lower-right and the blade toward the upper-left.
                presetModelPosition = new Vector3(0f, 0.01f, 0f);
                presetModelRotation =
                    Quaternion.AngleAxis(-125f, Vector3.forward) *
                    Quaternion.AngleAxis(7f, Vector3.right);
                presetModelScale = 1.55f;
            }
            else if (isBattleKnife)
            {
                // Polyland's blade runs along local Z, unlike the Dagger pack.
                presetModelPosition = new Vector3(-0.015f, 0.015f, 0f);
                presetModelRotation =
                    Quaternion.AngleAxis(-24f, Vector3.forward) *
                    Quaternion.AngleAxis(-90f, Vector3.up) *
                    Quaternion.AngleAxis(8f, Vector3.right);
                presetModelScale = 1.55f;
            }

            switch (knifeType)
            {
                case KnifeType.Karambit:
                    if (!isImportedDagger && !isBattleKnife)
                    {
                        // A reverse grip is a screen-space half turn around the
                        // handle; flipping local Y only made the model face backward.
                        presetModelPosition = new Vector3(0f, 0.01f, -0.01f);
                        presetModelRotation =
                            Quaternion.AngleAxis(125f, Vector3.forward) *
                            Quaternion.AngleAxis(8f, Vector3.right);
                    }
                    break;
                case KnifeType.Butterfly:
                    if (!isImportedDagger)
                    {
                        presetModelRotation = Quaternion.Euler(5f, 0f, 32f);
                        presetModelScale = 0.82f;
                    }
                    break;
                case KnifeType.Bayonet:
                    if (!isImportedDagger)
                    {
                        presetModelRotation = Quaternion.Euler(7f, -4f, 34f);
                        presetModelScale = 0.8f;
                    }
                    break;
                case KnifeType.M9Bayonet:
                    if (!isImportedDagger)
                    {
                        presetModelRotation = Quaternion.Euler(8f, -5f, 32f);
                        presetModelScale = 0.76f;
                    }
                    break;
                case KnifeType.FlipKnife:
                    if (!isImportedDagger)
                    {
                        presetModelRotation = Quaternion.Euler(5f, 0f, 38f);
                        presetModelScale = 0.84f;
                    }
                    break;
            }

            NormalizePresetScale(knifeType);
        }

        private void NormalizePresetScale(KnifeType knifeType)
        {
            if (currentKnifeModel == null) return;

            float longestSide = 0f;
            foreach (Renderer modelRenderer in currentKnifeModel.GetComponentsInChildren<Renderer>(true))
            {
                Vector3 size = modelRenderer.localBounds.size;
                longestSide = Mathf.Max(longestSide, size.x, size.y, size.z);
            }

            if (longestSide < 0.001f) return;
            float desiredLength = knifeType == KnifeType.Karambit ? 0.28f : 0.30f;
            presetModelScale = desiredLength / longestSide;
        }

        public void ApplyCurrentTransform()
        {
            if (currentKnifeModel == null || allowManualHierarchyControl) return;

            currentKnifeModel.transform.localPosition = presetModelPosition + customUserPositionOffset;
            currentKnifeModel.transform.localRotation =
                presetModelRotation * Quaternion.Euler(customUserRotationOffset);
            currentKnifeModel.transform.localScale =
                Vector3.one * (presetModelScale * Mathf.Max(0.01f, customUserScale));
        }

        public void SaveUserOffsets()
        {
            PlayerPrefs.SetFloat("KnifeVM_PosX", customUserPositionOffset.x);
            PlayerPrefs.SetFloat("KnifeVM_PosY", customUserPositionOffset.y);
            PlayerPrefs.SetFloat("KnifeVM_PosZ", customUserPositionOffset.z);
            PlayerPrefs.SetFloat("KnifeVM_RotX", customUserRotationOffset.x);
            PlayerPrefs.SetFloat("KnifeVM_RotY", customUserRotationOffset.y);
            PlayerPrefs.SetFloat("KnifeVM_RotZ", customUserRotationOffset.z);
            PlayerPrefs.SetFloat("KnifeVM_Scale", customUserScale);
            PlayerPrefs.Save();
        }

        private void LoadUserOffsets()
        {
            const int transformPresetVersion = 2;
            if (PlayerPrefs.GetInt("KnifeVM_PresetVersion", 0) != transformPresetVersion)
            {
                customUserPositionOffset = Vector3.zero;
                customUserRotationOffset = Vector3.zero;
                customUserScale = 1f;
                PlayerPrefs.SetInt("KnifeVM_PresetVersion", transformPresetVersion);
                SaveUserOffsets();
                return;
            }

            customUserPositionOffset = new Vector3(
                PlayerPrefs.GetFloat("KnifeVM_PosX", 0f),
                PlayerPrefs.GetFloat("KnifeVM_PosY", 0f),
                PlayerPrefs.GetFloat("KnifeVM_PosZ", 0f));
            customUserRotationOffset = new Vector3(
                PlayerPrefs.GetFloat("KnifeVM_RotX", 0f),
                PlayerPrefs.GetFloat("KnifeVM_RotY", 0f),
                PlayerPrefs.GetFloat("KnifeVM_RotZ", 0f));
            customUserScale = PlayerPrefs.GetFloat("KnifeVM_Scale", 1f);
        }

        private void Update()
        {
            HandleInput();
            UpdateMovementImpulses();
            AnimateViewmodel();
        }

        private void HandleInput()
        {
            if (MainMenuUI.Instance != null && MainMenuUI.Instance.IsMenuOpen) return;

            if (currentAction != ViewmodelAction.Idle) return;

            if (BhopInput.GetMouseLeftDown())
            {
                StartSlashAttack();
            }
            else if (BhopInput.GetMouseRightDown())
            {
                StartStabAttack();
            }
            else if (BhopInput.GetKeyFDown())
            {
                StartInspectKnife();
            }
        }

        private void UpdateMovementImpulses()
        {
            BhopPlayerController player = BhopPlayerController.Instance;
            if (player == null) return;

            if (player.JumpCount != observedJumpCount)
            {
                observedJumpCount = player.JumpCount;
                jumpKick = 1f;
            }

            if (!wasGrounded && player.IsGrounded)
            {
                landingKick = Mathf.Clamp01(Mathf.Abs(player.VerticalVelocity) / 7f + 0.45f);
            }
            wasGrounded = player.IsGrounded;

            jumpKick = Mathf.MoveTowards(jumpKick, 0f, Time.deltaTime * 4.5f);
            landingKick = Mathf.MoveTowards(landingKick, 0f, Time.deltaTime * 5.5f);
        }

        private void AnimateViewmodel()
        {
            Vector3 proceduralPosition = Vector3.zero;
            Vector3 proceduralRotation = Vector3.zero;

            float mouseX = Mathf.Clamp(BhopInput.GetMouseX(), -18f, 18f);
            float mouseY = Mathf.Clamp(BhopInput.GetMouseY(), -18f, 18f);
            float lookBlend = 1f - Mathf.Exp(-18f * Time.deltaTime);
            smoothedLookDelta = Vector2.Lerp(smoothedLookDelta, new Vector2(mouseX, mouseY), lookBlend);

            if (enableSway)
            {
                float swayScale = Mathf.Max(0.25f, swayAmount * 50f);
                proceduralPosition += new Vector3(
                    -smoothedLookDelta.x * 0.0022f,
                    -smoothedLookDelta.y * 0.0018f,
                    -Mathf.Abs(smoothedLookDelta.x) * 0.00035f) * swayScale;
                proceduralRotation += new Vector3(
                    smoothedLookDelta.y * 0.38f,
                    -smoothedLookDelta.x * 0.48f,
                    -smoothedLookDelta.x * 0.16f) * swayScale;
            }

            float horizontal = BhopInput.GetAxisRawHorizontal();
            float vertical = BhopInput.GetAxisRawVertical();
            float moveAmount = Mathf.Clamp01(new Vector2(horizontal, vertical).magnitude);
            BhopPlayerController player = BhopPlayerController.Instance;
            bool grounded = player == null || player.IsGrounded;
            float speedRatio = player == null ? moveAmount :
                Mathf.Clamp01(player.CurrentSpeedUnitsPerSec / 450f);

            if (moveAmount > 0.05f && grounded)
            {
                locomotionTime += Time.deltaTime * Mathf.Lerp(7.5f, 12.5f, speedRatio);
                float bobWeight = moveAmount * Mathf.Lerp(0.6f, 1f, speedRatio);
                float stepSide = Mathf.Sin(locomotionTime);
                float stepUp = Mathf.Cos(locomotionTime * 2f);
                proceduralPosition += new Vector3(
                    stepSide * 0.009f,
                    -Mathf.Abs(stepUp) * 0.007f,
                    stepUp * 0.0025f) * bobWeight;
                proceduralRotation += new Vector3(
                    Mathf.Abs(stepUp) * 1.2f,
                    stepSide * 0.75f,
                    -stepSide * 1.6f) * bobWeight;
            }
            else
            {
                locomotionTime += Time.deltaTime * 1.2f;
                proceduralPosition.y += Mathf.Sin(locomotionTime) * 0.0018f;
                proceduralRotation.z += Mathf.Sin(locomotionTime * 0.5f) * 0.22f;
            }

            // A short upward recoil on jump and a heavier downward settle on landing.
            proceduralPosition += new Vector3(0f, jumpKick * 0.018f - landingKick * 0.035f, 0f);
            proceduralRotation.x += jumpKick * -2.5f + landingKick * 4.5f;

            Vector3 actionPosition = Vector3.zero;
            Vector3 actionRotation = Vector3.zero;
            Vector3 modelPosition = Vector3.zero;
            Vector3 modelRotation = Vector3.zero;

            if (currentAction != ViewmodelAction.Idle)
            {
                animTimer += Time.deltaTime / GetCurrentActionDuration();
                EvaluateActionPose(Mathf.Clamp01(animTimer), out actionPosition,
                    out actionRotation, out modelPosition, out modelRotation);

                if (animTimer >= 1f)
                {
                    currentAction = ViewmodelAction.Idle;
                    animTimer = 0f;
                    actionPosition = Vector3.zero;
                    actionRotation = Vector3.zero;
                    modelPosition = Vector3.zero;
                    modelRotation = Vector3.zero;
                }
            }

            Vector3 targetPosition = initialHierarchyPosition + proceduralPosition + actionPosition;
            Quaternion targetRotation = initialHierarchyRotation *
                Quaternion.Euler(proceduralRotation + actionRotation);
            float holderBlend = 1f - Mathf.Exp(-30f * Time.deltaTime);
            transform.localPosition = Vector3.Lerp(transform.localPosition, targetPosition, holderBlend);
            transform.localRotation = Quaternion.Slerp(transform.localRotation, targetRotation, holderBlend);

            if (currentKnifeModel != null && !allowManualHierarchyControl)
            {
                currentKnifeModel.transform.localPosition =
                    presetModelPosition + customUserPositionOffset + modelPosition;
                currentKnifeModel.transform.localRotation =
                    presetModelRotation *
                    Quaternion.Euler(customUserRotationOffset) *
                    Quaternion.Euler(modelRotation);
                currentKnifeModel.transform.localScale =
                    Vector3.one * (presetModelScale * Mathf.Max(0.01f, customUserScale));
            }
        }

        private float GetCurrentActionDuration()
        {
            KnifeType knifeType = currentKnifeInfo != null ? currentKnifeInfo.knifeType : KnifeType.Classic;

            switch (currentAction)
            {
                case ViewmodelAction.Draw:
                    if (knifeType == KnifeType.Butterfly) return 1.05f;
                    if (knifeType == KnifeType.Karambit) return 0.82f;
                    return 0.58f;
                case ViewmodelAction.Slash:
                    return knifeType == KnifeType.Karambit ? 0.34f : 0.40f;
                case ViewmodelAction.Stab:
                    return knifeType == KnifeType.M9Bayonet ? 0.56f : 0.50f;
                case ViewmodelAction.Inspect:
                    if (knifeType == KnifeType.Butterfly) return 3.1f;
                    if (knifeType == KnifeType.Karambit) return 2.65f;
                    return 2.35f;
                default:
                    return 1f;
            }
        }

        private void EvaluateActionPose(float t, out Vector3 holderPosition,
            out Vector3 holderRotation, out Vector3 modelPosition, out Vector3 modelRotation)
        {
            holderPosition = Vector3.zero;
            holderRotation = Vector3.zero;
            modelPosition = Vector3.zero;
            modelRotation = Vector3.zero;

            KnifeType knifeType = currentKnifeInfo != null ? currentKnifeInfo.knifeType : KnifeType.Classic;

            switch (currentAction)
            {
                case ViewmodelAction.Draw:
                {
                    float settle = EaseOutBack(t);
                    Vector3 hiddenPosition = knifeType == KnifeType.Karambit
                        ? new Vector3(0.17f, -0.30f, -0.16f)
                        : new Vector3(0.12f, -0.34f, -0.20f);
                    Vector3 hiddenRotation = knifeType == KnifeType.Karambit
                        ? new Vector3(42f, -25f, 78f)
                        : new Vector3(50f, -32f, 62f);
                    holderPosition = Vector3.LerpUnclamped(hiddenPosition, Vector3.zero, settle);
                    holderRotation = Vector3.LerpUnclamped(hiddenRotation, Vector3.zero, settle);

                    if (knifeType == KnifeType.Karambit)
                        modelRotation.z = Mathf.Lerp(-300f, 0f, Smooth01(t));
                    else if (knifeType == KnifeType.Butterfly)
                    {
                        modelRotation.x = Mathf.Lerp(-540f, 0f, Smooth01(t));
                        modelRotation.z = Mathf.Sin(t * Mathf.PI * 3f) * (1f - t) * 65f;
                    }
                    else
                        modelRotation.z = Mathf.Lerp(-72f, 0f, Smooth01(t));
                    break;
                }

                case ViewmodelAction.Slash:
                {
                    Vector3 windPosition;
                    Vector3 windRotation;
                    Vector3 hitPosition;
                    Vector3 hitRotation;

                    if (knifeType == KnifeType.Karambit)
                    {
                        if (slashVariant == 0)
                        {
                            windPosition = new Vector3(0.08f, -0.03f, -0.06f);
                            windRotation = new Vector3(10f, -20f, 32f);
                            hitPosition = new Vector3(-0.23f, 0.10f, 0.10f);
                            hitRotation = new Vector3(-26f, 58f, -78f);
                        }
                        else
                        {
                            windPosition = new Vector3(-0.07f, 0.06f, -0.05f);
                            windRotation = new Vector3(-14f, 18f, -38f);
                            hitPosition = new Vector3(0.14f, -0.08f, 0.13f);
                            hitRotation = new Vector3(30f, -42f, 64f);
                        }
                        modelRotation.z = -Mathf.Sin(t * Mathf.PI) * 38f;
                    }
                    else
                    {
                        if (slashVariant == 0)
                        {
                            windPosition = new Vector3(0.10f, -0.045f, -0.08f);
                            windRotation = new Vector3(13f, -24f, 28f);
                            hitPosition = new Vector3(-0.25f, 0.11f, 0.12f);
                            hitRotation = new Vector3(-35f, 50f, -52f);
                        }
                        else
                        {
                            windPosition = new Vector3(-0.08f, 0.06f, -0.07f);
                            windRotation = new Vector3(-8f, 28f, -34f);
                            hitPosition = new Vector3(0.16f, -0.09f, 0.13f);
                            hitRotation = new Vector3(24f, -38f, 48f);
                        }
                    }

                    EvaluateThreeStagePose(t, 0.19f, 0.52f,
                        windPosition, windRotation, hitPosition, hitRotation,
                        out holderPosition, out holderRotation);
                    break;
                }

                case ViewmodelAction.Stab:
                {
                    Vector3 windPosition = new Vector3(0.035f, -0.025f, -0.15f);
                    Vector3 windRotation = new Vector3(15f, -12f, 10f);
                    Vector3 hitPosition = new Vector3(-0.025f, 0.018f, 0.32f);
                    Vector3 hitRotation = new Vector3(-10f, 5f, -5f);
                    if (knifeType == KnifeType.Karambit)
                    {
                        windRotation = new Vector3(-10f, -25f, 35f);
                        hitRotation = new Vector3(22f, 35f, -38f);
                        hitPosition = new Vector3(-0.08f, 0.03f, 0.22f);
                    }

                    EvaluateThreeStagePose(t, 0.27f, 0.58f,
                        windPosition, windRotation, hitPosition, hitRotation,
                        out holderPosition, out holderRotation);
                    break;
                }

                case ViewmodelAction.Inspect:
                {
                    if (t < 0.20f)
                    {
                        float p = SmoothSegment(t, 0f, 0.20f);
                        holderPosition = Vector3.Lerp(Vector3.zero, new Vector3(-0.12f, 0.10f, -0.07f), p);
                        holderRotation = Vector3.Lerp(Vector3.zero, new Vector3(24f, -42f, 24f), p);
                    }
                    else if (t < 0.48f)
                    {
                        float p = SmoothSegment(t, 0.20f, 0.48f);
                        holderPosition = Vector3.Lerp(new Vector3(-0.12f, 0.10f, -0.07f), new Vector3(-0.16f, 0.12f, -0.02f), p);
                        holderRotation = Vector3.Lerp(new Vector3(24f, -42f, 24f), new Vector3(-8f, -92f, 58f), p);
                    }
                    else if (t < 0.72f)
                    {
                        float p = SmoothSegment(t, 0.48f, 0.72f);
                        holderPosition = Vector3.Lerp(new Vector3(-0.16f, 0.12f, -0.02f), new Vector3(-0.09f, 0.08f, -0.05f), p);
                        holderRotation = Vector3.Lerp(new Vector3(-8f, -92f, 58f), new Vector3(28f, -25f, -20f), p);
                    }
                    else
                    {
                        float p = SmoothSegment(t, 0.72f, 1f);
                        holderPosition = Vector3.Lerp(new Vector3(-0.09f, 0.08f, -0.05f), Vector3.zero, p);
                        holderRotation = Vector3.Lerp(new Vector3(28f, -25f, -20f), Vector3.zero, p);
                    }

                    if (knifeType == KnifeType.Karambit)
                    {
                        modelRotation.z = 360f * SmoothSegment(t, 0.12f, 0.88f);
                        modelRotation.y = Mathf.Sin(t * Mathf.PI) * 24f;
                    }
                    else if (knifeType == KnifeType.Butterfly)
                    {
                        float flourish = Mathf.Sin(t * Mathf.PI);
                        modelRotation.x = 720f * Smooth01(t);
                        modelRotation.z = Mathf.Sin(t * Mathf.PI * 6f) * 72f * flourish;
                        modelPosition.y = Mathf.Abs(Mathf.Sin(t * Mathf.PI * 3f)) * 0.025f * flourish;
                    }
                    else
                    {
                        modelRotation.y = Mathf.Sin(t * Mathf.PI) * 42f;
                        modelRotation.z = Mathf.Sin(t * Mathf.PI * 2f) * 12f;
                    }
                    break;
                }
            }
        }

        private static void EvaluateThreeStagePose(float t, float windEnd, float hitEnd,
            Vector3 windPosition, Vector3 windRotation, Vector3 hitPosition,
            Vector3 hitRotation, out Vector3 position, out Vector3 rotation)
        {
            if (t < windEnd)
            {
                float p = SmoothSegment(t, 0f, windEnd);
                position = Vector3.Lerp(Vector3.zero, windPosition, p);
                rotation = Vector3.Lerp(Vector3.zero, windRotation, p);
            }
            else if (t < hitEnd)
            {
                float p = SmoothSegment(t, windEnd, hitEnd);
                position = Vector3.Lerp(windPosition, hitPosition, p);
                rotation = Vector3.Lerp(windRotation, hitRotation, p);
            }
            else
            {
                float p = SmoothSegment(t, hitEnd, 1f);
                position = Vector3.Lerp(hitPosition, Vector3.zero, p);
                rotation = Vector3.Lerp(hitRotation, Vector3.zero, p);
            }
        }

        private static float SmoothSegment(float value, float start, float end)
        {
            return Smooth01(Mathf.InverseLerp(start, end, value));
        }

        private static float Smooth01(float value)
        {
            value = Mathf.Clamp01(value);
            return value * value * (3f - 2f * value);
        }

        private static float EaseOutBack(float value)
        {
            value = Mathf.Clamp01(value) - 1f;
            const float overshoot = 1.35f;
            return 1f + value * value * ((overshoot + 1f) * value + overshoot);
        }

        private void StartDrawAnimation()
        {
            currentAction = ViewmodelAction.Draw;
            animTimer = 0f;

            if (ProceduralAudio.Instance != null)
                ProceduralAudio.Instance.PlaySound("inspect", 0.42f);
        }

        public void StartSlashAttack()
        {
            slashVariant = (slashVariant + 1) % 2;
            currentAction = ViewmodelAction.Slash;
            animTimer = 0f;

            if (ProceduralAudio.Instance != null)
                ProceduralAudio.Instance.PlaySound("swing", 0.7f);
        }

        public void StartStabAttack()
        {
            currentAction = ViewmodelAction.Stab;
            animTimer = 0f;

            if (ProceduralAudio.Instance != null)
                ProceduralAudio.Instance.PlaySound("stab", 0.9f);
        }

        public void StartInspectKnife()
        {
            currentAction = ViewmodelAction.Inspect;
            animTimer = 0f;

            if (ProceduralAudio.Instance != null)
                ProceduralAudio.Instance.PlaySound("inspect", 0.6f);
        }
    }
}
