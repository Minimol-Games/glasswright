using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Glasswright.Editor
{
    // C01. Prévia sob demanda da loja com o compositor das câmeras de estudo.
    public sealed class WorkshopLookWindow : EditorWindow
    {
        private static readonly string[] Views =
        {
            "Cam_REF01_Jogo18", "Cam_REF02_Jogo18_Esquerda", "Cam_REF03_Jogo18_Direita", "Cam_REF04_Vitrola",
            "Cam_DET01_Cartao", "Cam_DET02_Sol", "Cam_DET03_Vitrine", "Cam_DET04_Bandeira"
        };
        private static readonly string[] Labels =
        {
            "01   Oficina", "02   Esquerda", "03   Direita", "04   Gramofone",
            "05   Cartão", "06   Rosácea", "07   Vitrine", "08   Tulipas"
        };
        [SerializeField] private int _view;
        private float _look;
        private RenderTexture _preview;
        private string _notice;
        private bool _pending;

        [MenuItem("Glasswright/Arte/Oficina • Revisar câmeras")]
        public static void Open()
        {
            var window = GetWindow<WorkshopLookWindow>("Oficina • Arte");
            window.minSize = new Vector2(520, 360);
            window.Request();
        }

        private void OnEnable()
        {
            EditorApplication.hierarchyChanged += InvalidateScene;
            Request();
        }

        private void InvalidateScene()
        {
            if (SceneManager.GetActiveScene().name != "House_LookDev") Request();
        }

        private void OnDisable()
        {
            EditorApplication.hierarchyChanged -= InvalidateScene;
            EditorApplication.delayCall -= RenderView;
            _pending = false;
            if (!_preview) return;
            _preview.Release();
            DestroyImmediate(_preview);
        }

        private void Request()
        {
            if (_pending) return;
            _pending = true;
            EditorApplication.delayCall += RenderView;
        }

        private void RenderView()
        {
            _pending = false;
            if (!this) return;
            var scene = SceneManager.GetActiveScene();
            var camera = scene.name == "House_LookDev"
                ? scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Camera>(true))
                    .FirstOrDefault(c => c.name == Views[_view])
                : null;
            if (!camera)
            {
                _notice = "Abra House_LookDev e clique em Atualizar. Câmera esperada: " + Views[_view];
                Repaint();
                return;
            }
            var target = camera.targetTexture;
            var rotation = camera.transform.localRotation;
            var previous = RenderTexture.active;
            try
            {
                if (_view == 0 && _look != 0)
                {
                    var limit = camera.transform.parent.Find(Views[_look < 0 ? 1 : 2]);
                    if (limit) camera.transform.localRotation = Quaternion.Slerp(rotation, limit.localRotation, Mathf.Abs(_look));
                }
                if (!_preview)
                    _preview = new RenderTexture(2184, 1224, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB)
                    {
                        antiAliasing = 4, hideFlags = HideFlags.HideAndDontSave, name = "Oficina • Prévia"
                    };
                camera.targetTexture = _preview;
                camera.Render();
                _notice = null;
            }
            catch (Exception error) { _notice = error.Message; }
            finally
            {
                camera.targetTexture = target;
                if (_view == 0 && _look != 0) camera.transform.localRotation = rotation;
                RenderTexture.active = previous;
                Repaint();
            }
        }

        // M06 · em Play, o giro pelas bordas (GwShopHeadLook) mostra o olhar atual e pode voltar ao centro.
        // O Editor não referencia o assembly de estudo; o componente é achado pelo nome do tipo.
        private void HeadLookControls()
        {
            var scene = SceneManager.GetActiveScene();
            var look = scene.name == "House_LookDev"
                ? scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<MonoBehaviour>(true))
                    .FirstOrDefault(m => m && m.GetType().Name == "GwShopHeadLook")
                : null;
            if (!look) return;
            var type = look.GetType();
            float Read(string name) => (float)type.GetProperty(name).GetValue(look);
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                var reason = (string)type.GetProperty("PauseReason").GetValue(look);
                GUILayout.Label($"Giro em Play   {Read("Yaw"):F1}° / {Read("Pitch"):F1}°   {reason}", EditorStyles.miniLabel);
                GUILayout.FlexibleSpace();
                if (GUILayout.Button("Centralizar giro", EditorStyles.toolbarButton)) type.GetMethod("Recenter").Invoke(look, null);
            }
            Repaint();
        }

        private void OnGUI()
        {
            var e = Event.current;
            int next = _view;
            if (e.type == EventType.KeyDown && (e.keyCode == KeyCode.RightArrow || e.keyCode == KeyCode.LeftArrow))
            {
                next = (_view + (e.keyCode == KeyCode.RightArrow ? 1 : Views.Length - 1)) % Views.Length;
                e.Use();
            }
            next = GUILayout.SelectionGrid(next, Labels, 4);
            if (next != _view) { _view = next; _look = 0; Request(); }
            if (_view == 0)
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    GUILayout.Label("Esquerda", GUILayout.Width(65));
                    var look = GUILayout.HorizontalSlider(_look, -1, 1);
                    GUILayout.Label("Direita", GUILayout.Width(50));
                    if (GUILayout.Button("Centralizar", GUILayout.Width(88))) look = 0;
                    if (look != _look) { _look = look; Request(); }
                }
            }
            if (EditorApplication.isPlaying) HeadLookControls();
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                GUILayout.Label(Views[_view] + "    /    2184 × 1224", EditorStyles.miniLabel);
                GUILayout.FlexibleSpace();
                if (GUILayout.Button("Atualizar", EditorStyles.toolbarButton)) Request();
            }
            if (_notice != null) EditorGUILayout.HelpBox(_notice, MessageType.Info);
            else if (_preview && _preview.IsCreated())
                GUI.DrawTexture(GUILayoutUtility.GetRect(1, 10000, 1, 10000), _preview, ScaleMode.ScaleToFit, false);
        }
    }
}
