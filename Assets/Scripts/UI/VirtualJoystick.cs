using UnityEngine;
using UnityEngine.EventSystems;

namespace Mumbai.UI
{
    public class VirtualJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public Vector2 Value { get; private set; }
        public float MaxRadius = 86f;

        private RectTransform _bg;
        private RectTransform _knob;
        private int _pointerId = -999;

        public void Bind(RectTransform bg, RectTransform knob) { _bg = bg; _knob = knob; }

        public void OnPointerDown(PointerEventData e)
        {
            _pointerId = e.pointerId;
            OnDrag(e);
        }

        public void OnDrag(PointerEventData e)
        {
            if (e.pointerId != _pointerId || _bg == null || _knob == null) return;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_bg, e.position, e.pressEventCamera, out var pt);
            Vector2 clamped = Vector2.ClampMagnitude(pt, MaxRadius);
            _knob.anchoredPosition = clamped;
            Value = clamped / MaxRadius;
        }

        public void OnPointerUp(PointerEventData e)
        {
            if (e.pointerId != _pointerId) return;
            _pointerId = -999;
            Value = Vector2.zero;
            if (_knob != null) _knob.anchoredPosition = Vector2.zero;
        }

        private void OnDisable()
        {
            Value = Vector2.zero;
            if (_knob != null) _knob.anchoredPosition = Vector2.zero;
        }
    }
}
