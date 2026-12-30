using UnityEngine;
using UnityEngine.InputSystem;

namespace Fantasy.Player
{
    /// <summary>
    /// 이동: 좌우 방향키(또는 A/D)는 X 축, 위아래 방향키(위는 W 도)는 Z 축(깊이) 이동. Space 점프.
    /// SideScroll 이 켜져 있으면 카메라가 옆면 고정 시점이라 방향이 화면 기준 좌우·앞뒤로 일정하다.
    /// 끄면 카메라 기준 자유 이동으로 돌아간다.
    /// 1인칭(F1)에서는 좌우 방향키로 돌고, 위아래 방향키로 앞뒤, A/D 로 옆걸음한다.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        /// <summary>true 면 옆면 시점 이동(월드 X/Z 고정 방향).</summary>
        public static bool SideScroll = true;

        public float moveSpeed = 6f;
        public float jumpHeight = 1.6f;
        public float gravity = -25f;
        public float turnSpeed = 18f;
        /// <summary>1인칭에서 좌우 방향키로 도는 속도(도/초).</summary>
        public float firstPersonTurn = 150f;

        CharacterController _cc;
        float _vy;

        void Awake()
        {
            _cc = GetComponent<CharacterController>();
            // 시작할 때 오른쪽(+X)을 본다. 옆면 시점에서 앞모습이 측면으로 보인다.
            if (SideScroll) transform.rotation = Quaternion.LookRotation(Vector3.right);
            if (GetComponent<PlayerSkills>() == null) gameObject.AddComponent<PlayerSkills>();
            // 시험 장면의 캡슐 대신 사람 모양을 쓴다.
            if (GetComponent<HumanoidModel>() == null)
            {
                var capsule = GetComponent<MeshRenderer>();
                if (capsule != null) capsule.enabled = false;
                gameObject.AddComponent<HumanoidModel>();
            }
        }

        void Update()
        {
            var kb = Keyboard.current;
            if (kb == null) return;

            Vector2 input = Vector2.zero;
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) input.x += 1;
            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) input.x -= 1;
            if (kb.upArrowKey.isPressed) input.y += 1;     // W 는 월드맵
            if (kb.downArrowKey.isPressed) input.y -= 1;   // S 는 능력치 창
            input = Vector2.ClampMagnitude(input, 1f);
            // 쓰러지면 묘비 곁의 유령이 되므로 걷거나 뛸 수 없다.
            var stats = GetComponent<PlayerStats>();
            bool dead = stats != null && stats.Dead;
            if (dead) input = Vector2.zero;

            Vector3 move;
            bool first = FollowCamera.FirstPerson;
            if (first)
            {
                float turn = dead ? 0f : (kb.rightArrowKey.isPressed ? 1f : 0f) - (kb.leftArrowKey.isPressed ? 1f : 0f);
                float side = dead ? 0f : (kb.dKey.isPressed ? 1f : 0f) - (kb.aKey.isPressed ? 1f : 0f);
                transform.Rotate(0f, turn * firstPersonTurn * Time.deltaTime, 0f, Space.World);
                move = Vector3.ClampMagnitude(transform.forward * input.y + transform.right * side, 1f);
            }
            else if (SideScroll)
            {
                move = new Vector3(input.x, 0f, input.y);     // 오른쪽=+X, 위=+Z(화면 안쪽)
            }
            else
            {
                var cam = Camera.main != null ? Camera.main.transform : transform;
                Vector3 fwd = Vector3.ProjectOnPlane(cam.forward, Vector3.up).normalized;
                Vector3 right = Vector3.ProjectOnPlane(cam.right, Vector3.up).normalized;
                move = fwd * input.y + right * input.x;
            }

            if (!first && move.sqrMagnitude > 0.001f)
                transform.rotation = Quaternion.Slerp(transform.rotation,
                    Quaternion.LookRotation(move), turnSpeed * Time.deltaTime);

            if (_cc.isGrounded && _vy < 0f) _vy = -2f;
            bool jumpPressed = kb.spaceKey.wasPressedThisFrame || kb.leftAltKey.wasPressedThisFrame || kb.rightAltKey.wasPressedThisFrame;
            if (_cc.isGrounded && jumpPressed && !dead)
                _vy = Mathf.Sqrt(jumpHeight * -2f * gravity) * (1f + (stats != null ? stats.JumpBonus : 0) / 100f);
            _vy += gravity * Time.deltaTime;

            float speed = moveSpeed * (1f + (stats != null ? stats.SpeedBonus : 0) / 100f);
            _cc.Move((move * speed + Vector3.up * _vy) * Time.deltaTime);
        }
    }
}
