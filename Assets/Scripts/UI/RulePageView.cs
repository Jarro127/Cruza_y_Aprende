using UnityEngine;
using UnityEngine.UI;

namespace CruzaYAprende
{
    // Página de una norma: señal grande y su ficha. Solo muestra la regla que le pasan,
    // para que el folleto y la práctica guiada la compartan.
    public sealed class RulePageView : MonoBehaviour
    {
        [Tooltip("Elementos que toman el color de la regla.")]
        [SerializeField] private Graphic[] _accents;
        [SerializeField] private Image _icon;
        [SerializeField] private TMPro.TMP_Text _name;
        [SerializeField] private TMPro.TMP_Text _what;
        [SerializeField] private TMPro.TMP_Text _why;
        [SerializeField] private TMPro.TMP_Text _yes;
        [SerializeField] private TMPro.TMP_Text _no;
        [SerializeField] private TMPro.TMP_Text _tip;
        [SerializeField] private GameObject _tipBox;
        [SerializeField] private TMPro.TMP_Text _citation;

        public void Show(TrafficRuleSO rule)
        {
            foreach (Graphic accent in _accents) accent.color = rule.Color;
            _icon.sprite = rule.Icon;
            _icon.enabled = rule.Icon != null;
            _name.text = rule.DisplayName.GetLocalizedString();
            _what.text = rule.WhatItSays.GetLocalizedString();
            _why.text = rule.WhyItMatters.GetLocalizedString();
            _yes.text = rule.HowToDoIt.GetLocalizedString();
            _no.text = rule.CommonMistake.GetLocalizedString();

            _tipBox.SetActive(rule.HasTip);
            if (rule.HasTip) _tip.text = rule.Tip.GetLocalizedString();

            // Sin fuente verificada no se muestra ninguna cita.
            _citation.gameObject.SetActive(rule.HasCitation);
            if (rule.HasCitation) _citation.text = rule.Citation.GetLocalizedString();

            gameObject.SetActive(true);
        }

        public void Hide() => gameObject.SetActive(false);
    }
}
