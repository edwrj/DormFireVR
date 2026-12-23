using UnityEngine;
using UnityEngine.InputSystem;

namespace DormFire.Desktop
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CharacterController))]
    public sealed class DesktopPlayer : MonoBehaviour
    {
        [SerializeField, Min(0f)] float walkSpeed = 2.4f;
        [SerializeField, Min(0f)] float slowSpeed = 1f;
        [SerializeField, Min(0f)] float degreesPerPixel = 0.1f;

        public bool Captured { get; private set; }
        internal bool flightActive;
        internal Vector2 lookScale=Vector2.one;
        bool inMenu,skipLook;

        internal void Menu(bool active)
        {
            inMenu=active;
            SetCapture(!active);
            skipLook=true;
        }

        CharacterController body;
        Transform eyes;
        float pitch;
        float verticalSpeed;
        bool leftHeld;

        void Awake()
        {
            body = GetComponent<CharacterController>();
            eyes = GetComponentInChildren<Camera>().transform;
        }

        void OnEnable() => SetCapture(true);
        void OnDisable() => SetCapture(false);

        void OnApplicationFocus(bool focused)
        {
            if (!focused && Captured)
                SetCapture(false);
        }

        void SetCapture(bool capture)
        {
            Captured = capture;
            Cursor.lockState = capture ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !capture;
        }

        void Update()
        {
            Keyboard keyboard = Keyboard.current;
            Mouse mouse = Mouse.current;
            Vector3 velocity = Vector3.zero;

            bool leftDown = mouse != null && mouse.leftButton.isPressed;
            bool clicked = mouse != null && (mouse.leftButton.wasPressedThisFrame || (leftDown && !leftHeld));
            leftHeld = leftDown;

            if (inMenu || skipLook)
                skipLook=false;
            else if (keyboard != null && (keyboard.escapeKey.wasPressedThisFrame || keyboard.escapeKey.isPressed))
                SetCapture(false);
            else if (!Captured)
            {
                // Ignore the mouse delta from the click that reacquired focus.
                if (clicked)
                    SetCapture(true);
            }
            else if (!flightActive)
            {
                if (mouse != null)
                    Look(mouse.delta.ReadValue()*lookScale);
                if (keyboard != null)
                    velocity = ReadMovement(keyboard);
            }

            if (flightActive) return;
            // Keep ground contact even with the cursor released.
            float dt = Time.deltaTime;
            verticalSpeed = body.isGrounded ? -2f : verticalSpeed + Physics.gravity.y * dt;
            velocity.y = verticalSpeed;
            body.Move(velocity * dt);
        }

        void Look(Vector2 pixels)
        {
            transform.Rotate(0f, pixels.x * degreesPerPixel, 0f);
            pitch = Mathf.Clamp(pitch - pixels.y * degreesPerPixel, -85f, 85f);
            eyes.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }

        Vector3 ReadMovement(Keyboard keyboard)
        {
            float x = keyboard.dKey.ReadValue() - keyboard.aKey.ReadValue();
            float z = keyboard.wKey.ReadValue() - keyboard.sKey.ReadValue();
            float speed = keyboard.shiftKey.isPressed ? slowSpeed : walkSpeed;
            return transform.TransformDirection(new Vector3(x, 0f, z).normalized) * speed;
        }
    }
}
