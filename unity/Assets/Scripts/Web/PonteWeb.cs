using System;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Scripting;

namespace Spell.Web
{
    /// <summary>
    /// Ponte entre o jogo e a página web (spec 003). No WebGL, publica dados em <c>window.spell</c> e recebe
    /// comandos da página e dos testes. No editor e no Android, as chamadas não fazem nada.
    /// </summary>
    public class PonteWeb : MonoBehaviour
    {
        /// <summary>Nome do objeto que recebe <c>SendMessage</c> da página.</summary>
        public const string NomeObjeto = "SpellPonte";

        /// <summary>Comando vindo da página: nome (irPara, tocar, continuar, soltar...) e o JSON completo.</summary>
        public static event Action<Comando> AoComando;

        [Serializable]
        public struct Comando
        {
            public string c;   // nome do comando
            public string t;   // texto (ex.: a tela de irPara)
            public float x, y; // ponto no mundo do jogo
            public string json;
        }

#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] static extern void SpellPublicar(string chave, string json);
        [DllImport("__Internal")] static extern void SpellVibrar(int ms);
        [DllImport("__Internal")] static extern void SpellPronto();
        public static bool NaWeb => true;
#else
        static void SpellPublicar(string chave, string json) { }
        static void SpellVibrar(int ms) { }
        static void SpellPronto() { }
        public static bool NaWeb => false;
#endif

        /// <summary>Publica um JSON em <c>window.spell._dados[chave]</c>. Ex.: Publicar("estado", "{...}").</summary>
        public static void Publicar(string chave, string json) { SpellPublicar(chave, json); }

        /// <summary>Vibra o celular. Na web usa a Vibration API; no Android, o Handheld.</summary>
        public static void Vibrar(int ms)
        {
            if (NaWeb) SpellVibrar(ms);
#if UNITY_ANDROID && !UNITY_EDITOR
            else Handheld.Vibrate();
#endif
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Criar()
        {
            var g = new GameObject(NomeObjeto);
            DontDestroyOnLoad(g);
            g.AddComponent<PonteWeb>();
        }

        void Start()
        {
            Publicar("versao", "\"" + Application.version + "\"");
            SpellPronto();
        }

        // Recebe da página: window.spell.comando({ c: "irPara", t: "titulo" }).
        [Preserve]
        public void ReceberComando(string json)
        {
            Comando c;
            try { c = JsonUtility.FromJson<Comando>(json); }
            catch (Exception e) { Debug.LogWarning("Comando inválido da página: " + e.Message); return; }
            c.json = json;
            AoComando?.Invoke(c);
        }

        // A página converte pontos do mundo em pixels da tela com estes números (window.spell.paraTela).
        float ox, oy, escala, altura;
        void LateUpdate()
        {
            if (!NaWeb) return;
            var cam = Camera.main;
            if (cam == null) return;
            var o = cam.WorldToScreenPoint(Vector3.zero);
            var u = cam.WorldToScreenPoint(Vector3.up);
            float e = u.y - o.y, h = Screen.height;
            if (Mathf.Approximately(o.x, ox) && Mathf.Approximately(o.y, oy) && Mathf.Approximately(e, escala) && Mathf.Approximately(h, altura)) return;
            ox = o.x; oy = o.y; escala = e; altura = h;
            Publicar("camera", "{\"ox\":" + N(ox) + ",\"oy\":" + N(oy) + ",\"escala\":" + N(escala) + ",\"altura\":" + N(altura) + ",\"largura\":" + N(Screen.width) + "}");
        }

        static string N(float v) { return v.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture); }
    }
}
