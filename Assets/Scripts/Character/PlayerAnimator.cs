using Mumbai.Geometry;
using UnityEngine;

namespace Mumbai.Character
{
    /// <summary>
    /// Procedural skeletal animation blender for Idle, Walk, Run, Jump, Enter/Exit transition,
    /// and seated Driving posture. Operates directly on the articulated joint hierarchy so there
    /// are zero missing AnimatorController transitions or broken avatars.
    /// </summary>
    public class PlayerAnimator : MonoBehaviour
    {
        private RiggedCharacterVisuals _rig;
        private float _cycle;

        public void Bind(RiggedCharacterVisuals rig) => _rig = rig;

        public void UpdatePose(float speedNorm, bool airborne, bool seatedDriving, float steerInput)
        {
            if (_rig == null || _rig.Hips == null) return;

            if (seatedDriving)
            {
                _rig.Hips.localPosition = new Vector3(0, 0.56f, 0);
                _rig.Spine.localRotation = Quaternion.Euler(6f, 0f, 0f);
                _rig.LeftUpperLeg.localRotation = Quaternion.Euler(-82f, 0f, 0f);
                _rig.RightUpperLeg.localRotation = Quaternion.Euler(-82f, 0f, 0f);
                _rig.LeftLowerLeg.localRotation = Quaternion.Euler(78f, 0f, 0f);
                _rig.RightLowerLeg.localRotation = Quaternion.Euler(78f, 0f, 0f);
                _rig.LeftUpperArm.localRotation = Quaternion.Euler(-58f, 0f, -14f + steerInput * 12f);
                _rig.RightUpperArm.localRotation = Quaternion.Euler(-58f, 0f, 14f + steerInput * 12f);
                _rig.Head.localRotation = Quaternion.Euler(0f, steerInput * 14f, 0f);
                return;
            }

            float dt = Time.deltaTime;
            float strideFreq = Mathf.Lerp(2.2f, 10.5f, speedNorm);
            _cycle += dt * strideFreq;

            if (airborne)
            {
                _rig.LeftUpperLeg.localRotation = Quaternion.Euler(-28f, 0f, 0f);
                _rig.RightUpperLeg.localRotation = Quaternion.Euler(18f, 0f, 0f);
                _rig.LeftLowerLeg.localRotation = Quaternion.Euler(26f, 0f, 0f);
                _rig.RightLowerLeg.localRotation = Quaternion.Euler(32f, 0f, 0f);
                _rig.LeftUpperArm.localRotation = Quaternion.Euler(-24f, 0f, -20f);
                _rig.RightUpperArm.localRotation = Quaternion.Euler(-24f, 0f, 20f);
                return;
            }

            float bob = speedNorm > 0.05f ? Mathf.Abs(Mathf.Sin(_cycle)) * 0.045f * speedNorm : Mathf.Sin(Time.time * 2.2f) * 0.014f;
            _rig.Hips.localPosition = new Vector3(0, 0.92f + bob, 0);
            _rig.Spine.localRotation = Quaternion.Euler(speedNorm * 8f, Mathf.Sin(_cycle) * 5f * speedNorm, 0f);

            float legSwing = Mathf.Sin(_cycle) * 42f * speedNorm;
            _rig.LeftUpperLeg.localRotation = Quaternion.Euler(legSwing, 0f, 0f);
            _rig.RightUpperLeg.localRotation = Quaternion.Euler(-legSwing, 0f, 0f);
            _rig.LeftLowerLeg.localRotation = Quaternion.Euler(Mathf.Max(0f, -legSwing) * 0.72f, 0f, 0f);
            _rig.RightLowerLeg.localRotation = Quaternion.Euler(Mathf.Max(0f, legSwing) * 0.72f, 0f, 0f);

            float armSwing = Mathf.Sin(_cycle) * 34f * speedNorm;
            _rig.LeftUpperArm.localRotation = Quaternion.Euler(-armSwing, 0f, -6f);
            _rig.RightUpperArm.localRotation = Quaternion.Euler(armSwing, 0f, 6f);
            _rig.Head.localRotation = Quaternion.Euler(-speedNorm * 4f, 0f, 0f);
        }
    }
}
