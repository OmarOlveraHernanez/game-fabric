using Tacos.Logic;
using Tacos.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Tacos
{
    /// <summary>
    /// "ELIGE TU COCINERO" a pantalla completa, estilo Metal Slug (como la primera propuesta del Figma):
    /// tres franjas de brocha (rojo, turquesa, maiz) con el cocinero de cuerpo entero, su nombre y lo que hace.
    /// Sale cada vez que vas a empezar una mision desde la calle; antes eran tres caritas en la tarjeta
    /// y los jugadores no se daban cuenta de que se podia escoger.
    /// </summary>
    public sealed partial class TacosGame
    {
        RectTransform _cooks;
        Image _cooksBg;
        Text _cooksMission;
        Button _cooksGo;
        readonly RectTransform[] _cookCol = new RectTransform[3];
        readonly Image[] _cookBrush = new Image[3], _cookArt = new Image[3];
        readonly Text[] _cookName = new Text[3], _cookPerk = new Text[3];
        readonly Image[] _cookCheck = new Image[3];
        static readonly Color[] CookColors = { UiKit.Chile, UiKit.Turq, UiKit.Maiz };
        float _cookPickTime = -10f;
        int _cookPicked = -1;

        void BuildCookSelect()
        {
            _cooks = UiKit.Stretch(UiKit.NewRect("EligeCocinero", _root));
            var bg = UiKit.Panel(_cooks, "Fondo", UiKit.Night, false, true);
            UiKit.Stretch(bg.rectTransform);
            _cooksBg = UiKit.Picture(_cooks, "Calle", null);
            _cooksBg.preserveAspect = false;
            _cooksBg.color = new Color(0.32f, 0.28f, 0.42f, 1f); // la calle del mundo, oscurita, de fondo
            _cooksBg.raycastTarget = false;
            UiKit.Stretch(_cooksBg.rectTransform);

            for (int i = 0; i < 3; i++)
            {
                int slot = i;
                var col = UiKit.NewRect("Cocinero " + i, _cooks);
                Corner(col, new Vector2(0.5f, 0.5f), new Vector2((i - 1) * 560f, 10f), new Vector2(520f, 780f));
                _cookCol[i] = col;
                var brush = UiKit.Picture(col, "Brocha", TacosArt.Get("ui_brocha"));
                brush.preserveAspect = false;
                UiKit.Stretch(brush.rectTransform);
                if (brush.sprite == null) brush.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -6f); // respaldo: franja lisa inclinada
                _cookBrush[i] = brush;

                var art = UiKit.Picture(col, "Cuerpo", null);
                art.preserveAspect = true;
                art.raycastTarget = false;
                var ar = art.rectTransform;
                ar.anchorMin = new Vector2(0.04f, 0.2f); ar.anchorMax = new Vector2(0.96f, 0.97f);
                ar.offsetMin = ar.offsetMax = Vector2.zero;
                ar.pivot = new Vector2(0.5f, 0f);
                _cookArt[i] = art;

                var name = UiKit.Outlined(col, "", 62, Color.white, TextAnchor.MiddleCenter, 5f);
                name.font = UiKit.Display;
                name.raycastTarget = false;
                Corner(name.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 120f), new Vector2(560f, 90f));
                name.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 4f);
                _cookName[i] = name;

                var perkBg = UiKit.Panel(col, "Habilidad", new Color(0.05f, 0.04f, 0.08f, 0.85f), true, false);
                Corner(perkBg.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 20f), new Vector2(470f, 86f));
                var perk = UiKit.Label(perkBg.transform, "", 25, UiKit.Cream, TextAnchor.MiddleCenter);
                UiKit.Stretch(perk.rectTransform).offsetMin = new Vector2(14f, 6f);
                perk.rectTransform.offsetMax = new Vector2(-14f, -6f);
                _cookPerk[i] = perk;

                // palomita del que va a cocinar
                var check = UiKit.Picture(col, "Elegido", UiKit.CircleSprite);
                check.color = Color.white;
                check.raycastTarget = false;
                Corner(check.rectTransform, new Vector2(1f, 1f), new Vector2(-30f, -20f), new Vector2(86f, 86f));
                var tick = UiKit.Star(check.transform, "Estrella");
                tick.color = UiKit.Maiz;
                UiKit.Stretch(tick.rectTransform).offsetMin = new Vector2(12f, 12f);
                tick.rectTransform.offsetMax = new Vector2(-12f, -12f);
                tick.raycastTarget = false;
                _cookCheck[i] = check;

                // toda la franja se toca: un toque lo elige, otro toque (o el boton) empieza
                var hit = col.gameObject.AddComponent<Image>();
                hit.color = new Color(0f, 0f, 0f, 0f);
                var b = col.gameObject.AddComponent<Button>();
                b.transition = Selectable.Transition.None;
                b.onClick.AddListener(() => PickCook(slot));
            }

            var title = UiKit.Outlined(_cooks, "ELIGE TU COCINERO", 76, UiKit.Maiz, TextAnchor.MiddleLeft, 6f);
            title.font = UiKit.Display;
            title.raycastTarget = false;
            Corner(title.rectTransform, new Vector2(0f, 1f), new Vector2(230f, -14f), new Vector2(1100f, 110f));
            title.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 2f);

            _cooksMission = UiKit.Outlined(_cooks, "", 30, UiKit.Cream, TextAnchor.MiddleRight, 3f);
            _cooksMission.raycastTarget = false;
            Corner(_cooksMission.rectTransform, new Vector2(1f, 1f), new Vector2(-30f, -30f), new Vector2(620f, 70f));

            var back = UiKit.MakeButton(_cooks, "Regresar", "‹ Misiones", new Color(0.08f, 0.07f, 0.12f, 0.9f), UiKit.Cream, 26, ShowZone);
            Corner((RectTransform)back.transform, new Vector2(0f, 1f), new Vector2(18f, -22f), new Vector2(190f, 66f));

            _cooksGo = UiKit.MakeButton(_cooks, "Empezar", "¡A COCINAR!", UiKit.Chile, Color.white, 40, StartTurn);
            Corner((RectTransform)_cooksGo.transform, new Vector2(0.5f, 0f), new Vector2(0f, 6f), new Vector2(460f, 92f));
            UiKit.Highlight(_cooksGo, UiKit.Maiz, true);
            _cooks.gameObject.SetActive(false);
        }

        /// <summary>De la calle a escoger cocinero (el que traias ya viene elegido).</summary>
        void ShowCookSelect()
        {
            if (!Unlocked(_mission)) return;
            if (_cooks == null) { StartTurn(); return; }
            ShowScreen(_cooks);
            var lvl = Missions[_mission];
            _cooksBg.sprite = TacosArt.Get(StreetArt[Mathf.Min(_playWorld, StreetArt.Length - 1)]);
            _cooksBg.enabled = _cooksBg.sprite != null;
            _cooksMission.text = $"Misión {_mission + 1} · {lvl.Name}";
            var grito = new[] { "¡A TAQUEAR!", "¡A GARNACHEAR!", "¡A ELOTEAR!", "¡A POZOLEAR!", "¡A TAMALEAR!", "¡A LA FERIA!" };
            _cooksGo.GetComponentInChildren<Text>().text = grito[Mathf.Clamp((int)lvl.Stall, 0, grito.Length - 1)];
            var cooks = TaqueroDef.For(lvl.Stall);
            for (int i = 0; i < 3; i++)
            {
                bool has = i < cooks.Length;
                _cookCol[i].gameObject.SetActive(has);
                if (!has) continue;
                _cookName[i].text = cooks[i].Name.ToUpperInvariant();
                _cookPerk[i].text = cooks[i].Perk;
            }
            _cookPicked = -1;
            RefreshCooks();
        }

        void PickCook(int slot)
        {
            var cooks = TaqueroDef.For(Missions[_mission].Stall);
            if (slot >= cooks.Length) return;
            // tocar otra vez al que ya estaba elegido = empezar (como en las maquinitas)
            if (cooks[slot] == _taq && Time.unscaledTime - _cookPickTime < 1.2f && _cookPicked == slot) { StartTurn(); return; }
            _taq = cooks[slot];
            _cookPicked = slot;
            _cookPickTime = Time.unscaledTime;
            UiKit.Clicked?.Invoke();
            Audio.PlaySfx(_snd.Listo, 0.35f);
            RefreshCooks();
        }

        void RefreshCooks()
        {
            var cooks = TaqueroDef.For(Missions[_mission].Stall);
            for (int i = 0; i < 3 && i < cooks.Length; i++)
            {
                bool sel = cooks[i] == _taq;
                var c = CookColors[i];
                _cookBrush[i].color = sel ? c : Color.Lerp(c, new Color(0.1f, 0.08f, 0.14f), 0.62f);
                _cookArt[i].sprite = TacosArt.Taquero(cooks[i].Id, sel ? TacosArt.Pose.Festeja : TacosArt.Pose.Quieto);
                _cookArt[i].enabled = _cookArt[i].sprite != null;
                _cookArt[i].color = sel ? Color.white : new Color(0.5f, 0.48f, 0.56f, 1f);
                _cookName[i].color = sel ? Color.white : new Color(0.7f, 0.68f, 0.75f);
                _cookCheck[i].enabled = sel;
                _cookCheck[i].transform.GetChild(0).gameObject.SetActive(sel);
                _cookCol[i].SetAsLastSibling();
            }
            // el elegido queda encima de los otros
            for (int i = 0; i < 3 && i < cooks.Length; i++)
                if (cooks[i] == _taq) _cookCol[i].SetAsLastSibling();
            _cooksGo.transform.SetAsLastSibling();
        }

        /// <summary>Cada cuadro: el elegido brinca un poquito y se ve mas grande.</summary>
        void AnimateCooks()
        {
            if (_cooks == null || !_cooks.gameObject.activeSelf) return;
            // el fondo tambien se sale de la zona segura (sin franja negra junto al notch)
            if (Stage.CanvasArea(_cooks, out var full, out var mid))
                foreach (var bgRt in new[] { (RectTransform)_cooksBg.transform.parent.GetChild(0), _cooksBg.rectTransform })
                {
                    bgRt.anchorMin = bgRt.anchorMax = bgRt.pivot = new Vector2(0.5f, 0.5f);
                    bgRt.sizeDelta = full;
                    bgRt.anchoredPosition = mid;
                }
            var cooks = TaqueroDef.For(Missions[_mission].Stall);
            float t = Time.unscaledTime;
            for (int i = 0; i < 3 && i < cooks.Length; i++)
            {
                bool sel = cooks[i] == _taq;
                float target = sel ? 1.06f : 0.94f;
                float s = Mathf.Lerp(_cookCol[i].localScale.x, target, 1f - Mathf.Exp(-12f * Time.unscaledDeltaTime));
                if (sel && t - _cookPickTime < 0.25f) s += 0.05f * Mathf.Sin((t - _cookPickTime) / 0.25f * Mathf.PI);
                _cookCol[i].localScale = new Vector3(s, s, 1f);
                float bob = sel ? 6f * Mathf.Sin(t * 4f) : 0f;
                _cookArt[i].rectTransform.anchoredPosition = new Vector2(0f, bob);
            }
            float pulse = 1f + 0.04f * Mathf.Sin(t * 5f);
            _cooksGo.transform.localScale = new Vector3(pulse, pulse, 1f);
        }
    }
}
