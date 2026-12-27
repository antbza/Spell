using System;
using System.Collections.Generic;

namespace Spell.Core
{
    // Os seis primeiros mantêm os números de antes (a versão web usa o número como id).
    public enum Feitico { Faisca, Casco, Redemoinho, Raiz, Clarao, Eco, Corte, Lanca, Asa, Arco, Raio, Onda, Laco, Gancho, Estrela, No }

    /// <summary>Ponto 2D simples, com y para cima. Não depende do Unity.</summary>
    public struct Pt
    {
        public float X, Y;
        public Pt(float x, float y) { X = x; Y = y; }
    }

    /// <summary>
    /// Os desenhos-modelo das magias. Para mudar um símbolo, mude só este arquivo.
    /// Todos são um traço contínuo (spec 005): dá para desenhar sem levantar o dedo.
    /// As coordenadas vão de cerca de -50 a 50, com y para baixo, como no plano.
    /// </summary>
    public static class Simbolos
    {
        /// <summary>As quatro do treino do início (nível 1). As outras são conquistadas na aventura.</summary>
        public static readonly Feitico[] Todos = { Feitico.Corte, Feitico.Lanca, Feitico.Asa, Feitico.Arco };
        /// <summary>Os seis feitiços que agem nas salas do labirinto.</summary>
        public static readonly Feitico[] Seis = { Feitico.Faisca, Feitico.Casco, Feitico.Redemoinho, Feitico.Raiz, Feitico.Clarao, Feitico.Eco };

        /// <summary>As 16 magias da spec 005, da mais simples à mais complexa.</summary>
        public static readonly Feitico[] Progressao = {
            Feitico.Corte, Feitico.Lanca, Feitico.Asa, Feitico.Arco,
            Feitico.Raio, Feitico.Onda, Feitico.Laco, Feitico.Gancho,
            Feitico.Faisca, Feitico.Raiz, Feitico.Casco, Feitico.Clarao, Feitico.Eco,
            Feitico.Estrela, Feitico.Redemoinho, Feitico.No };

        public static string Nome(Feitico f)
        {
            switch (f)
            {
                case Feitico.Faisca: return "Faísca";
                case Feitico.Casco: return "Casco";
                case Feitico.Raiz: return "Raiz";
                case Feitico.Clarao: return "Clarão";
                case Feitico.Eco: return "Eco";
                case Feitico.Corte: return "Corte";
                case Feitico.Lanca: return "Lança";
                case Feitico.Asa: return "Asa";
                case Feitico.Arco: return "Arco";
                case Feitico.Raio: return "Raio";
                case Feitico.Onda: return "Onda";
                case Feitico.Laco: return "Laço";
                case Feitico.Gancho: return "Gancho";
                case Feitico.Estrela: return "Estrela";
                case Feitico.No: return "Nó";
                default: return "Redemoinho";
            }
        }

        /// <summary>Nível da magia (1 a 4): força e complexidade do desenho.</summary>
        public static int Nivel(Feitico f)
        {
            switch (f)
            {
                case Feitico.Corte: case Feitico.Lanca: case Feitico.Asa: case Feitico.Arco: return 1;
                case Feitico.Raio: case Feitico.Onda: case Feitico.Laco: case Feitico.Gancho: return 2;
                case Feitico.Redemoinho: case Feitico.Estrela: case Feitico.No: return 4;
                default: return 3;
            }
        }

        /// <summary>Tempo de desenho no combate antigo, em segundos.</summary>
        public static float Tempo(Feitico f) { return f == Feitico.Redemoinho ? 5f : 4f; }

        /// <summary>Tempo máximo para desenhar no combate do corredor: cresce com o nível.</summary>
        public static float TempoMaximo(Feitico f) { return 1.5f + 1.2f * (Nivel(f) - 1); }

        /// <summary>
        /// Complexidade do desenho: quartos de volta que o traço faz (soma das mudanças de direção)
        /// mais o comprimento, medido em lados do quadro do símbolo.
        /// </summary>
        public static float Complexidade(Feitico f)
        {
            float volta = 0, comp = 0;
            foreach (var l in Modelo(f))
            {
                double antes = double.NaN;
                for (int i = 1; i < l.Count; i++)
                {
                    float dx = l[i].X - l[i - 1].X, dy = l[i].Y - l[i - 1].Y, c = (float)Math.Sqrt(dx * dx + dy * dy);
                    if (c < 1e-5f) continue;
                    comp += c;
                    double a = Math.Atan2(dy, dx);
                    if (!double.IsNaN(antes))
                    {
                        double d = a - antes;
                        while (d > Math.PI) d -= 2 * Math.PI;
                        while (d < -Math.PI) d += 2 * Math.PI;
                        volta += (float)Math.Abs(d);
                    }
                    antes = a;
                }
            }
            return volta / (float)(Math.PI / 2) + comp;
        }

        static readonly Dictionary<Feitico, List<List<Pt>>> cache = new Dictionary<Feitico, List<List<Pt>>>();

        /// <summary>Linhas do modelo, centralizadas, com o lado maior igual a 1. Sempre uma linha só.</summary>
        public static List<List<Pt>> Modelo(Feitico f)
        {
            // Com trava: os testes rodam em paralelo e um Dictionary não aguenta escrita de duas threads.
            lock (cache)
            {
                List<List<Pt>> m;
                if (!cache.TryGetValue(f, out m)) cache[f] = m = Normalizar(new List<List<Pt>> { Criar(f) });
                return m;
            }
        }

        static List<Pt> Criar(Feitico f)
        {
            switch (f)
            {
                // Nível 1: um traço reto, um vértice ou uma curva só.
                case Feitico.Corte: return Linha(-46, 0, 46, 0);
                case Feitico.Lanca: return Linha(0, -46, 0, 46);
                case Feitico.Asa: return Linha(-40, -36, 0, 36, 40, -36);
                case Feitico.Arco: return Param(24, t => Math.Cos(Math.PI + Math.PI * t) * 46, t => 23 + Math.Sin(Math.PI + Math.PI * t) * 46);
                // Nível 2: dois ou três vértices, ou uma curva que muda de direção.
                case Feitico.Raio: return Linha(-46, 20, -23, -20, 0, 20, 23, -20, 46, 20);
                case Feitico.Onda: return Param(32, t => -30 * Math.Sin(2 * Math.PI * t), t => -46 + 92 * t);
                case Feitico.Laco: return Param(40, t => 14 * 2 * Math.PI * t - 34 * Math.Sin(2 * Math.PI * t), t => -34 * Math.Cos(2 * Math.PI * t));
                case Feitico.Gancho: return Linha(-36, 40, -36, -40, 36, 40, 36, -40);
                // Nível 3: quatro ou mais vértices, ou curvas combinadas.
                case Feitico.Faisca: return Linha(12, -46, -14, -16, 10, -10, -12, 18, 10, 24, -8, 46);
                case Feitico.Casco:
                    // Domo de fora, a base e o domo de dentro.
                    var domo = Curva(-46, 30, -46, -46, 46, -46, 46, 30);
                    domo.Add(new Pt(22, 30));
                    domo.AddRange(Curva(22, 30, 22, -8, -22, -8, -22, 30));
                    return domo;
                // Raiz: tronco descendo e as raízes abrindo em leque no pé.
                case Feitico.Raiz: return Linha(0, -46, 0, 10, -34, 46, -12, 32, 0, 46, 12, 32, 34, 46, 0, 10);
                case Feitico.Clarao: return Linha(0, -46, 11, -11, 46, 0, 11, 11, 0, 46, -11, 11, -46, 0, -11, -11, 0, -46);
                case Feitico.Redemoinho:
                    var espiral = new List<Pt>();
                    Arco(espiral, 8, 0, 8, true);
                    Arco(espiral, 0, 0, 16, false);
                    Arco(espiral, 8, 0, 24, true);
                    Arco(espiral, -2, 0, 34, false);
                    return espiral;
                // Nível 4: desenhos longos, com curvas e vértices, para os chefes.
                case Feitico.Eco:
                    // Três arcos concêntricos ligados num vai e vem.
                    var eco = new List<Pt>();
                    for (int k = 0; k < 3; k++)
                    {
                        float raio = 30 + 30 * k;
                        for (int i = 0; i <= 20; i++)
                        {
                            double a = -Math.PI / 3 + 2 * Math.PI / 3 * (k % 2 == 0 ? i : 20 - i) / 20.0;
                            eco.Add(new Pt(-50 + raio * (float)Math.Cos(a), raio * (float)Math.Sin(a)));
                        }
                    }
                    return eco;
                case Feitico.Estrela:
                    var estrela = new List<Pt>();
                    for (int i = 0; i <= 5; i++) { double a = -Math.PI / 2 + i * 4 * Math.PI / 5; estrela.Add(new Pt(46 * (float)Math.Cos(a), 46 * (float)Math.Sin(a))); }
                    return estrela;
                default: // Nó: três laços em volta do centro, num traço só.
                    return Param(72, t => 46 * Math.Cos(3 * Math.PI * t) * Math.Cos(Math.PI * t), t => 46 * Math.Cos(3 * Math.PI * t) * Math.Sin(Math.PI * t));
            }
        }

        static List<Pt> Param(int n, Func<double, double> x, Func<double, double> y)
        {
            var r = new List<Pt>();
            for (int i = 0; i <= n; i++) { double t = i / (double)n; r.Add(new Pt((float)x(t), (float)y(t))); }
            return r;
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
