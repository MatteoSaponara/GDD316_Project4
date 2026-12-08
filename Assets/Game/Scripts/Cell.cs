using System;
using UnityEngine;
using UnityEngine.UI;

namespace Game
{
    [RequireComponent(typeof(Button))]
    public class Cell : MonoBehaviour
    {
        [SerializeField] private Image markImage;

        private Button button;

        private void Awake()
        {
            button = GetComponent<Button>();
            Show(null, Color.white);
        }
        
        public void Init(int index, Action<int> onClicked)
        {
            button.onClick.AddListener(() => onClicked(index));
        }

        public void Show(Sprite sprite, Color color)
        {
            markImage.sprite = sprite;
            markImage.color = color;
            markImage.enabled = sprite != null;

            button.interactable = sprite == null;
        }
    }
}
