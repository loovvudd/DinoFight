using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace DinoFight.UI
{
    /// <summary>Cortinilla de bandas que tapa la pantalla al cambiar de escena.</summary>
    public sealed class SceneTransition : MonoBehaviour
    {
        [SerializeField] private RectTransform[] bands;
        [SerializeField] private Graphic blocker;
        [SerializeField, Min(0.05f)] private float duration = 0.35f;

        private bool _busy;

        public void Load(string sceneName)
        {
            if (_busy) return;
            _busy = true;
            StartCoroutine(LoadRoutine(sceneName));
        }

        private void Start() => StartCoroutine(Animate(1f, 0f));

        private IEnumerator LoadRoutine(string sceneName)
        {
            yield return Animate(0f, 1f);
            Time.timeScale = 1f;
            SceneManager.LoadScene(sceneName);
        }

        private IEnumerator Animate(float from, float to)
        {
            blocker.raycastTarget = to > 0f;
            for (float t = 0f; t < 1f; t += Mathf.Min(Time.unscaledDeltaTime, 0.05f) / duration)
            {
                SetCover(Mathf.Lerp(from, to, t));
                yield return null;
            }
            SetCover(to);
        }

        private void SetCover(float cover)
        {
            for (int i = 0; i < bands.Length; i++)
            {
                // Cada banda arranca un poco después que la anterior.
                float delay = i / (float)bands.Length * 0.5f;
                float amount = Mathf.Clamp01((cover - delay) / 0.5f);
                bands[i].localScale = new Vector3(1f, amount, 1f);
            }
        }
    }
}
