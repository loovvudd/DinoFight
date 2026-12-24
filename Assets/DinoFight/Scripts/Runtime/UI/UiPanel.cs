using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DinoFight.UI
{
    /// <summary>Panel que se muestra u oculta y enfoca su primer control para poder usarlo con mando.</summary>
    public sealed class UiPanel : MonoBehaviour
    {
        [SerializeField] private Selectable firstSelected;

        public bool IsOpen => gameObject.activeSelf;

        public void Open()
        {
            gameObject.SetActive(true);
            Focus();
        }

        public void Close() => gameObject.SetActive(false);

        private void Update()
        {
            // Un clic en el fondo pierde el foco: se recupera para que teclado y mando sigan respondiendo.
            if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject == null) Focus();
        }

        private void Focus()
        {
            if (firstSelected != null && EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(firstSelected.gameObject);
        }
    }
}
