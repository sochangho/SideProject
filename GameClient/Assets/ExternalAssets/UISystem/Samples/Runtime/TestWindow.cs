using UnityEngine;
using UnityEngine.UI;
using UISystem;

namespace UISystem.Samples
{
    public class TestWindow : UIWindow
    {
        [SerializeField] private Button _close;
        private void Awake()
        {
            _close.onClick.AddListener(() => Close());
        }

    }
}
