using UnityEngine;
using UnityEngine.InputSystem;

namespace Fantasy.Player
{
    /// <summary>우클릭을 누른 채 마우스를 움직이면 회전, 휠로 거리 조절하는 3인칭 추적 카메라.</summary>
    public class FollowCamera : MonoBehaviour
    {
        /// <summary>목록을 휠로 넘기는 창이 열려 있으면 true. 그동안 휠로 카메라 거리를 바꾸지 않는다.</summary>
        public static bool ZoomBlocked;
        public Transform target;
        public Vector3 pivotOffset = new Vector3(0, 1.6f, 0);
        public float distance = 7f;
        public float minDistance = 3f, maxDistance = 14f;
        public float yaw = 0f, pitch = 25f;
        public float sensitivity = 0.15f;

        void LateUpdate()
        {
            // 장면에 연결이 비어 있어도 플레이어를 스스로 찾는다.
            if (target == null)
            {
                var pc = FindFirstObjectByType<PlayerController>();
                if (pc == null) return;
                target = pc.transform;
            }
            var mouse = Mouse.current;
            if (PlayerController.SideScroll)
            {
                // 옆에서 보는 고정 시점: 회전은 잠그고, 휠로 거리만 조절한다.
                yaw = 0f; pitch = 8f;
                mouse = null;
            }
            if (mouse != null)
            {
                if (mouse.rightButton.isPressed)
                {
                    Vector2 d = mouse.delta.ReadValue();
                    yaw += d.x * sensitivity;
                    pitch = Mathf.Clamp(pitch - d.y * sensitivity, -10f, 70f);
                }
                float scroll = mouse.scroll.ReadValue().y;
                if (scroll != 0f && !ZoomBlocked)
                    distance = Mathf.Clamp(distance - Mathf.Sign(scroll) * 0.8f, minDistance, maxDistance);
            }

            Quaternion rot = Quaternion.Euler(pitch, yaw, 0f);
            Vector3 pivot = target.position + pivotOffset;
            transform.position = pivot - rot * Vector3.forward * distance;
            transform.rotation = rot;
        }
    }
}
