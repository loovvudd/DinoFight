using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DinoFight.UI
{
    /// <summary>Casilla de un objeto: a color si está activado, apagada y tachada si no.</summary>
    [RequireComponent(typeof(Button))]
    public sealed class ItemToggle : MonoBehaviour, ISelectHandler
    {
        [SerializeField] private Button button;
        [SerializeField] private Image icon;
        [SerializeField] private Graphic crossedOut;
        [SerializeField] private Color offTint = new(0.3f, 0.26f, 0.36f, 1f);

        public event Action Focused;
        public event Action Pressed;

        public void Setup(Sprite sprite)
        {
            icon.sprite = sprite;
            button.onClick.AddListener(() => Pressed?.Invoke());
        }

        public void SetOn(bool on)
        {
            icon.color = on ? Color.white : offTint;
            crossedOut.enabled = !on;
        }

        public void OnSelect(BaseEventData eventData) => Focused?.Invoke();
    }
}
