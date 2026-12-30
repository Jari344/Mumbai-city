using Mumbai.Core;
using Mumbai.Geometry;
using UnityEngine;

namespace Mumbai.AI
{
    public class PedestrianAI : MonoBehaviour
    {
        private Vector3 _ptA, _ptB;
        private bool _toB = true;
        private float _speed = 1.65f;
        private RiggedCharacterVisuals _rig;
        private float _phase;
        private float _dodgeTimer;

        public void Configure(Vector3 a, Vector3 b, RiggedCharacterVisuals rig, float speed)
        {
            _ptA = a;
            _ptB = b;
            _rig = rig;
            _speed = speed;
            _phase = Random.Range(0f, 6.28f);
            transform.position = Vector3.Lerp(a, b, Random.value);
            GameEvents.OnHornHonked += OnHorn;
        }

        private void OnDestroy() => GameEvents.OnHornHonked -= OnHorn;

        private void OnHorn(Vector3 origin, float radius)
        {
            if (Vector3.Distance(origin, transform.position) <= radius * 0.65f)
                _dodgeTimer = 1.4f;
        }

        private void Update()
        {
            Vector3 goal = _toB ? _ptB : _ptA;
            Vector3 delta = goal - transform.position;
            delta.y = 0f;
            if (delta.magnitude < 0.8f) { _toB = !_toB; return; }

            float curSpd = _dodgeTimer > 0f ? _speed * 2.1f : _speed;
            if (_dodgeTimer > 0f) _dodgeTimer -= Time.deltaTime;

            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(delta.normalized), Time.deltaTime * 6f);
            transform.position = Vector3.MoveTowards(transform.position, new Vector3(goal.x, transform.position.y, goal.z), curSpd * Time.deltaTime);

            if (_rig != null && _rig.LeftUpperLeg != null)
            {
                _phase += Time.deltaTime * (curSpd * 3.8f);
                float s = Mathf.Sin(_phase) * 28f;
                _rig.LeftUpperLeg.localRotation = Quaternion.Euler(s, 0, 0);
                _rig.RightUpperLeg.localRotation = Quaternion.Euler(-s, 0, 0);
                _rig.LeftUpperArm.localRotation = Quaternion.Euler(-s * 0.7f, 0, -5);
                _rig.RightUpperArm.localRotation = Quaternion.Euler(s * 0.7f, 0, 5);
            }
        }
    }
}
