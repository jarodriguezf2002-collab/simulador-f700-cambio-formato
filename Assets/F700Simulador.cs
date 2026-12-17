// F700Simulador.cs - Simulador MultiPack Fardellatrice F 700 (archivo único)
// Copiar en Assets/ y pulsar Play en cualquier escena.
using System.Collections.Generic;
using System.Collections;
using System;
using UnityEngine.Rendering;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem;
#endif

// ===== SimInput.cs =====
// Envoltura de entrada: funciona con el Input Manager clásico o con el nuevo Input System.

namespace F700
{
    public enum SimKey { Forward, Back, Left, Right, Run, Interact, Increase, Decrease, Escape, Help, Checklist, Tour }

    public static class SimInput
    {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
        static KeyControl[] Controls(SimKey k)
        {
            var kb = Keyboard.current;
            if (kb == null) return new KeyControl[0];
            switch (k)
            {
                case SimKey.Forward: return new[] { kb.wKey, kb.upArrowKey };
                case SimKey.Back: return new[] { kb.sKey, kb.downArrowKey };
                case SimKey.Left: return new[] { kb.aKey, kb.leftArrowKey };
                case SimKey.Right: return new[] { kb.dKey, kb.rightArrowKey };
                case SimKey.Run: return new[] { kb.leftShiftKey, kb.rightShiftKey };
                case SimKey.Interact: return new[] { kb.eKey };
                case SimKey.Increase: return new[] { kb.rKey };
                case SimKey.Decrease: return new[] { kb.fKey };
                case SimKey.Escape: return new[] { kb.escapeKey };
                case SimKey.Help: return new[] { kb.hKey };
                case SimKey.Checklist: return new[] { kb.tabKey };
                case SimKey.Tour: return new[] { kb.vKey };
            }
            return new KeyControl[0];
        }
        public static bool Held(SimKey k) { foreach (var c in Controls(k)) if (c != null && c.isPressed) return true; return false; }
        public static bool Down(SimKey k) { foreach (var c in Controls(k)) if (c != null && c.wasPressedThisFrame) return true; return false; }
        public static Vector2 MouseDelta { get { var m = Mouse.current; return m == null ? Vector2.zero : m.delta.ReadValue() * 0.08f; } }
        public static float Scroll { get { var m = Mouse.current; if (m == null) return 0f; float y = m.scroll.ReadValue().y; return Mathf.Abs(y) < 0.01f ? 0f : Mathf.Sign(y); } }
        public static bool LeftClick { get { var m = Mouse.current; return m != null && m.leftButton.wasPressedThisFrame; } }
        public static bool RightHeld { get { var m = Mouse.current; return m != null && m.rightButton.isPressed; } }
#else
        static KeyCode[] Codes(SimKey k)
        {
            switch (k)
            {
                case SimKey.Forward: return new[] { KeyCode.W, KeyCode.UpArrow };
                case SimKey.Back: return new[] { KeyCode.S, KeyCode.DownArrow };
                case SimKey.Left: return new[] { KeyCode.A, KeyCode.LeftArrow };
                case SimKey.Right: return new[] { KeyCode.D, KeyCode.RightArrow };
                case SimKey.Run: return new[] { KeyCode.LeftShift, KeyCode.RightShift };
                case SimKey.Interact: return new[] { KeyCode.E };
                case SimKey.Increase: return new[] { KeyCode.R };
                case SimKey.Decrease: return new[] { KeyCode.F };
                case SimKey.Escape: return new[] { KeyCode.Escape };
                case SimKey.Help: return new[] { KeyCode.H };
                case SimKey.Checklist: return new[] { KeyCode.Tab };
                case SimKey.Tour: return new[] { KeyCode.V };
            }
            return new KeyCode[0];
        }
        public static bool Held(SimKey k) { foreach (var c in Codes(k)) if (Input.GetKey(c)) return true; return false; }
        public static bool Down(SimKey k) { foreach (var c in Codes(k)) if (Input.GetKeyDown(c)) return true; return false; }
        public static Vector2 MouseDelta { get { return new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y")) * 2.2f; } }
        public static float Scroll { get { float y = Input.mouseScrollDelta.y; return Mathf.Abs(y) < 0.01f ? 0f : Mathf.Sign(y); } }
        public static bool LeftClick { get { return Input.GetMouseButtonDown(0); } }
        public static bool RightHeld { get { return Input.GetMouseButton(1); } }
#endif
    }
}

// ===== Mat.cs =====
// Fábrica de materiales: compatible con Built-in (Standard) y con URP (Lit).

namespace F700
{
    public static class Mat
    {
        static Shader lit;
        static bool srp;
        static readonly Dictionary<string, Material> cache = new Dictionary<string, Material>();

        static Shader Lit
        {
            get
            {
                if (lit != null) return lit;
                srp = GraphicsSettings.currentRenderPipeline != null;
                if (srp) lit = Shader.Find("Universal Render Pipeline/Lit");
                if (lit == null) { lit = Shader.Find("Standard"); srp = false; }
                if (lit == null) lit = Shader.Find("Diffuse");
                return lit;
            }
        }

        public static Material Solid(Color c, float metallic = 0f, float smooth = 0.4f)
        {
            string key = "S" + c + metallic + smooth;
            Material m;
            if (cache.TryGetValue(key, out m)) return m;
            m = New(c, metallic, smooth);
            cache[key] = m;
            return m;
        }

        public static Material New(Color c, float metallic = 0f, float smooth = 0.4f)
        {
            var m = new Material(Lit);
            SetColor(m, c);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smooth);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
            return m;
        }

        public static Material Steel() { return Solid(new Color(0.72f, 0.74f, 0.76f), 0.85f, 0.62f); }
        public static Material DarkSteel() { return Solid(new Color(0.30f, 0.31f, 0.33f), 0.8f, 0.5f); }
        public static Material Alu() { return Solid(new Color(0.80f, 0.81f, 0.83f), 0.6f, 0.45f); }
        public static Material Black() { return Solid(new Color(0.06f, 0.06f, 0.07f), 0.3f, 0.35f); }
        public static Material LeverGreen() { return Solid(new Color(0.15f, 0.72f, 0.62f), 0f, 0.55f); }

        public static Material Emissive(Color c, Color emission)
        {
            var m = New(c, 0f, 0.5f);
            if (m.HasProperty("_EmissionColor"))
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", emission);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            }
            return m;
        }

        public static Material Transparent(Color c, float smooth = 0.9f)
        {
            var m = New(c, 0f, smooth);
            bool urp = m.HasProperty("_Surface");
            if (urp)
            {
                m.SetFloat("_Surface", 1f);
                m.SetFloat("_Blend", 0f);
                m.SetOverrideTag("RenderType", "Transparent");
                m.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
                m.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
                if (m.HasProperty("_SrcBlendAlpha")) m.SetInt("_SrcBlendAlpha", (int)BlendMode.One);
                if (m.HasProperty("_DstBlendAlpha")) m.SetInt("_DstBlendAlpha", (int)BlendMode.OneMinusSrcAlpha);
                m.SetInt("_ZWrite", 0);
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            }
            else
            {
                m.SetFloat("_Mode", 2f);
                m.SetOverrideTag("RenderType", "Transparent");
                m.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
                m.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
                m.SetInt("_ZWrite", 0);
                m.DisableKeyword("_ALPHATEST_ON");
                m.EnableKeyword("_ALPHABLEND_ON");
                m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            }
            m.renderQueue = 3000;
            return m;
        }

        public static Material Textured(Texture2D tex, Color tint, Vector2 tiling, float metallic = 0f, float smooth = 0.3f)
        {
            var m = New(tint, metallic, smooth);
            if (m.HasProperty("_BaseMap")) { m.SetTexture("_BaseMap", tex); m.SetTextureScale("_BaseMap", tiling); }
            if (m.HasProperty("_MainTex")) { m.SetTexture("_MainTex", tex); m.SetTextureScale("_MainTex", tiling); }
            return m;
        }

        public static void SetColor(Material m, Color c)
        {
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            if (m.HasProperty("_Color")) m.SetColor("_Color", c);
        }

        public static void SetOffset(Material m, Vector2 o)
        {
            if (m.HasProperty("_BaseMap")) m.SetTextureOffset("_BaseMap", o);
            if (m.HasProperty("_MainTex")) m.SetTextureOffset("_MainTex", o);
        }

        // ---------- Texturas procedurales ----------
        public static Texture2D Stripes(Color a, Color b, int size = 64, int stripe = 6)
        {
            var t = new Texture2D(size, size, TextureFormat.RGBA32, true);
            for (int x = 0; x < size; x++)
                for (int y = 0; y < size; y++)
                    t.SetPixel(x, y, (x % (size / 2)) < stripe ? b : a);
            t.wrapMode = TextureWrapMode.Repeat; t.filterMode = FilterMode.Bilinear; t.Apply();
            return t;
        }

        public static Texture2D Mesh(Color bg, Color wire, int size = 64)
        {
            var t = new Texture2D(size, size, TextureFormat.RGBA32, true);
            for (int x = 0; x < size; x++)
                for (int y = 0; y < size; y++)
                {
                    bool w = (x % 8) < 2 || ((x + y) % 16) < 3;
                    t.SetPixel(x, y, w ? wire : bg);
                }
            t.wrapMode = TextureWrapMode.Repeat; t.Apply();
            return t;
        }

        public static Texture2D Grid(Color bg, Color line, int size = 128)
        {
            var t = new Texture2D(size, size, TextureFormat.RGBA32, true);
            for (int x = 0; x < size; x++)
                for (int y = 0; y < size; y++)
                    t.SetPixel(x, y, (x < 2 || y < 2) ? line : bg);
            t.wrapMode = TextureWrapMode.Repeat; t.Apply();
            return t;
        }
    }
}

// ===== Build.cs =====
// Utilidades para construir la máquina con primitivas.

namespace F700
{
    public static class Build
    {
        static Font font;
        // Relación tamaño de fuente -> unidades de mundo de TextMesh (ajústela si el texto se ve muy grande/pequeño).
        public const float TextUnitsPerFontPoint = 0.1f;

        public static Transform Node(string name, Transform parent, Vector3 lpos)
        {
            var g = new GameObject(name);
            g.transform.SetParent(parent, false);
            g.transform.localPosition = lpos;
            return g.transform;
        }

        public static Transform Node(string name, Transform parent, Vector3 lpos, Quaternion lrot)
        {
            var t = Node(name, parent, lpos);
            t.localRotation = lrot;
            return t;
        }

        public static GameObject Box(string name, Transform parent, Vector3 lpos, Vector3 size, Material m, bool collider = true)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Setup(g, name, parent, lpos, Quaternion.identity, size, m, collider);
            return g;
        }

        public static GameObject Box(string name, Transform parent, Vector3 lpos, Quaternion lrot, Vector3 size, Material m, bool collider = true)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Setup(g, name, parent, lpos, lrot, size, m, collider);
            return g;
        }

        // Cilindro con eje "axis" (en espacio local del padre).
        public static GameObject Cyl(string name, Transform parent, Vector3 lpos, float radius, float length, Vector3 axis, Material m, bool collider = true)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Setup(g, name, parent, lpos, Quaternion.FromToRotation(Vector3.up, axis.normalized),
                new Vector3(radius * 2f, length * 0.5f, radius * 2f), m, collider);
            return g;
        }

        public static GameObject Sphere(string name, Transform parent, Vector3 lpos, float radius, Material m, bool collider = true)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Setup(g, name, parent, lpos, Quaternion.identity, Vector3.one * radius * 2f, m, collider);
            return g;
        }

        static void Setup(GameObject g, string name, Transform parent, Vector3 lpos, Quaternion lrot, Vector3 scale, Material m, bool collider)
        {
            g.name = name;
            g.transform.SetParent(parent, false);
            g.transform.localPosition = lpos;
            g.transform.localRotation = lrot;
            g.transform.localScale = scale;
            g.GetComponent<Renderer>().sharedMaterial = m;
            if (!collider)
            {
                var c = g.GetComponent<Collider>();
                c.enabled = false;
                UnityEngine.Object.Destroy(c);
            }
        }

        public static void NoShadows(GameObject g)
        {
            foreach (var r in g.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.Off;
        }

        public static SphereCollider Trigger(GameObject g, float radius)
        {
            var s = g.AddComponent<SphereCollider>();
            s.isTrigger = true; s.radius = radius;
            return s;
        }

        public static Font DefaultFont
        {
            get
            {
                if (font != null) return font;
#if UNITY_2022_2_OR_NEWER
                font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
#else
                font = Resources.GetBuiltinResource<Font>("Arial.ttf");
#endif
                return font;
            }
        }

        public static TextMesh Label(string name, Transform parent, Vector3 lpos, string text, float height, Color color, bool billboard, TextAnchor anchor = TextAnchor.MiddleCenter)
        {
            var g = new GameObject(name);
            g.transform.SetParent(parent, false);
            g.transform.localPosition = lpos;
            var tm = g.AddComponent<TextMesh>();
            tm.font = DefaultFont;
            tm.fontSize = 64;
            tm.characterSize = height / (64f * TextUnitsPerFontPoint);
            tm.anchor = anchor;
            tm.alignment = TextAlignment.Center;
            tm.color = color;
            tm.text = text;
            var mr = g.GetComponent<MeshRenderer>();
            if (tm.font != null) mr.sharedMaterial = tm.font.material;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            if (billboard) g.AddComponent<Billboard>();
            return tm;
        }

        public static float Smooth(float t) { t = Mathf.Clamp01(t); return t * t * (3f - 2f * t); }
    }

    public class Billboard : MonoBehaviour
    {
        void LateUpdate()
        {
            var c = Camera.main;
            if (c == null) return;
            Vector3 d = transform.position - c.transform.position;
            if (d.sqrMagnitude > 1e-6f) transform.rotation = Quaternion.LookRotation(d, Vector3.up);
        }
    }

    // Gira continuamente un transform alrededor de su eje local Y mientras "spin" sea verdadero.
    public class Spinner : MonoBehaviour
    {
        public float degPerSec = 360f;
        public System.Func<bool> active;
        void Update()
        {
            if (active == null || active()) transform.Rotate(Vector3.up, degPerSec * Time.deltaTime, Space.Self);
        }
    }

    // Listones que avanzan sobre una banda para que se vea su movimiento.
    public class BeltAnimator : MonoBehaviour
    {
        public float x0, x1;
        public System.Func<float> speed;
        readonly System.Collections.Generic.List<Transform> slats = new System.Collections.Generic.List<Transform>();

        public static BeltAnimator Create(Transform parent, float x0, float x1, float topY, float z, float width, float spacing, Color color, System.Func<float> speed)
        {
            var node = Build.Node("Listones", parent, Vector3.zero);
            var a = node.gameObject.AddComponent<BeltAnimator>();
            a.x0 = x0; a.x1 = x1; a.speed = speed;
            var m = Mat.Solid(color, 0f, 0.3f);
            for (float x = x0; x < x1; x += spacing)
            {
                var g = Build.Box("Liston", node, new Vector3(x, topY + 0.0006f, z), new Vector3(0.008f, 0.0012f, width), m, false);
                g.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
                a.slats.Add(g.transform);
            }
            return a;
        }

        void Update()
        {
            float v = speed != null ? speed() : 0f;
            if (v == 0f) return;
            float L = x1 - x0;
            foreach (var s in slats)
            {
                var p = s.localPosition;
                p.x += v * Time.deltaTime;
                if (p.x > x1) p.x -= L;
                s.localPosition = p;
            }
        }
    }
}

// ===== ProductFormat.cs =====
// Recetas de producto: dimensiones del estuche y configuración del fardo.

namespace F700
{
    public class ProductFormat
    {
        public string Name;
        public string Code;
        public string Desc;
        public float F;      // frente del estuche (mm) – dirección de avance en la cinta
        public float P;      // profundidad / ancho entre guías (mm)
        public float H;      // alto del estuche acostado (mm)
        public int PerRow;   // estuches por fila
        public int Layers;   // capas por fardo
        public Color Color;

        public float RowLen { get { return F * PerRow; } }
        public float StackH { get { return H * Layers; } }
        public int Units { get { return PerRow * Layers; } }

        // Valores de ajuste de la receta (mm)
        public float GuideTarget { get { return P + 2f; } }          // ancho entre guías de entrada
        public float RollerTarget { get { return H + 2f; } }         // altura de los rodillitos sobre la cinta (los estuches pasan por debajo)
        public float BrushTarget { get { return StackH; } }          // altura del cepillo sobre la mesa
        public float HoldTarget { get { return StackH + 6f; } }      // placa roja: 6 mm sobre la pila
        public float FilmRollTarget { get { return StackH + 10f; } } // rodillo antes de la enfardadora
        public float CountTarget { get { return PerRow; } }          // estuches por fila (perilla del tope)
        public string Plate1 { get { return Code + "-E1"; } }        // placa del empujador 1
        public string Plate2 { get { return Code + "-E2"; } }        // placa del empujador 2

        public string Dims { get { return string.Format("{0:0} x {1:0} x {2:0} mm", P, F, H); } }

        public static readonly ProductFormat[] All =
        {
            new ProductFormat { Name = "Acetaminofén", Code = "F-ACE", Desc = "Estuche x 10 comprimidos (pequeño)",
                F = 50, P = 90, H = 18, PerRow = 6, Layers = 3, Color = new Color(0.86f, 0.13f, 0.13f) },
            new ProductFormat { Name = "Ulgarin", Code = "F-ULG", Desc = "Estuche x 20 comprimidos (mediano)",
                F = 62, P = 110, H = 24, PerRow = 5, Layers = 3, Color = new Color(0.12f, 0.36f, 0.85f) },
            new ProductFormat { Name = "Letisan", Code = "F-LET", Desc = "Estuche x 30 comprimidos (grande)",
                F = 70, P = 125, H = 30, PerRow = 4, Layers = 2, Color = new Color(0.10f, 0.62f, 0.30f) },
        };
    }
}

// ===== Interactables.cs =====
// Elementos con los que el operador puede interactuar.

namespace F700
{
    public abstract class Interactable : MonoBehaviour
    {
        [HideInInspector] public Machine machine;
        protected bool busy;
        public bool Busy { get { return busy; } }
        public abstract string Prompt { get; }
        public virtual void Interact() { }
        public virtual Adjustable AdjustTarget { get { return null; } }

        protected bool CheckStopped()
        {
            if (machine.Busy)
            {
                machine.Toast("La máquina está en marcha. Deténgala desde el panel táctil (HMI) antes de intervenir.");
                return false;
            }
            return true;
        }
    }

    // ------------------------------------------------------------------
    // Palanca de bloqueo (manija verde). Bloqueada = apretada.
    public class LockLever : Interactable
    {
        public string label;
        public Transform handle;
        public Vector3 axis = Vector3.right;
        public float unlockedAngle = -95f;
        public bool locked = true;
        public Adjustable target;
        public string kindName = "palanca";   // "palanca" o "perilla"

        public override Adjustable AdjustTarget { get { return target; } }

        public override string Prompt
        {
            get
            {
                string s = busy ? "..." : string.Format("[E] {0} {1} · {2}", locked ? "AFLOJAR" : "APRETAR", kindName, label);
                s += locked ? "   (apretada)" : "   (floja)";
                if (target != null) s += "\n" + target.StatusLine;
                return s;
            }
        }

        public override void Interact()
        {
            if (busy || !CheckStopped()) return;
            StartCoroutine(Anim());
        }

        IEnumerator Anim()
        {
            busy = true;
            float a0 = locked ? 0f : unlockedAngle;
            float a1 = locked ? unlockedAngle : 0f;
            // pequeño sobre-recorrido al apretar para que se note el "clic"
            float over = locked ? 0f : 8f * Mathf.Sign(unlockedAngle);
            for (float t = 0; t < 1f; t += Time.deltaTime / 0.55f)
            {
                float a = Mathf.Lerp(a0, a1 - over, Build.Smooth(t));
                handle.localRotation = Quaternion.AngleAxis(a, axis);
                yield return null;
            }
            for (float t = 0; t < 1f; t += Time.deltaTime / 0.12f)
            {
                handle.localRotation = Quaternion.AngleAxis(Mathf.Lerp(a1 - over, a1, t), axis);
                yield return null;
            }
            handle.localRotation = Quaternion.AngleAxis(a1, axis);
            locked = !locked;
            busy = false;
            machine.Toast(label + ": " + kindName + (locked ? " APRETADA" : " AFLOJADA – ya puede desplazar el elemento"));
        }

        public void SetImmediate(bool isLocked)
        {
            locked = isLocked;
            handle.localRotation = Quaternion.AngleAxis(isLocked ? 0f : unlockedAngle, axis);
        }
    }

    // ------------------------------------------------------------------
    // Tornillo Allen. Se afloja/aprieta con una llave Allen animada.
    public class AllenScrew : Interactable
    {
        public string label;
        public Transform moving;      // cabeza del tornillo (sube al aflojar)
        public Renderer socket;       // hexágono interior coloreado (verde apretado / rojo flojo)
        public bool tight = true;
        public Adjustable target;
        public PusherPlate plate;
        public const float Travel = 0.005f;

        Material socketMat;

        public override Adjustable AdjustTarget { get { return target; } }

        public override string Prompt
        {
            get
            {
                string s = busy ? "Girando llave Allen..." :
                    string.Format("[E] {0} tornillo Allen · {1}", tight ? "AFLOJAR" : "APRETAR", label);
                s += tight ? "   (apretado)" : "   (flojo)";
                if (target != null) s += "\n" + target.StatusLine;
                return s;
            }
        }

        public void Init()
        {
            socketMat = Mat.New(Color.green, 0f, 0.3f);
            socket.sharedMaterial = socketMat;
            SetImmediate(tight);
        }

        public void SetImmediate(bool isTight)
        {
            tight = isTight;
            moving.localPosition = isTight ? Vector3.zero : Vector3.up * Travel;
            if (socketMat != null) Mat.SetColor(socketMat, isTight ? new Color(0.1f, 0.8f, 0.2f) : new Color(0.95f, 0.15f, 0.1f));
        }

        public override void Interact()
        {
            if (busy) return;
            if (plate != null && !plate.OnMachine) { machine.Toast("Esta placa está en el carro. Móntela en su empujador antes de fijarla."); return; }
            if (plate != null && plate.Busy) return;
            if (!CheckStopped()) return;
            StartCoroutine(Anim());
        }

        IEnumerator Anim()
        {
            busy = true;
            bool loosening = tight;
            var key = AllenKey.Create(transform);
            Vector3 seat = moving.localPosition;
            Vector3 away = seat + Vector3.up * 0.06f;

            // acercar la llave
            for (float t = 0; t < 1f; t += Time.deltaTime / 0.3f)
            {
                key.localPosition = Vector3.Lerp(away, seat, Build.Smooth(t));
                yield return null;
            }
            // girar
            float turns = 3f;
            float dir = loosening ? 1f : -1f;
            Vector3 p0 = moving.localPosition;
            Vector3 p1 = loosening ? Vector3.up * Travel : Vector3.zero;
            Quaternion r0 = moving.localRotation;
            float dur = 1.3f;
            for (float t = 0; t < 1f; t += Time.deltaTime / dur)
            {
                float k = Build.Smooth(t);
                float ang = dir * k * turns * 360f;
                moving.localPosition = Vector3.Lerp(p0, p1, k);
                moving.localRotation = r0 * Quaternion.AngleAxis(ang, Vector3.up);
                key.localPosition = moving.localPosition;
                key.localRotation = Quaternion.AngleAxis(ang, Vector3.up);
                yield return null;
            }
            moving.localPosition = p1;
            if (!loosening)
            {
                // golpe final de apriete
                for (float t = 0; t < 1f; t += Time.deltaTime / 0.25f)
                {
                    key.localRotation = Quaternion.AngleAxis(-turns * 360f - 12f * Mathf.Sin(t * Mathf.PI), Vector3.up);
                    yield return null;
                }
            }
            // retirar la llave
            Vector3 k0 = key.localPosition;
            for (float t = 0; t < 1f; t += Time.deltaTime / 0.25f)
            {
                key.localPosition = Vector3.Lerp(k0, k0 + Vector3.up * 0.06f, Build.Smooth(t));
                yield return null;
            }
            Destroy(key.gameObject);
            SetImmediate(!loosening);
            busy = false;
            machine.Toast(label + (tight ? ": tornillo APRETADO" : ": tornillo AFLOJADO"));
        }
    }

    public static class AllenKey
    {
        // Llave Allen en "L": la pata corta entra en el tornillo (eje Y local), la larga hace de palanca.
        public static Transform Create(Transform screw)
        {
            var root = Build.Node("LlaveAllen", screw, Vector3.up * 0.06f);
            var m = Mat.Solid(new Color(0.08f, 0.08f, 0.09f), 0.9f, 0.7f);
            Build.Cyl("PataCorta", root, new Vector3(0, 0.016f, 0), 0.0028f, 0.032f, Vector3.up, m, false);
            Build.Cyl("PataLarga", root, new Vector3(0.045f, 0.032f, 0), 0.0028f, 0.09f, Vector3.right, m, false);
            Build.Sphere("Codo", root, new Vector3(0, 0.032f, 0), 0.0028f, m, false);
            return root;
        }
    }

    // ------------------------------------------------------------------
    // Elemento ajustable (guías, empujadores, cepillo).
    public class Adjustable : Interactable
    {
        public string label;
        public float value, min, max, tol;
        public System.Func<float> target;
        public System.Action<float> apply;
        public List<LockLever> levers = new List<LockLever>();
        public List<AllenScrew> screws = new List<AllenScrew>();
        public List<Transform> wheels = new List<Transform>();
        public float mmPerTurn = 5f;
        public TextMesh readout;
        public string readoutTitle;
        public float step;                 // > 0: valor entero (p. ej. estuches por fila)
        public string unit = "mm";
        public string freeHint;            // texto cuando está libre (opcional)
        float acc, nextStep;

        string Fmt(float v) { return step > 0 ? v.ToString("0") : v.ToString("0.0"); }
        public string ValueText(float v) { return Fmt(v) + " " + unit; }
        public string FastenerText
        {
            get
            {
                if (levers.Count > 0) return levers.Count > 1 ? "afloje las " + levers[0].kindName + "s" : "afloje la " + levers[0].kindName;
                if (screws.Count > 0) return "afloje el tornillo Allen";
                return "";
            }
        }

        public bool Locked
        {
            get
            {
                foreach (var l in levers) if (l.locked || l.Busy) return true;
                foreach (var s in screws) if (s.tight || s.Busy) return true;
                return false;
            }
        }

        public bool AllFastened
        {
            get
            {
                foreach (var l in levers) if (!l.locked) return false;
                foreach (var s in screws) if (!s.tight) return false;
                return true;
            }
        }

        public bool InTol { get { return Mathf.Abs(value - target()) <= tol + 0.001f; } }

        public string StatusLine
        {
            get
            {
                return string.Format("{0}: {1}  |  receta {2}{3}  {4}",
                    label, ValueText(value), ValueText(target()), step > 0 ? "" : " (±" + tol.ToString("0.#") + ")", InTol ? "[OK]" : "[FUERA]");
            }
        }

        public override Adjustable AdjustTarget { get { return this; } }

        public override string Prompt
        {
            get
            {
                string s = StatusLine + "\n";
                if (Locked)
                    s += "BLOQUEADO: " + FastenerText + " con [E]";
                else
                    s += !string.IsNullOrEmpty(freeHint) ? freeHint : "LIBRE: rueda del ratón o R / F para ajustar (Shift = más rápido)";
                return s;
            }
        }

        public void Nudge(float deltaMm)
        {
            if (!CheckStopped()) return;
            if (Locked)
            {
                machine.Toast(label + " está bloqueado: " + FastenerText + ".");
                return;
            }
            if (step > 0)
            {
                acc += deltaMm;
                if (Mathf.Abs(acc) < 0.5f || Time.time < nextStep) return;
                deltaMm = Mathf.Sign(acc) * step;
                acc = 0f;
                nextStep = Time.time + 0.25f;
            }
            float nv = Mathf.Clamp(value + deltaMm, min, max);
            float dv = nv - value;
            value = nv;
            foreach (var w in wheels) if (w != null) w.Rotate(Vector3.up, dv / mmPerTurn * 360f, Space.Self);
            Refresh();
        }

        public void Refresh()
        {
            if (apply != null) apply(value);
            if (readout != null)
            {
                readout.text = readoutTitle + "\n" + ValueText(value);
                readout.color = InTol ? new Color(0.3f, 1f, 0.4f) : new Color(1f, 0.75f, 0.2f);
            }
        }
    }

    // Reenvía la interacción a un ajustable (para volantes, contadores...).
    public class AdjustProxy : Interactable
    {
        public Adjustable target;
        public string label;
        public override Adjustable AdjustTarget { get { return target; } }
        public override string Prompt { get { return label + "\n" + target.Prompt; } }
    }

    // ------------------------------------------------------------------
    // Soporte de placa de un empujador.
    public class PlateMount
    {
        public int index;
        public Transform node;
        public PusherPlate plate;
        public string Name { get { return "Empujador " + index; } }
    }

    // Placa de formato de un empujador (una por producto y por empujador). Se fija con 1 tornillo.
    public class PusherPlate : Interactable
    {
        public ProductFormat fmt;
        public int pusher;
        public Transform cartSlot;
        public AllenScrew screw;
        public bool OnMachine;

        public string Code { get { return pusher == 1 ? fmt.Plate1 : fmt.Plate2; } }

        public override string Prompt
        {
            get
            {
                if (busy) return "Trasladando placa...";
                if (OnMachine)
                    return (screw.tight || screw.Busy)
                        ? string.Format("Placa {0} ({1}) montada en el EMPUJADOR {2}\nPara retirarla afloje su tornillo Allen", fmt.Name, Code, pusher)
                        : string.Format("[E] RETIRAR placa {0} ({1}) del empujador {2} y llevarla al carro", fmt.Name, Code, pusher);
                return string.Format("[E] MONTAR placa {0} ({1}) en el EMPUJADOR {2}\nEstuche {3}", fmt.Name, Code, pusher, fmt.Dims);
            }
        }

        public override void Interact()
        {
            if (busy || !CheckStopped()) return;
            if (machine.plateInTransit) return;
            var mount = machine.Mount(pusher);
            if (OnMachine)
            {
                if (screw.tight || screw.Busy) { machine.Toast("Afloje primero el tornillo Allen que fija la placa del empujador " + pusher + "."); return; }
                mount.plate = null;
                StartCoroutine(MoveTo(cartSlot, false, mount));
            }
            else
            {
                if (mount.plate != null)
                {
                    machine.Toast("El empujador " + pusher + " ya tiene la placa " + mount.plate.Code + ". Retírela primero.");
                    return;
                }
                StartCoroutine(MoveTo(mount.node, true, mount));
            }
        }

        IEnumerator MoveTo(Transform dest, bool toMachine, PlateMount mount)
        {
            busy = true;
            machine.plateInTransit = true;
            transform.SetParent(null, true);
            Vector3 p0 = transform.position;
            Quaternion r0 = transform.rotation;
            float dur = 2.0f;
            for (float t = 0; t < 1f; t += Time.deltaTime / dur)
            {
                float k = Build.Smooth(t);
                transform.position = Vector3.Lerp(p0, dest.position, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 0.45f;
                transform.rotation = Quaternion.Slerp(r0, dest.rotation, k) * Quaternion.Euler(Mathf.Sin(k * Mathf.PI) * 10f, 0, 0);
                yield return null;
            }
            transform.SetParent(dest, false);
            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.identity;
            OnMachine = toMachine;
            if (toMachine) mount.plate = this;
            machine.plateInTransit = false;
            busy = false;
            machine.Toast(toMachine
                ? "Placa " + Code + " montada en el empujador " + pusher + ". Apriete su tornillo Allen."
                : "Placa " + Code + " guardada en el carro de formatos.");
        }
    }

    // ------------------------------------------------------------------
    public class SafetyDoor : Interactable
    {
        public Transform hinge, hinge2;
        public bool open;
        public float openAngle = 105f;
        public string sideName = "";

        public override string Prompt { get { return busy ? "..." : string.Format("[E] {0} puerta de protección {1}", open ? "CERRAR" : "ABRIR", sideName); } }

        public override void Interact()
        {
            if (busy) return;
            if (!open && machine.Busy) { machine.Toast("Puerta enclavada: la máquina está en marcha."); return; }
            StartCoroutine(Anim());
        }

        IEnumerator Anim()
        {
            busy = true;
            float a0 = open ? openAngle : 0f, a1 = open ? 0f : openAngle;
            for (float t = 0; t < 1f; t += Time.deltaTime / 0.9f)
            {
                float a = Mathf.Lerp(a0, a1, Build.Smooth(t));
                hinge.localRotation = Quaternion.Euler(0, a, 0);
                if (hinge2 != null) hinge2.localRotation = Quaternion.Euler(0, -a, 0);
                yield return null;
            }
            hinge.localRotation = Quaternion.Euler(0, a1, 0);
            if (hinge2 != null) hinge2.localRotation = Quaternion.Euler(0, -a1, 0);
            open = !open;
            busy = false;
        }
    }

    public class HMITerminal : Interactable
    {
        public override string Prompt { get { return "[E] Usar panel táctil (HMI)"; } }
        public override void Interact() { machine.OpenHMI(); }
    }
}

// ===== Machine.cs =====
// MultiPack · Fardellatrice F 700 – simulación de cambio de formato.
// Proceso: cinta con guías -> rodillitos superiores -> almacén (contador por fila, cepillo) -> EMPUJADOR 1
// -> placa dorada (giro excéntrico de 90°) -> EMPUJADOR 2 -> rodillo -> film y sellado -> placa de espera
// (bajo la placa roja) -> el siguiente fardo lo empuja al túnel.

namespace F700
{
    public class ProductionRunner : MonoBehaviour { }

    public class Pack
    {
        public Transform t;
        public float len, h, depth;
        public Transform shell;
        public Material shellMat;
    }

    public partial class Machine : MonoBehaviour
    {
        // ---------------- Geometría principal (metros) ----------------
        public const float C = 0.95f;          // altura de la cinta de entrada / recepción en el almacén
        public const float T = 0.85f;          // altura de la placa dorada, mesa y túnel
        public const float ZS = -0.5f;         // eje de la línea de fardos (placa dorada, film, túnel)
        public const float STOP_X = -0.2f;     // tope de fila dentro del almacén
        public const float GX = -0.35f;        // centro de la placa dorada
        public const float ROLL_X0 = -1.30f, ROLL_X1 = -0.62f; // camino de rodillos
        public const float FILM_X = 0.30f, SEAL_X = 0.31f, HOLD_X = 0.41f, BELT_X0 = 0.47f;   // placa roja sobre la placa de espera, antes del túnel
        public const float TUN_IN = 1.0f, TUN_OUT = 2.4f, OUT_END = 3.55f;
        const float P1_REST = 0.20f, P2_REST = -0.64f, SEAL_REST = T + 0.215f;
        const float P2_MZ = -0.2f, P2_ARM_Y = 0.025f, P2_RZ = -0.27f;   // empujador 2: soporte de placa, altura del brazo, riel (relativos a ZS/T)
        const float HOLDER_Y = 0.19f;          // altura (relativa a T) de la barra porta-placas
        const float BELT_SPEED = 0.9f, TUNNEL_SPEED = 0.22f, SPAWN_X = -3.25f;

        // ---------------- Estado ----------------
        public ProductFormat recipe;
        public bool Running;
        bool homing;
        public bool Busy { get { return Running || homing; } }
        public bool plateInTransit;
        public bool HmiOpen;
        public int produced;
        public string hoverPrompt;

        public Adjustable guides, rollers, counter, brush, redPlate, filmRoll;
        public SafetyDoor door, doorBack;
        public bool AnyDoorOpen { get { return door.open || doorBack.open; } }
        public bool DoorsBusy { get { return door.Busy || doorBack.Busy; } }
        public readonly PlateMount mount1 = new PlateMount { index = 1 };
        public readonly PlateMount mount2 = new PlateMount { index = 2 };
        public PlateMount Mount(int i) { return i == 1 ? mount1 : mount2; }
        public readonly List<PusherPlate> plates = new List<PusherPlate>();
        readonly List<LockLever> allLevers = new List<LockLever>();

        Transform root, p1Car, p1Root, p2Root, elevPivot, goldPivot, sealPivot, holdPivot, rollerBed, brushNode;
        GameObject filmSheet;
        float p1Z = P1_REST, p2X = P2_REST, elevY = C, sealY = SEAL_REST, goldAng;
        bool filmFeeding;

        ProductionRunner runner;
        Material sealMat;
        readonly List<Pack> packs = new List<Pack>();
        Pack waitPack;            // fardo sellado esperando sobre la placa gris (bajo la placa roja)
        Vector3 waitLoose;
        readonly List<GameObject> inProcess = new List<GameObject>();
        readonly List<Transform> curtainIn = new List<Transform>();
        readonly List<Transform> curtainOut = new List<Transform>();
        TextMesh hmiText;
        Material lampGreen, lampAmber, lampRed;

        string toastMsg;
        float toastUntil;

        public void Toast(string msg) { toastMsg = msg; toastUntil = Time.time + 4f; }

        // =====================================================================
        void Awake()
        {
            recipe = ProductFormat.All[0];
            root = Build.Node("F700", transform, Vector3.zero);
            runner = gameObject.AddComponent<ProductionRunner>();

            BuildRoom();
            BuildCabinets();
            BuildInfeed();
            BuildRollerTrack();
            BuildMagazine();
            BuildPusher1();
            BuildGoldPlate();
            BuildPusher2();
            BuildFilmAndSeal();
            BuildHoldDown();
            BuildTunnel();
            BuildGuarding();
            BuildPlatesAndCart();

            foreach (var i in GetComponentsInChildren<Interactable>(true)) i.machine = this;
            foreach (var s in GetComponentsInChildren<AllenScrew>(true)) s.Init();

            // Estado inicial: máquina ajustada para Acetaminofén
            guides.value = recipe.GuideTarget;
            rollers.value = recipe.RollerTarget;
            brush.value = recipe.BrushTarget;
            redPlate.value = recipe.HoldTarget;
            counter.value = recipe.CountTarget;
            filmRoll.value = recipe.FilmRollTarget;
            RefreshAll();
            SetP1(P1_REST); SetP2(P2_REST); SetElev(C); SetSeal(SEAL_REST); SetGold(0);

            var player = new GameObject("Operador");
            player.transform.position = new Vector3(-0.9f, 0.05f, 2.1f);
            var pc = player.AddComponent<PlayerFPS>();
            pc.machine = this;


        }

        void RefreshAll() { foreach (var a in AllAdjustables) a.Refresh(); }
        public Adjustable[] AllAdjustables { get { return new[] { guides, rollers, counter, brush, redPlate, filmRoll }; } }

        // =====================================================================
        //  CONSTRUCCIÓN
        // =====================================================================
        void BuildRoom()
        {
            var env = Build.Node("Planta", transform, Vector3.zero);
            var floorTex = Mat.Grid(new Color(0.78f, 0.80f, 0.82f), new Color(0.68f, 0.70f, 0.72f));
            Build.Box("Piso", env, new Vector3(0, -0.05f, 0.5f), new Vector3(18, 0.1f, 13), Mat.Textured(floorTex, Color.white, new Vector2(18, 13), 0f, 0.55f));
            var wall = Mat.Solid(new Color(0.92f, 0.93f, 0.94f), 0f, 0.2f);
            var w1 = Build.Box("Pared", env, new Vector3(0, 2f, -6f), new Vector3(18, 4, 0.2f), wall);
            var w2 = Build.Box("Pared", env, new Vector3(0, 2f, 7f), new Vector3(18, 4, 0.2f), wall);
            var w3 = Build.Box("Pared", env, new Vector3(-9f, 2f, 0.5f), new Vector3(0.2f, 4, 13), wall);
            var w4 = Build.Box("Pared", env, new Vector3(9f, 2f, 0.5f), new Vector3(0.2f, 4, 13), wall);
            var ceil = Build.Box("Techo", env, new Vector3(0, 4.05f, 0.5f), new Vector3(18, 0.1f, 13), wall);
            foreach (var g in new[] { w1, w2, w3, w4, ceil }) Build.NoShadows(g);
            var yellow = Mat.Solid(new Color(0.95f, 0.8f, 0.1f), 0f, 0.3f);
            Build.Box("LineaSeg", env, new Vector3(0.2f, 0.002f, 0.75f), new Vector3(7.2f, 0.004f, 0.06f), yellow, false);
            Build.Box("LineaSeg", env, new Vector3(0.2f, 0.002f, -1.2f), new Vector3(7.2f, 0.004f, 0.06f), yellow, false);
            var lampMat = Mat.Emissive(Color.white, new Color(1.6f, 1.6f, 1.55f));
            for (int i = -2; i <= 2; i++)
                for (int j = 0; j < 2; j++)
                    Build.NoShadows(Build.Box("Luminaria", env, new Vector3(i * 2.8f, 3.98f, -1.5f + j * 3f), new Vector3(1.2f, 0.03f, 0.3f), lampMat, false));
            var sun = new GameObject("LuzPrincipal").AddComponent<Light>();
            sun.transform.SetParent(env, false);
            sun.type = LightType.Directional;
            sun.intensity = 0.95f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.5f;
            sun.transform.rotation = Quaternion.Euler(58f, -35f, 0f);
            for (int i = -1; i <= 1; i++)
            {
                var pl = new GameObject("LuzTecho").AddComponent<Light>();
                pl.transform.SetParent(env, false);
                pl.transform.position = new Vector3(i * 2.5f, 3.2f, 0.4f);
                pl.type = LightType.Point; pl.range = 7f; pl.intensity = 0.7f;
            }
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.52f, 0.54f, 0.58f);
        }

        void BuildCabinets()
        {
            var panel = Mat.Solid(new Color(0.88f, 0.89f, 0.90f), 0.1f, 0.35f);
            Build.Box("BastidorPrincipal", root, new Vector3(-0.1f, 0.4f, -0.2f), new Vector3(1.8f, 0.8f, 1.4f), panel);
            Build.Box("TapaSuperior", root, new Vector3(-0.1f, 0.805f, -0.2f), new Vector3(1.82f, 0.01f, 1.42f), Mat.Steel(), false);
            for (int i = 0; i < 3; i++)
            {
                float x = -0.7f + i * 0.6f;
                Build.Box("PuertaBastidor", root, new Vector3(x, 0.42f, 0.497f), new Vector3(0.56f, 0.7f, 0.01f), Mat.Solid(new Color(0.82f, 0.83f, 0.85f), 0.2f, 0.4f), false);
                Build.Box("Manija", root, new Vector3(x + 0.22f, 0.45f, 0.505f), new Vector3(0.02f, 0.12f, 0.01f), Mat.DarkSteel(), false);
            }
            var plate = Build.Label("Placa", root, new Vector3(-0.1f, 0.74f, 0.504f), "MultiPack  ·  Fardellatrice F 700", 0.035f, new Color(0.1f, 0.2f, 0.45f), false);
            plate.transform.localRotation = Quaternion.Euler(0, 180, 0);
        }

        // ---------------------------------------------------------------------
        LockLever MakeLever(Transform parent, Vector3 lpos, Vector3 outward, string label, Adjustable target)
        {
            var node = Build.Node("Palanca_" + label, parent, lpos, Quaternion.LookRotation(outward, Vector3.up));
            var lever = node.gameObject.AddComponent<LockLever>();
            var handle = Build.Node("Manija", node, Vector3.zero);
            var green = Mat.LeverGreen();
            Build.Cyl("Cubo", handle, new Vector3(0, 0, 0.012f), 0.016f, 0.024f, Vector3.forward, Mat.DarkSteel(), false);
            Build.Box("Brazo", handle, new Vector3(0, -0.045f, 0.024f), new Vector3(0.024f, 0.085f, 0.018f), green, false);
            Build.Sphere("Pomo", handle, new Vector3(0, -0.092f, 0.024f), 0.02f, green, false);
            Build.Trigger(node.gameObject, 0.09f).center = new Vector3(0, -0.04f, 0.02f);
            lever.label = label;
            lever.handle = handle;
            lever.axis = Vector3.forward;
            lever.unlockedAngle = -95f;
            lever.target = target;
            if (target != null) target.levers.Add(lever);
            allLevers.Add(lever);
            return lever;
        }

        // Perilla negra de bloqueo (estrella de 5 lóbulos). Se gira para aflojar / apretar.
        LockLever MakeKnob(Transform parent, Vector3 lpos, Vector3 outward, string label, Adjustable target)
        {
            var node = Build.Node("Perilla_" + label, parent, lpos, Quaternion.LookRotation(outward, Vector3.up));
            var lever = node.gameObject.AddComponent<LockLever>();
            var handle = Build.Node("Pomo", node, Vector3.zero);
            var black = Mat.Solid(new Color(0.07f, 0.07f, 0.08f), 0.1f, 0.35f);
            Build.Cyl("Espiga", handle, new Vector3(0, 0, 0.01f), 0.006f, 0.02f, Vector3.forward, Mat.Steel(), false);
            Build.Cyl("Cuerpo", handle, new Vector3(0, 0, 0.026f), 0.02f, 0.016f, Vector3.forward, black, false);
            for (int i = 0; i < 5; i++)
            {
                float a = i * 72f * Mathf.Deg2Rad;
                Build.Cyl("Lobulo", handle, new Vector3(Mathf.Cos(a) * 0.022f, Mathf.Sin(a) * 0.022f, 0.026f), 0.009f, 0.016f, Vector3.forward, black, false);
            }
            Build.Box("Marca", handle, new Vector3(0, 0.03f, 0.035f), new Vector3(0.004f, 0.012f, 0.002f), Mat.Solid(Color.white), false);
            Build.Trigger(node.gameObject, 0.08f).center = new Vector3(0, 0, 0.026f);
            lever.label = label;
            lever.handle = handle;
            lever.axis = Vector3.forward;
            lever.unlockedAngle = -300f;
            lever.kindName = "perilla";
            lever.target = target;
            if (target != null) target.levers.Add(lever);
            allLevers.Add(lever);
            return lever;
        }

        // Tornillo Allen grande (cabeza con pomo), eje = local "up" del nodo.
        AllenScrew MakeScrew(Transform parent, Vector3 lpos, Quaternion lrot, string label)
        {
            var node = Build.Node("Tornillo_" + label, parent, lpos, lrot);
            var screw = node.gameObject.AddComponent<AllenScrew>();
            var mov = Build.Node("Cabeza", node, Vector3.zero);
            Build.Cyl("Arandela", node, new Vector3(0, -0.009f, 0), 0.02f, 0.003f, Vector3.up, Mat.Steel(), false);
            Build.Cyl("CabezaCil", mov, new Vector3(0, -0.006f, 0), 0.013f, 0.012f, Vector3.up, Mat.Solid(new Color(0.15f, 0.15f, 0.16f), 0.9f, 0.6f), false);
            var sock = Build.Cyl("Hexagono", mov, new Vector3(0, 0.0004f, 0), 0.0055f, 0.0015f, Vector3.up, Mat.Black(), false);
            Build.Box("Marca", mov, new Vector3(0.0095f, 0.0003f, 0), new Vector3(0.005f, 0.001f, 0.002f), Mat.Solid(Color.white), false);
            Build.Trigger(node.gameObject, 0.06f);
            screw.label = label;
            screw.moving = mov;
            screw.socket = sock.GetComponent<Renderer>();
            return screw;
        }

        Transform MakeHandwheel(Transform parent, Vector3 lpos, Quaternion rot, float radius, Adjustable target, string label)
        {
            var node = Build.Node("Volante_" + label, parent, lpos, rot);
            var wheel = Build.Node("Rueda", node, Vector3.zero);
            var dark = Mat.Solid(new Color(0.12f, 0.12f, 0.13f), 0.4f, 0.5f);
            Build.Cyl("Aro", wheel, Vector3.zero, radius, 0.012f, Vector3.up, dark, false);
            Build.Cyl("Disco", wheel, new Vector3(0, 0.001f, 0), radius * 0.78f, 0.012f, Vector3.up, Mat.Alu(), false);
            for (int i = 0; i < 3; i++)
            {
                float a = i * 120f;
                Build.Box("Radio", wheel, Quaternion.Euler(0, a, 0) * new Vector3(radius * 0.4f, 0.008f, 0), Quaternion.Euler(0, a, 0), new Vector3(radius * 0.8f, 0.007f, 0.01f), dark, false);
            }
            Build.Cyl("Manivela", wheel, new Vector3(radius * 0.8f, 0.03f, 0), 0.009f, 0.05f, Vector3.up, Mat.LeverGreen(), false);
            Build.Cyl("Cubo", wheel, new Vector3(0, 0.007f, 0), 0.015f, 0.016f, Vector3.up, Mat.Steel(), false);
            Build.Trigger(node.gameObject, radius + 0.04f);
            var proxy = node.gameObject.AddComponent<AdjustProxy>();
            proxy.target = target;
            proxy.label = "Volante de ajuste";
            target.wheels.Add(wheel);
            return node;
        }

        // ---------------------------------------------------------------------
        void BuildInfeed()
        {
            var r = Build.Node("Alimentacion", root, Vector3.zero);
            var steel = Mat.Steel();
            var beltTex = Mat.Stripes(new Color(0.16f, 0.55f, 0.42f), new Color(0.10f, 0.42f, 0.32f));
            var beltMat = Mat.Textured(beltTex, Color.white, new Vector2(20f, 1f), 0f, 0.45f);
            float x0 = SPAWN_X + 0.05f, x1 = ROLL_X1;
            float len = x1 - x0, cx = (x0 + x1) * 0.5f;
            Build.Box("Banda", r, new Vector3(cx, C - 0.01f, 0), new Vector3(len, 0.02f, 0.2f), beltMat);
            BeltAnimator.Create(r, x0, x1, C, 0f, 0.19f, 0.1f, new Color(0.08f, 0.33f, 0.25f), () => Running ? BELT_SPEED : 0f);
            Build.Box("Larguero", r, new Vector3(cx, C - 0.03f, 0.11f), new Vector3(len, 0.04f, 0.015f), steel);
            Build.Box("Larguero", r, new Vector3(cx, C - 0.03f, -0.11f), new Vector3(len, 0.04f, 0.015f), steel);
            foreach (float lx in new[] { -3.1f, -2.2f, -1.4f })
                foreach (float lz in new[] { 0.1f, -0.1f })
                    Build.Box("Pata", r, new Vector3(lx, (C - 0.05f) * 0.5f, lz), new Vector3(0.04f, C - 0.05f, 0.04f), steel);
            Build.Cyl("Motor", r, new Vector3(-1.9f, C - 0.13f, 0.17f), 0.055f, 0.14f, Vector3.forward, Mat.Solid(new Color(0.55f, 0.6f, 0.66f), 0.4f, 0.4f));
            Build.Box("CampanaTecho", r, new Vector3(-3.3f, C + 0.17f, 0), new Vector3(0.35f, 0.01f, 0.3f), steel);
            Build.Box("CampanaLado", r, new Vector3(-3.3f, C + 0.08f, 0.15f), new Vector3(0.35f, 0.18f, 0.01f), steel);
            Build.Box("CampanaLado", r, new Vector3(-3.3f, C + 0.08f, -0.15f), new Vector3(0.35f, 0.18f, 0.01f), steel);
            Build.Label("Rotulo", r, new Vector3(-3.3f, C + 0.27f, 0), "Desde estuchadora", 0.03f, new Color(0.2f, 0.2f, 0.25f), true);
            var glass = Mat.Transparent(new Color(0.8f, 0.9f, 1f, 0.18f));
            Build.Box("CubiertaEntrada", r, new Vector3(-2.5f, C + 0.25f, 0), new Vector3(1.2f, 0.006f, 0.32f), glass, false);

            // ---- Guías de entrada (2 palancas) ----
            var gRoot = Build.Node("Guias", r, Vector3.zero);
            guides = gRoot.gameObject.AddComponent<Adjustable>();
            guides.label = "Guías de entrada (ancho)";
            guides.readoutTitle = "GUÍAS";
            guides.min = 70; guides.max = 150; guides.tol = 1.5f; guides.mmPerTurn = 4f;
            guides.target = () => recipe.GuideTarget;
            const float gx0 = -3.0f, gx1 = -1.33f;
            float gcx = (gx0 + gx1) * 0.5f, glen = gx1 - gx0;
            var gN = Build.Node("GuiaOperador", gRoot, new Vector3(gcx, C + 0.018f, 0.05f));
            var gF = Build.Node("GuiaFondo", gRoot, new Vector3(gcx, C + 0.018f, -0.05f));
            var guideMat = Mat.Solid(new Color(0.85f, 0.86f, 0.88f), 0.7f, 0.7f);
            float[] rodX = { -0.65f, 0f, 0.65f };
            foreach (var side in new[] { 1f, -1f })
            {
                var g = side > 0 ? gN : gF;
                Build.Box("Riel", g, Vector3.zero, new Vector3(glen, 0.03f, 0.01f), guideMat);
                foreach (var rx in rodX)
                {
                    Build.Cyl("Varilla", g, new Vector3(rx, 0, side * 0.065f), 0.006f, 0.13f, Vector3.forward, steel, false);
                    Build.Box("BloqueFijo", r, new Vector3(gcx + rx, C + 0.018f, side * 0.17f), new Vector3(0.04f, 0.036f, 0.034f), Mat.DarkSteel());
                    Build.Box("PostBloque", r, new Vector3(gcx + rx, C - 0.012f, side * 0.17f), new Vector3(0.02f, 0.03f, 0.02f), steel, false);
                }
            }
            MakeLever(r, new Vector3(gcx, C + 0.018f, 0.189f), Vector3.forward, "Guía lado operador", guides);
            MakeLever(r, new Vector3(gcx + 0.65f, C + 0.018f, -0.189f), Vector3.back, "Guía lado fondo", guides);
            Build.Box("SoporteVolante", r, new Vector3(-2.75f, C - 0.07f, 0.15f), new Vector3(0.05f, 0.07f, 0.05f), steel);
            MakeHandwheel(r, new Vector3(-2.75f, C - 0.07f, 0.2f), Quaternion.FromToRotation(Vector3.up, Vector3.forward), 0.07f, guides, "Guías");
            guides.readout = Build.Label("LecturaGuias", r, new Vector3(-2.75f, C + 0.14f, 0.22f), "", 0.03f, Color.green, true);
            guides.apply = v =>
            {
                float z = v / 2000f + 0.005f;
                gN.localPosition = new Vector3(gcx, C + 0.018f, z);
                gF.localPosition = new Vector3(gcx, C + 0.018f, -z);
            };
        }

        // ---- Camino de rodillos (altura ajustable) ----
        void BuildRollerTrack()
        {
            // Rodillitos superiores: los estuches pasan POR DEBAJO; su altura se ajusta con una palanca.
            var r = Build.Node("Rodillitos", root, Vector3.zero);
            var steel = Mat.Steel();
            float x0 = ROLL_X0, x1 = ROLL_X1, cx = (x0 + x1) * 0.5f, len = x1 - x0;
            float[] colX = { x0 + 0.06f, x1 - 0.06f };
            foreach (float px in colX)
                Build.Box("Columna", r, new Vector3(px, C + 0.1f, -0.15f), new Vector3(0.04f, 0.26f, 0.03f), steel);
            Build.Box("Regla", r, new Vector3(colX[0] + 0.035f, C + 0.04f, -0.15f), new Vector3(0.022f, 0.08f, 0.03f), Mat.Solid(new Color(0.95f, 0.85f, 0.2f)), false);
            for (int i = 0; i <= 8; i++)
                Build.Box("Marca", r, new Vector3(colX[0] + 0.035f, C + 0.005f + i * 0.0075f, -0.1345f), new Vector3(0.014f, 0.0012f, 0.001f), Mat.Black(), false);

            rollerBed = Build.Node("BarraRodillitos", r, new Vector3(0, C + 0.02f, 0));
            rollers = rollerBed.gameObject.AddComponent<Adjustable>();
            rollers.label = "Rodillitos (altura sobre la cinta)";
            rollers.readoutTitle = "RODILLITOS";
            rollers.min = 10; rollers.max = 50; rollers.tol = 1.5f; rollers.mmPerTurn = 3f;
            rollers.target = () => recipe.RollerTarget;
            Build.Box("Barra", rollerBed, new Vector3(cx, 0.03f, 0), new Vector3(len, 0.016f, 0.032f), Mat.Alu());
            foreach (float px in colX)
                Build.Box("Travesano", rollerBed, new Vector3(px, 0.03f, -0.075f), new Vector3(0.03f, 0.016f, 0.13f), steel, false);
            var dark = Mat.Solid(new Color(0.12f, 0.12f, 0.13f), 0.3f, 0.5f);
            int n = Mathf.RoundToInt(len / 0.04f);
            var spinners = new List<Transform>();
            for (int i = 0; i < n; i++)
            {
                float x = x0 + 0.02f + i * 0.04f;
                Build.Box("Horquilla", rollerBed, new Vector3(x, 0.018f, 0), new Vector3(0.006f, 0.012f, 0.03f), steel, false);
                var piv = Build.Node("Rodillito", rollerBed, new Vector3(x, 0.012f, 0), Quaternion.FromToRotation(Vector3.up, Vector3.forward));
                Build.Cyl("Rueda", piv, Vector3.zero, 0.012f, 0.024f, Vector3.up, dark);
                Build.Box("Raya", piv, new Vector3(0.0118f, 0, 0), new Vector3(0.002f, 0.02f, 0.005f), Mat.Solid(Color.white), false);
                spinners.Add(piv);
            }
            var sp = rollerBed.gameObject.AddComponent<MultiSpinner>();
            sp.items = spinners; sp.degPerSec = BELT_SPEED / 0.012f * Mathf.Rad2Deg; sp.active = () => Running;
            Build.Box("Indicador", rollerBed, new Vector3(colX[0] + 0.035f, -0.02f, -0.133f), new Vector3(0.03f, 0.003f, 0.004f), Mat.Solid(new Color(0.9f, 0.1f, 0.1f)), false);
            // Escuadra delantera con palanca (fuera del paso de los estuches)
            Build.Box("Escuadra", rollerBed, new Vector3(cx, 0.065f, 0.055f), new Vector3(0.05f, 0.06f, 0.08f), Mat.Solid(new Color(0.55f, 0.42f, 0.25f), 0.4f, 0.4f));
            MakeLever(rollerBed, new Vector3(cx, 0.09f, 0.098f), Vector3.forward, "Rodillitos", rollers);
            Build.Label("A1", rollerBed, new Vector3(cx, 0.045f, 0.0965f), "A-1", 0.012f, new Color(0.05f, 0.4f, 0.1f), false).transform.localRotation = Quaternion.Euler(0, 180, 0);
            rollers.readout = Build.Label("Lectura", rollerBed, new Vector3(cx, 0.19f, 0.06f), "", 0.03f, Color.green, true);
            Build.Box("CubiertaRodillitos", r, new Vector3(cx, C + 0.25f, -0.02f), new Vector3(len, 0.006f, 0.28f), Mat.Transparent(new Color(0.8f, 0.9f, 1f, 0.15f)), false);
            rollers.apply = v => rollerBed.localPosition = new Vector3(0, C + v / 1000f, 0);
        }

        // ---- Almacén de apilado (elevador que baja una capa por fila) ----
        void BuildMagazine()
        {
            var steel = Mat.Steel();
            elevPivot = Build.Node("Almacen_Elevador", root, new Vector3(0, C, 0));
            Build.Box("Plataforma", elevPivot, new Vector3(-0.405f, -0.01f, -0.1075f), new Vector3(0.43f, 0.02f, 0.385f), Mat.Solid(new Color(0.62f, 0.64f, 0.66f), 0.6f, 0.5f));
            Build.Box("Columna", elevPivot, new Vector3(-0.405f, -0.13f, 0), new Vector3(0.05f, 0.22f, 0.05f), Mat.DarkSteel(), false);
            // Varillas de entrada y tope de fila
            foreach (float z in new[] { 0.09f, -0.09f })
                Build.Cyl("Varilla", root, new Vector3(ROLL_X1 - 0.01f, C + 0.06f, z), 0.007f, 0.24f, Vector3.up, steel);
            Build.Box("TopeFila", root, new Vector3(STOP_X + 0.006f, C + 0.03f, 0), new Vector3(0.012f, 0.06f, 0.18f), Mat.DarkSteel());
            Build.Label("Rotulo", root, new Vector3(-0.4f, C + 0.26f, 0.0f), "Almacén de apilado", 0.025f, new Color(0.2f, 0.2f, 0.25f), true);

            // Contador de estuches por fila: perilla con dial junto al tope
            Vector3 cp = new Vector3(STOP_X + 0.07f, C + 0.07f, 0.13f);
            Build.Box("SoporteContador", root, new Vector3(cp.x, C + 0.01f, cp.z - 0.012f), new Vector3(0.03f, 0.14f, 0.02f), steel);
            var cn = Build.Node("ContadorFila", root, cp);
            counter = cn.gameObject.AddComponent<Adjustable>();
            counter.label = "Estuches por fila (tope)";
            counter.readoutTitle = "ESTUCHES / FILA";
            counter.min = 3; counter.max = 8; counter.tol = 0.01f; counter.step = 1f; counter.unit = "estuches";
            counter.target = () => recipe.CountTarget;
            counter.freeHint = "Gire la perilla con la rueda del ratón o R / F";
            Build.Cyl("Dial", cn, new Vector3(0, 0, 0.004f), 0.055f, 0.008f, Vector3.forward, Mat.Solid(new Color(0.95f, 0.95f, 0.93f)), false);
            for (int k = 3; k <= 8; k++)
            {
                float a = (135f - (k - 3) * 54f) * Mathf.Deg2Rad;
                var nl = Build.Label("N" + k, cn, new Vector3(Mathf.Cos(a) * 0.042f, Mathf.Sin(a) * 0.042f, 0.0085f), k.ToString(), 0.012f, Color.black, false);
                nl.transform.localRotation = Quaternion.Euler(0, 180, 0);
            }
            var knob = Build.Node("Perilla", cn, new Vector3(0, 0, 0.01f));
            var black = Mat.Solid(new Color(0.07f, 0.07f, 0.08f), 0.1f, 0.35f);
            Build.Cyl("Cuerpo", knob, new Vector3(0, 0, 0.01f), 0.022f, 0.02f, Vector3.forward, black, false);
            Build.Box("Indice", knob, new Vector3(0, 0.017f, 0.021f), new Vector3(0.005f, 0.02f, 0.003f), Mat.Solid(Color.white), false);
            Build.Trigger(cn.gameObject, 0.09f);
            counter.readout = Build.Label("Lectura", cn, new Vector3(0, 0.1f, 0.02f), "", 0.026f, Color.green, true);
            counter.apply = v => knob.localRotation = Quaternion.AngleAxis(135f - (v - 3f) * 54f - 90f, Vector3.forward);
        }

        // ---- Empujador 1 (lateral, -Z) con cepillo de tira ----
        void BuildPusher1()
        {
            var steel = Mat.Steel();
            var blue = Mat.Solid(new Color(0.25f, 0.35f, 0.5f), 0.4f, 0.4f);
            // El empujador 1 va montado sobre el elevador: sube y baja con la pila (y con él el cepillo)
            p1Car = Build.Node("Empujador1_Carro", root, new Vector3(STOP_X, 0, P1_REST));
            p1Root = Build.Node("Empujador1", root, new Vector3(STOP_X, C, P1_REST));
            float hx = 0.035f;
            Build.Box("Carro", p1Car, new Vector3(hx, 1.31f, 0.03f), new Vector3(0.07f, 0.04f, 0.08f), blue, false);
            Build.Cyl("Camisa", p1Car, new Vector3(hx, 1.205f, 0.03f), 0.017f, 0.17f, Vector3.up, Mat.Alu(), false);
            Build.Box("BarraPortaPlaca", p1Root, new Vector3(-0.15f, HOLDER_Y, 0.03f), new Vector3(0.38f, 0.02f, 0.03f), steel);
            Build.Cyl("Vastago", p1Root, new Vector3(hx, HOLDER_Y + 0.11f, 0.03f), 0.01f, 0.22f, Vector3.up, steel, false);
            Build.Box("Abrazadera", p1Root, new Vector3(-0.15f, HOLDER_Y, 0.012f), new Vector3(0.05f, 0.04f, 0.012f), Mat.DarkSteel(), false);
            mount1.node = Build.Node("SoportePlaca1", p1Root, new Vector3(-0.15f, 0, 0));
            Build.Label("Rotulo", p1Root, new Vector3(-0.15f, HOLDER_Y + 0.07f, 0.05f), "EMPUJADOR 1", 0.026f, new Color(0.15f, 0.25f, 0.5f), true);

            // Cepillo (altura ajustable con una palanca)
            Build.Box("GuiaCepillo", p1Root, new Vector3(-0.04f, HOLDER_Y - 0.05f, 0.085f), new Vector3(0.03f, 0.12f, 0.008f), Mat.Alu());
            Build.Box("MensulaCepillo", p1Root, new Vector3(-0.04f, HOLDER_Y, 0.06f), new Vector3(0.03f, 0.02f, 0.05f), steel, false);
            brushNode = Build.Node("Cepillo", p1Root, new Vector3(0, 0.054f, -0.045f));
            brush = brushNode.gameObject.AddComponent<Adjustable>();
            brush.label = "Cepillo (altura máxima de la pila)";
            brush.readoutTitle = "CEPILLO";
            brush.min = 35; brush.max = 110; brush.tol = 2f; brush.mmPerTurn = 3f;
            brush.target = () => recipe.BrushTarget;
            Build.Box("Cerdas", brushNode, new Vector3(-0.17f, 0.009f, 0), new Vector3(0.33f, 0.018f, 0.022f), Mat.Solid(new Color(0.55f, 0.5f, 0.42f), 0f, 0.1f));
            Build.Box("Perfil", brushNode, new Vector3(-0.17f, 0.027f, 0), new Vector3(0.34f, 0.018f, 0.03f), Mat.Alu());
            Build.Box("Brazo", brushNode, new Vector3(-0.04f, 0.06f, 0), new Vector3(0.025f, 0.05f, 0.012f), Mat.Alu(), false);
            Build.Box("Enlace", brushNode, new Vector3(-0.04f, 0.085f, 0.065f), new Vector3(0.025f, 0.012f, 0.13f), Mat.Alu(), false);
            Build.Box("Carro", brushNode, new Vector3(-0.04f, 0.085f, 0.13f), new Vector3(0.045f, 0.04f, 0.014f), Mat.DarkSteel());
            MakeKnob(brushNode, new Vector3(-0.04f, 0.085f, 0.137f), Vector3.forward, "Cepillo", brush);
            brush.readout = Build.Label("Lectura", brushNode, new Vector3(-0.17f, 0.18f, 0.05f), "", 0.028f, Color.green, true);
            brush.apply = v => brushNode.localPosition = new Vector3(0, v / 1000f, -0.045f);

            // Riel superior a lo largo de Z
            float rx = STOP_X + hx;
            Build.Box("RielEmpujador1", root, new Vector3(rx, 1.345f, -0.25f), new Vector3(0.04f, 0.03f, 1.26f), steel);
            Build.Cyl("Cilindro1", root, new Vector3(rx, 1.375f, -0.2f), 0.02f, 0.7f, Vector3.forward, Mat.Alu(), false);
            Build.Box("Poste", root, new Vector3(rx, 1.08f, 0.40f), new Vector3(0.04f, 0.56f, 0.04f), steel);
            Build.Box("Poste", root, new Vector3(rx, 1.08f, -0.90f), new Vector3(0.04f, 0.56f, 0.04f), steel);
        }

        // ---- Placa dorada giratoria ----
        void BuildGoldPlate()
        {
            // Eje EXCÉNTRICO en la esquina delantera-derecha: la placa gira 90° alrededor de él,
            // de modo que se desplaza hacia el film mientras gira (no gira sobre su propio centro).
            Vector3 piv = new Vector3(GX + 0.2f, T, ZS + 0.2f);
            goldPivot = Build.Node("PlacaDorada", root, piv);
            var gold = Mat.Solid(new Color(0.78f, 0.65f, 0.32f), 0.75f, 0.55f);
            var body = Build.Node("Cuerpo", goldPivot, new Vector3(-0.2f, 0, -0.2f));
            Build.Box("Placa", body, new Vector3(0, -0.006f, 0), new Vector3(0.40f, 0.012f, 0.40f), gold);
            foreach (var c in new[] { new Vector2(1, -1), new Vector2(-1, 1), new Vector2(-1, -1) })
                Build.Cyl("Redondeo", body, new Vector3(c.x * 0.2f, -0.006f, c.y * 0.2f), 0.02f, 0.012f, Vector3.up, gold, false);
            for (int i = -1; i <= 1; i += 2)
                Build.Box("Ranura", body, new Vector3(i * 0.1f, 0.0005f, 0), new Vector3(0.012f, 0.001f, 0.3f), Mat.Black(), false);
            Build.Cyl("Buje", goldPivot, new Vector3(0, 0.002f, 0), 0.028f, 0.004f, Vector3.up, Mat.DarkSteel(), false);
            Build.Cyl("EjeExcentrico", root, new Vector3(piv.x, (0.81f + T - 0.012f) * 0.5f, piv.z), 0.032f, T - 0.012f - 0.81f, Vector3.up, Mat.Alu(), false);
            Build.Label("Rotulo", root, new Vector3(GX + 0.2f, T + 0.33f, ZS - 0.1f), "Placa dorada (eje excéntrico)", 0.025f, new Color(0.45f, 0.35f, 0.1f), true);
        }

        // ---- Empujador 2 (+X hacia el film) ----
        void BuildPusher2()
        {
            // Carro bajo por el lado trasero: nada pasa por encima del fardo, así la placa del empujador
            // pasa por debajo de la placa roja y del rodillo de entrada al film.
            var steel = Mat.Steel();
            var blue = Mat.Solid(new Color(0.25f, 0.35f, 0.5f), 0.4f, 0.4f);
            p2Root = Build.Node("Empujador2", root, new Vector3(P2_REST, T, ZS));
            Build.Box("Carro", p2Root, new Vector3(-0.03f, -0.025f, P2_RZ), new Vector3(0.09f, 0.026f, 0.05f), blue, false);
            Build.Box("Poste", p2Root, new Vector3(-0.015f, (-0.012f + P2_ARM_Y + 0.01f) * 0.5f, P2_RZ), new Vector3(0.022f, P2_ARM_Y + 0.022f, 0.022f), steel, false);
            Build.Box("Brazo", p2Root, new Vector3(-0.015f, P2_ARM_Y, (P2_RZ + P2_MZ) * 0.5f), new Vector3(0.022f, 0.02f, P2_MZ - P2_RZ), steel);
            Build.Box("Abrazadera", p2Root, new Vector3(-0.022f, P2_ARM_Y, P2_MZ), new Vector3(0.02f, 0.034f, 0.05f), Mat.DarkSteel(), false);
            mount2.node = Build.Node("SoportePlaca2", p2Root, new Vector3(0, 0, P2_MZ), Quaternion.Euler(0, -90f, 0));
            Build.Label("Rotulo", p2Root, new Vector3(-0.03f, 0.12f, P2_RZ), "EMPUJADOR 2", 0.026f, new Color(0.15f, 0.25f, 0.5f), true);
            Build.Box("RielEmpujador2", root, new Vector3(0.05f, T - 0.025f, ZS + P2_RZ), new Vector3(1.75f, 0.02f, 0.03f), steel);
            Build.Cyl("Cilindro2", root, new Vector3(0.05f, T - 0.03f, ZS + P2_RZ - 0.035f), 0.014f, 1.5f, Vector3.right, Mat.Alu(), false);
        }

        void BuildFilmAndSeal()
        {
            var steel = Mat.Steel();
            Build.Box("PlacaEspera", root, new Vector3((0.32f + BELT_X0) * 0.5f, T - 0.005f, ZS), new Vector3(BELT_X0 - 0.32f, 0.01f, 0.36f), steel);
            Build.Box("BastidorFilm", root, new Vector3(FILM_X + 0.02f, T + 0.13f, ZS + 0.215f), new Vector3(0.2f, 0.34f, 0.012f), Mat.DarkSteel());
            var filmMat = Mat.Transparent(new Color(0.85f, 0.93f, 1f, 0.35f));
            var roll = Build.Node("BobinaSuperior", root, new Vector3(FILM_X + 0.06f, T + 0.27f, ZS), Quaternion.FromToRotation(Vector3.up, Vector3.forward));
            Build.Cyl("Film", roll, Vector3.zero, 0.035f, 0.38f, Vector3.up, Mat.Solid(new Color(0.88f, 0.92f, 0.96f), 0f, 0.9f), false);
            Build.Cyl("Nucleo", roll, Vector3.zero, 0.012f, 0.41f, Vector3.up, Mat.Solid(new Color(0.6f, 0.45f, 0.3f)), false);
            Build.Box("Cinta", roll, new Vector3(0.035f, 0, 0), new Vector3(0.002f, 0.38f, 0.012f), Mat.Solid(new Color(0.9f, 0.3f, 0.2f)), false);
            var sp = roll.gameObject.AddComponent<Spinner>(); sp.degPerSec = -240f; sp.active = () => filmFeeding;
            Build.Cyl("RodilloGuia", root, new Vector3(FILM_X, T + 0.235f, ZS), 0.008f, 0.4f, Vector3.forward, steel, false);
            Build.Cyl("RodilloGuia", root, new Vector3(FILM_X, T - 0.012f, ZS), 0.008f, 0.4f, Vector3.forward, steel, false);
            filmSheet = Build.Box("LaminaFilm", root, new Vector3(FILM_X, T + 0.112f, ZS), new Vector3(0.001f, 0.24f, 0.36f), filmMat, false);
            Build.NoShadows(filmSheet);
            sealMat = Mat.Emissive(new Color(0.75f, 0.3f, 0.15f), new Color(0.4f, 0.08f, 0.02f));
            sealPivot = Build.Node("BarraSellado", root, new Vector3(SEAL_X, SEAL_REST, ZS));
            Build.Box("Barra", sealPivot, Vector3.zero, new Vector3(0.014f, 0.016f, 0.38f), sealMat);
            Build.Box("Soporte", sealPivot, new Vector3(0, 0.012f, 0.195f), new Vector3(0.02f, 0.03f, 0.02f), Mat.DarkSteel(), false);
            Build.Cyl("GuiaSellado", root, new Vector3(SEAL_X, T + 0.14f, ZS + 0.205f), 0.006f, 0.3f, Vector3.up, steel, false);
            Build.Cyl("CilindroSellado", root, new Vector3(SEAL_X, T + 0.33f, ZS + 0.205f), 0.018f, 0.08f, Vector3.up, Mat.Alu(), false);
            Build.Label("Rotulo", root, new Vector3(FILM_X + 0.02f, T + 0.4f, ZS + 0.2f), "Film / Sellado", 0.025f, new Color(0.2f, 0.2f, 0.25f), true);

            // Rodillo ANTES de la enfardadora: altura graduable con perilla negra (guía ranurada + regla)
            float frx = 0.255f, zfr = ZS + 0.215f;
            Build.Box("GuiaRodillo", root, new Vector3(frx, T + 0.11f, zfr + 0.0065f), new Vector3(0.012f, 0.18f, 0.002f), Mat.Black(), false);
            Build.Box("Regla", root, new Vector3(frx + 0.032f, T + 0.11f, zfr + 0.0075f), new Vector3(0.018f, 0.18f, 0.003f), Mat.Solid(new Color(0.95f, 0.85f, 0.2f)), false);
            for (int i = 0; i <= 12; i++)
                Build.Box("Marca", root, new Vector3(frx + 0.032f, T + 0.025f + i * 0.014f, zfr + 0.0095f), new Vector3(0.012f, 0.0012f, 0.001f), Mat.Black(), false);
            var fr = Build.Node("RodilloEntradaFilm", root, new Vector3(frx, T + 0.064f, ZS));
            filmRoll = fr.gameObject.AddComponent<Adjustable>();
            filmRoll.label = "Rodillo antes de la enfardadora (altura)";
            filmRoll.readoutTitle = "RODILLO";
            filmRoll.min = 40; filmRoll.max = 150; filmRoll.tol = 2f; filmRoll.mmPerTurn = 3f;
            filmRoll.target = () => recipe.FilmRollTarget;
            Build.Cyl("Rodillo", fr, new Vector3(0, 0.02f, 0.015f), 0.02f, 0.37f, Vector3.forward, Mat.Alu());
            Build.Box("Carro", fr, new Vector3(0, 0.02f, 0.226f), new Vector3(0.05f, 0.05f, 0.016f), Mat.Solid(new Color(0.75f, 0.77f, 0.8f), 0.5f, 0.4f));
            Build.Box("Indicador", fr, new Vector3(0.032f, 0f, 0.231f), new Vector3(0.024f, 0.003f, 0.006f), Mat.Solid(new Color(0.9f, 0.1f, 0.1f)), false);
            MakeKnob(fr, new Vector3(0, 0.02f, 0.234f), Vector3.forward, "Rodillo antes de la enfardadora", filmRoll);
            filmRoll.readout = Build.Label("Lectura", fr, new Vector3(0, 0.16f, 0.24f), "", 0.026f, Color.green, true);
            filmRoll.apply = v => fr.localPosition = new Vector3(frx, T + v / 1000f, ZS);
        }

        // ---- Placa roja de sujeción: ANTES de la enfardadora, a la altura de la pila (graduable) ----
        void BuildHoldDown()
        {
            // Placa roja: se afloja 1 tornillo Allen, se sube/baja a mano hasta 6 mm sobre la pila y se aprieta.
            float zf = ZS + 0.215f;
            var colMat = Mat.Solid(new Color(0.8f, 0.82f, 0.84f), 0.4f, 0.4f);
            const float cxo = 0.05f;     // la columna va desplazada hacia el túnel, junto al bastidor del film
            Build.Box("ColumnaRoja", root, new Vector3(HOLD_X + cxo, T + 0.2f, zf + 0.01f), new Vector3(0.05f, 0.4f, 0.03f), colMat);
            Build.Box("GuiaRanurada", root, new Vector3(HOLD_X + cxo, T + 0.1f, zf + 0.026f), new Vector3(0.014f, 0.17f, 0.002f), Mat.Black(), false);
            Build.Box("Regla", root, new Vector3(HOLD_X + cxo + 0.04f, T + 0.1f, zf + 0.026f), new Vector3(0.022f, 0.17f, 0.004f), Mat.Solid(new Color(0.95f, 0.85f, 0.2f)), false);
            for (int i = 0; i <= 10; i++)
                Build.Box("Marca", root, new Vector3(HOLD_X + cxo + 0.04f, T + 0.025f + i * 0.015f, zf + 0.0285f), new Vector3(0.014f, 0.0015f, 0.001f), Mat.Black(), false);

            holdPivot = Build.Node("PlacaRoja", root, new Vector3(HOLD_X, T + 0.06f, ZS));
            redPlate = holdPivot.gameObject.AddComponent<Adjustable>();
            redPlate.label = "Placa roja (6 mm sobre la pila)";
            redPlate.readoutTitle = "PLACA ROJA";
            redPlate.min = 30; redPlate.max = 140; redPlate.tol = 1.5f;
            redPlate.target = () => recipe.HoldTarget;
            redPlate.freeHint = "LIBRE: suba / baje la placa a mano (rueda del ratón o R / F) y apriete el tornillo";
            var red = Mat.Solid(new Color(0.78f, 0.12f, 0.1f), 0.1f, 0.4f);
            Build.Box("PlacaInferior", holdPivot, new Vector3(0, 0.006f, 0), new Vector3(0.10f, 0.012f, 0.22f), red);
            Build.Box("PlacaSuperior", holdPivot, new Vector3(0, 0.052f, 0), new Vector3(0.10f, 0.01f, 0.16f), red);
            var dark = Mat.Solid(new Color(0.2f, 0.2f, 0.22f), 0.7f, 0.5f);
            foreach (float mx in new[] { -0.03f, 0.03f })
                Build.Cyl("Muelle", holdPivot, new Vector3(mx, 0.029f, 0), 0.007f, 0.036f, Vector3.up, dark, false);
            Build.Box("Brazo", holdPivot, new Vector3(cxo * 0.5f, 0.052f, 0.165f), new Vector3(0.04f + cxo, 0.014f, 0.15f), Mat.Alu());
            Build.Box("Carro", holdPivot, new Vector3(cxo, 0.045f, 0.248f), new Vector3(0.06f, 0.06f, 0.016f), Mat.DarkSteel());
            Build.Box("Indicador", holdPivot, new Vector3(cxo + 0.04f, 0f, 0.243f), new Vector3(0.03f, 0.003f, 0.008f), Mat.Solid(new Color(0.9f, 0.1f, 0.1f)), false);
            var scr = MakeScrew(holdPivot, new Vector3(cxo, 0.045f, 0.268f), Quaternion.FromToRotation(Vector3.up, Vector3.forward), "Placa roja");
            scr.target = redPlate;
            redPlate.screws.Add(scr);
            redPlate.readout = Build.Label("Lectura", holdPivot, new Vector3(cxo, 0.15f, 0.25f), "", 0.026f, Color.green, true);
            redPlate.apply = v => holdPivot.localPosition = new Vector3(HOLD_X, T + v / 1000f, ZS);
            Build.Label("Rotulo", root, new Vector3(HOLD_X + cxo, T + 0.5f, zf), "Placa roja", 0.024f, new Color(0.5f, 0.1f, 0.1f), true);
        }

        void BuildTunnel()
        {
            var r = Build.Node("TunelTermo", root, Vector3.zero);
            var steel = Mat.Steel();
            var panel = Mat.Solid(new Color(0.86f, 0.87f, 0.88f), 0.2f, 0.35f);
            float x0 = BELT_X0, x1 = 2.9f, cx = (x0 + x1) * 0.5f;
            var meshTex = Mat.Mesh(new Color(0.45f, 0.33f, 0.25f), new Color(0.75f, 0.62f, 0.5f));
            Build.Box("BandaMalla", r, new Vector3(cx, T - 0.01f, ZS), new Vector3(x1 - x0, 0.02f, 0.4f), Mat.Textured(meshTex, Color.white, new Vector2(20f, 4f), 0.5f, 0.3f));
            BeltAnimator.Create(r, x0, x1, T, ZS, 0.39f, 0.05f, new Color(0.3f, 0.22f, 0.16f), () => (Running || packs.Count > 0) ? TUNNEL_SPEED : 0f);
            Build.Box("BaseTunel", r, new Vector3(cx, (T - 0.03f) * 0.5f, ZS), new Vector3(x1 - x0, T - 0.03f, 0.42f), panel);
            float hcx = (TUN_IN + TUN_OUT) * 0.5f, hl = TUN_OUT - TUN_IN;
            Build.Box("Techo", r, new Vector3(hcx, T + 0.33f, ZS), new Vector3(hl, 0.03f, 0.6f), panel);
            Build.Box("PanelTrasero", r, new Vector3(hcx, T + 0.16f, ZS - 0.29f), new Vector3(hl, 0.34f, 0.02f), panel);
            Build.Box("PanelFrontalSup", r, new Vector3(hcx, T + 0.285f, ZS + 0.29f), new Vector3(hl, 0.06f, 0.02f), panel);
            Build.Box("Mirilla", r, new Vector3(hcx, T + 0.13f, ZS + 0.295f), new Vector3(hl, 0.25f, 0.008f), Mat.Transparent(new Color(1f, 0.6f, 0.3f, 0.22f)));
            foreach (float ex in new[] { TUN_IN, TUN_OUT })
            {
                Build.Box("Dintel", r, new Vector3(ex, T + 0.27f, ZS), new Vector3(0.03f, 0.12f, 0.6f), panel);
                Build.Box("Jamba", r, new Vector3(ex, T + 0.1f, ZS - 0.26f), new Vector3(0.03f, 0.22f, 0.08f), panel);
                Build.Box("Jamba", r, new Vector3(ex, T + 0.1f, ZS + 0.26f), new Vector3(0.03f, 0.22f, 0.08f), panel);
                var list = ex == TUN_IN ? curtainIn : curtainOut;
                var red = Mat.Solid(new Color(0.45f, 0.12f, 0.12f), 0f, 0.3f);
                for (int i = 0; i < 12; i++)
                {
                    float z = ZS - 0.2f + i * 0.0364f;
                    var piv = Build.Node("Cortina", r, new Vector3(ex - 0.02f, T + 0.21f, z));
                    Build.Box("Tira", piv, new Vector3(0, -0.1f, 0), new Vector3(0.003f, 0.2f, 0.034f), red, false);
                    list.Add(piv);
                }
            }
            var heat = Mat.Emissive(new Color(0.8f, 0.3f, 0.1f), new Color(1.5f, 0.45f, 0.1f));
            for (int i = 0; i < 4; i++)
                Build.Cyl("Resistencia", r, new Vector3(hcx, T + 0.05f + i * 0.06f, ZS - 0.27f), 0.006f, hl - 0.1f, Vector3.right, heat, false);
            var hl1 = new GameObject("LuzCalor").AddComponent<Light>();
            hl1.transform.SetParent(r, false);
            hl1.transform.position = new Vector3(hcx, T + 0.15f, ZS);
            hl1.type = LightType.Point; hl1.color = new Color(1f, 0.55f, 0.25f); hl1.range = 0.9f; hl1.intensity = 1.5f;
            for (int i = 0; i < 2; i++)
            {
                Build.Cyl("Ventilador", r, new Vector3(hcx - 0.35f + i * 0.7f, T + 0.4f, ZS), 0.11f, 0.1f, Vector3.up, Mat.Solid(new Color(0.75f, 0.76f, 0.78f), 0.5f, 0.5f));
                Build.Cyl("Rejilla", r, new Vector3(hcx - 0.35f + i * 0.7f, T + 0.451f, ZS), 0.08f, 0.004f, Vector3.up, Mat.Black(), false);
            }
            Build.Box("CuadroTunel", r, new Vector3(2.65f, T + 0.2f, ZS + 0.27f), new Vector3(0.22f, 0.3f, 0.12f), panel);
            Build.Box("Display", r, new Vector3(2.65f, T + 0.27f, ZS + 0.332f), new Vector3(0.12f, 0.07f, 0.004f), Mat.Black(), false);
            var tl = Build.Label("Temp", r, new Vector3(2.65f, T + 0.27f, ZS + 0.335f), "TÚNEL\n175 °C", 0.025f, new Color(0.2f, 1f, 0.3f), false);
            tl.transform.localRotation = Quaternion.Euler(0, 180, 0);
            Build.Box("BastidorSalida", r, new Vector3(3.25f, T - 0.03f, ZS), new Vector3(0.7f, 0.03f, 0.42f), steel);
            for (int i = 0; i < 11; i++)
                Build.Cyl("Rodillo", r, new Vector3(2.92f + i * 0.065f, T - 0.012f, ZS), 0.012f, 0.4f, Vector3.forward, Mat.Alu(), false);
            foreach (float lx in new[] { 2.95f, 3.55f }) foreach (float lz in new[] { ZS - 0.18f, ZS + 0.18f })
                    Build.Box("Pata", r, new Vector3(lx, (T - 0.045f) * 0.5f, lz), new Vector3(0.04f, T - 0.045f, 0.04f), steel);
            Build.Label("Rotulo", r, new Vector3(hcx, T + 0.58f, ZS), "Túnel de termoencogido", 0.035f, new Color(0.2f, 0.2f, 0.25f), true);
        }

        SafetyDoor BuildDoor(Transform r, string name, float xa, float xb, float z, float openAngle, string side, Material glass, Material frame, float y0, float y1)
        {
            var dRoot = Build.Node(name, r, Vector3.zero);
            var d = dRoot.gameObject.AddComponent<SafetyDoor>();
            d.openAngle = openAngle;
            d.sideName = side;
            float dw = (xb - xa - 0.01f) * 0.5f, dh = y1 - y0 - 0.02f;
            for (int k = 0; k < 2; k++)
            {
                float sgn = k == 0 ? 1f : -1f;
                var hinge = Build.Node("Bisagra", dRoot, new Vector3(k == 0 ? xa : xb, y0, z));
                if (k == 0) d.hinge = hinge; else d.hinge2 = hinge;
                Build.NoShadows(Build.Box("Vidrio", hinge, new Vector3(sgn * dw * 0.5f, dh * 0.5f, 0), new Vector3(dw, dh, 0.008f), glass));
                Build.Box("Marco", hinge, new Vector3(sgn * dw * 0.5f, 0.01f, 0), new Vector3(dw, 0.02f, 0.025f), frame);
                Build.Box("Marco", hinge, new Vector3(sgn * dw * 0.5f, dh - 0.01f, 0), new Vector3(dw, 0.02f, 0.025f), frame);
                Build.Box("Marco", hinge, new Vector3(sgn * 0.01f, dh * 0.5f, 0), new Vector3(0.02f, dh, 0.025f), frame);
                Build.Box("Marco", hinge, new Vector3(sgn * (dw - 0.01f), dh * 0.5f, 0), new Vector3(0.02f, dh, 0.025f), frame);
                float hz = z > 0 ? 0.03f : -0.03f;
                Build.Box("Tirador", hinge, new Vector3(sgn * (dw - 0.06f), dh * 0.45f, hz), new Vector3(0.03f, 0.18f, 0.03f), Mat.LeverGreen());
            }
            return d;
        }

        // Consola HMI empotrada en el frente, delante de los rodillitos
        void BuildHMIConsole(Transform r)
        {
            float hx = -0.99f;
            var panelMat = Mat.Solid(new Color(0.82f, 0.84f, 0.86f), 0.5f, 0.4f);
            Build.Box("PedestalHMI", r, new Vector3(hx, 0.42f, 0.63f), new Vector3(0.42f, 0.84f, 0.1f), panelMat);
            var con = Build.Node("ConsolaHMI", r, new Vector3(hx, 1.0f, 0.65f), Quaternion.Euler(-20f, 0, 0));
            Build.Box("Frente", con, Vector3.zero, new Vector3(0.42f, 0.32f, 0.05f), panelMat);
            var head = Build.Node("Pantalla", con, new Vector3(-0.07f, 0.0f, 0.026f));
            head.gameObject.AddComponent<HMITerminal>();
            Build.Box("Marco", head, new Vector3(0, 0, 0.004f), new Vector3(0.24f, 0.19f, 0.012f), Mat.Solid(new Color(0.78f, 0.76f, 0.72f), 0.2f, 0.4f));
            Build.Box("Vidrio", head, new Vector3(0, 0.005f, 0.011f), new Vector3(0.19f, 0.14f, 0.003f), Mat.Emissive(new Color(0.05f, 0.12f, 0.25f), new Color(0.05f, 0.15f, 0.35f)));
            hmiText = Build.Label("TextoHMI", head, new Vector3(0, 0.005f, 0.0135f), "", 0.012f, new Color(0.8f, 0.95f, 1f), false);
            hmiText.transform.localRotation = Quaternion.Euler(0, 180, 0);
            Build.Trigger(head.gameObject, 0.18f);
            var lbl = Build.Label("Rotulo", con, new Vector3(-0.07f, 0.135f, 0.027f), "PANEL TÁCTIL (HMI)", 0.014f, new Color(0.15f, 0.25f, 0.5f), false);
            lbl.transform.localRotation = Quaternion.Euler(0, 180, 0);
            // Botonera y regulador de temperatura (decorativos)
            Build.Box("Termorregulador", con, new Vector3(0.13f, 0.1f, 0.03f), new Vector3(0.07f, 0.05f, 0.012f), Mat.Black(), false);
            var tl = Build.Label("Temp", con, new Vector3(0.13f, 0.1f, 0.0365f), "182", 0.016f, new Color(0.3f, 1f, 0.4f), false);
            tl.transform.localRotation = Quaternion.Euler(0, 180, 0);
            Color[] cols = { new Color(0.1f, 0.35f, 0.9f), new Color(0.1f, 0.1f, 0.1f), new Color(0.1f, 0.1f, 0.1f), new Color(0.92f, 0.92f, 0.9f) };
            for (int i = 0; i < 4; i++)
                Build.Cyl("Pulsador", con, new Vector3(0.1f + (i % 2) * 0.06f, 0.02f - (i / 2) * 0.07f, 0.03f), 0.014f, 0.012f, Vector3.forward, Mat.Solid(cols[i], 0.2f, 0.6f), false);
            Build.Cyl("BaseSeta", con, new Vector3(0.18f, -0.11f, 0.027f), 0.028f, 0.006f, Vector3.forward, Mat.Solid(new Color(0.95f, 0.8f, 0.1f)), false);
            Build.Cyl("Seta", con, new Vector3(0.18f, -0.11f, 0.04f), 0.022f, 0.02f, Vector3.forward, Mat.Solid(new Color(0.85f, 0.1f, 0.1f)), false);
        }

        void BuildGuarding()
        {
            var r = Build.Node("Protecciones", root, Vector3.zero);
            var frame = Mat.Solid(new Color(0.62f, 0.64f, 0.66f), 0.7f, 0.5f);
            var glass = Mat.Transparent(new Color(0.82f, 0.92f, 1f, 0.15f));
            float x0 = -1.0f, x1 = 0.85f, zf = 0.56f, zb = -0.95f, y0 = 0.81f, y1 = 1.75f;
            foreach (float px in new[] { x0, x1 }) foreach (float pz in new[] { zf, zb })
                    Build.Box("Perfil", r, new Vector3(px, (y0 + y1) * 0.5f, pz), new Vector3(0.04f, y1 - y0, 0.04f), frame);
            Build.Box("Travesano", r, new Vector3((x0 + x1) * 0.5f, y1, zf), new Vector3(x1 - x0, 0.04f, 0.04f), frame);
            Build.Box("Travesano", r, new Vector3((x0 + x1) * 0.5f, y1, zb), new Vector3(x1 - x0, 0.04f, 0.04f), frame);
            Build.Box("Travesano", r, new Vector3(x0, y1, (zf + zb) * 0.5f), new Vector3(0.04f, 0.04f, zf - zb), frame);
            Build.Box("Travesano", r, new Vector3(x1, y1, (zf + zb) * 0.5f), new Vector3(0.04f, 0.04f, zf - zb), frame);
            Build.NoShadows(Build.Box("VidrioLateral", r, new Vector3(x0, 1.42f, (zf + zb) * 0.5f), new Vector3(0.008f, 0.66f, zf - zb), glass));
            Build.NoShadows(Build.Box("VidrioLateral", r, new Vector3(x1, 1.42f, (zf + zb) * 0.5f), new Vector3(0.008f, 0.66f, zf - zb), glass));

            // Puertas abatibles de dos hojas: frontal (junto al HMI) y trasera (todo el largo)
            const float fdx0 = -0.76f;   // a la izquierda queda la consola HMI, delante de los rodillitos
            Build.Box("Perfil", r, new Vector3(fdx0, (y0 + y1) * 0.5f, zf), new Vector3(0.03f, y1 - y0, 0.04f), frame);
            Build.NoShadows(Build.Box("VidrioFijo", r, new Vector3((x0 + fdx0) * 0.5f, 1.45f, zf), new Vector3(fdx0 - x0, 0.6f, 0.008f), glass));
            door = BuildDoor(r, "PuertasFrontales", fdx0 + 0.02f, x1 - 0.02f, zf, -100f, "frontal", glass, frame, y0, y1);
            BuildHMIConsole(r);
            doorBack = BuildDoor(r, "PuertasTraseras", x0 + 0.02f, x1 - 0.02f, zb, 105f, "trasera", glass, frame, y0, y1);
            Build.Label("RotuloPuerta", r, new Vector3((x0 + x1) * 0.5f, y1 + 0.08f, zb), "PUERTA TRASERA", 0.03f, new Color(0.2f, 0.25f, 0.35f), true);

            lampGreen = Mat.Emissive(new Color(0.1f, 0.5f, 0.1f), Color.black);
            lampAmber = Mat.Emissive(new Color(0.6f, 0.45f, 0.05f), Color.black);
            lampRed = Mat.Emissive(new Color(0.5f, 0.08f, 0.08f), Color.black);
            var bx = new Vector3(x1, y1 + 0.02f, zf);
            Build.Cyl("BalizaBase", r, bx + Vector3.up * 0.02f, 0.025f, 0.04f, Vector3.up, Mat.Black(), false);
            Build.Cyl("BalizaVerde", r, bx + Vector3.up * 0.065f, 0.024f, 0.05f, Vector3.up, lampGreen, false);
            Build.Cyl("BalizaAmbar", r, bx + Vector3.up * 0.115f, 0.024f, 0.05f, Vector3.up, lampAmber, false);
            Build.Cyl("BalizaRoja", r, bx + Vector3.up * 0.165f, 0.024f, 0.05f, Vector3.up, lampRed, false);
        }

        // ---- Placas de los empujadores y carro de formatos ----
        PusherPlate BuildPusherPlate(ProductFormat F, int pusher)
        {
            var pr = new GameObject("Placa_" + (pusher == 1 ? F.Plate1 : F.Plate2)).transform;
            var pp = pr.gameObject.AddComponent<PusherPlate>();
            pp.fmt = F; pp.pusher = pusher;
            float rowLen = F.RowLen / 1000f, sh = F.StackH / 1000f;
            float w = rowLen - 0.004f;
            float hgt = sh - 0.004f;
            // Desplazamiento del cuerpo respecto al punto de fijación (en el empujador 2 la X local apunta a +Z del mundo)
            float ox = pusher == 1 ? 0.15f - rowLen * 0.5f - 0.002f : 0.15f - rowLen * 0.5f - P2_MZ;
            var body = Mat.Solid(new Color(0.84f, 0.86f, 0.88f), 0.5f, 0.6f);
            Build.Box("Cuerpo", pr, new Vector3(ox, 0.004f + hgt * 0.5f, 0.004f), new Vector3(w, hgt, 0.008f), body);
            Build.Box("Franja", pr, new Vector3(ox, 0.004f + hgt - 0.008f, 0.0085f), new Vector3(w, 0.012f, 0.001f), Mat.Solid(F.Color), false);
            AllenScrew screw;
            string code = pusher == 1 ? F.Plate1 : F.Plate2;
            if (pusher == 1)
            {
                // Pestaña vertical hasta la barra porta-placa; tornillo frontal
                float tabBottom = 0.004f + hgt - 0.01f;
                float tabH = HOLDER_Y + 0.02f - tabBottom;
                Build.Box("Pestana", pr, new Vector3(0, tabBottom + tabH * 0.5f, 0.013f), new Vector3(0.04f, tabH, 0.008f), Mat.Alu());
                screw = MakeScrew(pr, new Vector3(0, HOLDER_Y, 0.0175f), Quaternion.FromToRotation(Vector3.up, Vector3.forward), "Placa " + code);
            }
            else
            {
                // Pestaña horizontal baja hasta la abrazadera del brazo trasero; tornillo vertical
                float bodyStart = ox - w * 0.5f;
                float tx0 = -0.025f, tx1 = bodyStart + 0.015f;
                Build.Box("Pestana", pr, new Vector3((tx0 + tx1) * 0.5f, P2_ARM_Y, 0.013f), new Vector3(tx1 - tx0, 0.03f, 0.01f), Mat.Alu());
                screw = MakeScrew(pr, new Vector3(0, P2_ARM_Y + 0.015f + 0.012f, 0.013f), Quaternion.identity, "Placa " + code);
            }
            var lbl = Build.Label("Rotulo", pr, new Vector3(ox, 0.004f + hgt * 0.45f, 0.0086f), F.Name.ToUpper() + "\n" + code, Mathf.Min(0.016f, hgt * 0.28f), new Color(0.1f, 0.1f, 0.15f), false);
            lbl.transform.localRotation = Quaternion.Euler(0, 180, 0);
            Build.Trigger(pr.gameObject, 0.09f).center = new Vector3(ox, 0.004f + hgt * 0.5f, 0.01f);
            screw.plate = pp;
            pp.screw = screw;
            return pp;
        }

        // Carro de placas de un empujador (3 huecos, uno por producto)
        Transform[] BuildCart(string name, Vector3 pos, float yaw, int pusher, float slotX)
        {
            var cart = Build.Node(name, root, pos, Quaternion.Euler(0, yaw, 0));
            var steel = Mat.Steel();
            foreach (float px in new[] { -0.3f, 0.3f }) foreach (float pz in new[] { -0.16f, 0.16f })
                {
                    Build.Box("Poste", cart, new Vector3(px, 0.55f, pz), new Vector3(0.03f, 1.0f, 0.03f), steel);
                    Build.Cyl("Rueda", cart, new Vector3(px, 0.03f, pz), 0.03f, 0.025f, Vector3.right, Mat.Black(), false);
                }
            Build.Cyl("Asa", cart, new Vector3(0, 1.0f, 0.18f), 0.012f, 0.6f, Vector3.right, Mat.LeverGreen(), false);
            var shelfMat = Mat.Solid(new Color(0.7f, 0.72f, 0.74f), 0.5f, 0.4f);
            Build.Box("EstanteInferior", cart, new Vector3(0, 0.29f, 0), new Vector3(0.62f, 0.02f, 0.34f), shelfMat);
            Build.Box("Estante", cart, new Vector3(0, 0.71f, 0), new Vector3(0.62f, 0.02f, 0.34f), shelfMat);
            var slots = new Transform[3];
            for (int i = 0; i < 3; i++)
            {
                slots[i] = Build.Node("Hueco", cart, new Vector3(slotX, 0.72f, -0.1f + i * 0.1f));
                var F = ProductFormat.All[i];
                Build.Label("Etiqueta", cart, new Vector3(-0.27f, 0.75f, -0.1f + i * 0.1f + 0.03f), "E" + pusher + " " + F.Name, 0.016f, F.Color, true);
            }
            Build.Label("Rotulo", cart, new Vector3(0, 1.15f, 0), "CARRO DE PLACAS · EMPUJADOR " + pusher, 0.03f, new Color(0.15f, 0.2f, 0.35f), true);
            return slots;
        }

        void BuildPlatesAndCart()
        {
            // Empujador 1: carro en el lado frontal · Empujador 2: carro en el lado trasero (junto a su soporte)
            var slots1 = BuildCart("CarroPlacasE1", new Vector3(1.55f, 0, 1.3f), 0f, 1, 0f);
            var slots2 = BuildCart("CarroPlacasE2", new Vector3(0.35f, 0, -1.65f), 180f, 2, -0.2f);
            for (int i = 0; i < ProductFormat.All.Length; i++)
            {
                var F = ProductFormat.All[i];
                for (int pusher = 1; pusher <= 2; pusher++)
                {
                    var pp = BuildPusherPlate(F, pusher);
                    pp.cartSlot = pusher == 1 ? slots1[i] : slots2[i];
                    var mount = Mount(pusher);
                    bool onMachine = i == 0;
                    pp.transform.SetParent(onMachine ? mount.node : pp.cartSlot, false);
                    pp.transform.localPosition = Vector3.zero;
                    pp.transform.localRotation = Quaternion.identity;
                    pp.OnMachine = onMachine;
                    pp.screw.tight = onMachine;
                    if (onMachine) mount.plate = pp;
                    plates.Add(pp);
                }
            }
        }

        // =====================================================================
        //  ACTUADORES
        // =====================================================================
        void SetP1(float z) { p1Z = z; p1Car.localPosition = new Vector3(STOP_X, 0, z); p1Root.localPosition = new Vector3(STOP_X, elevY, z); }
        void SetP2(float x) { p2X = x; p2Root.localPosition = new Vector3(x, T, ZS); }
        void SetElev(float y) { elevY = y; elevPivot.localPosition = new Vector3(0, y, 0); if (p1Root != null) p1Root.localPosition = new Vector3(STOP_X, y, p1Z); }
        void SetSeal(float y) { sealY = y; sealPivot.localPosition = new Vector3(SEAL_X, y, ZS); }
        void SetGold(float a) { goldAng = a; goldPivot.localRotation = Quaternion.Euler(0, a, 0); }

        static IEnumerator Tween(float from, float to, float dur, Action<float> set)
        {
            for (float t = 0; t < 1f; t += Time.deltaTime / dur)
            {
                set(Mathf.Lerp(from, to, Build.Smooth(t)));
                yield return null;
            }
            set(to);
        }

        static IEnumerator Linear(float from, float to, float speed, Action<float> set)
        {
            float dur = Mathf.Max(0.05f, Mathf.Abs(to - from) / speed);
            for (float t = 0; t < 1f; t += Time.deltaTime / dur)
            {
                set(Mathf.Lerp(from, to, t));
                yield return null;
            }
            set(to);
        }

        // =====================================================================
        //  CONDICIONES Y MARCHA
        // =====================================================================
        public List<string> CheckReady()
        {
            var a = new List<string>();
            if (door.open || door.Busy) a.Add("Puerta de protección frontal abierta");
            if (doorBack.open || doorBack.Busy) a.Add("Puerta de protección trasera abierta");
            foreach (var l in allLevers) if (!l.locked) a.Add((l.kindName == "perilla" ? "Perilla floja: " : "Palanca floja: ") + l.label);
            if (plateInTransit) a.Add("Placa en traslado");
            foreach (var m in new[] { mount1, mount2 })
            {
                if (m.plate == null) a.Add(m.Name + ": sin placa");
                else
                {
                    if (m.plate.fmt != recipe) a.Add(string.Format("{0}: placa {1} no corresponde a la receta ({2})", m.Name, m.plate.Code, m.index == 1 ? recipe.Plate1 : recipe.Plate2));
                    if (!m.plate.screw.tight) a.Add(m.Name + ": tornillo de la placa flojo");
                }
            }
            foreach (var adj in AllAdjustables)
            {
                foreach (var sc in adj.screws) if (!sc.tight) a.Add("Tornillo Allen flojo: " + sc.label);
                if (!adj.InTol) a.Add(string.Format("{0}: {1}, receta {2}", adj.label, adj.ValueText(adj.value), adj.ValueText(adj.target())));
            }
            return a;
        }

        public bool PlateOk(PlateMount m) { return m.plate != null && m.plate.fmt == recipe && m.plate.screw.tight; }

        public void OpenHMI()
        {
            HmiOpen = true;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        public void CloseHMI()
        {
            HmiOpen = false;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        public void SelectRecipe(ProductFormat f)
        {
            if (Busy) { Toast("No se puede cambiar la receta con la máquina en marcha."); return; }
            if (f == recipe) return;
            recipe = f;
            RefreshAll();
            Toast("Receta " + f.Name + " cargada. Realice el cambio de formato" + (guided ? " (siga la lista de pasos)." : "."));
        }

        public void StartMachine()
        {
            if (Busy) return;
            if (CheckReady().Count > 0) { Toast("Arranque bloqueado: revise las condiciones en el HMI."); return; }
            Running = true;
            runner.StartCoroutine(Production());
            Toast("Máquina en marcha: " + recipe.Name);
            if (recipe != ProductFormat.All[0] && completedTime < 0f && !MenuOpen)
                completedTime = Time.time - startTime;
        }

        public void StopMachine()
        {
            if (!Running) return;
            Running = false;
            runner.StopAllCoroutines();
            foreach (var g in inProcess) if (g != null) Destroy(g);
            inProcess.Clear();
            waitPack = null;
            filmFeeding = false;
            Mat.SetColor(sealMat, new Color(0.75f, 0.3f, 0.15f));
            StartCoroutine(HomeRoutine());
        }

        IEnumerator HomeRoutine()
        {
            homing = true;
            float a0 = p1Z, b0 = p2X, s0 = sealY, g0 = goldAng;
            for (float t = 0; t < 1f; t += Time.deltaTime / 0.9f)
            {
                float k = Build.Smooth(t);
                SetP1(Mathf.Lerp(a0, P1_REST, k));
                SetP2(Mathf.Lerp(b0, P2_REST, k));
                SetSeal(Mathf.Lerp(s0, SEAL_REST, k));
                SetGold(Mathf.Lerp(g0, 0, k));
                yield return null;
            }
            SetP1(P1_REST); SetP2(P2_REST); SetSeal(SEAL_REST); SetGold(0);
            filmSheet.SetActive(true);
            float e0 = elevY;
            for (float t = 0; t < 1f; t += Time.deltaTime / 0.6f)
            {
                SetElev(Mathf.Lerp(e0, C, Build.Smooth(t)));
                yield return null;
            }
            SetElev(C);
            homing = false;
            Toast("Máquina detenida y en posición de reposo.");
        }

        // =====================================================================
        //  CICLO DE PRODUCCIÓN
        // =====================================================================
        Transform SpawnBox(ProductFormat F)
        {
            float f = F.F / 1000f, p = F.P / 1000f, h = F.H / 1000f;
            var b = new GameObject("Estuche_" + F.Code).transform;
            b.position = new Vector3(SPAWN_X, C + h * 0.5f, 0);
            Build.Box("Carton", b, Vector3.zero, new Vector3(f, h, p), Mat.Solid(new Color(0.96f, 0.96f, 0.95f), 0f, 0.25f), false);
            var cm = Mat.Solid(F.Color, 0f, 0.3f);
            Build.Box("Franja", b, new Vector3(0, h * 0.5f + 0.0004f, -p * 0.18f), new Vector3(f * 0.96f, 0.0008f, p * 0.25f), cm, false);
            Build.Box("Logo", b, new Vector3(0, h * 0.5f + 0.0004f, p * 0.22f), new Vector3(f * 0.4f, 0.0008f, f * 0.4f), cm, false);
            Build.Box("Lateral", b, new Vector3(0, 0, p * 0.5f + 0.0004f), new Vector3(f * 0.9f, h * 0.45f, 0.0008f), cm, false);
            Build.Box("Lateral2", b, new Vector3(0, 0, -p * 0.5f - 0.0004f), new Vector3(f * 0.9f, h * 0.45f, 0.0008f), cm, false);
            inProcess.Add(b.gameObject);
            return b;
        }

        float SurfaceY(float x) { return C; }

        IEnumerator TravelBox(Transform b, float tx, float h, Action done)
        {
            while (b != null && b.position.x < tx)
            {
                var p = b.position;
                p.x = Mathf.Min(tx, p.x + BELT_SPEED * Time.deltaTime);
                p.y = Mathf.MoveTowards(p.y, SurfaceY(p.x) + h * 0.5f, 0.3f * Time.deltaTime);
                b.position = p;
                yield return null;
            }
            if (b != null) { var q = b.position; q.y = C + h * 0.5f; b.position = q; }
            done();
        }

        IEnumerator Production()
        {
            while (true)
            {
                var F = recipe;
                float f = F.F / 1000f, p = F.P / 1000f, h = F.H / 1000f;
                float rowLen = F.RowLen / 1000f, sh = F.StackH / 1000f;
                var stackGo = new GameObject("Pila_" + F.Code);
                inProcess.Add(stackGo);
                var stack = stackGo.transform;
                stack.SetParent(elevPivot, false);
                stack.localPosition = Vector3.zero;

                // 0) Empujador 1 a posición de apilado: el cepillo queda justo encima de la pila
                float p1Stack = p * 0.5f + 0.002f;
                if (Mathf.Abs(p1Z - p1Stack) > 0.0001f) yield return Tween(p1Z, p1Stack, 0.5f, SetP1);

                // 1) Formación de la pila: cada fila entra por abajo y la pila sube una capa,
                //    hasta llegar al cepillo (altura máxima de la pila).
                for (int layer = 0; layer < F.Layers; layer++)
                {
                    int arrived = 0;
                    var row = new List<Transform>();
                    for (int i = 0; i < F.PerRow; i++)
                    {
                        var b = SpawnBox(F);
                        row.Add(b);
                        if (layer == 0 && i == 0) { tourProdStep = 0; tourFocus = b; tourFocusIsBox = true; }
                        runner.StartCoroutine(TravelBox(b, STOP_X - f * 0.5f - i * f, h, () => arrived++));
                        yield return new WaitForSeconds((f + 0.035f) / BELT_SPEED);
                    }
                    while (arrived < F.PerRow) yield return null;
                    foreach (var b in row) if (b != null) { b.SetParent(stack, true); inProcess.Remove(b.gameObject); }
                    if (layer == 0)
                    {
                        var fc = new GameObject("FocoRecorrido").transform;
                        fc.position = new Vector3(STOP_X - rowLen * 0.5f, C + h * 0.5f, 0);
                        fc.SetParent(stack, true);
                        tourFocus = fc; tourFocusIsBox = false; tourProdStep = 3;
                    }
                    if (layer < F.Layers - 1)
                    {
                        float y0 = stack.localPosition.y;
                        yield return Tween(y0, y0 + h, 0.3f, y => stack.localPosition = new Vector3(0, y, 0));
                    }
                    yield return new WaitForSeconds(0.15f);
                }
                // 2) Bajar la pila (con el empujador 1 y el cepillo encima) a la cota de la placa dorada
                tourProdStep = 4;
                yield return Tween(elevY, T, 0.7f, SetElev);
                stack.SetParent(null, true);

                // 3) EMPUJADOR 1 (con el cepillo encima de la pila) hacia la placa dorada
                tourProdStep = 5;
                yield return Tween(p1Z, p * 0.5f + 0.002f, 0.4f, SetP1);
                yield return Tween(p1Z, ZS + p * 0.5f, 1.1f, z =>
                {
                    SetP1(z);
                    var q = stack.position; q.z = z - p * 0.5f; stack.position = q;
                });
                stack.SetParent(goldPivot, true);
                yield return Tween(p1Z, p1Stack, 0.6f, SetP1);
                yield return Tween(elevY, C, 0.6f, SetElev);

                // 4) Giro excéntrico de 90° de la placa dorada: la pila se traslada hacia el film mientras gira
                tourProdStep = 6;
                yield return Tween(goldAng, -90f, 1.3f, SetGold);
                stack.SetParent(null, true);

                // 5) Crear el fardo (centrado en sus límites reales) y EMPUJADOR 2 hacia el film
                var bounds = ComputeBounds(stack);
                var packRoot = new GameObject("Fardo_" + F.Code).transform;
                packRoot.position = new Vector3(bounds.center.x, T + sh * 0.5f, bounds.center.z);
                inProcess.Add(packRoot.gameObject);
                stack.SetParent(packRoot, true);
                tourFocus = packRoot; tourFocusIsBox = false; tourProdStep = 7;
                inProcess.Remove(stackGo);
                float len = p;                 // largo del fardo en X tras el giro
                float depth = rowLen;          // ancho del fardo en Z tras el giro
                var shellMat = Mat.Transparent(new Color(0.9f, 0.95f, 1f, 0.28f));
                var shellGo = Build.Box("Film", packRoot, Vector3.zero, Vector3.one, shellMat, false);
                Build.NoShadows(shellGo);
                shellGo.SetActive(false);
                var shell = shellGo.transform;
                Vector3 loose = new Vector3(len + 0.012f, sh + 0.014f, depth + 0.014f);
                float pz = packRoot.position.z, py = packRoot.position.y;
                float rear0 = packRoot.position.x - len * 0.5f;

                yield return Tween(p2X, rear0 - 0.002f, 0.6f, SetP2);
                // Empuje a través del film. Si hay un fardo esperando sobre la placa gris, el nuevo lo empuja al túnel.
                float sealRear = FILM_X + 0.035f;
                Pack contact = waitPack;
                yield return Linear(p2X, sealRear, 0.32f, x =>
                {
                    SetP2(x);
                    float rear = x + 0.002f;
                    packRoot.position = new Vector3(rear + len * 0.5f, py, pz);
                    float front = rear + len;
                    bool crossing = front > FILM_X;
                    filmFeeding = crossing && rear < FILM_X;
                    if (crossing)
                    {
                        tourProdStep = 8;
                        filmSheet.SetActive(false);
                        shellGo.SetActive(true);
                        float covered = Mathf.Min(len, front - Mathf.Max(rear, FILM_X));
                        shell.localScale = new Vector3(covered + 0.006f, loose.y, loose.z);
                        shell.localPosition = new Vector3(front - covered * 0.5f + 0.003f - packRoot.position.x, 0, 0);
                    }
                    if (contact != null && contact.t != null)
                    {
                        float wRear = contact.t.position.x - contact.len * 0.5f;
                        if (front > wRear) contact.t.position += Vector3.right * (front - wRear);
                        if (contact == waitPack && contact.t.position.x + contact.len * 0.5f > BELT_X0 + 0.03f)
                        {
                            // Entregar el fardo en espera a la banda del túnel
                            inProcess.Remove(contact.t.gameObject);
                            packs.Add(contact);
                            if (tourPack == null) tourPack = contact.t;
                            StartCoroutine(TunnelRun(contact, waitLoose));
                            waitPack = null;
                        }
                    }
                });
                filmFeeding = false;
                // Corte y sellado (3 s)
                yield return Tween(sealY, T + 0.008f, 0.25f, SetSeal);
                shell.localScale = loose;
                shell.localPosition = Vector3.zero;
                for (float t = 0; t < 3f; t += Time.deltaTime)
                {
                    float k = 0.5f + 0.5f * Mathf.Sin(t * 9f);
                    Mat.SetColor(sealMat, Color.Lerp(new Color(0.95f, 0.35f, 0.1f), new Color(1f, 0.7f, 0.3f), k));
                    yield return null;
                }
                Mat.SetColor(sealMat, new Color(0.75f, 0.3f, 0.15f));
                yield return Tween(sealY, SEAL_REST, 0.3f, SetSeal);

                // El fardo sellado queda en espera sobre la placa gris, bajo la placa roja
                waitPack = new Pack { t = packRoot, len = len, h = sh, depth = depth, shell = shell, shellMat = shellMat };
                waitLoose = loose;
                tourProdStep = 9;

                // Retornos
                yield return Tween(goldAng, 0f, 0.9f, SetGold);
                yield return Tween(p2X, P2_REST, 0.8f, SetP2);
                filmSheet.SetActive(true);
            }
        }

        static Bounds ComputeBounds(Transform t)
        {
            var rs = t.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return new Bounds(t.position, Vector3.zero);
            var b = rs[0].bounds;
            for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
            return b;
        }

        IEnumerator TunnelRun(Pack pk, Vector3 loose)
        {
            Vector3 tight = new Vector3(pk.len + 0.002f, pk.h + 0.002f, pk.depth + 0.002f);
            while (pk.t != null && pk.t.position.x - pk.len * 0.5f < OUT_END)
            {
                pk.t.position += Vector3.right * TUNNEL_SPEED * Time.deltaTime;
                float s = Mathf.InverseLerp(TUN_IN + 0.1f, TUN_OUT - 0.3f, pk.t.position.x);
                pk.shell.localScale = Vector3.Lerp(loose, tight, s);
                Mat.SetColor(pk.shellMat, new Color(0.9f, 0.95f, 1f, Mathf.Lerp(0.28f, 0.42f, s)));
                yield return null;
            }
            packs.Remove(pk);
            if (tourPack == pk.t) tourPack = null;
            if (pk.t != null) Destroy(pk.t.gameObject);
            produced++;
        }

        // =====================================================================
        void Update()
        {
            UpdateCurtain(curtainIn, TUN_IN);
            UpdateCurtain(curtainOut, TUN_OUT);

            bool alarm = !Running && !homing && CheckReady().Count > 0;
            SetLamp(lampGreen, Running ? new Color(0.2f, 2.2f, 0.3f) : Color.black);
            SetLamp(lampAmber, (!Running && !alarm) ? new Color(2f, 1.4f, 0.1f) : Color.black);
            SetLamp(lampRed, (alarm && Mathf.Repeat(Time.time, 1f) < 0.5f) ? new Color(2.5f, 0.15f, 0.1f) : Color.black);

            if (hmiText != null && Time.frameCount % 10 == 0)
                hmiText.text = string.Format("F 700  ·  {0}\nReceta: {1}\nFardos: {2}\n[E] Abrir panel",
                    Running ? "EN MARCHA" : (homing ? "PARANDO" : "DETENIDA"), recipe.Name, produced);
        }

        static void SetLamp(Material m, Color emi)
        {
            if (m != null && m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", emi);
        }

        void UpdateCurtain(List<Transform> strips, float cx)
        {
            bool any = false;
            foreach (var pk in packs)
            {
                if (pk.t == null) continue;
                float px = pk.t.position.x;
                if (px + pk.len * 0.5f > cx - 0.03f && px - pk.len * 0.5f < cx + 0.03f) { any = true; break; }
            }
            float target = any ? 62f : 0f;
            for (int i = 0; i < strips.Count; i++)
            {
                var s = strips[i];
                float cur = s.localEulerAngles.z;
                if (cur > 180f) cur -= 360f;
                float wobble = any ? Mathf.Sin(Time.time * 7f + i) * 4f : 0f;
                s.localRotation = Quaternion.Euler(0, 0, Mathf.Lerp(cur, target + wobble, Time.deltaTime * 6f));
            }
        }
    }

    // Gira varios transforms a la vez (rodillos).
    public class MultiSpinner : MonoBehaviour
    {
        public List<Transform> items;
        public float degPerSec;
        public Func<bool> active;
        void Update()
        {
            if (active == null || !active() || items == null) return;
            foreach (var t in items) t.Rotate(Vector3.up, degPerSec * Time.deltaTime, Space.Self);
        }
    }
}

// ===== MachineUI.cs =====
// HUD del operador y panel táctil (HMI) dibujados con IMGUI (no requiere paquetes).

namespace F700
{
    public partial class Machine
    {
        public bool showHelp = true;
        public bool showChecklist = true;
        public bool MenuOpen = true;      // pantalla de inicio
        public bool guided = true;        // jugar con instrucciones
        bool menuInstructions;
        float startTime;
        float completedTime = -1f;
        GUIStyle sBig, sMenuTitle;

        const string InstructionsText =
            "<b>OBJETIVO</b>\n" +
            "Cambiar la máquina de Acetaminofén a Ulgarin o Letisan y dejarla produciendo.\n\n" +
            "<b>CONTROLES</b>\n" +
            "W A S D: caminar  ·  Ratón: mirar  ·  Shift: correr  ·  Clic derecho: zoom\n" +
            "E: usar (palancas, perillas, tornillos, placas, puertas y HMI)\n" +
            "Rueda del ratón o R / F: ajustar el elemento apuntado\n" +
            "Esc: soltar el cursor / cerrar el HMI  ·  V: recorrido de los estuches\n" +
            "Lectura <color=#5BE36B>verde</color> = medida correcta  ·  <color=#FFC53D>ámbar</color> = fuera de medida\n\n" +
            "<b>PASOS DEL CAMBIO DE FORMATO</b>\n" +
            "1. HMI (consola delante de los rodillitos): PARAR y elegir el producto.\n" +
            "2. Abrir una puerta de protección (frontal o trasera).\n" +
            "3. Guías: aflojar las 2 palancas, ajustar el ancho y apretar.\n" +
            "4. Rodillitos: aflojar la palanca, ajustar la altura y apretar.\n" +
            "5. Estuches por fila: girar la perilla del tope (Acetaminofén 6 · Ulgarin 5 · Letisan 4).\n" +
            "6. Cepillo: aflojar la perilla negra, ponerlo a la altura de la pila y apretar.\n" +
            "7. Placa roja: aflojar el tornillo Allen, dejarla 6 mm sobre la pila y apretar.\n" +
            "8. Rodillo antes de la enfardadora: aflojar la perilla, ajustar la altura y apretar.\n" +
            "9. Placas de los empujadores 1 y 2: aflojar su tornillo, llevar la placa al carro,\n" +
            "    montar la del producto nuevo y apretar el tornillo.\n" +
            "10. Cerrar las puertas y pulsar ARRANCAR en el HMI.";

        void StartGame(bool withInstructions)
        {
            guided = withInstructions;
            showChecklist = withInstructions;
            showHelp = withInstructions;
            MenuOpen = false;
            menuInstructions = false;
            startTime = Time.time;
            completedTime = -1f;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            Toast(withInstructions ? "Modo guiado: siga la lista de pasos (izquierda). El HMI está delante de los rodillitos."
                                   : "Modo sin instrucciones: realice el cambio de formato por su cuenta. ¡Suerte!");
        }

        void DrawMenu(float W, float H)
        {
            GUI.DrawTexture(new Rect(0, 0, W, H), Tex(new Color(0.03f, 0.05f, 0.09f, 0.93f)));
            float w = Mathf.Min(980f, W - 40f);
            float x = (W - w) / 2;
            GUI.Label(new Rect(x, 40, w, 110), "Cambio de Formato Fase 2 TPM\n<size=22>MultiPack · Fardellatrice F 700</size>", sMenuTitle);
            if (menuInstructions)
            {
                GUI.Box(new Rect(x, 160, w, H - 270), InstructionsText, sBig);
                if (GUI.Button(new Rect(x + w / 2 - 150, H - 96, 300, 60), "VOLVER", sBtnGray)) menuInstructions = false;
                return;
            }
            float bw = 460, by = 200;
            if (GUI.Button(new Rect(W / 2 - bw / 2, by, bw, 80), "JUGAR CON INSTRUCCIONES\n<size=15>Lista de pasos, ayuda y siguiente paso en pantalla</size>", sBtnGreen)) StartGame(true);
            if (GUI.Button(new Rect(W / 2 - bw / 2, by + 100, bw, 80), "JUGAR SIN INSTRUCCIONES\n<size=15>Solo la máquina y el HMI · se mide el tiempo</size>", sBtnRed)) StartGame(false);
            if (GUI.Button(new Rect(W / 2 - bw / 2, by + 200, bw, 64), "VER RECORRIDO DE LOS ESTUCHES", sBtnBlue)) { StartGame(true); StartTour(true); }
            if (GUI.Button(new Rect(W / 2 - bw / 2, by + 280, bw, 64), "VER INSTRUCCIONES", sBtnGray)) menuInstructions = true;
            GUI.Label(new Rect(x, by + 365, w, 60),
                "Productos: Acetaminofén (90x50x18 mm) · Ulgarin (110x62x24 mm) · Letisan (125x70x30 mm)\nLa máquina comienza ajustada para Acetaminofén.", sSmallCenter);
        }

        GUIStyle sSmallCenter, sBtnBlue, sStage;

        GUIStyle sBox, sText, sSmall, sTitle, sHeader, sPrompt, sToast, sBtnProd, sBtnProdSel, sBtnGreen, sBtnRed, sBtnGray, sCell, sCellHead, sCross;
        Texture2D tWhite;
        bool stylesReady;

        static readonly Dictionary<Color, Texture2D> texCache = new Dictionary<Color, Texture2D>();
        static Texture2D Tex(Color c)
        {
            Texture2D t;
            if (texCache.TryGetValue(c, out t) && t != null) return t;
            t = new Texture2D(1, 1);
            t.SetPixel(0, 0, c); t.Apply();
            texCache[c] = t;
            return t;
        }

        GUIStyle Style(GUIStyle baseStyle, int size, Color text, Color? bg = null, TextAnchor anchor = TextAnchor.UpperLeft, bool bold = false)
        {
            var s = new GUIStyle(baseStyle);
            s.fontSize = size;
            s.normal.textColor = text;
            s.hover.textColor = text;
            s.active.textColor = text;
            s.alignment = anchor;
            s.richText = true;
            s.wordWrap = true;
            if (bold) s.fontStyle = FontStyle.Bold;
            if (bg.HasValue)
            {
                var tx = Tex(bg.Value);
                s.normal.background = tx;
                s.hover.background = Tex(Color.Lerp(bg.Value, Color.white, 0.12f));
                s.active.background = Tex(Color.Lerp(bg.Value, Color.black, 0.2f));
            }
            s.padding = new RectOffset(10, 10, 6, 6);
            return s;
        }

        void InitStyles()
        {
            if (stylesReady) return;
            stylesReady = true;
            tWhite = Tex(Color.white);
            sBox = Style(GUI.skin.box, 14, Color.white, new Color(0.05f, 0.07f, 0.1f, 0.78f));
            sText = Style(GUI.skin.label, 15, Color.white);
            sSmall = Style(GUI.skin.label, 13, new Color(0.85f, 0.9f, 0.95f));
            sTitle = Style(GUI.skin.label, 17, new Color(0.55f, 0.85f, 1f), null, TextAnchor.UpperLeft, true);
            sHeader = Style(GUI.skin.label, 20, Color.white, new Color(0.04f, 0.33f, 0.58f), TextAnchor.MiddleLeft, true);
            sPrompt = Style(GUI.skin.box, 16, Color.white, new Color(0.02f, 0.04f, 0.08f, 0.82f), TextAnchor.MiddleCenter);
            sToast = Style(GUI.skin.box, 16, new Color(1f, 0.95f, 0.6f), new Color(0.12f, 0.1f, 0.02f, 0.85f), TextAnchor.MiddleCenter);
            sBtnProd = Style(GUI.skin.button, 15, Color.white, new Color(0.16f, 0.22f, 0.31f), TextAnchor.MiddleLeft);
            sBtnProdSel = Style(GUI.skin.button, 15, Color.white, new Color(0.08f, 0.42f, 0.62f), TextAnchor.MiddleLeft);
            sBtnGreen = Style(GUI.skin.button, 22, Color.white, new Color(0.1f, 0.55f, 0.2f), TextAnchor.MiddleCenter, true);
            sBtnRed = Style(GUI.skin.button, 22, Color.white, new Color(0.7f, 0.12f, 0.1f), TextAnchor.MiddleCenter, true);
            sBtnGray = Style(GUI.skin.button, 18, Color.white, new Color(0.35f, 0.38f, 0.42f), TextAnchor.MiddleCenter, true);
            sCell = Style(GUI.skin.label, 14, Color.white, new Color(0.12f, 0.16f, 0.22f), TextAnchor.MiddleLeft);
            sCellHead = Style(GUI.skin.label, 13, new Color(0.7f, 0.85f, 1f), new Color(0.08f, 0.11f, 0.16f), TextAnchor.MiddleLeft, true);
            sCross = Style(GUI.skin.label, 22, Color.white, null, TextAnchor.MiddleCenter, true);
            sCross.padding = new RectOffset(0, 0, 0, 0);
            sBig = Style(GUI.skin.box, 17, Color.white, new Color(0.08f, 0.11f, 0.17f, 0.95f));
            sBig.padding = new RectOffset(24, 24, 18, 18);
            sMenuTitle = Style(GUI.skin.label, 36, Color.white, null, TextAnchor.MiddleCenter, true);
            sBtnBlue = Style(GUI.skin.button, 20, Color.white, new Color(0.1f, 0.35f, 0.65f), TextAnchor.MiddleCenter, true);
            sStage = Style(GUI.skin.box, 22, Color.white, new Color(0.03f, 0.2f, 0.4f, 0.88f), TextAnchor.MiddleCenter, true);
            sSmallCenter = Style(GUI.skin.label, 15, new Color(0.75f, 0.82f, 0.9f), null, TextAnchor.MiddleCenter);
        }

        void OnGUI()
        {
            InitStyles();
            float scale = Mathf.Clamp(Screen.height / 900f, 0.6f, 2f);
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(scale, scale, 1));
            float W = Screen.width / scale, H = Screen.height / scale;

            if (MenuOpen) { DrawMenu(W, H); return; }
            if (HmiOpen) { DrawHMI(W, H); return; }
            if (TourOn) { DrawTour(W, H); return; }

            // Mira
            GUI.Label(new Rect(W / 2 - 20, H / 2 - 20, 40, 40), hoverPrompt != null ? "<color=#7CFFB0>+</color>" : "+", sCross);

            // Indicación del objeto apuntado
            if (!string.IsNullOrEmpty(hoverPrompt))
            {
                float pw = 760;
                float ph = 28 + 22 * hoverPrompt.Split('\n').Length;
                GUI.Box(new Rect(W / 2 - pw / 2, H - ph - 40, pw, ph), hoverPrompt, sPrompt);
            }

            // Mensaje temporal
            if (!string.IsNullOrEmpty(toastMsg) && Time.time < toastUntil)
                GUI.Box(new Rect(W / 2 - 380, 18, 760, 44), toastMsg, sToast);

            // Estado (arriba a la derecha)
            string st = Running ? "<color=#5BE36B>EN MARCHA</color>" : (homing ? "<color=#FFC53D>PARANDO</color>" : "<color=#FFC53D>DETENIDA</color>");
            GUI.Box(new Rect(W - 330, 18, 312, 92),
                string.Format("<b>F 700</b>  ·  {0}\nReceta HMI: <b>{1}</b>\nPlacas: E1 {2} · E2 {3}\nFardos producidos: {4}",
                    st, recipe.Name, mount1.plate != null ? mount1.plate.Code : "—", mount2.plate != null ? mount2.plate.Code : "—", produced), sBox);

            if (guided)
            {
                if (showChecklist) DrawChecklist(W);
                if (showHelp) DrawHelp(H);
                else GUI.Label(new Rect(18, H - 34, 420, 26), "H = ayuda   ·   TAB = lista de cambio de formato", sSmall);
            }
            else
            {
                if (showHelp) DrawHelp(H);
                else GUI.Label(new Rect(18, H - 34, 420, 26), "H = controles", sSmall);
            }
            // Cronómetro / resultado
            float tNow = completedTime >= 0f ? completedTime : Time.time - startTime;
            string clock = string.Format("{0:00}:{1:00}", Mathf.FloorToInt(tNow / 60f), Mathf.FloorToInt(tNow % 60f));
            GUI.Box(new Rect(W - 330, 116, 312, 34), (completedTime >= 0f ? "<color=#5BE36B>Cambio completado en </color>" : "Tiempo: ") + "<b>" + clock + "</b>", sBox);

            if (Cursor.lockState != CursorLockMode.Locked)
                GUI.Box(new Rect(W / 2 - 200, H / 2 + 30, 400, 40), "Haga clic para controlar la vista", sToast);
        }

        static string Mark(bool ok) { return ok ? "<color=#5BE36B>[OK]</color>" : "<color=#FF6B5B>[  ]</color>"; }

        struct Step { public bool ok; public string text; public string hint; }

        Step AdjStep(Adjustable a, string what, string hint)
        {
            bool ok = a.InTol && a.AllFastened;
            string extra = a.AllFastened ? "" : "  <color=#FFC53D>(" + what + " floja/o)</color>";
            return new Step { ok = ok, text = string.Format("{0}: {1} / <b>{2}</b>{3}", a.label, a.ValueText(a.value), a.ValueText(a.target()), extra), hint = hint };
        }

        Step PlateStep(PlateMount m, string code)
        {
            string extra = "";
            if (m.plate == null) extra = "  <color=#FFC53D>(sin placa)</color>";
            else if (m.plate.fmt != recipe) extra = "  <color=#FFC53D>(montada: " + m.plate.Code + ")</color>";
            else if (!m.plate.screw.tight) extra = "  <color=#FFC53D>(tornillo flojo)</color>";
            return new Step
            {
                ok = PlateOk(m),
                text = "Placa del " + m.Name.ToLower() + ": <b>" + code + "</b> con su tornillo Allen apretado" + extra,
                hint = "Placa del " + m.Name.ToLower() + ": afloje su tornillo Allen (E), lleve la placa al carro (E sobre la placa), tome " + code + " del carro (E) y apriete el tornillo."
            };
        }

        List<Step> BuildSteps()
        {
            var st = new List<Step>();
            bool allOk = CheckReady().Count == 0;
            st.Add(new Step { ok = !Busy, text = "Máquina detenida (HMI → PARAR)", hint = "Vaya a la consola HMI (delante de los rodillitos), pulse E y luego PARAR." });
            st.Add(new Step { ok = recipe != ProductFormat.All[0] || Running, text = "Producto elegido en el HMI: <b>" + recipe.Name + "</b>", hint = "En el HMI elija Ulgarin o Letisan." });
            st.Add(new Step { ok = AnyDoorOpen || allOk, text = "Abrir una puerta de protección (frontal: " + (door.open ? "abierta" : "cerrada") + " · trasera: " + (doorBack.open ? "abierta" : "cerrada") + ")", hint = "Abra la puerta frontal o la trasera: apunte al vidrio y pulse E." });
            st.Add(AdjStep(guides, "palancas", "Guías: afloje las 2 palancas verdes (E), ajuste con la rueda del ratón y apriete las palancas."));
            st.Add(AdjStep(rollers, "palanca", "Rodillitos: afloje la palanca A-1 (E), ajuste la altura con la rueda del ratón y apriete."));
            st.Add(AdjStep(counter, "perilla", "Estuches por fila: apunte a la perilla del tope y gírela con la rueda del ratón."));
            st.Add(AdjStep(brush, "perilla", "Cepillo: afloje la perilla negra (E), póngalo a la altura de la pila y apriete la perilla."));
            st.Add(AdjStep(redPlate, "tornillo Allen", "Placa roja: afloje el tornillo Allen (E), súbala o bájela a mano (rueda del ratón) a 6 mm sobre la pila y apriete."));
            st.Add(AdjStep(filmRoll, "perilla", "Rodillo antes de la enfardadora: afloje la perilla (E), ajuste la altura y apriete."));
            st.Add(PlateStep(mount1, recipe.Plate1));
            st.Add(PlateStep(mount2, recipe.Plate2));
            st.Add(new Step { ok = !AnyDoorOpen && !DoorsBusy, text = "Cerrar las 2 puertas de protección", hint = "Cierre las puertas abiertas (E sobre el vidrio)." });
            st.Add(new Step { ok = Running, text = "Arrancar desde el HMI", hint = "En el HMI pulse ARRANCAR. Si no arranca, revise las condiciones que muestra el panel." });
            return st;
        }

        void DrawChecklist(float W)
        {
            var steps = BuildSteps();
            var lines = new List<string>();
            lines.Add("<b>CAMBIO DE FORMATO  →  " + recipe.Name.ToUpper() + "</b>  (estuche " + recipe.Dims + ")");
            string next = null;
            for (int i = 0; i < steps.Count; i++)
            {
                lines.Add(Mark(steps[i].ok) + " " + (i + 1) + ". " + steps[i].text);
                if (next == null && !steps[i].ok) next = steps[i].hint;
            }
            string txt = string.Join("\n", lines.ToArray());
            float hgt = 26 + 21 * lines.Count;
            GUI.Box(new Rect(18, 18, 640, hgt), txt, sBox);
            if (next != null && !Running)
                GUI.Box(new Rect(18, 18 + hgt + 8, 640, 52), "<color=#7CFFB0><b>► SIGUIENTE:</b></color> " + next, sBox);
        }

        void DrawHelp(float H)
        {
            string txt =
                "<b>CONTROLES</b>\n" +
                "W A S D / flechas: caminar   ·   Shift: correr\n" +
                "Ratón: mirar   ·   Clic derecho: zoom\n" +
                "E: usar (palancas, perillas, tornillos, placas, puertas, HMI)\n" +
                "Rueda del ratón o R / F: ajustar el elemento apuntado\n" +
                (guided ? "TAB: lista de cambio de formato   ·   " : "") + "H: ocultar ayuda\n" +
                "Esc: liberar el cursor / cerrar el HMI\n" +
                "V: recorrido de los estuches (máquina en marcha)";
            GUI.Box(new Rect(18, H - 212, 470, 194), txt, sBox);
        }

        // ---------------------------------------------------------------------
        void DrawHMI(float W, float H)
        {
            float w = 1040, h = 700;
            var R = new Rect((W - w) / 2, (H - h) / 2, w, h);
            GUI.color = Color.white;
            GUI.DrawTexture(new Rect(0, 0, W, H), Tex(new Color(0, 0, 0, 0.45f)));
            GUI.DrawTexture(new Rect(R.x - 14, R.y - 14, R.width + 28, R.height + 28), Tex(new Color(0.8f, 0.82f, 0.85f)));
            GUI.DrawTexture(R, Tex(new Color(0.09f, 0.12f, 0.17f)));

            string state = Running ? "<color=#7CFF8A>● EN MARCHA</color>" : (homing ? "<color=#FFD25A>● PARANDO</color>" : "<color=#FFD25A>● DETENIDA</color>");
            GUI.Label(new Rect(R.x, R.y, R.width, 46), "  MultiPack · Fardellatrice F 700  —  Panel de operador        " + state, sHeader);

            // ---- Selección de producto ----
            float lx = R.x + 16, ly = R.y + 60;
            GUI.Label(new Rect(lx, ly, 470, 26), "SELECCIÓN DE PRODUCTO (según tamaño del estuche)", sTitle);
            ly += 32;
            foreach (var F in ProductFormat.All)
            {
                bool sel = F == recipe;
                var br = new Rect(lx, ly, 470, 104);
                string txt = string.Format("<size=20><b>{0}</b></size>   {1}\nEstuche (L x A x H): <b>{2}</b>\nFardo: {3} x {4} capas = {5} estuches   ·   Placas {6} / {7}",
                    F.Name, sel ? "<color=#9CFFB0>◄ RECETA ACTIVA</color>" : "", F.Dims, F.PerRow, F.Layers, F.Units, F.Plate1, F.Plate2);
                if (GUI.Button(br, txt, sel ? sBtnProdSel : sBtnProd)) SelectRecipe(F);
                GUI.DrawTexture(new Rect(br.x, br.y, 8, br.height), Tex(F.Color));
                // Silueta del estuche a escala
                float sc = 0.55f;
                var boxR = new Rect(br.xMax - 14 - F.P * sc, br.y + br.height / 2 - F.F * sc / 2, F.P * sc, F.F * sc);
                GUI.DrawTexture(boxR, Tex(new Color(0.95f, 0.95f, 0.95f)));
                GUI.DrawTexture(new Rect(boxR.x, boxR.y, boxR.width * 0.3f, boxR.height), Tex(F.Color));
                ly += 114;
            }

            // ---- Parámetros ----
            float rx = R.x + 508, ry = R.y + 60, rw = 516;
            GUI.Label(new Rect(rx, ry, rw, 26), "PARÁMETROS DE FORMATO  —  receta " + recipe.Name, sTitle);
            ry += 32;
            float[] cw = { 232, 96, 96, 92 };
            string[] heads = { "Parámetro", "Receta", "Actual", "Estado" };
            float cx = rx;
            for (int i = 0; i < 4; i++) { GUI.Label(new Rect(cx, ry, cw[i] - 2, 26), heads[i], sCellHead); cx += cw[i]; }
            ry += 28;
            foreach (var a in AllAdjustables)
            {
                string est = !a.InTol ? "<color=#FF7B6B>FUERA</color>" : (a.AllFastened ? "<color=#7CFF8A>OK</color>" : "<color=#FFD25A>SIN FIJAR</color>");
                Row(rx, ry, cw, a.label.Split('(')[0].Trim(), a.ValueText(a.target()), a.ValueText(a.value), est);
                ry += 27;
            }
            foreach (var m in new[] { mount1, mount2 })
            {
                string want = m.index == 1 ? recipe.Plate1 : recipe.Plate2;
                string est = m.plate == null ? "<color=#FF7B6B>FALTA</color>" :
                    (m.plate.fmt != recipe ? "<color=#FF7B6B>INCORRECTA</color>" : (m.plate.screw.tight ? "<color=#7CFF8A>OK</color>" : "<color=#FFD25A>SIN FIJAR</color>"));
                Row(rx, ry, cw, "Placa " + m.Name.ToLower(), want, m.plate != null ? m.plate.Code : "—", est);
                ry += 27;
            }
            Row(rx, ry, cw, "Puerta frontal", "cerrada", door.open ? "abierta" : "cerrada",
                door.open ? "<color=#FFD25A>ABIERTA</color>" : "<color=#7CFF8A>OK</color>"); ry += 27;
            Row(rx, ry, cw, "Puerta trasera", "cerrada", doorBack.open ? "abierta" : "cerrada",
                doorBack.open ? "<color=#FFD25A>ABIERTA</color>" : "<color=#7CFF8A>OK</color>"); ry += 32;

            // ---- Alarmas / condiciones ----
            GUI.Label(new Rect(rx, ry, rw, 24), "CONDICIONES DE ARRANQUE", sTitle);
            ry += 26;
            var alarms = Busy ? new List<string>() : CheckReady();
            string alTxt;
            if (Running) alTxt = "<color=#7CFF8A>Producción en curso: " + recipe.Name + " (" + recipe.Units + " estuches por fardo)</color>";
            else if (alarms.Count == 0) alTxt = "<color=#7CFF8A>Todas las condiciones cumplidas. Puede ARRANCAR.</color>";
            else
            {
                var shown = alarms.Count > 4 ? alarms.GetRange(0, 4) : alarms;
                alTxt = "<color=#FF8A7A>• " + string.Join("\n• ", shown.ToArray()) + "</color>" + (alarms.Count > 4 ? "\n  ... (" + (alarms.Count - 4) + " más)" : "");
            }
            GUI.Box(new Rect(rx, ry, Mathf.Min(rw, R.xMax - rx - 16), Mathf.Max(60f, R.yMax - 90 - ry)), alTxt, sBox);

            // ---- Botonera ----
            float by = R.yMax - 76;
            if (GUI.Button(new Rect(R.x + 16, by, 230, 60), "► ARRANCAR", sBtnGreen)) StartMachine();
            if (GUI.Button(new Rect(R.x + 258, by, 230, 60), "■ PARAR", sBtnRed)) StopMachine();
            GUI.Label(new Rect(R.x + 508, by, 300, 60), "Fardos producidos: <b>" + produced + "</b>\nVelocidad nominal: 8 fardos/min", sText);
            if (GUI.Button(new Rect(R.xMax - 196, by, 180, 60), "CERRAR (Esc)", sBtnGray)) CloseHMI();

            if (!string.IsNullOrEmpty(toastMsg) && Time.time < toastUntil)
                GUI.Box(new Rect(W / 2 - 380, R.y - 64, 760, 44), toastMsg, sToast);
        }

        void Row(float x, float y, float[] cw, string a, string b, string c, string d)
        {
            string[] v = { a, b, c, d };
            for (int i = 0; i < 4; i++) { GUI.Label(new Rect(x, y, cw[i] - 2, 26), v[i], sCell); x += cw[i]; }
        }
    }
}

// ===== MachineTour.cs =====
// Modo "Recorrido de los estuches": cámara que sigue a los estuches por todo el proceso.

namespace F700
{
    public partial class Machine
    {
        public bool TourOn;
        [HideInInspector] public Camera playerCam;
        Camera tourCam;
        Transform tourFocus, tourPack;
        bool tourFocusIsBox, tourInit, tourFromMenu;
        int tourProdStep, tourStartFrame;
        float tYaw = 160f, tPitch = 28f, tDist = 1.0f;
        Vector3 tLook;

        static readonly string[] TourSteps =
        {
            "Entrada por la cinta, entre las guías",
            "Paso por debajo de los rodillitos",
            "La fila llega al tope (contador de estuches por fila)",
            "Apilado: cada fila entra por abajo y la pila sube hasta el cepillo",
            "El elevador baja la pila (el cepillo la sujeta por arriba)",
            "Empujador 1: pasa la pila a la placa dorada",
            "Placa dorada: giro de 90° sobre su eje excéntrico (traslada la pila)",
            "Empujador 2: lleva el fardo por debajo del rodillo",
            "Enfardadora: el fardo atraviesa el film; corte y sellado (3 s)",
            "Espera bajo la placa roja hasta que el siguiente fardo lo empuje",
            "Túnel de termoencogido: el film se retrae sobre el fardo",
            "Salida: fardo terminado",
        };

        int TourStepNow
        {
            get
            {
                if (tourPack != null)
                {
                    float x = tourPack.position.x;
                    return x < TUN_OUT ? 10 : 11;
                }
                if (tourFocus != null && tourFocusIsBox)
                {
                    float x = tourFocus.position.x;
                    return x < ROLL_X0 ? 0 : (x < ROLL_X1 ? 1 : 2);
                }
                return tourProdStep;
            }
        }

        public void StartTour(bool fromMenu)
        {
            if (!Running)
            {
                if (Busy || CheckReady().Count > 0)
                {
                    Toast("Para ver el recorrido la máquina debe estar en marcha: termine el cambio de formato y arránquela desde el HMI.");
                    return;
                }
                StartMachine();
            }
            if (tourCam == null)
            {
                var go = new GameObject("CamaraRecorrido");
                go.transform.SetParent(transform, false);
                tourCam = go.AddComponent<Camera>();
                tourCam.nearClipPlane = 0.01f;
                tourCam.fieldOfView = 55f;
                tourCam.clearFlags = CameraClearFlags.SolidColor;
                tourCam.backgroundColor = new Color(0.85f, 0.88f, 0.9f);
            }
            tourFromMenu = fromMenu;
            tourStartFrame = Time.frameCount;
            TourOn = true;
            tourInit = false;
            tourCam.enabled = true;
            if (playerCam != null) playerCam.enabled = false;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        public void StopTour()
        {
            TourOn = false;
            if (tourCam != null) tourCam.enabled = false;
            if (playerCam != null) playerCam.enabled = true;
            if (tourFromMenu)
            {
                startTime = Time.time;
                Toast("Fin del recorrido. La máquina sigue en marcha: para el cambio de formato, PARAR en el HMI.");
            }
        }

        void LateUpdate()
        {
            if (!TourOn || tourCam == null) return;
            if (Time.frameCount != tourStartFrame && (SimInput.Down(SimKey.Tour) || SimInput.Down(SimKey.Escape))) { StopTour(); return; }
            var md = SimInput.MouseDelta;
            tYaw += md.x;
            tPitch = Mathf.Clamp(tPitch - md.y, 5f, 80f);
            tDist = Mathf.Clamp(tDist - SimInput.Scroll * 0.12f, 0.35f, 3f);

            Transform f = tourPack != null ? tourPack : tourFocus;
            Vector3 target = f != null ? f.position : (tourInit ? tLook : new Vector3(-1.5f, C, 0));
            if (!tourInit) { tLook = target; tourInit = true; }
            else tLook = Vector3.Lerp(tLook, target, 1f - Mathf.Exp(-3.5f * Time.deltaTime));
            var rot = Quaternion.Euler(tPitch, tYaw, 0);
            tourCam.transform.rotation = rot;
            tourCam.transform.position = tLook - rot * Vector3.forward * tDist;
        }

        void DrawTour(float W, float H)
        {
            int cur = TourStepNow;
            GUI.Box(new Rect(W / 2 - 430, 18, 860, 70),
                "<size=15>RECORRIDO DE LOS ESTUCHES · " + recipe.Name.ToUpper() + "</size>\n" + (cur + 1) + ". " + TourSteps[cur], sStage);
            var lines = new System.Text.StringBuilder("<b>ETAPAS DEL PROCESO</b>\n");
            for (int i = 0; i < TourSteps.Length; i++)
            {
                string t = (i + 1) + ". " + TourSteps[i];
                lines.Append(i == cur ? "<color=#7CFFB0><b>► " + t + "</b></color>" : (i < cur ? "<color=#9AA7B5>" + t + "</color>" : t));
                if (i < TourSteps.Length - 1) lines.Append('\n');
            }
            GUI.Box(new Rect(18, 110, 560, 34 + 21 * TourSteps.Length), lines.ToString(), sBox);
            GUI.Box(new Rect(W / 2 - 380, H - 62, 760, 42), "Ratón: girar la vista  ·  Rueda: acercar / alejar  ·  V o Esc: volver al operador", sBox);
            if (!string.IsNullOrEmpty(toastMsg) && Time.time < toastUntil)
                GUI.Box(new Rect(W / 2 - 380, 96, 760, 44), toastMsg, sToast);
        }
    }
}

// ===== PlayerFPS.cs =====
// Controlador en primera persona del operador.

namespace F700
{
    [RequireComponent(typeof(CharacterController))]
    public class PlayerFPS : MonoBehaviour
    {
        public Machine machine;
        public float walkSpeed = 1.6f, runSpeed = 3.2f, reach = 3.0f;

        CharacterController cc;
        Camera cam;
        float yaw = 180f, pitch = 12f, vy;
        float baseFov = 65f;
        Transform marker;

        void Awake()
        {
            cc = GetComponent<CharacterController>();
            cc.height = 1.75f; cc.radius = 0.25f; cc.center = new Vector3(0, 0.875f, 0);
            cc.stepOffset = 0.2f; cc.skinWidth = 0.02f;
            var camGo = new GameObject("CamaraOperador");
            camGo.tag = "MainCamera";
            camGo.transform.SetParent(transform, false);
            camGo.transform.localPosition = new Vector3(0, 1.62f, 0);
            cam = camGo.AddComponent<Camera>();
            cam.nearClipPlane = 0.01f;
            cam.fieldOfView = baseFov;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.85f, 0.88f, 0.9f);
            camGo.AddComponent<AudioListener>();
            // Marcador de selección (esfera amarilla translúcida)
            var m = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(m.GetComponent<Collider>());
            m.name = "MarcadorSeleccion";
            var r = m.GetComponent<Renderer>();
            r.sharedMaterial = Mat.Transparent(new Color(1f, 0.85f, 0.1f, 0.22f), 0.2f);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            marker = m.transform;
            marker.gameObject.SetActive(false);
        }

        // Busca un elemento interactivo: primero rayo exacto, luego un "rayo grueso" para que sea fácil apuntar.
        Interactable FindTarget(out Vector3 point)
        {
            point = Vector3.zero;
            var ray = new Ray(cam.transform.position, cam.transform.forward);
            RaycastHit hit;
            if (Physics.Raycast(ray, out hit, reach, ~0, QueryTriggerInteraction.Collide))
            {
                var it = hit.collider.GetComponentInParent<Interactable>();
                if (it != null) { point = hit.point; return it; }
            }
            foreach (float rad in new[] { 0.04f, 0.08f })
            {
                var hits = Physics.SphereCastAll(ray, rad, reach, ~0, QueryTriggerInteraction.Collide);
                Interactable best = null; float bestD = float.MaxValue;
                foreach (var h in hits)
                {
                    var it = h.collider.GetComponentInParent<Interactable>();
                    if (it == null || h.distance <= 0f) continue;
                    if (h.distance < bestD) { bestD = h.distance; best = it; point = h.point; }
                }
                if (best != null) return best;
            }
            return null;
        }

        void Start()
        {
            machine.playerCam = cam;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        void Update()
        {
            if (machine.TourOn)
            {
                machine.hoverPrompt = null;
                if (marker != null) marker.gameObject.SetActive(false);
                return;
            }
            if (machine.MenuOpen)
            {
                machine.hoverPrompt = null;
                if (marker != null) marker.gameObject.SetActive(false);
                if (Cursor.lockState != CursorLockMode.None) { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
                return;
            }
            if (machine.HmiOpen)
            {
                machine.hoverPrompt = null;
                if (marker != null) marker.gameObject.SetActive(false);
                if (SimInput.Down(SimKey.Escape)) machine.CloseHMI();
                return;
            }

            if (SimInput.Down(SimKey.Tour)) { machine.StartTour(false); return; }
            if (SimInput.Down(SimKey.Help)) machine.showHelp = !machine.showHelp;
            if (SimInput.Down(SimKey.Checklist) && machine.guided) machine.showChecklist = !machine.showChecklist;

            bool locked = Cursor.lockState == CursorLockMode.Locked;
            if (!locked && SimInput.LeftClick) { Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; return; }
            if (locked && SimInput.Down(SimKey.Escape)) { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }

            // Mirar
            if (locked)
            {
                Vector2 d = SimInput.MouseDelta;
                float zoomK = cam.fieldOfView / baseFov;
                yaw += d.x * zoomK;
                pitch = Mathf.Clamp(pitch - d.y * zoomK, -85f, 85f);
            }
            transform.rotation = Quaternion.Euler(0, yaw, 0);
            cam.transform.localRotation = Quaternion.Euler(pitch, 0, 0);
            cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, SimInput.RightHeld ? 28f : baseFov, Time.deltaTime * 10f);

            // Caminar
            Vector3 input = Vector3.zero;
            if (SimInput.Held(SimKey.Forward)) input.z += 1;
            if (SimInput.Held(SimKey.Back)) input.z -= 1;
            if (SimInput.Held(SimKey.Right)) input.x += 1;
            if (SimInput.Held(SimKey.Left)) input.x -= 1;
            input = Vector3.ClampMagnitude(input, 1f);
            float speed = SimInput.Held(SimKey.Run) ? runSpeed : walkSpeed;
            Vector3 move = transform.TransformDirection(input) * speed;
            if (cc.isGrounded && vy < 0) vy = -1f;
            vy += Physics.gravity.y * Time.deltaTime;
            move.y = vy;
            cc.Move(move * Time.deltaTime);

            // Apuntar e interactuar
            Vector3 hp;
            Interactable hover = FindTarget(out hp);
            machine.hoverPrompt = hover != null ? hover.Prompt : null;
            if (hover == null) { marker.gameObject.SetActive(false); return; }
            var sc0 = hover.GetComponent<SphereCollider>();
            marker.gameObject.SetActive(true);
            if (sc0 != null && sc0.isTrigger)
            {
                marker.position = hover.transform.TransformPoint(sc0.center);
                marker.localScale = Vector3.one * Mathf.Min(sc0.radius * 1.6f, 0.2f);
            }
            else
            {
                marker.position = hp;
                marker.localScale = Vector3.one * 0.07f;
            }

            if (SimInput.Down(SimKey.Interact)) hover.Interact();

            var adj = hover.AdjustTarget;
            if (adj != null)
            {
                bool fast = SimInput.Held(SimKey.Run);
                float step = fast ? 5f : 0.5f;
                float sc = SimInput.Scroll;
                if (sc != 0f) adj.Nudge(sc * step);
                float rate = fast ? 40f : 8f; // mm/s
                if (SimInput.Held(SimKey.Increase)) adj.Nudge(rate * Time.deltaTime);
                if (SimInput.Held(SimKey.Decrease)) adj.Nudge(-rate * Time.deltaTime);
            }
        }
    }
}

// ===== Bootstrap.cs =====
// Arranca la simulación automáticamente al pulsar Play en cualquier escena.

namespace F700
{
    public static class Bootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Init()
        {
#if UNITY_2023_1_OR_NEWER
            if (UnityEngine.Object.FindFirstObjectByType<Machine>() != null) return;
#else
            if (UnityEngine.Object.FindObjectOfType<Machine>() != null) return;
#endif
            // Desactivar cámaras y luces de la escena por defecto: la simulación crea las suyas.
            foreach (var c in Camera.allCameras) c.gameObject.SetActive(false);
#if UNITY_2023_1_OR_NEWER
            foreach (var l in UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None)) l.gameObject.SetActive(false);
#else
            foreach (var l in UnityEngine.Object.FindObjectsOfType<Light>()) l.gameObject.SetActive(false);
#endif
            var go = new GameObject("Simulacion_F700");
            go.AddComponent<Machine>();
        }
    }
}
