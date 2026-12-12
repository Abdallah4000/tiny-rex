using UnityEngine;

namespace Plunkiva.Core
{
    /// <summary>
    /// 3D movement on the ground plane (X/Z) with optional jump. By default "forward" means
    /// "away from the camera", so it works with any camera angle (including straight top-down).
    /// Keys are Inspector arrays. Mobile: write InputHelper.VirtualAxis from an on-screen joystick
    /// and call Jump() from a UI button.
    ///
    /// NEEDS: Rigidbody (added automatically) + any Collider on the same object.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class Mover3D : MonoBehaviour
    {
        [Tooltip("Units per second.")]
        [Min(0f)] [SerializeField] private float speed = 6f;

        [Header("Keys")]
        [SerializeField] private KeyCode[] leftKeys = { KeyCode.A, KeyCode.LeftArrow };
        [SerializeField] private KeyCode[] rightKeys = { KeyCode.D, KeyCode.RightArrow };
        [SerializeField] private KeyCode[] forwardKeys = { KeyCode.W, KeyCode.UpArrow };
        [SerializeField] private KeyCode[] backKeys = { KeyCode.S, KeyCode.DownArrow };
        [SerializeField] private KeyCode[] jumpKeys = { KeyCode.Space };
        [Tooltip("Read keys + InputHelper.VirtualAxis automatically. Turn off to drive the mover from your own code with SetInput().")]
        [SerializeField] private bool readInput = true;

        [Header("Jump")]
        [SerializeField] private bool canJump = true;
        [Tooltip("Upward speed applied when jumping.")]
        [Min(0f)] [SerializeField] private float jumpForce = 6f;
        [Tooltip("Which layers count as ground.")]
        [SerializeField] private LayerMask groundLayers = ~0;
        [Tooltip("Extra distance below the collider checked for ground.")]
        [Min(0.001f)] [SerializeField] private float groundCheckDistance = 0.1f;
        [Tooltip("Optional sound played on every jump.")]
        [SerializeField] private AudioClip jumpSound;

        [Header("Direction")]
        [Tooltip("Forward = away from the camera. Off = forward is world +Z.")]
        [SerializeField] private bool cameraRelative = true;
        [Tooltip("Optional. Camera used for Camera Relative. Empty = Camera.main.")]
        [SerializeField] private Camera referenceCamera;
        [Tooltip("Rotate the object to face where it moves.")]
        [SerializeField] private bool faceMoveDirection = true;
        [Tooltip("Degrees per second.")]
        [Min(0f)] [SerializeField] private float turnSpeed = 720f;

        private Rigidbody rb;
        private Collider col;
        private Vector2 input;
        private bool jumpRequested;

        private Vector3 Velocity
        {
#if UNITY_6000_0_OR_NEWER
            get => rb.linearVelocity;
            set => rb.linearVelocity = value;
#else
            get => rb.velocity;
            set => rb.velocity = value;
#endif
        }

        private void Awake()
        {
            rb = GetComponent<Rigidbody>();
            col = GetComponent<Collider>();
            rb.freezeRotation = true;
        }

        private void Update()
        {
            if (!readInput) return;
            Vector2 keys = new Vector2(InputHelper.Axis(leftKeys, rightKeys), InputHelper.Axis(backKeys, forwardKeys));
            input = Vector2.ClampMagnitude(keys + InputHelper.VirtualAxis, 1f);
            if (InputHelper.AnyDown(jumpKeys)) jumpRequested = true;
        }

        private void FixedUpdate()
        {
            Vector3 dir = GetMoveDirection();

            Vector3 v = Velocity;
            v.x = dir.x * speed;
            v.z = dir.z * speed;

            if (jumpRequested && canJump && IsGrounded())
            {
                v.y = jumpForce;
                AudioManager.PlaySound(jumpSound);
            }
            jumpRequested = false;

            Velocity = v;

            if (faceMoveDirection && dir.sqrMagnitude > 0.0001f)
            {
                Quaternion target = Quaternion.LookRotation(dir, Vector3.up);
                rb.MoveRotation(Quaternion.RotateTowards(rb.rotation, target, turnSpeed * Time.fixedDeltaTime));
            }
        }

        /// <summary>Request a jump (UI button / your code).</summary>
        public void Jump() => jumpRequested = true;

        /// <summary>Set movement yourself, -1..1 per axis (x = right, y = forward). Use with Read Input turned off.</summary>
        public void SetInput(Vector2 move) => input = Vector2.ClampMagnitude(move, 1f);

        /// <summary>Ray from the collider centre straight down. No collider = always grounded.</summary>
        public bool IsGrounded()
        {
            if (col == null) return true;
            Bounds b = col.bounds;
            return Physics.Raycast(b.center, Vector3.down, b.extents.y + groundCheckDistance,
                                   groundLayers, QueryTriggerInteraction.Ignore);
        }

        private Vector3 GetMoveDirection()
        {
            Vector3 dir = new Vector3(input.x, 0f, input.y);

            Camera cam = null;
            if (cameraRelative) cam = referenceCamera != null ? referenceCamera : Camera.main;

            if (cam != null)
            {
                Transform c = cam.transform;
                Vector3 forward = Vector3.ProjectOnPlane(c.forward, Vector3.up);
                if (forward.sqrMagnitude < 0.0001f) forward = Vector3.ProjectOnPlane(c.up, Vector3.up); // straight top-down camera
                forward.Normalize();
                Vector3 right = Vector3.Cross(Vector3.up, forward);
                dir = right * input.x + forward * input.y;
            }

            return Vector3.ClampMagnitude(dir, 1f);
        }
    }
}
