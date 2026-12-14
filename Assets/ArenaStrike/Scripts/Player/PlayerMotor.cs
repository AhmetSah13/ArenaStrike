using UnityEngine;

namespace ArenaStrike.Player
{
    /// <summary>Rigidbody movement and jumping.</summary>
    [RequireComponent(typeof(Rigidbody), typeof(CapsuleCollider))]
    public class PlayerMotor : MonoBehaviour
    {
        private const float GroundProbeShrink = 0.9f;

        [SerializeField] private float moveSpeed = 6f;
        [SerializeField] private float jumpSpeed = 6f;
        [SerializeField] private float groundCheckDistance = 0.08f;

        private readonly RaycastHit[] groundHits = new RaycastHit[8];
        private Rigidbody body;
        private CapsuleCollider capsule;
        private Vector2 moveInput;
        private bool jumpQueued;

        public bool IsGrounded { get; private set; }

        private void Awake()
        {
            body = GetComponent<Rigidbody>();
            capsule = GetComponent<CapsuleCollider>();
        }

        public void SetInput(Vector2 move, bool jump)
        {
            moveInput = move;
            jumpQueued |= jump;
        }

        public void Stop()
        {
            moveInput = Vector2.zero;
            jumpQueued = false;
            if (!body.isKinematic) body.linearVelocity = Vector3.zero;
        }

        private void FixedUpdate()
        {
            if (body.isKinematic) return;

            IsGrounded = CheckGround();

            Vector3 wish = transform.right * moveInput.x + transform.forward * moveInput.y;
            Vector3 velocity = wish * moveSpeed;
            velocity.y = body.linearVelocity.y;
            if (jumpQueued && IsGrounded) velocity.y = jumpSpeed;
            jumpQueued = false;

            body.linearVelocity = velocity;
        }

        private bool CheckGround()
        {
            float radius = capsule.radius * GroundProbeShrink;
            Vector3 center = transform.TransformPoint(capsule.center);
            float distance = capsule.height * 0.5f - radius + groundCheckDistance;
            int count = Physics.SphereCastNonAlloc(center, radius, Vector3.down, groundHits, distance,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);

            for (int i = 0; i < count; i++)
                if (!groundHits[i].transform.IsChildOf(transform)) return true;
            return false;
        }
    }
}
