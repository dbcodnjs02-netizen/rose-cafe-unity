using System;
using UnityEngine;
using UnityEngine.UI;

namespace RoseCafe
{
    public class FurnitureCard : MonoBehaviour
    {
        [SerializeField] Button button;
        [SerializeField] Image icon;
        [SerializeField] Text title;
        [SerializeField] Text count;
        [SerializeField] CanvasGroup group;

        public FurnitureDefinition Definition { get; private set; }
        public Button Button => button;

        public void Setup(FurnitureDefinition definition, Action<FurnitureDefinition> picked)
        {
            Definition = definition;
            icon.sprite = definition.icon;
            title.text = definition.displayName;
            button.onClick.AddListener(() => picked(definition));
        }

        public void SetCount(int value)
        {
            count.text = "x" + value;
            button.interactable = value > 0;
            group.alpha = value > 0 ? 1f : .45f;
        }
    }
}
