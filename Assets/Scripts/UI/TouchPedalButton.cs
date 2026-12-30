using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Mumbai.UI
{
    public class TouchPedalButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public bool IsPressed { get; private set; }
        public float Value => IsPressed ? 1f : 0f;

        private Image _img;
        private Color _baseCol;
        private Vector3 _baseScale = Vector3.one;
        private int _pointerId = -999;

        public void Setup(Image img, Color baseCol)
        {
            _img = img;
            _baseCol = baseCol;
            _baseScale = transform.localScale;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            _pointerId = eventData.pointerId;
            IsPressed = true;
            if (_img != null) _img.color = Color.Lerp(_baseCol, UITheme.OrangeAccent, 0.72f);
            transform.localScale = _baseScale * 0.93f;
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.pointerId == _pointerId) Release();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (eventData.pointerId == _pointerId) Release();
        }

        private void OnDisable() => Release();

        private void Release()
        {
            IsPressed = false;
            _pointerId = -999;
            if (_img != null) _img.color = _baseCol;
            transform.localScale = _baseScale;
        }
    }
}
