using DinoFight.Audio;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DinoFight.UI
{
    /// <summary>Sonido y resalte de un control al enfocarlo o pulsarlo, igual con ratón, teclado o mando.</summary>
    [RequireComponent(typeof(Selectable))]
    public sealed class UiFeedback : MonoBehaviour, ISelectHandler, IDeselectHandler, IPointerEnterHandler, ISubmitHandler, IPointerClickHandler
    {
        [SerializeField] private AudioChannel channel;
        [SerializeField] private SoundCue submitCue = SoundCue.UiConfirm;
        [SerializeField] private Graphic marker;
        [SerializeField] private RectTransform content;
        [Tooltip("Desplazamiento del contenido al enfocar. Cero en las casillas.")]
        [SerializeField] private float nudge = 4f;

        private bool _selected;
        private Vector2 _origin;

        private void Awake()
        {
            _origin = content.anchoredPosition;
            marker.enabled = false;
        }

        private void OnDisable() => SetSelected(false);

        private void Update()
        {
            Vector2 target = _origin + (_selected ? Vector2.right * nudge : Vector2.zero);
            content.anchoredPosition = Vector2.Lerp(content.anchoredPosition, target, 1f - Mathf.Exp(-20f * Time.unscaledDeltaTime));
        }

        public void OnSelect(BaseEventData eventData)
        {
            if (!_selected) channel.PlayCue(SoundCue.UiMove);
            SetSelected(true);
        }

        public void OnDeselect(BaseEventData eventData) => SetSelected(false);
        public void OnPointerEnter(PointerEventData eventData) => EventSystem.current.SetSelectedGameObject(gameObject);
        public void OnSubmit(BaseEventData eventData) => channel.PlayCue(submitCue);
        public void OnPointerClick(PointerEventData eventData) => channel.PlayCue(submitCue);

        private void SetSelected(bool selected)
        {
            _selected = selected;
            marker.enabled = selected;
        }
    }
}
