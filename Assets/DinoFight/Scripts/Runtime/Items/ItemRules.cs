using System.Collections.Generic;
using UnityEngine;

namespace DinoFight.Items
{
    public enum ItemFrequency { Few, Normal, Many }

    /// <summary>Qué objetos aparecen y cada cuánto. Lo elige el jugador y se recuerda entre sesiones.</summary>
    [CreateAssetMenu(menuName = "DinoFight/Item Rules")]
    public sealed class ItemRules : ScriptableObject
    {
        private const string Prefix = "DinoFight.Item.";
        private const string FrequencyKey = "DinoFight.ItemFrequency";

        [SerializeField] private List<ItemEffect> items = new();
        [Tooltip("Segundos entre objetos: pocos, normal y muchos.")]
        [SerializeField] private float[] intervals = { 13f, 8f, 4.5f };

        public IReadOnlyList<ItemEffect> Items => items;

        public ItemFrequency Frequency
        {
            get => (ItemFrequency)Mathf.Clamp(PlayerPrefs.GetInt(FrequencyKey, (int)ItemFrequency.Normal), 0, intervals.Length - 1);
            set => PlayerPrefs.SetInt(FrequencyKey, (int)value);
        }

        public float Interval => intervals[(int)Frequency];

        public bool IsEnabled(ItemEffect item) => PlayerPrefs.GetInt(Prefix + item.name, 1) == 1;
        public void SetEnabled(ItemEffect item, bool value) => PlayerPrefs.SetInt(Prefix + item.name, value ? 1 : 0);

        public void SetAll(bool value)
        {
            foreach (ItemEffect item in items) SetEnabled(item, value);
        }

        /// <summary>Objeto al azar según su peso, o nulo si están todos desactivados.</summary>
        public ItemEffect Pick()
        {
            float total = 0f;
            foreach (ItemEffect item in items) if (IsEnabled(item)) total += item.Weight;
            float roll = Random.Range(0f, total);
            ItemEffect last = null;
            foreach (ItemEffect item in items)
            {
                if (!IsEnabled(item)) continue;
                last = item;
                roll -= item.Weight;
                if (roll <= 0f) break;
            }
            return last;
        }
    }
}
