using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using System.Runtime.InteropServices.JavaScript;
using System.Text;
using Spell.Core;

// Ponte entre a página (JavaScript) e o núcleo do jogo (C#).
// Toda a lógica fica no núcleo; aqui só se convertem os dados.
[System.Runtime.Versioning.SupportedOSPlatform("browser")]
public static partial class Ponte
{
    static PuzzleLanternas puzzle;
    static Combate combate;

    public static void Main() { }

    [JSExport]
    public static string Versao()
    {
        var a = typeof(Ponte).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>();
        var v = a != null ? a.InformationalVersion : "0";
        int mais = v.IndexOf('+');
        return mais > 0 ? v.Substring(0, mais) : v;
    }

    /// <summary>Constantes e modelos, para a página desenhar guias e textos.</summary>
    [JSExport]
    public static string Dados()
    {
        var s = new StringBuilder();
        s.Append("{\"minimo\":").Append(Avaliador.Minimo)
         .Append(",\"forte\":").Append(Avaliador.Forte)
         .Append(",\"coracoesMax\":").Append(Combate.CoracoesMax)
         .Append(",\"folegoMax\":").Append(N(Combate.FolegoMax))
         .Append(",\"feiticos\":[");
        foreach (var f in Simbolos.Todos)
        {
            if (f != Simbolos.Todos[0]) s.Append(',');
            s.Append("{\"id\":").Append((int)f)
             .Append(",\"nome\":\"").Append(Simbolos.Nome(f))
             .Append("\",\"tempo\":").Append(N(Simbolos.Tempo(f)))
             .Append(",\"custo\":").Append(N(Combate.Custo(f)))
             .Append(",\"linhas\":");
            Linhas(s, Simbolos.Modelo(f));
            s.Append('}');
        }
        s.Append("]}");
        return s.ToString();
    }

    /// <summary>
    /// Avalia o desenho. xy traz os pontos em sequência (x, y, x, y...) com y para cima;
    /// tamanhos traz quantos pontos tem cada linha.
    /// </summary>
    [JSExport]
    public static string Avaliar(double[] xy, int[] tamanhos)
    {
        var desenho = new List<List<Pt>>();
        int k = 0;
        foreach (var n in tamanhos)
        {
            var l = new List<Pt>(n);
            for (int i = 0; i < n && k + 1 < xy.Length; i++, k += 2) l.Add(new Pt((float)xy[k], (float)xy[k + 1]));
            if (l.Count > 0) desenho.Add(l);
        }
        if (desenho.Count == 0) return "{\"feitico\":0,\"porcentagem\":0,\"faltou\":[]}";
        var a = Avaliador.Avaliar(desenho, Simbolos.Todos);
        var s = new StringBuilder();
        s.Append("{\"feitico\":").Append((int)a.Feitico).Append(",\"porcentagem\":").Append(a.Porcentagem).Append(",\"faltou\":[");
        for (int i = 0; i < a.Faltou.Count; i++)
        {
            if (i > 0) s.Append(',');
            s.Append(N(a.Faltou[i].X)).Append(',').Append(N(a.Faltou[i].Y));
        }
        s.Append("]}");
        return s.ToString();
    }

    // ---------- Puzzle ----------

    [JSExport] public static void NovoPuzzle() { puzzle = new PuzzleLanternas(); }

    [JSExport] public static string LancarNoPuzzle(int feitico, int lanterna) { return puzzle.Lancar((Feitico)feitico, lanterna).ToString(); }

    [JSExport]
    public static string EstadoDoPuzzle()
    {
        var s = new StringBuilder();
        s.Append("{\"agua\":").Append(puzzle.Agua).Append(",\"acesas\":").Append(puzzle.Acesas)
         .Append(",\"resolvido\":").Append(puzzle.Resolvido ? "true" : "false").Append(",\"acesa\":[");
        for (int i = 0; i < puzzle.Acesa.Length; i++) s.Append(i > 0 ? "," : "").Append(puzzle.Acesa[i] ? "true" : "false");
        s.Append("],\"ordem\":[");
        for (int i = 0; i < puzzle.Ordem.Length; i++) s.Append(i > 0 ? "," : "").Append(puzzle.Ordem[i]);
        return s.Append("]}").ToString();
    }

    // ---------- Combate ----------

    [JSExport] public static void NovoCombate(int criatura, int coracoes) { combate = new Combate((Criatura)criatura, coracoes); }

    [JSExport] public static string PassarCombate(double dt) { return combate.Passar((float)dt).ToString(); }

    [JSExport] public static bool TemFolego(int feitico) { return combate.TemFolego((Feitico)feitico); }

    [JSExport] public static string LancarNoCombate(int feitico, bool forte) { return combate.Lancar((Feitico)feitico, forte).ToString(); }

    [JSExport]
    public static string EstadoDoCombate()
    {
        var c = combate;
        return new StringBuilder()
            .Append("{\"criatura\":").Append((int)c.Criatura)
            .Append(",\"vida\":").Append(c.Vida).Append(",\"vidaMax\":").Append(c.VidaMax)
            .Append(",\"coracoes\":").Append(c.Coracoes)
            .Append(",\"folego\":").Append(N(c.Folego))
            .Append(",\"escudo\":").Append(N(c.Escudo))
            .Append(",\"virado\":").Append(N(c.Virado))
            .Append(",\"aviso\":").Append(N(c.Aviso))
            .Append(",\"venceu\":").Append(c.Venceu ? "true" : "false")
            .Append(",\"perdeu\":").Append(c.Perdeu ? "true" : "false")
            .Append('}').ToString();
    }

    // ---------- Apoio ----------

    static string N(float v) { return v.ToString("0.####", CultureInfo.InvariantCulture); }

    static void Linhas(StringBuilder s, List<List<Pt>> linhas)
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
