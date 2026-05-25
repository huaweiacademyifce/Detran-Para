using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class FirstPersonController : MonoBehaviour
{
    public Camera cam;
    public float walkSpeed = 4f;
    public float lookSensitivity = 0.12f;
    public float gravity = -20f;
    public float pitchLimit = 85f;

    CharacterController cc;
    InputAction moveAction;
    InputAction lookAction;
    Vector3 velocity;
    float pitch;

    void Awake()
    {
        cc = GetComponent<CharacterController>();
        if (cam == null) cam = GetComponentInChildren<Camera>();

        moveAction = new InputAction("Move");
        moveAction.AddCompositeBinding("2DVector")
            .With("Up", "<Keyboard>/w")
            .With("Down", "<Keyboard>/s")
            .With("Left", "<Keyboard>/a")
            .With("Right", "<Keyboard>/d");
        moveAction.AddCompositeBinding("2DVector")
            .With("Up", "<Keyboard>/upArrow")
            .With("Down", "<Keyboard>/downArrow")
            .With("Left", "<Keyboard>/leftArrow")
            .With("Right", "<Keyboard>/rightArrow");
        moveAction.AddBinding("<Gamepad>/leftStick");

        lookAction = new InputAction("Look");
        lookAction.AddBinding("<Mouse>/delta");
        lookAction.AddBinding("<Gamepad>/rightStick").WithProcessor("scaleVector2(x=10,y=10)");
    }

    void OnEnable()
    {
        moveAction.Enable();
        lookAction.Enable();
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void OnDisable()
    {
        moveAction?.Disable();
        lookAction?.Disable();
    }

    void OnDestroy()
    {
        moveAction?.Dispose();
        lookAction?.Dispose();
    }

    void Update()
    {
        Vector2 look = lookAction.ReadValue<Vector2>() * lookSensitivity;
        transform.Rotate(0f, look.x, 0f);
        pitch = Mathf.Clamp(pitch - look.y, -pitchLimit, pitchLimit);
        if (cam != null)
            cam.transform.localEulerAngles = new Vector3(pitch, 0f, 0f);

        Vector2 move = moveAction.ReadValue<Vector2>();
        Vector3 motion = transform.right * move.x + transform.forward * move.y;
        motion *= walkSpeed;

        if (cc.isGrounded && velocity.y < 0f) velocity.y = -2f;
        velocity.y += gravity * Time.deltaTime;
        motion.y = velocity.y;

        cc.Move(motion * Time.deltaTime);
    }

    public void TeleportTo(Vector3 position, Quaternion rotation)
    {
        cc.enabled = false;
        transform.SetPositionAndRotation(position, rotation);
        pitch = 0f;
        velocity = Vector3.zero;
        cc.enabled = true;
    }
}
