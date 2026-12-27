using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace Spell.Ferramentas
{
    /// <summary>
    /// Deixa a aba Game no formato de celular (9:16), em resolução cheia e sem ampliação.
    /// Roda sozinho quando o editor abre e também pelo menu Spell/Tela de celular (9:16).
    /// Usa APIs internas do editor por reflexão; se alguma mudar numa versão futura, só avisa no Console.
    /// </summary>
    [InitializeOnLoad]
    public static class TelaCelular
    {
        const string Nome = "Celular 9:16";
        const string ChaveFeito = "Spell.TelaCelular.Feito";

        static TelaCelular()
        {
            if (SessionState.GetBool(ChaveFeito, false)) return;
            SessionState.SetBool(ChaveFeito, true);
            EditorApplication.delayCall += Aplicar;
        }

        [MenuItem("Spell/Tela de celular (9:16)")]
        public static void Aplicar()
        {
            try
            {
                var asm = typeof(Editor).Assembly;
                var tSizes = asm.GetType("UnityEditor.GameViewSizes");
                var tSingleton = typeof(ScriptableSingleton<>).MakeGenericType(tSizes);
                var sizes = tSingleton.GetProperty("instance").GetValue(null);
                var grupo = tSizes.GetProperty("currentGroup").GetValue(sizes);
                var tGrupo = grupo.GetType();

                var textos = (string[])tGrupo.GetMethod("GetDisplayTexts").Invoke(grupo, null);
                int indice = Array.FindIndex(textos, t => t.StartsWith(Nome));
                if (indice < 0)
                {
                    var tTipo = asm.GetType("UnityEditor.GameViewSizeType");
                    var tSize = asm.GetType("UnityEditor.GameViewSize");
                    var ctor = tSize.GetConstructor(new[] { tTipo, typeof(int), typeof(int), typeof(string) });
                    var tamanho = ctor.Invoke(new[] { Enum.Parse(tTipo, "AspectRatio"), 9, 16, (object)Nome });
                    tGrupo.GetMethod("AddCustomSize").Invoke(grupo, new[] { tamanho });
                    tSizes.GetMethod("SaveToHDD").Invoke(sizes, null);
                    indice = (int)tGrupo.GetMethod("GetTotalCount").Invoke(grupo, null) - 1;
                }

                var tGame = asm.GetType("UnityEditor.GameView");
                var game = EditorWindow.GetWindow(tGame, false, null, false);
                const BindingFlags F = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

                // Sem "Low Resolution Aspect Ratios": renderiza na densidade real da tela.
                var baixa = tGame.GetProperty("lowResolutionForAspectRatios", F);
                if (baixa != null && baixa.CanWrite) baixa.SetValue(game, false);

                var sel = tGame.GetProperty("selectedSizeIndex", F);
                if (sel != null && sel.CanWrite) sel.SetValue(game, indice);
                else tGame.GetMethod("SizeSelectionCallback", F)?.Invoke(game, new object[] { indice, null });

                // Escala 1x: cada pixel do jogo é um pixel da tela, sem ampliação borrada.
                tGame.GetMethod("SnapZoom", F, null, new[] { typeof(float) }, null)?.Invoke(game, new object[] { 1f });
                game.Repaint();
                Debug.Log("Spell: aba Game em " + Nome + ", resolução cheia e escala 1x.");
            }
            catch (Exception e)
            {
                Debug.LogWarning("Spell: não consegui ajustar a aba Game automaticamente (" + e.GetBaseException().Message +
                                 "). Escolha 9:16 no menu de proporção da aba Game.");
            }
        }
    }
}
