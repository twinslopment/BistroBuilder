using System;
using System.Collections;
using System.IO;
using System.Linq;
using BistroBuilder.CameraSystem;
using BistroBuilder.Marmiton;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BistroBuilder.Cocinero
{
    // Cortina de espera, panel con lo que hace cada uno y vistas de camara.
    public sealed partial class CocinaDemostracion
    {
        private enum Vista { Cocina, Cocinero, Marmiton, Sala }

        private static readonly Color Oscuro = new Color32(40, 33, 26, 245), Marfil = new Color32(246, 236, 218, 255), Oro = new Color32(168, 116, 52, 255), Boton0 = new Color32(76, 63, 49, 255);

        private RectTransform _raiz, _cortina, _panel;
        private TMP_Text _aviso, _hace, _lava;
        private readonly Image[] _botones = new Image[4];
        private Vista _vista = Vista.Cocina;
        private BistroBuilderProfessionalCameraController _camara;
        private BistroBuilderCameraNavigationState _sala;
        private CocineroPresencia _cocineros;
        private MarmitonPresencia _marmitones;
        private BistroBuilderKitchenPorterService _lavado;

        private void CrearPantalla()
        {
            var o = new GameObject("DemoCocina", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            o.transform.SetParent(transform, false);
            var lienzo = o.GetComponent<Canvas>();
            lienzo.renderMode = RenderMode.ScreenSpaceOverlay;
            lienzo.sortingOrder = 30000;
            var escala = o.GetComponent<CanvasScaler>();
            escala.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            escala.referenceResolution = new Vector2(1600, 900);
            escala.matchWidthOrHeight = 0.5f;
            _raiz = (RectTransform)o.transform;

            _cortina = Caja("Cortina", _raiz, Vector2.zero, Vector2.one, new Color32(30, 24, 19, 255));
            _aviso = Texto("Aviso", _cortina, "Preparando la cocina…", 34, Marfil, true);
            _aviso.rectTransform.anchorMin = new Vector2(0.1f, 0.3f);
            _aviso.rectTransform.anchorMax = new Vector2(0.9f, 0.7f);
            _aviso.rectTransform.offsetMin = _aviso.rectTransform.offsetMax = Vector2.zero;
            _aviso.alignment = TextAlignmentOptions.Center;
        }

        private void Aviso(string texto)
        {
            if (_aviso == null) return;
            _aviso.text = texto;
            _aviso.fontSize = 22;
        }

        private static RectTransform Caja(string nombre, Transform padre, Vector2 min, Vector2 max, Color color)
        {
            var r = (RectTransform)new GameObject(nombre, typeof(RectTransform), typeof(Image)).transform;
            r.SetParent(padre, false);
            r.anchorMin = min;
            r.anchorMax = max;
            r.offsetMin = r.offsetMax = Vector2.zero;
            r.GetComponent<Image>().color = color;
            return r;
        }

        private static TMP_Text Texto(string nombre, Transform padre, string texto, float cuerpo, Color color, bool titulo)
        {
            var o = new GameObject(nombre, typeof(RectTransform));
            o.transform.SetParent(padre, false);
            var t = o.AddComponent<TextMeshProUGUI>();
            t.font = titulo ? BistroBuilderEditorV2ApprovedTypography.Heading : BistroBuilderTypography.Emphasis;
            t.text = texto;
            t.fontSize = cuerpo;
            t.color = color;
            t.raycastTarget = false;
            return t;
        }

        private static void Poner(RectTransform r, float x, float y, float ancho, float alto)
        {
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(0, 1);
            r.anchoredPosition = new Vector2(x, -y);
            r.sizeDelta = new Vector2(ancho, alto);
        }

        private void QuitarCortina()
        {
            _cocineros = FindFirstObjectByType<CocineroPresencia>();
            _marmitones = FindFirstObjectByType<MarmitonPresencia>();
            _lavado = FindFirstObjectByType<BistroBuilderKitchenPorterService>();
            Destroy(_cortina.gameObject);
            _panel = Caja("Panel", _raiz, new Vector2(1, 1), new Vector2(1, 1), Oscuro);
            _panel.pivot = new Vector2(1, 1);
            _panel.anchoredPosition = new Vector2(-16, -98);
            _panel.sizeDelta = new Vector2(520, 222);
            Poner(Texto("Titulo", _panel, "Cocina en marcha", 23, Marfil, true).rectTransform, 18, 12, 484, 30);
            Poner((_hace = Texto("Cocinero", _panel, "", 16, Marfil, false)).rectTransform, 18, 48, 484, 24);
            Poner((_lava = Texto("Marmiton", _panel, "", 16, Marfil, false)).rectTransform, 18, 73, 484, 24);
            string[] nombres = { "Cocina", "Cocinero", "Marmitón", "Local" };
            for (int i = 0; i < 4; i++)
            {
                Vista v = (Vista)i;
                RectTransform b = Caja("Ver" + nombres[i], _panel, Vector2.zero, Vector2.zero, Boton0);
                Poner(b, 18 + i * 123, 106, 115, 36);
                _botones[i] = b.GetComponent<Image>();
                b.gameObject.AddComponent<Button>().onClick.AddListener(() => Mirar(v, false));
                TMP_Text t = Texto("Nombre", b, nombres[i], 14, Marfil, false);
                t.textWrappingMode = TextWrappingModes.NoWrap;
                t.rectTransform.anchorMin = Vector2.zero;
                t.rectTransform.anchorMax = Vector2.one;
                t.rectTransform.offsetMin = t.rectTransform.offsetMax = Vector2.zero;
                t.alignment = TextAlignmentOptions.Center;
            }
            Poner(Texto("Ayuda", _panel, "Botón derecho: girar  ·  Rueda: acercar  ·  Botón central: mover", 13, new Color32(206, 190, 164, 255), false).rectTransform, 18, 192, 484, 22);
            RectTransform lava = Caja("CambiarLavado", _panel, Vector2.zero, Vector2.zero, Boton0);
            Poner(lava, 18, 149, 484, 34);
            lava.gameObject.AddComponent<Button>().onClick.AddListener(() =>
            {
                _marmitones.SoloFregadero = !_marmitones.SoloFregadero;
                _modoLavado.text = ModoLavado;
            });
            _modoLavado = Texto("Nombre", lava, "", 14, Marfil, false);
            _modoLavado.rectTransform.anchorMin = Vector2.zero;
            _modoLavado.rectTransform.anchorMax = Vector2.one;
            _modoLavado.rectTransform.offsetMin = _modoLavado.rectTransform.offsetMax = Vector2.zero;
            _modoLavado.alignment = TextAlignmentOptions.Center;
            _modoLavado.text = ModoLavado;
            PonerBotonGenero();
        }

        private TMP_Text _modoLavado;
        private string ModoLavado => _marmitones.SoloFregadero ? "Lava a mano en el fregadero  ·  pulsa para usar el lavavajillas" : "Usa el lavavajillas  ·  pulsa para que friegue a mano";

        private static string Actividad(MarmitonAgente a)
        {
            if (a == null || !a.Trabajando) return "Espera platos sucios";
            if (!a.Gestos.Ocupado) return "Va a su puesto";
            return a.Gestos.Actual switch
            {
                GestoMarmiton.AbrirLavavajillas => "Abre el lavavajillas",
                GestoMarmiton.ColocarPlatos => "Coloca los platos",
                GestoMarmiton.CerrarLavavajillas => "Cierra el lavavajillas",
                GestoMarmiton.PlatosAlFregadero => "Lleva los platos al fregadero",
                _ => "Friega los platos"
            };
        }

        private void Mirar(Vista vista, bool deGolpe)
        {
            if (_camara == null)
            {
                _camara = FindFirstObjectByType<BistroBuilderCameraInspectionService>().Controller;
                _sala = _camara.CurrentState;
            }
            _vista = vista;
            // En servicio la camara del juego es fija; aqui se puede mover para ver el trabajo de cerca.
            _camara.SetContextAllowsNavigation(true);
            switch (vista)
            {
                case Vista.Sala: _camara.SetTargetState(_sala, deGolpe); break;
                case Vista.Cocina: _camara.SetTargetState(new BistroBuilderCameraNavigationState(_centro + Vector3.up * 0.7f - _v * 0.1f - _u * 0.7f, _giro, 56f, 6.4f), deGolpe); break;
                default: _camara.SetTargetState(new BistroBuilderCameraNavigationState(Foco(vista), _giro, 42f, 3.5f), deGolpe); break;
            }
        }

        private Vector3 Foco(Vista vista)
        {
            Transform t = vista == Vista.Cocinero ? _cocineros?.Agentes.FirstOrDefault()?.transform : _marmitones?.Agentes.FirstOrDefault()?.transform;
            return (t != null ? t.position + t.forward * 0.25f : _centro) + Vector3.up * 1.0f;
        }

        private void LateUpdate()
        {
            if (_panel == null || _camara == null) return;
            DarFaena();
            SeguirAbierto();
            CocineroAgente c = _cocineros != null ? _cocineros.Agentes.FirstOrDefault() : null;
            _hace.text = "<color=#DEAC62>Cocinero</color>   " + (c != null ? c.Actividad : "Fuera de turno");
            MarmitonAgente m = _marmitones != null ? _marmitones.Agentes.FirstOrDefault() : null;
            int faltan = _lavado != null ? _lavado.Pending : 0;
            _lava.text = "<color=#DEAC62>Marmitón</color>   " + Actividad(m) + (faltan > 0 ? $"  ·  {faltan} en espera" : "");
            for (int i = 0; i < 4; i++) _botones[i].color = (int)_vista == i ? Oro : Boton0;
            // Mientras se sigue a alguien, la camara va con el; en cuanto se mueve a mano, se queda libre.
            if (_vista is Vista.Cocinero or Vista.Marmiton)
            {
                Vector3 foco = Foco(_vista);
                if ((_camara.TargetState.FocusPoint - foco).sqrMagnitude > 0.0004f)
                    _camara.SetFocusPoint(Vector3.Lerp(_camara.TargetState.FocusPoint, foco, 1f - Mathf.Exp(-3f * Time.unscaledDeltaTime)), false);
            }
        }

        // ---------------------------------------------------------------- comprobacion automatica (--bb-demo-capturas <carpeta> <segundos>)

        private IEnumerator Capturas()
        {
            string[] args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, "--bb-demo-capturas");
            if (i < 0) yield break;
            string carpeta = args[i + 1];
            float cambiar = Time.realtimeSinceStartup + 75f;
            float hasta = Time.realtimeSinceStartup + float.Parse(args[i + 2]);
            Directory.CreateDirectory(carpeta);
            int n = 0;
            string antes = "";
            float cambio = 0f, foto = 0f;
            using var diario = new StreamWriter(Path.Combine(carpeta, "demo.txt")) { AutoFlush = true };
            while (Time.realtimeSinceStartup < hasta)
            {
                if (Time.realtimeSinceStartup > cambiar) { cambiar = float.PositiveInfinity; _panel.Find("CambiarLavado").GetComponent<Button>().onClick.Invoke(); }
                CocineroAgente c = _cocineros.Agentes.FirstOrDefault();
                MarmitonAgente m = _marmitones.Agentes.FirstOrDefault();
                string ahora = (c != null ? c.Actividad + "/" + c.Gestos.Actual + (c.Tarea != "" ? " [" + c.Tarea + "]" : "") : "-") + " | " + Actividad(m) + " | lavados " + _lavado.Completed + "+" + _lavado.Pending;
                if (ahora != antes)
                {
                    antes = ahora;
                    cambio = Time.realtimeSinceStartup;
                    var reloj = FindFirstObjectByType<GameClock>();
                    diario.WriteLine($"{Time.realtimeSinceStartup:0.0}s {reloj.Hour:00}:{reloj.Minute:00} {1f / Mathf.Max(0.0001f, Time.smoothDeltaTime):0}fps {ahora}");
                    foto = cambio + 1.1f;
                }
                if (foto > 0f && Time.realtimeSinceStartup >= foto && n < 90)
                {
                    foto = 0f;
                    // Alterna las vistas para tener de cerca a los dos.
                    Vista v = n % 4 == 3 ? Vista.Cocina : n % 4 == 2 ? Vista.Marmiton : Vista.Cocinero;
                    Mirar(v, true);
                    yield return null;
                    yield return new WaitForEndOfFrame();
                    Texture2D t = ScreenCapture.CaptureScreenshotAsTexture();
                    File.WriteAllBytes(Path.Combine(carpeta, $"{n:00}_{v}_{(c != null ? c.Gestos.Actual : "")}.jpg"), t.EncodeToJPG(85));
                    Destroy(t);
                    n++;
                }
                yield return null;
            }
            diario.WriteLine("FIN");
            Application.Quit();
        }
    }
}
