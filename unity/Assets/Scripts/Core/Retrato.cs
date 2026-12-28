using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Spell.Core
{
    /// <summary>
    /// Retrato do jogo em JSON, no mesmo formato que a web leve publica em <c>window.spell</c> (specs 003 e 005).
    /// O build WebGL do Unity usa estes textos para os testes da web rodarem igual nos dois motores.
    /// </summary>
    public static class Retrato
    {
        public static string N(float v) { return v.ToString("0.####", CultureInfo.InvariantCulture); }

        public static string Texto(string s)
        {
            if (s == null) return "null";
            var b = new StringBuilder("\"");
            foreach (var c in s)
            {
                if (c == '"' || c == '\\') b.Append('\\').Append(c);
                else if (c == '\n') b.Append("\\n");
                else if (c < ' ') b.Append(' ');
                else b.Append(c);
            }
            return b.Append('"').ToString();
        }

        /// <summary>Constantes, magias (com os modelos) e monstros.</summary>
        public static string Dados()
        {
            var s = new StringBuilder();
            s.Append("{\"minimo\":").Append(Avaliador.Minimo)
             .Append(",\"forte\":").Append(Avaliador.Forte)
             .Append(",\"coracoesMax\":").Append(Combate.CoracoesMax)
             .Append(",\"folegoMax\":").Append(N(Combate.FolegoMax))
             .Append(",\"corredor\":{\"lanternas\":").Append(CombateNoCorredor.LanternasMax).Append(",\"ondas\":").Append(Ondas.PorFase)
             .Append(",\"entrada\":").Append(N(CombateNoCorredor.Entrada)).Append(",\"chegada\":").Append(N(CombateNoCorredor.Chegada))
             .Append(",\"lado\":").Append(N(CombateNoCorredor.LadoDaPlaca)).Append(",\"vao\":").Append(N(CombateNoCorredor.VaoDaPlaca))
             .Append(",\"menor\":").Append(N(CombateNoCorredor.LadoMenor)).Append(",\"lento\":").Append(N(CombateNoCorredor.TempoLento)).Append('}')
             .Append(",\"isometria\":{\"lado\":").Append(N(Isometria.Lado)).Append(",\"y0\":").Append(N(Isometria.Y0)).Append('}')
             .Append(",\"treino\":");
            Ids(s, Simbolos.Todos);
            s.Append(",\"monstros\":[");
            for (int i = 0; i < Bestiario.Todas.Count; i++)
            {
                var e = Bestiario.Todas[i];
                s.Append(i > 0 ? "," : "").Append("{\"id\":\"").Append(e.Tipo).Append("\",\"nome\":").Append(Texto(e.Nome)).Append(",\"lenda\":").Append(Texto(e.Lenda))
                 .Append(",\"jeito\":").Append(Texto(e.Jeito)).Append(",\"classe\":\"").Append(e.Classe).Append("\",\"regiao\":").Append(e.Regiao)
                 .Append(",\"pronto\":").Append(e.Pronto ? "true" : "false").Append('}');
            }
            s.Append("],\"feiticos\":[");
            for (int k = 0; k < Simbolos.Progressao.Length; k++)
            {
                var f = Simbolos.Progressao[k];
                s.Append(k > 0 ? "," : "").Append("{\"id\":").Append((int)f)
                 .Append(",\"nome\":").Append(Texto(Simbolos.Nome(f)))
                 .Append(",\"nivel\":").Append(Simbolos.Nivel(f))
                 .Append(",\"tempo\":").Append(N(Simbolos.TempoMaximo(f)))
                 .Append(",\"custo\":").Append(N(Combate.Custo(f)))
                 .Append(",\"linhas\":");
                Linhas(s, Simbolos.Modelo(f));
                s.Append('}');
            }
            return s.Append("]}").ToString();
        }

        public static string Nota(Avaliacao a)
        {
            if (a == null) return "null";
            var s = new StringBuilder();
            s.Append("{\"feitico\":").Append((int)a.Feitico).Append(",\"porcentagem\":").Append(a.Porcentagem).Append(",\"faltou\":[");
            for (int i = 0; i < a.Faltou.Count; i++) s.Append(i > 0 ? "," : "").Append(N(a.Faltou[i].X)).Append(',').Append(N(a.Faltou[i].Y));
            return s.Append("]}").ToString();
        }

        public static string Sala(Sala sala)
        {
            if (sala == null) return "null";
            var s = new StringBuilder();
            s.Append("{\"numero\":").Append(sala.Numero).Append(",\"resolvida\":").Append(sala.Resolvida ? "true" : "false");
            if (sala.Lanternas != null)
            {
                var p = sala.Lanternas;
                s.Append(",\"acesa\":[");
                for (int i = 0; i < p.Acesa.Length; i++) s.Append(i > 0 ? "," : "").Append(p.Acesa[i] ? "true" : "false");
                s.Append("],\"ordem\":[");
                for (int i = 0; i < p.Ordem.Length; i++) s.Append(i > 0 ? "," : "").Append(p.Ordem[i]);
                s.Append("],\"acesas\":").Append(p.Acesas);
            }
            s.Append(",\"alvos\":[");
            for (int i = 0; i < sala.Alvos.Count; i++)
            {
                var a = sala.Alvos[i];
                s.Append(i > 0 ? "," : "").Append("{\"tipo\":\"").Append(a.Tipo).Append("\",\"x\":").Append(N(a.X)).Append(",\"y\":").Append(N(a.Y))
                 .Append(",\"indice\":").Append(a.Indice).Append(",\"feito\":").Append(a.Feito ? "true" : "false")
                 .Append(",\"feitico\":").Append((int)Alvo.FeiticoDe(a.Tipo)).Append('}');
            }
            return s.Append("]}").ToString();
        }

        public static string Corredor(CombateNoCorredor c)
        {
            if (c == null) return "null";
            var s = new StringBuilder();
            s.Append("{\"onda\":").Append(c.Onda).Append(",\"ondas\":").Append(c.Tabela.Count).Append(",\"lanternas\":").Append(c.Lanternas)
             .Append(",\"pontos\":").Append(c.Pontos).Append(",\"derrotados\":").Append(c.Derrotados).Append(",\"escudos\":").Append(c.Escudos)
             .Append(",\"venceu\":").Append(c.Venceu ? "true" : "false").Append(",\"perdeu\":").Append(c.Perdeu ? "true" : "false")
             .Append(",\"tremendo\":").Append(c.Tremendo ? "true" : "false")
             .Append(",\"espera\":").Append(N(c.Espera)).Append(",\"apresentando\":").Append(c.EmApresentacao != null ? c.EmApresentacao.Id : 0)
             .Append(",\"pedidas\":");
            Ids(s, c.Pedidas());
            s.Append(",\"inimigos\":[");
            bool primeiro = true;
            foreach (var u in c.Inimigos)
            {
                if (!u.Vivo) continue;
                float px, py, pl, pa; u.Placa(out px, out py, out pl, out pa);
                s.Append(primeiro ? "" : ",").Append("{\"id\":").Append(u.Id).Append(",\"tipo\":\"").Append(u.Tipo).Append("\",\"x\":").Append(N(u.X)).Append(",\"y\":").Append(N(u.Y))
                 .Append(",\"idade\":").Append(N(u.Idade)).Append(",\"sumido\":").Append(u.Sumido ? "true" : "false").Append(",\"preso\":").Append(u.Preso > 0 ? "true" : "false")
                 .Append(",\"placa\":[").Append(N(px)).Append(',').Append(N(py)).Append(',').Append(N(pl)).Append(',').Append(N(pa)).Append("],\"fila\":");
                Ids(s, u.Fila.GetRange(u.Indice, u.Fila.Count - u.Indice));
                s.Append('}');
                primeiro = false;
            }
            return s.Append("]}").ToString();
        }

        public static void Ids(StringBuilder s, IEnumerable<Feitico> l)
        {
            s.Append('['); bool p = true;
            foreach (var f in l) { s.Append(p ? "" : ",").Append((int)f); p = false; }
            s.Append(']');
        }

        public static void Linhas(StringBuilder s, List<List<Pt>> linhas)
        {
            s.Append('[');
            for (int i = 0; i < linhas.Count; i++)
            {
                if (i > 0) s.Append(',');
                s.Append('[');
                for (int j = 0; j < linhas[i].Count; j++)
                {
                    if (j > 0) s.Append(',');
                    s.Append(N(linhas[i][j].X)).Append(',').Append(N(linhas[i][j].Y));
                }
                s.Append(']');
            }
            s.Append(']');
        }
    }
}
