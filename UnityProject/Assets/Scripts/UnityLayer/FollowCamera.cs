using UnityEngine;

namespace Valley.UnityLayer
{
    /// <summary>
    /// Test camera: follows a target from above at an angle. Zoom with mouse wheel or pinch, pan the focus with WASD/arrows or a
    /// one-finger drag. Input uses the OLD input manager only (Project Settings > Player > Active Input Handling = Both);
    /// without it the camera simply follows the target. UNVERIFIED: never run in Unity.
    /// </summary>
    public sealed class FollowCamera : MonoBehaviour
    {
        public Transform target;
        public float distance = 70f;
        public float pitch = 50f;
        public float yaw = 20f;
        public float minDistance = 15f, maxDistance = 400f;
        public float panSpeed = 60f;

        private Vector3 focusOffset;

        private void LateUpdate()
        {
            if (target == null) return;
            ReadInput();
            Vector3 focus = target.position + focusOffset;
            Quaternion rot = Quaternion.Euler(pitch, yaw, 0f);
            Vector3 want = focus - rot * Vector3.forward * distance;
            transform.position = Vector3.Lerp(transform.position, want, 1f - Mathf.Exp(-8f * Time.unscaledDeltaTime));
            transform.rotation = rot;
        }

        private void ReadInput()
        {
#if ENABLE_LEGACY_INPUT_MANAGER
            float scroll = Input.mouseScrollDelta.y;
            if (Mathf.Abs(scroll) > 0.01f) distance = Mathf.Clamp(distance * (1f - scroll * 0.1f), minDistance, maxDistance);

            if (Input.touchCount == 2)
            {
                Touch a = Input.GetTouch(0), b = Input.GetTouch(1);
                float prev = ((a.position - a.deltaPosition) - (b.position - b.deltaPosition)).magnitude;
                float now = (a.position - b.position).magnitude;
                if (prev > 1f) distance = Mathf.Clamp(distance * (prev / Mathf.Max(1f, now)), minDistance, maxDistance);
            }
            else if (Input.touchCount == 1 && Input.GetTouch(0).phase == TouchPhase.Moved)
            {
                Vector2 d = Input.GetTouch(0).deltaPosition * (distance / Mathf.Max(300f, Screen.height)) * 0.6f;
                Pan(-d.x, -d.y);
            }

            float h = Input.GetAxisRaw("Horizontal"), v = Input.GetAxisRaw("Vertical");
            if (h != 0f || v != 0f) Pan(h * panSpeed * Time.unscaledDeltaTime, v * panSpeed * Time.unscaledDeltaTime);
            if (Input.GetKeyDown(KeyCode.Space)) focusOffset = Vector3.zero;     // back to the player
#endif
        }

        private void Pan(float right, float forward)
        {
            Vector3 f = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward, r = Quaternion.Euler(0f, yaw, 0f) * Vector3.right;
            focusOffset += r * right + f * forward;
        }
    }
}
