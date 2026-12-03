using UnityEngine;
using UnityEngine.UI;

namespace CruzaYAprende
{
    // Tarjeta de una norma violada en la pantalla final. Solo muestra lo que le pasan.
    public sealed class RuleResultCard : MonoBehaviour
    {
        [Tooltip("Elementos que toman el color de la regla.")]
        [SerializeField] private Graphic[] _accents;
        [SerializeField] private Image _icon;
        [SerializeField] private TMPro.TMP_Text _name;
        [SerializeField] private TMPro.TMP_Text _times;
        [SerializeField] private TMPro.TMP_Text _happened;
        [SerializeField] private TMPro.TMP_Text _correct;

        public void Show(TrafficRuleSO rule, string times, string happened, string correct)
        {
            foreach (Graphic accent in _accents) accent.color = rule.Color;
            _icon.sprite = rule.Icon;
            _icon.enabled = rule.Icon != null;
            _name.text = rule.DisplayName.GetLocalizedString();
            _times.text = times;
            _happened.text = happened;
            _correct.text = correct;
            gameObject.SetActive(true);
        }

        public void Hide() => gameObject.SetActive(false);
    }
}
