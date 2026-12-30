using Mumbai.Audio;
using Mumbai.Core;
using Mumbai.Geometry;
using Mumbai.Physics;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Mumbai.Character
{
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        public float WalkSpeed = 4.6f;
        public float RunSpeed = 8.4f;
        public float JumpHeight = 1.35f;
        public float Gravity = -19.6f;

        public Vector2 TouchMoveInput { get; set; }
        public bool TouchSprint { get; set; }
        public bool IsControllingOnFoot { get; private set; } = true;
        public float PlanarSpeedNormalized { get; private set; }
        public bool IsGrounded => _cc != null && _cc.isGrounded;
        public RiggedCharacterVisuals Visuals { get; private set; }
        public PlayerAnimator Animator { get; private set; }

        private CharacterController _cc;
        private float _verticalVel;
        private float _stepAccum;

        public static PlayerController SpawnPlayer(Vector3 position, float yaw)
        {
            var go = new GameObject("PlayerCharacter");
            go.tag = GameConstants.TagPlayer;
            go.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            int pl = LayerMask.NameToLayer(GameConstants.LayerPlayer);
            if (pl >= 0) go.layer = pl;

            var cc = go.AddComponent<CharacterController>();
            cc.height = 1.76f;
            cc.radius = 0.34f;
            cc.center = new Vector3(0f, 0.88f, 0f);
            cc.stepOffset = 0.4f;

            var pc = go.AddComponent<PlayerController>();
            pc.BuildVisuals();
            return pc;
        }

        private void Awake() => _cc = GetComponent<CharacterController>();

        public void BuildVisuals()
        {
            if (Visuals != null && Visuals.Root != null) Destroy(Visuals.Root);
            Visuals = CharacterMeshBuilder.BuildCharacter(SaveSystem.Current.character, transform);

            // Attach real-time Verlet cloth scarf / coat-tail
            if (Visuals.ClothRenderer != null)
            {
                var cloth = Visuals.ClothRenderer.gameObject.AddComponent<ClothSimulator>();
                cloth.BodyCollisionCenter = Visuals.Spine;
                cloth.ClothWidth = 0.28f;
                cloth.ClothLength = SaveSystem.Current.character.outfitStyle == 1 ? 0.78f : 0.62f;
            }

            Animator = GetComponent<PlayerAnimator>() ?? gameObject.AddComponent<PlayerAnimator>();
            Animator.Bind(Visuals);
        }

        public void ApplyLookCustomization(CharacterSaveData look)
        {
            if (Visuals == null) return;
            if (Visuals.TopRenderer != null)
            {
                Visuals.TopRenderer.material.SetColor("_BaseColor", look.TopColor);
                Visuals.TopRenderer.material.SetColor("_Color", look.TopColor);
            }
            if (Visuals.ClothRenderer != null)
            {
                Visuals.ClothRenderer.material.SetColor("_BaseColor", look.ClothColor);
                Visuals.ClothRenderer.material.SetColor("_Color", look.ClothColor);
            }
            if (Visuals.SkinRenderer != null)
            {
                Visuals.SkinRenderer.material.SetColor("_BaseColor", look.SkinColor);
                Visuals.SkinRenderer.material.SetColor("_Color", look.SkinColor);
            }
            if (Visuals.Sunglasses != null) Visuals.Sunglasses.SetActive(look.sunglasses);
        }

        public void SetOnFootActive(bool active)
        {
            IsControllingOnFoot = active;
            _cc.enabled = active;
            if (Visuals != null && Visuals.Root != null) Visuals.Root.SetActive(true);
            if (!active) PlanarSpeedNormalized = 0f;
        }

        public void RequestJump()
        {
            if (IsControllingOnFoot && _cc.isGrounded)
                _verticalVel = Mathf.Sqrt(JumpHeight * -2f * Gravity);
        }

        private void Update()
        {
            if (!IsControllingOnFoot || (GameManager.Instance != null && GameManager.Instance.CurrentState == GameState.Paused))
                return;

            Vector2 move = TouchMoveInput;
            bool sprint = TouchSprint;
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) move.y += 1f;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) move.y -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) move.x += 1f;
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) move.x -= 1f;
                if (kb.leftShiftKey.isPressed) sprint = true;
                if (kb.spaceKey.wasPressedThisFrame) RequestJump();
            }
            if (move.sqrMagnitude > 1f) move.Normalize();

            var cam = Camera.main;
            Vector3 fwd = cam != null ? Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up).normalized : Vector3.forward;
            Vector3 right = cam != null ? Vector3.ProjectOnPlane(cam.transform.right, Vector3.up).normalized : Vector3.right;
            Vector3 moveDir = fwd * move.y + right * move.x;

            float targetSpeed = (sprint || move.magnitude > 0.88f) ? RunSpeed : WalkSpeed;
            Vector3 horizVel = moveDir * targetSpeed;

            if (moveDir.sqrMagnitude > 0.04f)
            {
                Quaternion targetRot = Quaternion.LookRotation(moveDir);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Time.deltaTime * 11f);
            }

            if (_cc.isGrounded && _verticalVel < 0f) _verticalVel = -2f;
            _verticalVel += Gravity * Time.deltaTime;

            _cc.Move((horizVel + Vector3.up * _verticalVel) * Time.deltaTime);

            float spd = new Vector3(horizVel.x, 0, horizVel.z).magnitude;
            PlanarSpeedNormalized = Mathf.Clamp01(spd / RunSpeed);

            if (_cc.isGrounded && spd > 0.6f)
            {
                _stepAccum += spd * Time.deltaTime;
                if (_stepAccum >= 2.1f)
                {
                    _stepAccum = 0f;
                    if (AudioManager.Instance != null) AudioManager.Instance.PlayFootstep(transform.position);
                }
            }

            if (Animator != null)
                Animator.UpdatePose(PlanarSpeedNormalized, !_cc.isGrounded, false, 0f);
        }
    }
}
