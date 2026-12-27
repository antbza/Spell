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
         .Append(",\"corredor\":{\"lanternas\":").Append(CombateNoCorredor.LanternasMax).Append(",\"ondas\":").Append(Ondas.PorFase)
         .Append(",\"entrada\":").Append(N(CombateNoCorredor.Entrada)).Append(",\"chegada\":").Append(N(CombateNoCorredor.Chegada))
         .Append(",\"lado\":").Append(N(CombateNoCorredor.LadoDaPlaca)).Append(",\"vao\":").Append(N(CombateNoCorredor.VaoDaPlaca))
         .Append(",\"menor\":").Append(N(CombateNoCorredor.LadoMenor)).Append(",\"lento\":").Append(N(CombateNoCorredor.TempoLento)).Append('}')
         .Append(",\"isometria\":{\"lado\":").Append(N(Isometria.Lado)).Append(",\"y0\":").Append(N(Isometria.Y0)).Append('}')
         .Append(",\"treino\":[");
        for (int i = 0; i < Simbolos.Todos.Length; i++) s.Append(i > 0 ? "," : "").Append((int)Simbolos.Todos[i]);
        s.Append("],\"monstros\":[");
        for (int i = 0; i < Bestiario.Todas.Count; i++)
        {
            var e = Bestiario.Todas[i];
            s.Append(i > 0 ? "," : "").Append("{\"id\":\"").Append(e.Tipo).Append("\",\"nome\":\"").Append(e.Nome).Append("\",\"lenda\":\"").Append(e.Lenda)
             .Append("\",\"jeito\":\"").Append(e.Jeito).Append("\",\"classe\":\"").Append(e.Classe).Append("\",\"regiao\":").Append(e.Regiao)
             .Append(",\"pronto\":").Append(e.Pronto ? "true" : "false").Append('}');
        }
        s.Append("],\"feiticos\":[");
        foreach (var f in Simbolos.Progressao)
        {
            if (f != Simbolos.Progressao[0]) s.Append(',');
            s.Append("{\"id\":").Append((int)f)
             .Append(",\"nome\":\"").Append(Simbolos.Nome(f))
             .Append("\",\"nivel\":").Append(Simbolos.Nivel(f))
             .Append(",\"tempo\":").Append(N(Simbolos.TempoMaximo(f)))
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

    // ---------- Spec 005: travessia, salas e combate no corredor ----------

    static Travessia travessia;
    static Sala sala;
    static CombateNoCorredor corredor;

    static List<List<Pt>> Desenho(double[] xy, int[] tamanhos)
    {
        var desenho = new List<List<Pt>>();
        int k = 0;
        foreach (var n in tamanhos)
        {
            var l = new List<Pt>(n);
            for (int i = 0; i < n && k + 1 < xy.Length; i++, k += 2) l.Add(new Pt((float)xy[k], (float)xy[k + 1]));
            if (l.Count > 0) desenho.Add(l);
        }
        return desenho;
    }

    static void Nota(StringBuilder s, Avaliacao a)
    {
        s.Append("\"feitico\":").Append(a == null ? 0 : (int)a.Feitico).Append(",\"porcentagem\":").Append(a == null ? 0 : a.Porcentagem).Append(",\"faltou\":[");
        if (a != null) for (int i = 0; i < a.Faltou.Count; i++) s.Append(i > 0 ? "," : "").Append(N(a.Faltou[i].X)).Append(',').Append(N(a.Faltou[i].Y));
        s.Append(']');
    }

    static void Ids(StringBuilder s, IEnumerable<Feitico> l)
    {
        s.Append('['); bool p = true;
        foreach (var f in l) { s.Append(p ? "" : ",").Append((int)f); p = false; }
        s.Append(']');
    }

    /// <summary>Avalia só contra os símbolos indicados (ids). Vazio: nenhum.</summary>
    [JSExport]
    public static string AvaliarEntre(double[] xy, int[] tamanhos, int[] ids)
    {
        var desenho = Desenho(xy, tamanhos);
        var permitidos = new List<Feitico>();
        foreach (var i in ids) permitidos.Add((Feitico)i);
        var s = new StringBuilder("{");
        Nota(s, desenho.Count == 0 || permitidos.Count == 0 ? null : Avaliador.Avaliar(desenho, permitidos));
        return s.Append('}').ToString();
    }

    [JSExport] public static void NovaTravessia() { travessia = new Travessia(); }
    [JSExport] public static string EtapaAtual() { return travessia.Atual.ToString(); }
    [JSExport] public static int NumeroDaSala() { return travessia.NumeroDaSala; }
    [JSExport] public static string Avancar() { return travessia.Avancar().ToString(); }
    /// <summary>Magia que o passo atual ensina (-1: nenhuma).</summary>
    [JSExport] public static int Ensina() { return travessia != null && travessia.Ensina.HasValue ? (int)travessia.Ensina.Value : -1; }

    [JSExport]
    public static string Conhecidas()
    {
        var s = new StringBuilder();
        Ids(s, travessia != null ? (IEnumerable<Feitico>)travessia.Conhecidas : Simbolos.Progressao);
        return s.ToString();
    }

    [JSExport] public static void NovaSala(int numero) { sala = new Sala(numero); }

    [JSExport]
    public static string LancarNaSala(double[] xy, int[] tamanhos)
    {
        var desenho = Desenho(xy, tamanhos);
        var s = new StringBuilder("{");
        if (desenho.Count == 0) { Nota(s, null); return s.Append(",\"evento\":\"Nada\"}").ToString(); }
        // Na sala valem as magias já conhecidas e a que a sala ensina.
        var permitidas = new List<Feitico>(travessia != null ? (IEnumerable<Feitico>)travessia.Conhecidas : Simbolos.Progressao);
        foreach (var a0 in sala.Alvos) { var f = Alvo.FeiticoDe(a0.Tipo); if (!permitidas.Contains(f)) permitidas.Add(f); }
        var a = Avaliador.Avaliar(desenho, permitidas);
        var c = Sala.Centro(desenho);
        var e = a.Porcentagem >= Avaliador.Minimo ? sala.Lancar(a.Feitico, c) : Evento.Nada;
        Nota(s, a);
        return s.Append(",\"evento\":\"").Append(e).Append("\",\"x\":").Append(N(c.X)).Append(",\"y\":").Append(N(c.Y)).Append('}').ToString();
    }

    [JSExport]
    public static string EstadoDaSala()
    {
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

    [JSExport]
    public static void NovoCombateNoCorredor()
    {
        corredor = new CombateNoCorredor(null, travessia != null && travessia.Atual == Etapa.Combate ? travessia.Conhecidas : null);
    }

    [JSExport]
    public static string PassarCorredor(double dt, bool desenhando)
    {
        var s = new StringBuilder("[");
        var ev = corredor.Passar((float)dt, desenhando);
        for (int i = 0; i < ev.Count; i++) s.Append(i > 0 ? "," : "").Append('"').Append(ev[i]).Append('"');
        return s.Append(']').ToString();
    }

    [JSExport]
    public static string LancarNoCorredor(double[] xy, int[] tamanhos)
    {
        var r = corredor.Lancar(Desenho(xy, tamanhos));
        var s = new StringBuilder("{");
        Nota(s, r.Avaliacao);
        s.Append(",\"evento\":\"").Append(r.Evento).Append("\",\"acertados\":").Append(r.Acertados).Append(",\"derrotados\":").Append(r.Derrotados)
         .Append(",\"pontos\":").Append(r.Pontos).Append(",\"ids\":[");
        for (int i = 0; i < r.Ids.Count; i++) s.Append(i > 0 ? "," : "").Append(r.Ids[i]);
        return s.Append("]}").ToString();
    }

    /// <summary>Lança direto uma magia com uma nota (para os testes ponta a ponta jogarem sem desenhar).</summary>
    [JSExport]
    public static string LancarMagiaNoCorredor(int feitico, int porcentagem)
    {
        var r = corredor.Lancar((Feitico)feitico, porcentagem);
        return "{\"evento\":\"" + r.Evento + "\",\"acertados\":" + r.Acertados + "}";
    }

    [JSExport]
    public static string EstadoDoCorredor()
    {
        var c = corredor;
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
