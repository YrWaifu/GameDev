using UnityEngine;

namespace StealthGame
{
    public enum MovementMode { Crouch, Walk, Run }

    [RequireComponent(typeof(CharacterController))]
    public class PlayerMotor : MonoBehaviour
    {
        [Header("Speeds")]
        public float crouchSpeed = 2f;
        public float walkSpeed = 4f;
        public float runSpeed = 7f;

        [Header("Noise per emission")]
        public float crouchNoise = 3f;
        public float walkNoise = 6f;
        public float runNoise = 12f;

        [Header("Physics")]
        public float gravity = -20f;
        public float rotationSpeed = 720f;

        [Header("Refs")]
        public Transform playerMesh;
        public Transform cameraRig;
        public Transform cameraPivot;
        public Camera playerCamera;

        [Header("Look")]
        public float mouseSensitivity = 350f;
        public float minPitch = -55f;
        public float maxPitch = 45f;

        [Header("Footsteps")]
        public float walkStepInterval = 0.5f;
        public float runStepInterval = 0.3f;
        public float crouchStepInterval = 0.9f;

        private CharacterController controller;
        private NoiseEmitter emitter;
        private Vector3 velocity;
        private float pitch;
        private float yaw;
        private float stepTimer;
        private float noiseEmitTimer;
        private float crouchHeightLerp = 1f;
        private int lastFootstepIndex = -1;

        public MovementMode CurrentMode { get; private set; } = MovementMode.Walk;
        public bool IsMoving { get; private set; }
        public float CurrentNoiseLevel { get; private set; }

        public float Yaw => yaw;

        private float defaultHeight;
        private Vector3 defaultCenter;

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            emitter = GetComponent<NoiseEmitter>();
            if (emitter == null) emitter = gameObject.AddComponent<NoiseEmitter>();
            defaultHeight = controller.height;
            defaultCenter = controller.center;
            yaw = transform.eulerAngles.y;
        }

        private void Start()
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        private void Update()
        {
            HandleCursor();
            if (UI.TerminalUI.IsOpen)
            {
                IsMoving = false;
                CurrentNoiseLevel = 0f;
                return;
            }
            HandleLook();
            HandleMovement();
            HandleCrouchVisual();
        }

        private void HandleCursor()
        {
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
            else if (Input.GetMouseButtonDown(1) && Cursor.lockState == CursorLockMode.None)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
        }

        private void HandleLook()
        {
            if (Cursor.lockState != CursorLockMode.Locked) return;
            float mx = Input.GetAxis("Mouse X") * mouseSensitivity * Time.deltaTime;
            float my = Input.GetAxis("Mouse Y") * mouseSensitivity * Time.deltaTime;

            yaw += mx;
            pitch -= my;
            pitch = Mathf.Clamp(pitch, minPitch, maxPitch);

            if (cameraRig != null) cameraRig.rotation = Quaternion.Euler(0f, yaw, 0f);
            if (cameraPivot != null) cameraPivot.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }

        private void HandleMovement()
        {
            float h = Input.GetAxisRaw("Horizontal");
            float v = Input.GetAxisRaw("Vertical");

            bool crouch = Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl);
            bool run = !crouch && (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift));

            if (crouch) CurrentMode = MovementMode.Crouch;
            else if (run) CurrentMode = MovementMode.Run;
            else CurrentMode = MovementMode.Walk;

            float speed = CurrentMode == MovementMode.Crouch ? crouchSpeed :
                          CurrentMode == MovementMode.Run ? runSpeed : walkSpeed;

            Vector3 forward = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
            Vector3 right = Quaternion.Euler(0f, yaw, 0f) * Vector3.right;
            Vector3 moveDir = (forward * v + right * h);
            if (moveDir.sqrMagnitude > 1f) moveDir.Normalize();

            IsMoving = moveDir.sqrMagnitude > 0.01f;

            if (controller.isGrounded && velocity.y < 0f) velocity.y = -1f;
            velocity.y += gravity * Time.deltaTime;

            Vector3 motion = moveDir * speed + Vector3.up * velocity.y;
            controller.Move(motion * Time.deltaTime);

            if (IsMoving && playerMesh != null)
            {
                Quaternion targetRot = Quaternion.LookRotation(moveDir, Vector3.up);
                playerMesh.rotation = Quaternion.RotateTowards(playerMesh.rotation, targetRot, rotationSpeed * Time.deltaTime);
            }

            HandleFootsteps();
            HandleNoise();
        }

        private void HandleFootsteps()
        {
            if (!IsMoving || !controller.isGrounded)
            {
                stepTimer = 0f;
                return;
            }
            float interval = CurrentMode == MovementMode.Run ? runStepInterval :
                             CurrentMode == MovementMode.Crouch ? crouchStepInterval : walkStepInterval;

            stepTimer += Time.deltaTime;
            if (stepTimer >= interval)
            {
                stepTimer = 0f;
                if (CurrentMode == MovementMode.Crouch) return;
                if (GameSounds.Instance == null) return;

                var clips = CurrentMode == MovementMode.Run
                    ? GameSounds.Instance.footstepRunClips
                    : GameSounds.Instance.footstepWalkClips;
                if (clips == null || clips.Length == 0) return;

                int idx = Random.Range(0, clips.Length);
                if (clips.Length > 1 && idx == lastFootstepIndex) idx = (idx + 1) % clips.Length;
                lastFootstepIndex = idx;

                float volume = CurrentMode == MovementMode.Run ? 0.9f : 0.45f;
                GameSounds.PlayAt(clips[idx], transform.position, volume);
            }
        }

        private void HandleNoise()
        {
            if (!IsMoving)
            {
                CurrentNoiseLevel = 0f;
                return;
            }

            float noiseVal = CurrentMode == MovementMode.Crouch ? crouchNoise :
                              CurrentMode == MovementMode.Run ? runNoise : walkNoise;

            float interval = CurrentMode == MovementMode.Run ? runStepInterval :
                             CurrentMode == MovementMode.Crouch ? crouchStepInterval : walkStepInterval;

            CurrentNoiseLevel = noiseVal;

            noiseEmitTimer += Time.deltaTime;
            if (noiseEmitTimer >= interval)
            {
                noiseEmitTimer = 0f;
                emitter.Emit(noiseVal);
            }
        }

        private void HandleCrouchVisual()
        {
            float target = CurrentMode == MovementMode.Crouch ? 0.5f : 1f;
            crouchHeightLerp = Mathf.MoveTowards(crouchHeightLerp, target, Time.deltaTime * 6f);
            controller.height = defaultHeight * crouchHeightLerp;
            controller.center = new Vector3(defaultCenter.x, defaultCenter.y * crouchHeightLerp, defaultCenter.z);
        }
    }
}
