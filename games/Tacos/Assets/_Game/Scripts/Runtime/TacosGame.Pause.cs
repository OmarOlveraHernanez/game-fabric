using Tacos.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Tacos
{
    /// <summary>
    /// Pausa de verdad (antes el boton II regresaba a la calle y se perdia la mision):
    /// el turno se detiene y salen Seguir, Repetir y Salir a la calle.
    /// Tambien se pausa sola si la app se va a segundo plano.
    /// </summary>
    public sealed partial class TacosGame
    {
        GameObject _pauseMenu;
        bool _menuPaused;
        Text _adsDiag;
        int _diagTaps;

        void BuildPauseMenu()
        {
            var veil = UiKit.Panel(_game, "Pausa", new Color(0.03f, 0.02f, 0.07f, 0.78f), false, true);
            UiKit.Stretch(veil.rectTransform);
            _pauseMenu = veil.gameObject;

            var card = UiKit.Panel(veil.transform, "Tarjeta", UiKit.Panel2, true, false);
            Corner(card.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(560f, 470f));
            UiKit.Highlight(card.rectTransform, UiKit.Maiz, false);

            var title = UiKit.Outlined(card.transform, "PAUSA", 60, UiKit.Maiz, TextAnchor.MiddleCenter, 4f);
            title.font = UiKit.Display;
            Corner(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -60f), new Vector2(500f, 80f));
            // Diagnostico escondido: 5 toques en "PAUSA" muestran como van los anuncios (para revisar en otra tablet o cel)
            title.raycastTarget = true;
            var tapTitle = title.gameObject.AddComponent<Button>();
            tapTitle.transition = Selectable.Transition.None;
            tapTitle.onClick.AddListener(() => { if (++_diagTaps >= 5) RefreshAdsDiag(true); });
            _adsDiag = UiKit.Label(veil.transform, "", 22, new Color(1f, 1f, 1f, 0.75f), TextAnchor.LowerCenter);
            Corner(_adsDiag.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 20f), new Vector2(1500f, 90f));

            PauseButton(card.transform, "¡Seguir!", UiKit.Chile, -165f, ClosePause);
            PauseButton(card.transform, "Repetir misión", new Color(0.45f, 0.3f, 0.18f), -265f, () => { ClosePause(); StartTurn(); });
            PauseButton(card.transform, "Salir a la calle", new Color(0.2f, 0.18f, 0.3f), -365f, () => { ClosePause(); ShowZone(); });
            _pauseMenu.SetActive(false);
        }

        void PauseButton(Transform parent, string text, Color color, float y, System.Action onTap)
        {
            var b = UiKit.MakeButton(parent, text, text, color, Color.white, 32, onTap);
            Corner((RectTransform)b.transform, new Vector2(0.5f, 1f), new Vector2(0f, y), new Vector2(420f, 80f));
        }

        void OpenPause()
        {
            if (_sim == null || _sim.IsFinished || _pauseMenu == null || _pauseMenu.activeSelf) return;
            _menuPaused = true;
            _paused = true;
            AudioListener.pause = true;
            _pauseMenu.SetActive(true);
            _pauseMenu.transform.SetAsLastSibling();
            RefreshAdsDiag(Debug.isDebugBuild || _diagTaps >= 5);
        }

        void RefreshAdsDiag(bool show)
        {
            if (_adsDiag == null) return;
            _adsDiag.gameObject.SetActive(show);
            if (show) _adsDiag.text = _ads != null ? _ads.Diagnostico : "Anuncios: no iniciados";
        }

        void ClosePause()
        {
            if (_pauseMenu == null || !_pauseMenu.activeSelf) return;
            _pauseMenu.SetActive(false);
            _menuPaused = false;
            AudioListener.pause = false;
            _paused = _tutorial.ShowingIntro || _cutT >= 0f; // si estaba hablando el Tio o pasando la franja, sigue en pausa
        }
    }
}
