using UnityEngine;
using UnityEngine.InputSystem;

namespace Fantasy.Player
{
    /// <summary>
    /// 횡스크롤식 이동: 좌우 방향키(또는 A/D)로 X 축을 따라 움직이고 이동 방향을 바라본다. Space 로 점프.
    /// 시작 위치의 Z 에 고정(레인)된다. SideScroll 을 끄면 예전의 카메라 기준 자유 이동으로 돌아간다.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        /// <summary>true 면 횡스크롤(좌우 이동, 옆면 카메라).</summary>
        public static bool SideScroll = true;

        public float moveSpeed = 6f;
        public float jumpHeight = 1.6f;
        public float gravity = -25f;
        public float turnSpeed = 18f;

        CharacterController _cc;
        float _vy, _laneZ;

        void Awake()
        {
            _cc = GetComponent<CharacterController>();
            _laneZ = transform.position.z;
            // 시험 장면의 캡슐 대신 사람 모양을 쓴다.
            if (GetComponent<HumanoidModel>() == null)
            {
                var capsule = GetComponent<MeshRenderer>();
                if (capsule != null) capsule.enabled = false;
                gameObject.AddComponent<HumanoidModel>();
            }
        }

        /// <summary>레인의 Z 좌표. 적이 같은 선으로 모여들 때 쓴다.</summary>
        public float LaneZ => _laneZ;

        void Update()
        {
            var kb = Keyboard.current;
            if (kb == null) return;

            Vector2 input = Vector2.zero;
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) input.x += 1;
            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) input.x -= 1;
            if (!SideScroll)
            {
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) input.y += 1;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) input.y -= 1;
            }
            input = Vector2.ClampMagnitude(input, 1f);

            Vector3 move;
            if (SideScroll)
            {
                move = Vector3.right * input.x;
            }
            else
            {
                var cam = Camera.main != null ? Camera.main.transform : transform;
                Vector3 fwd = Vector3.ProjectOnPlane(cam.forward, Vector3.up).normalized;
                Vector3 right = Vector3.ProjectOnPlane(cam.right, Vector3.up).normalized;
                move = fwd * input.y + right * input.x;
            }

            if (move.sqrMagnitude > 0.001f)
                transform.rotation = Quaternion.Slerp(transform.rotation,
                    Quaternion.LookRotation(move), turnSpeed * Time.deltaTime);

            if (_cc.isGrounded && _vy < 0f) _vy = -2f;
            if (_cc.isGrounded && kb.spaceKey.wasPressedThisFrame)
                _vy = Mathf.Sqrt(jumpHeight * -2f * gravity);
            _vy += gravity * Time.deltaTime;

            Vector3 velocity = move * moveSpeed + Vector3.up * _vy;
            if (SideScroll)   // 레인에서 벗어나면 되돌린다
                velocity.z = Mathf.Clamp((_laneZ - transform.position.z) * 10f, -moveSpeed, moveSpeed);
            _cc.Move(velocity * Time.deltaTime);
        }
    }
}
