using System;
using UnityEngine;

namespace CruzaYAprende
{
    [CreateAssetMenu(fileName = "Texts_esMX", menuName = "Cruza y Aprende/Textos")]
    public sealed class TextCatalogSO : ScriptableObject
    {
        [Serializable]
        private sealed class Entry
        {
            [SerializeField] private string _key;
            [SerializeField] private UnityEngine.Localization.LocalizedString _text;

            public string Key => _key;
            public UnityEngine.Localization.LocalizedString Text => _text;
        }

        [Header("Referencias a tablas de Localization")]
        [SerializeField] private Entry[] _entries = Array.Empty<Entry>();

        public UnityEngine.Localization.LocalizedString GetText(string key)
        {
            foreach (Entry entry in _entries)
            {
                if (entry != null && string.Equals(entry.Key, key, StringComparison.Ordinal))
                    return entry.Text;
            }

            throw new ArgumentException("No existe la clave de texto: " + key, nameof(key));
        }
    }
}
