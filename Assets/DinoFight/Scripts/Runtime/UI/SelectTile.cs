using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DinoFight.UI
{
    /// <summary>Casilla elegible (dinosaurio o escenario) con un marco por jugador. También acepta ratón.</summary>
    public sealed class SelectTile : MonoBehaviour, IPointerEnterHandler, IPointerClickHandler
    {
        [SerializeField] private Image picture;
        [SerializeField] private GameObject[] cursors;

        public event Action Hovered;
        public event Action Clicked;

        public void SetPicture(Sprite sprite) => picture.sprite = sprite;

        public void SetCursor(int slot, bool visible)
        {
            if (slot < cursors.Length) cursors[slot].SetActive(visible);
        }

        public void OnPointerEnter(PointerEventData eventData) => Hovered?.Invoke();
        public void OnPointerClick(PointerEventData eventData) => Clicked?.Invoke();
    }
}
