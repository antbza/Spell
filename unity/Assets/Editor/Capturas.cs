using System.IO;
using UnityEditor;
using UnityEngine;

namespace Spell.Ferramentas
{
    /// <summary>
    /// Grava um PNG 9:16 de cada tela, para conferir o visual (spec 004).
    /// Pelo menu Spell, ou criando o arquivo de pedido: o editor dá Play, captura e para sozinho.
    /// </summary>
    [InitializeOnLoad]
    public static class Capturas
    {
        public const string Pasta = "C:/Jogos/Spell-capturas/design";
        static string Pedido { get { return Path.Combine(Pasta, "pedido.txt"); } }
        const string Chave = "Spell.CapturarAoDarPlay";

        static Capturas()
        {
            EditorApplication.playModeStateChanged += Mudou;
            EditorApplication.delayCall += () =>
            {
                if (!File.Exists(Pedido) || EditorApplication.isPlayingOrWillChangePlaymode) return;
                File.Delete(Pedido);
                SessionState.SetBool(Chave, true);
                EditorApplication.isPlaying = true;
            };
        }

        static void Mudou(PlayModeStateChange m)
        {
            if (m != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(Chave, false)) return;
            SessionState.SetBool(Chave, false);
            Iniciar(true);
        }

        [MenuItem("Spell/Capturar telas (Play)")]
        public static void Capturar()
        {
            if (!EditorApplication.isPlaying) { SessionState.SetBool(Chave, true); EditorApplication.isPlaying = true; return; }
            Iniciar(false);
        }

        static void Iniciar(bool pararNoFim)
        {
            var jogo = Object.FindFirstObjectByType<Spell.Jogo.Jogo>();
            if (jogo == null) { EditorApplication.delayCall += () => { if (EditorApplication.isPlaying) Iniciar(pararNoFim); }; return; }
            jogo.StartCoroutine(Rodar(jogo, pararNoFim));
        }

        static System.Collections.IEnumerator Rodar(Spell.Jogo.Jogo jogo, bool pararNoFim)
        {
            yield return jogo.Capturar(Pasta);
            if (pararNoFim) EditorApplication.isPlaying = false;
        }
    }
}
