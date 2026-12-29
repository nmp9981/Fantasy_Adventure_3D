using UnityEngine;
using UnityEngine.InputSystem;

namespace Fantasy.Player
{
    /// <summary>
    /// 3인칭 추적 카메라와 1인칭 시점. F1 로 서로 바꾼다.
    /// 3인칭: 우클릭 드래그로 회전(옆면 시점에서는 잠금), 휠로 거리 조절.
    /// 1인칭: 캐릭터의 눈 위치에서 보고, 우클릭 드래그로 둘러본다. 머리만 그림자를 남기고 숨기며 팔과 무기는 보인다.
    /// </summary>
    public class FollowCamera : MonoBehaviour
    {
        /// <summary>목록을 휠로 넘기는 창이 열려 있으면 true. 그동안 휠로 카메라 거리를 바꾸지 않는다.</summary>
        public static bool ZoomBlocked;
        /// <summary>1인칭 시점이면 true.</summary>
        public static bool FirstPerson { get; private set; }
        const float FirstPersonFov = 70f, FirstPersonNear = 0.05f, LookLimit = 60f;
        float _lookPitch, _thirdFov, _thirdNear;
        readonly System.Collections.Generic.Dictionary<Renderer, UnityEngine.Rendering.ShadowCastingMode> _hidden =
            new System.Collections.Generic.Dictionary<Renderer, UnityEngine.Rendering.ShadowCastingMode>();
        readonly System.Collections.Generic.List<Renderer> _body = new System.Collections.Generic.List<Renderer>();
        public Transform target;
        public Vector3 pivotOffset = new Vector3(0, 1.6f, 0);
        public float distance = 7f;
        public float minDistance = 3f, maxDistance = 14f;
        public float yaw = 0f, pitch = 25f;
        public float sensitivity = 0.15f;

        void Update()
        {
            var kb = Keyboard.current;
            if (kb != null && kb.f1Key.wasPressedThisFrame) SetFirstPerson(!FirstPerson);
        }

        /// <summary>시점을 바꾼다. 3인칭 옆면 시점으로 돌아가면 캐릭터는 왼쪽이나 오른쪽을 본다.</summary>
        public void SetFirstPerson(bool on)
        {
            if (on == FirstPerson || target == null) return;
            FirstPerson = on;
            var cam = GetComponent<Camera>();
            Vector3 f = target.forward;
            if (on)
            {
                _lookPitch = 0f;
                if (cam != null)
                {
                    _thirdFov = cam.fieldOfView; _thirdNear = cam.nearClipPlane;
                    cam.fieldOfView = FirstPersonFov; cam.nearClipPlane = FirstPersonNear;     // 눈앞의 팔·무기가 잘리지 않게
                }
                return;
            }
            if (cam != null && _thirdFov > 0f) { cam.fieldOfView = _thirdFov; cam.nearClipPlane = _thirdNear; }
            if (PlayerController.SideScroll)
                target.rotation = Quaternion.LookRotation(f.x < -0.01f ? Vector3.left : Vector3.right);
            ShowHead();
        }

        void ShowHead()
        {
            foreach (var pair in _hidden) if (pair.Key != null) pair.Key.shadowCastingMode = pair.Value;
            _hidden.Clear();
        }

        // 투구·귀고리를 바꾸면 머리 부품이 새로 만들어지므로 매 프레임 확인한다.
        void HideHead(HumanoidModel model)
        {
            model.Head.GetComponentsInChildren(_body);
            foreach (var r in _body)
            {
                if (r.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly) continue;
                _hidden[r] = r.shadowCastingMode;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
            }
        }

        void OnDestroy() { FirstPerson = false; }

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
            if (FirstPerson)
            {
                if (mouse != null && mouse.rightButton.isPressed)
                {
                    Vector2 d = mouse.delta.ReadValue();
                    target.Rotate(0f, d.x * sensitivity, 0f, Space.World);
                    _lookPitch = Mathf.Clamp(_lookPitch - d.y * sensitivity, -LookLimit, LookLimit);
                }
                var model = target.GetComponent<HumanoidModel>();
                if (model != null) HideHead(model);
                Quaternion look = Quaternion.Euler(_lookPitch, target.eulerAngles.y, 0f);
                transform.position = model != null ? model.EyePosition : target.position;
                transform.rotation = look;
                return;
            }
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
