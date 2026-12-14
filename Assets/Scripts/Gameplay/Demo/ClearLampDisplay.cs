using System;
using UnityEngine;
using UnityEngine.UI;

namespace REmind.Gameplay.Demo
{
    [Serializable]
    internal sealed class ClearLampDisplay
    {
        [SerializeField] private Image image;
        [SerializeField] private Sprite[] medals = new Sprite[5];

        public void Show(ClearLamp lamp)
        {
            if (!image) return;
            image.sprite = lamp == ClearLamp.None ? null : medals[(int)lamp - 1];
            image.enabled = image.sprite;
        }
    }
}
