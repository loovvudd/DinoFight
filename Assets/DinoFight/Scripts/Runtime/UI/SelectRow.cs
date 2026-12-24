using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace DinoFight.UI
{
    /// <summary>Fila de ajustes de la selección: muestra un valor y se resalta cuando está señalada.</summary>
    public sealed class SelectRow : MonoBehaviour, IPointerEnterHandler, IPointerClickHandler
    {
        [SerializeField] private GameObject cursor;
        [SerializeField] private PixelText value;

        public event Action Hovered;
        public event Action Clicked;

        public string Value { set => this.value.Text = value; }
        public bool IsAvailable => gameObject.activeSelf;

        public void SetAvailable(bool available) => gameObject.SetActive(available);
        public void SetSelected(bool selected) => cursor.SetActive(selected);

        public void OnPointerEnter(PointerEventData eventData) => Hovered?.Invoke();
        public void OnPointerClick(PointerEventData eventData) => Clicked?.Invoke();
    }
}
