using UnityEngine;
using UnityEngine.InputSystem;

namespace CozyQuest
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class VillagePlayer : MonoBehaviour
    {
        public Transform view;
        public Transform model;
        public float speed = 4.5f;
        CharacterController controller;
        InputAction move;
        InputAction reset;
        Vector3 spawn;
        float fallSpeed;
        float stride;

        void Awake()
        {
            controller = GetComponent<CharacterController>();
            spawn = transform.position;
            move = new InputAction("Move", InputActionType.Value);
            move.AddCompositeBinding("2DVector").With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
            move.AddCompositeBinding("2DVector").With("Up", "<Keyboard>/upArrow").With("Down", "<Keyboard>/downArrow")
                .With("Left", "<Keyboard>/leftArrow").With("Right", "<Keyboard>/rightArrow");
            reset = new InputAction("Return home", InputActionType.Button, "<Keyboard>/r");
        }
        void OnEnable() { move.Enable(); reset.Enable(); }
        void OnDisable() { move.Disable(); reset.Disable(); }
        void OnDestroy() { move.Dispose(); reset.Dispose(); }
        void Update()
        {
            if (reset.WasPressedThisFrame() || transform.position.y < -5f) ReturnHome();
            Move(move.ReadValue<Vector2>(), Time.deltaTime);
        }
        // A second player's input source can drive its own instance of this motor later.
        public void Move(Vector2 input, float deltaTime)
        {
            input = Vector2.ClampMagnitude(input, 1f);
            Vector3 forward = view ? Vector3.ProjectOnPlane(view.forward, Vector3.up).normalized : Vector3.forward;
            Vector3 right = Vector3.Cross(Vector3.up, forward);
            Vector3 direction = forward * input.y + right * input.x;
            fallSpeed = controller.isGrounded && fallSpeed < 0f ? -2f : Mathf.Max(fallSpeed - 24f * deltaTime, -30f);
            controller.Move((direction * speed + Vector3.up * fallSpeed) * deltaTime);
            if (model && direction.sqrMagnitude > .01f)
            {
                model.rotation = Quaternion.Slerp(model.rotation, Quaternion.LookRotation(direction), 1f - Mathf.Exp(-14f * deltaTime));
                stride += deltaTime * 11f;
                model.localPosition = Vector3.up * (Mathf.Abs(Mathf.Sin(stride)) * .065f);
            }
            else if (model) model.localPosition = Vector3.Lerp(model.localPosition, Vector3.zero, deltaTime * 14f);
        }
        public void ReturnHome()
        {
            controller.enabled = false;
            transform.position = spawn;
            controller.enabled = true;
            fallSpeed = 0f;
        }
    }
}
