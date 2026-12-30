using UnityEngine;
using UnityEngine.EventSystems;

namespace Mumbai.UI
{
    public class VirtualSteeringWheel : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public float Value { get; private set; }
        public float MaxAngle = 125f;

        private RectTransform _wheelRt;
        private float _angle;
        private float _prevPointerAngle;
        private bool _holding;
        private int _pointerId = -999;

        public void Bind(RectTransform wheelRt) => _wheelRt = wheelRt;

        public void OnPointerDown(PointerEventData e)
        {
            _holding = true;
            _pointerId = e.pointerId;
            _prevPointerAngle = GetPointerAngle(e);
        }

        public void OnDrag(PointerEventData e)
        {
            if (!_holding || e.pointerId != _pointerId) return;
            float cur = GetPointerAngle(e);
            float delta = Mathf.DeltaAngle(_prevPointerAngle, cur);
            _prevPointerAngle = cur;
            _angle = Mathf.Clamp(_angle - delta, -MaxAngle, MaxAngle);
            Value = Mathf.Clamp(_angle / MaxAngle, -1f, 1f);
            if (_wheelRt != null) _wheelRt.localEulerAngles = new Vector3(0, 0, -_angle);
        }

        public void OnPointerUp(PointerEventData e)
        {
            if (e.pointerId != _pointerId) return;
            _holding = false;
            _pointerId = -999;
        }

        private float GetPointerAngle(PointerEventData e)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_wheelRt.parent as RectTransform, e.position, e.pressEventCamera, out var local);
            return Mathf.Atan2(local.y, local.x) * Mathf.Rad2Deg;
        }

        private void Update()
        {
            if (!_holding && Mathf.Abs(_angle) > 0.1f)
            {
                _angle = Mathf.MoveTowards(_angle, 0f, Time.unscaledDeltaTime * 340f);
                Value = Mathf.Clamp(_angle / MaxAngle, -1f, 1f);
                if (_wheelRt != null) _wheelRt.localEulerAngles = new Vector3(0, 0, -_angle);
            }
        }
    }
}
