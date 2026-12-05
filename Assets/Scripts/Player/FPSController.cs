using UnityEngine;

/// <summary>Controlador em primeira pessoa: olhar, movimento, agachar, correr, salto, headbob e recuo.</summary>
[RequireComponent(typeof(CharacterController))]
public class FPSController : MonoBehaviour
{
    public static FPSController I;

    public Camera cam;

    [Header("Movimento")]
    public float walkSpeed = 5.4f;
    public float sprintSpeed = 8.6f;
    public float crouchSpeed = 2.8f;
    public float jumpHeight = 1.1f;
    public float gravity = 24f;
    public float mouseSensitivity = 1.35f;

    const float StandHeight = 1.85f;
    const float CrouchHeight = 1.2f;
    const float EyeStand = 1.66f;
    const float EyeCrouch = 0.98f;

    CharacterController cc;
    float yaw;
    float pitch;
    float recoilPitch;
    float recoilYaw;
    float shake;
    float vy;
    Vector3 horizVel;
    float bobT;
    float heightT;
    bool crouched;
    bool grounded;
    float adsAmount;
    float lean;

    public bool IsAds { get { return adsAmount > 0.4f; } }
    public bool IsSprinting { get; private set; }
    public bool IsCrouched { get { return heightT > 0.5f; } }
    public float HorizontalSpeed { get { return new Vector3(horizVel.x, 0f, horizVel.z).magnitude; } }
    public float AdsAmount { get { return adsAmount; } set { adsAmount = Mathf.Clamp01(value); } }
    public Vector3 EyePosition { get { return cam.transform.position; } }
    public float LeanAmount { get { return lean; } }

    void Awake()
    {
        I = this;
        cc = GetComponent<CharacterController>();
        cc.height = StandHeight;
        cc.radius = 0.34f;
        cc.center = new Vector3(0f, StandHeight * 0.5f, 0f);
        cc.slopeLimit = 52f;
        cc.stepOffset = 0.45f;
        cc.skinWidth = 0.03f;
    }

    void Start()
    {
        yaw = transform.eulerAngles.y;
    }

    public void SetYaw(float value)
    {
        yaw = value;
    }

    void Update()
    {
        if (GameManager.I == null || GameManager.I.State != GameState.Playing) return;

        Look();
        Move();
        UpdateLean();
        Recover();
    }

    void LateUpdate()
    {
        if (cam == null) return;

        float feetY = Mathf.Lerp(EyeStand, EyeCrouch, heightT);

        Vector3 bob = Vector3.zero;
        if (grounded && HorizontalSpeed > 0.6f)
        {
            float amp = 0.021f * (1f - 0.65f * adsAmount);
            bob.x = Mathf.Sin(bobT * 0.5f) * amp;
            bob.y = Mathf.Abs(Mathf.Sin(bobT)) * amp * 1.5f;
        }

        float strafe = transform.InverseTransformDirection(horizVel).x;
        float roll = Mathf.Clamp(-strafe * 0.55f, -1.6f, 1.6f);

        Vector3 shakeOffset = Vector3.zero;
        if (shake > 0.001f)
        {
            shakeOffset = new Vector3(
                (Mathf.PerlinNoise(Time.time * 40f, 1.3f) - 0.5f) * shake * 0.06f,
                (Mathf.PerlinNoise(1.7f, Time.time * 40f) - 0.5f) * shake * 0.06f,
                0f);
        }

        // inclinar o corpo (Q/E): a cabeça desloca-se para o lado e a câmara rola
        float leanX = lean * 0.34f;
        float leanY = -Mathf.Abs(lean) * 0.05f;

        cam.transform.localPosition = new Vector3(leanX + bob.x + shakeOffset.x, feetY + leanY + bob.y + shakeOffset.y, 0f);
        cam.transform.localRotation = Quaternion.Euler(pitch + recoilPitch, recoilYaw, roll - lean * 11f + shakeOffset.x * 12f);

        float baseFov = GameSettings.Fov;
        float targetFov = baseFov;
        if (IsSprinting) targetFov += 6f;
        targetFov -= (baseFov - 58f) * adsAmount;
        cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, targetFov, 1f - Mathf.Exp(-11f * Time.deltaTime));
    }

    void Look()
    {
        Vector2 look = InputReader.Look;
        float sens = GameSettings.Sensitivity * Mathf.Lerp(1f, 0.68f, adsAmount);
        yaw += look.x * sens * 1.5f;
        pitch += (GameSettings.InvertY ? look.y : -look.y) * sens * 1.5f;
        pitch = Mathf.Clamp(pitch, -86f, 86f);
        transform.rotation = Quaternion.Euler(0f, yaw, 0f);
    }

    void Move()
    {
        grounded = cc.isGrounded;

        Vector2 input = InputReader.Move;
        Vector3 wish = transform.right * input.x + transform.forward * input.y;
        if (wish.sqrMagnitude > 1f) wish.Normalize();

        IsSprinting = InputReader.Sprint && input.y > 0.15f && !crouched && !IsAds && grounded;

        float targetSpeed = crouched ? crouchSpeed : (IsSprinting ? sprintSpeed : walkSpeed);
        if (IsAds) targetSpeed *= 0.7f;

        Vector3 targetVel = wish * targetSpeed;
        horizVel = Vector3.Lerp(horizVel, targetVel, 1f - Mathf.Exp(-13f * Time.deltaTime));

        if (grounded)
        {
            if (vy < 0f) vy = -2f;
            if (InputReader.JumpPressed && !crouched)
            {
                vy = Mathf.Sqrt(2f * gravity * jumpHeight);
                bobT += 1.2f;
            }
        }
        else
        {
            vy -= gravity * Time.deltaTime;
        }

        UpdateCrouch();

        cc.Move((horizVel + Vector3.up * vy) * Time.deltaTime);

        if (grounded && HorizontalSpeed > 1f && !crouched && !IsSprinting)
            bobT += Time.deltaTime * (4f + HorizontalSpeed * 1.1f);
        else if (grounded && HorizontalSpeed > 1f)
            bobT += Time.deltaTime * 5.5f;
    }

    void UpdateLean()
    {
        float target = 0f;
        if (!IsSprinting && !crouched)
        {
            if (InputReader.LeanRightHeld) target += 1f;
            if (InputReader.LeanLeftHeld) target -= 1f;
        }

        lean = Mathf.MoveTowards(lean, target, Time.deltaTime * 4.2f);
    }

    void UpdateCrouch()
    {
        bool wantsCrouch = InputReader.Crouch;
        if (wantsCrouch && !crouched)
        {
            crouched = true;
        }
        else if (!wantsCrouch && crouched)
        {
            if (!BlockedAbove(CrouchHeight + 0.02f, StandHeight - 0.02f))
                crouched = false;
        }

        heightT = Mathf.MoveTowards(heightT, crouched ? 1f : 0f, Time.deltaTime * 7f);

        float h = Mathf.Lerp(StandHeight, CrouchHeight, heightT);
        cc.height = h;
        cc.center = new Vector3(0f, h * 0.5f, 0f);
    }

    bool BlockedAbove(float fromY, float toY)
    {
        Vector3 p = transform.position;
        return Physics.CheckCapsule(p + Vector3.up * fromY, p + Vector3.up * toY, 0.3f,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
    }

    void Recover()
    {
        float k = 1f - Mathf.Exp(-9f * Time.deltaTime);
        recoilPitch = Mathf.Lerp(recoilPitch, 0f, k);
        recoilYaw = Mathf.Lerp(recoilYaw, 0f, k);
        shake = Mathf.MoveTowards(shake, 0f, Time.deltaTime * 3.2f);
    }

    public void AddRecoil(float pitchKick, float yawKick)
    {
        recoilPitch += pitchKick;
        recoilYaw += yawKick;
    }

    public void AddShake(float amount)
    {
        shake = Mathf.Min(1.6f, shake + amount);
    }
}
