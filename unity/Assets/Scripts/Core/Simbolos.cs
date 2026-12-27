using System;
using System.Collections.Generic;

namespace Spell.Core
{
    public enum Feitico { Faisca, Casco, Redemoinho }

    /// <summary>Ponto 2D simples, com y para cima. Não depende do Unity.</summary>
    public struct Pt
    {
        public float X, Y;
        public Pt(float x, float y) { X = x; Y = y; }
    }

    /// <summary>
    /// Os desenhos-modelo dos feitiços. Para mudar um símbolo, mude só este arquivo.
    /// As coordenadas vão de cerca de -50 a 50, com y para baixo, como no plano.
    /// </summary>
    public static class Simbolos
    {
        public static readonly Feitico[] Todos = { Feitico.Faisca, Feitico.Casco, Feitico.Redemoinho };

        public static string Nome(Feitico f)
        {
            switch (f)
            {
                case Feitico.Faisca: return "Faísca";
                case Feitico.Casco: return "Casco";
                default: return "Redemoinho";
            }
        }

        /// <summary>Tempo de desenho em combate, em segundos.</summary>
        public static float Tempo(Feitico f) { return f == Feitico.Redemoinho ? 5f : 4f; }

        static readonly Dictionary<Feitico, List<List<Pt>>> cache = new Dictionary<Feitico, List<List<Pt>>>();

        /// <summary>Linhas do modelo, centralizadas, com o lado maior igual a 1.</summary>
        public static List<List<Pt>> Modelo(Feitico f)
        {
            List<List<Pt>> m;
            if (!cache.TryGetValue(f, out m)) cache[f] = m = Normalizar(Criar(f));
            return m;
        }

        static List<List<Pt>> Criar(Feitico f)
        {
            var l = new List<List<Pt>>();
            switch (f)
            {
                case Feitico.Faisca:
                    l.Add(Linha(0, -8, 26, 20, 0, 46, -26, 20, 0, -8));
                    l.Add(Linha(0, -22, 0, -44));
                    l.Add(Linha(-22, -12, -36, -30));
                    l.Add(Linha(22, -12, 36, -30));
                    break;
                case Feitico.Casco:
                    var domo = Curva(-46, 30, -46, -46, 46, -46, 46, 30);
                    domo.Add(new Pt(-46, 30));
                    l.Add(domo);
                    l.Add(Curva(-22, 30, -22, -8, 22, -8, 22, 30));
                    l.Add(Linha(0, -27, 0, 1));
                    break;
                default:
                    var espiral = new List<Pt>();
                    Arco(espiral, 8, -14, 8, true);
                    Arco(espiral, 0, -14, 16, false);
                    Arco(espiral, 8, -14, 24, true);
                    Arco(espiral, -2, -14, 34, false);
                    l.Add(espiral);
                    var onda = new List<Pt>();
                    for (int i = 0; i <= 40; i++)
                    {
                        float t = i / 40f;
                        onda.Add(new Pt(-46 + 92 * t, 42 - 7 * (float)Math.Sin(t * 4 * Math.PI)));
                    }
                    l.Add(onda);
                    break;
            }
            return l;
        }

        static List<Pt> Linha(params float[] v)
        {
            var r = new List<Pt>();
            for (int i = 0; i < v.Length; i += 2) r.Add(new Pt(v[i], v[i + 1]));
            return r;
        }

        static List<Pt> Curva(float ax, float ay, float bx, float by, float cx, float cy, float dx, float dy)
        {
            var r = new List<Pt>();
            for (int i = 0; i <= 32; i++)
            {
                float t = i / 32f, u = 1 - t;
                float a = u * u * u, b = 3 * u * u * t, c = 3 * u * t * t, d = t * t * t;
                r.Add(new Pt(a * ax + b * bx + c * cx + d * dx, a * ay + b * by + c * cy + d * dy));
            }
            return r;
        }

        // Meia-volta: por cima vai da esquerda para a direita; por baixo, da direita para a esquerda.
        static void Arco(List<Pt> r, float cx, float cy, float raio, bool porCima)
        {
            for (int i = 0; i <= 24; i++)
            {
                double a = Math.PI * i / 24.0 + (porCima ? Math.PI : 0);
                r.Add(new Pt(cx + raio * (float)Math.Cos(a), cy + raio * (float)Math.Sin(a)));
            }
        }

        static List<List<Pt>> Normalizar(List<List<Pt>> linhas)
        {
            float x0 = 1e9f, y0 = 1e9f, x1 = -1e9f, y1 = -1e9f;
            foreach (var l in linhas) foreach (var p in l)
            {
                x0 = Math.Min(x0, p.X); x1 = Math.Max(x1, p.X);
                y0 = Math.Min(y0, p.Y); y1 = Math.Max(y1, p.Y);
            }
            float s = 1f / Math.Max(x1 - x0, y1 - y0), mx = (x0 + x1) / 2, my = (y0 + y1) / 2;
            var r = new List<List<Pt>>();
            foreach (var l in linhas)
            {
                var n = new List<Pt>();
                foreach (var p in l) n.Add(new Pt((p.X - mx) * s, -(p.Y - my) * s));
                r.Add(n);
            }
            return r;
        }
    }
}
