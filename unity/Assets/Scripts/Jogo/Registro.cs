using System;
using System.Globalization;
using System.IO;
using Spell.Core;
using UnityEngine;

namespace Spell.Jogo
{
    /// <summary>Guarda o resultado de cada desenho só no aparelho, para medir se o jogo está justo.</summary>
    public class Registro
    {
        readonly int[] total = new int[3], bons = new int[3], trocados = new int[3];
        readonly float[] soma = new float[3], tempo = new float[3];

        public static string Arquivo { get { return Path.Combine(Application.persistentDataPath, "desenhos.csv"); } }

        /// <param name="pedido">O feitiço que o jogo pediu, quando o jogo sabe qual era.</param>
        public void Anotar(string etapa, Feitico? pedido, Lancamento l)
        {
            int i = (int)(pedido ?? l.Avaliacao.Feitico);
            total[i]++;
            soma[i] += l.Avaliacao.Porcentagem;
            tempo[i] += l.Tempo;
            bool certo = !pedido.HasValue || pedido.Value == l.Avaliacao.Feitico;
            if (l.Valeu && certo) bons[i]++;
            if (l.Valeu && !certo) trocados[i]++;
            try
            {
                if (!File.Exists(Arquivo)) File.WriteAllText(Arquivo, "data;etapa;pedido;identificado;acerto;segundos;tempo_acabou\n");
                File.AppendAllText(Arquivo, string.Format(CultureInfo.InvariantCulture, "{0:s};{1};{2};{3};{4};{5:0.00};{6}\n",
                    DateTime.Now, etapa, pedido.HasValue ? pedido.Value.ToString() : "", l.Avaliacao.Feitico,
                    l.Avaliacao.Porcentagem, l.Tempo, l.TempoAcabou ? 1 : 0));
            }
            catch (Exception e) { Debug.LogWarning("Não consegui salvar o registro: " + e.Message); }
        }

        public string Resumo()
        {
            string s = "";
            foreach (var f in Simbolos.Todos)
            {
                int i = (int)f;
                if (total[i] == 0) continue;
                s += string.Format(CultureInfo.InvariantCulture, "{0}: {1} de {2} valeram\nmédia {3:0}% em {4:0.0} s{5}\n\n",
                    Simbolos.Nome(f), bons[i], total[i], soma[i] / total[i], tempo[i] / total[i],
                    trocados[i] > 0 ? ", " + trocados[i] + " trocados" : "");
            }
            return s;
        }
    }
}
