using UnityEngine;

namespace Plunkiva.Core
{
    /// <summary>
    /// 2D character movement. Two modes:
    ///   Platformer — left/right + jump, uses gravity.
    ///   TopDown    — 8-direction movement, gravity is turned off.
    /// Keys are Inspector arrays (several keys per action). Mobile: write InputHelper.VirtualAxis from
    /// on-screen controls and call Jump() from a UI button.
    ///
    /// NEEDS: Rigidbody2D (added automatically) + any Collider2D on the same object.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class Mover2D : MonoBehaviour
    {
        public enum MoveMode { Platformer, TopDown }

        [SerializeField] private MoveMode mode = MoveMode.Platformer;
        [Tooltip("Units per second.")]
        [Min(0f)] [SerializeField] private float speed = 6f;

        [Header("Keys")]
        [SerializeField] private KeyCode[] leftKeys = { KeyCode.A, KeyCode.LeftArrow };
        [SerializeField] private KeyCode[] rightKeys = { KeyCode.D, KeyCode.RightArrow };
        [Tooltip("TopDown mode only.")]
        [SerializeField] private KeyCode[] upKeys = { KeyCode.W, KeyCode.UpArrow };
        [Tooltip("TopDown mode only.")]
        [SerializeField] private KeyCode[] downKeys = { KeyCode.S, KeyCode.DownArrow };
        [Tooltip("Platformer mode only.")]
        [SerializeField] private KeyCode[] jumpKeys = { KeyCode.Space };
        [Tooltip("Read keys + InputHelper.VirtualAxis automatically. Turn off to drive the mover from your own code with SetInput().")]
        [SerializeField] private bool readInput = true;

        [Header("Platformer")]
        [Tooltip("Upward speed applied when jumping.")]
        [Min(0f)] [SerializeField] private float jumpForce = 12f;
        [Tooltip("Extra jumps while in the air. 0 = single jump, 1 = double jump.")]
        [Min(0)] [SerializeField] private int extraJumps = 0;
        [Tooltip("How far below the collider we look for ground.")]
        [Min(0.001f)] [SerializeField] private float groundCheckDistance = 0.05f;
        [Tooltip("How flat a surface must be to count as ground. 1 = only perfectly flat, 0.5 ≈ slopes up to 60°.")]
        [Range(0f, 1f)] [SerializeField] private float minGroundNormalY = 0.5f;
        [Tooltip("Optional sound played on every jump.")]
        [SerializeField] private AudioClip jumpSound;

        [Header("Visuals")]
        [Tooltip("Flip the SpriteRenderer (on this object or a child) to face the move direction.")]
        [SerializeField] private bool flipSpriteWithDirection = true;

        /// <summary>True when standing on ground (Platformer mode).</summary>
        public bool IsGrounded { get; private set; }

        private Rigidbody2D rb;
        private SpriteRenderer sprite;
        private Vector2 input;
        private bool jumpRequested;
        private int jumpsLeft;
        private readonly RaycastHit2D[] hits = new RaycastHit2D[8];

        private Vector2 Velocity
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
            rb = GetComponent<Rigidbody2D>();
            sprite = GetComponentInChildren<SpriteRenderer>();
            rb.freezeRotation = true;
            if (mode == MoveMode.TopDown) rb.gravityScale = 0f;
        }

        private void Update()
        {
            if (readInput)
            {
                Vector2 keys = new Vector2(InputHelper.Axis(leftKeys, rightKeys), InputHelper.Axis(downKeys, upKeys));
                input = Vector2.ClampMagnitude(keys + InputHelper.VirtualAxis, 1f);
                if (InputHelper.AnyDown(jumpKeys)) jumpRequested = true;
            }

            if (flipSpriteWithDirection && sprite != null && Mathf.Abs(input.x) > 0.01f)
                sprite.flipX = input.x < 0f;
        }

        private void FixedUpdate()
        {
            Vector2 v = Velocity;

            if (mode == MoveMode.TopDown)
            {
                v = Vector2.ClampMagnitude(input, 1f) * speed;
            }
            else
            {
                IsGrounded = CheckGrounded();
                if (IsGrounded) jumpsLeft = extraJumps;

                v.x = input.x * speed;

                if (jumpRequested && (IsGrounded || jumpsLeft > 0))
                {
                    if (!IsGrounded) jumpsLeft--;
                    v.y = jumpForce;
                    AudioManager.PlaySound(jumpSound);
                }
            }

            jumpRequested = false;
            Velocity = v;
        }

        /// <summary>Request a jump (UI button / your code). Platformer mode only.</summary>
        public void Jump() => jumpRequested = true;

        /// <summary>Set movement yourself, -1..1 per axis. Use with Read Input turned off.</summary>
        public void SetInput(Vector2 move) => input = Vector2.ClampMagnitude(move, 1f);

        private bool CheckGrounded()
        {
            if (Velocity.y > 0.01f) return false; // moving up = not grounded
            int count = rb.Cast(Vector2.down, hits, groundCheckDistance); // ignores our own colliders
            for (int i = 0; i < count; i++)
            {
                if (!hits[i].collider.isTrigger && hits[i].normal.y >= minGroundNormalY) return true;
            }
            return false;
        }
    }
}
