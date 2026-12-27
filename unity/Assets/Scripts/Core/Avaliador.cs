using System;
using System.Collections.Generic;

namespace Spell.Core
{
    public class Avaliacao
    {
        public Feitico Feitico;
        /// <summary>Acerto de 0 a 100.</summary>
        public int Porcentagem;
        /// <summary>Partes do modelo que faltaram, na posição em que o jogador desenhou.</summary>
        public List<Pt> Faltou = new List<Pt>();
    }

    /// <summary>
    /// Compara o desenho com os modelos. Primeiro alinha posição e tamanho; depois mede
    /// quanto do modelo foi coberto e quanto do desenho ficou perto das linhas certas,
    /// seguindo a mesma direção. Vale a menor das duas medidas.
    /// </summary>
    public static class Avaliador
    {
        public const int Minimo = 70;
        public const int Forte = 90;

        // Distâncias relativas ao lado maior do desenho. Aumente para facilitar.
        const float Perfeito = 0.045f;
        const float Errado = 0.14f;
        const float Passo = 0.03f;
        // Diferença de direção entre as linhas: até ~32 graus não perde nada; acima de ~70, perde tudo.
        const float CosPerfeito = 0.85f, CosErrado = 0.34f;

        /// <summary>Ponto do desenho com a direção da linha e o número da linha.</summary>
        struct Amostra { public float X, Y, Dx, Dy; public int Linha; }
        // Quanto o desenho pode ser mais comprido que o modelo antes de perder pontos.
        const float FolgaComprimento = 1.35f;

        /// <summary>Identifica o feitiço mais parecido e calcula o acerto.</summary>
        public static Avaliacao Avaliar(List<List<Pt>> desenho, IEnumerable<Feitico> permitidos)
        {
            Avaliacao melhor = null;
            foreach (var f in permitidos)
            {
                var a = Comparar(desenho, f);
                if (melhor == null || a.Porcentagem > melhor.Porcentagem) melhor = a;
            }
            return melhor;
        }

        public static Avaliacao Comparar(List<List<Pt>> desenho, Feitico f)
        {
            var r = new Avaliacao { Feitico = f };
            float x0 = 1e9f, y0 = 1e9f, x1 = -1e9f, y1 = -1e9f;
            foreach (var l in desenho) foreach (var p in l)
            {
                x0 = Math.Min(x0, p.X); x1 = Math.Max(x1, p.X);
                y0 = Math.Min(y0, p.Y); y1 = Math.Max(y1, p.Y);
            }
            float lado = Math.Max(x1 - x0, y1 - y0);
            if (lado < 1e-4f) return r;

            var linhas = Simbolos.Modelo(f);
            float compModelo, compDesenho;
            var modelo = Reamostrar(linhas, Passo, out compModelo);
            var d = Reamostrar(desenho, Passo * lado, out compDesenho);

            float s0 = 1f / lado, s = s0, tx = -(x0 + x1) / 2 * s, ty = -(y0 + y1) / 2 * s;
            float melhorNota = -1, bs = s, bx = tx, by = ty;
            for (int i = 0; i < 8; i++)
            {
                float nota = Nota(d, modelo, linhas.Count, s, tx, ty, compModelo, compDesenho);
                if (nota > melhorNota) { melhorNota = nota; bs = s; bx = tx; by = ty; }
                Ajustar(d, modelo, s0, ref s, ref tx, ref ty);
            }

            r.Porcentagem = (int)Math.Round(100 * melhorNota);
            foreach (var m in modelo)
                if (Credito(m, d, bs, bx, by) < 0.4f)
                    r.Faltou.Add(new Pt((m.X - bx) / bs, (m.Y - by) / bs));
            return r;
        }

        static float Nota(List<Amostra> d, List<Amostra> modelo, int linhas, float s, float tx, float ty, float cm, float cd)
        {
            // Cobertura: metade é a média geral, metade é a pior linha. Assim, pular uma parte pesa.
            var soma = new float[linhas]; var total = new int[linhas];
            float cobertura = 0, precisao = 0, pior = 1;
            foreach (var m in modelo)
            {
                float c = Credito(m, d, s, tx, ty);
                cobertura += c; soma[m.Linha] += c; total[m.Linha]++;
            }
            for (int i = 0; i < linhas; i++) pior = Math.Min(pior, soma[i] / total[i]);
            cobertura = 0.5f * cobertura / modelo.Count + 0.5f * pior;

            foreach (var p in d)
            {
                var q = p; q.X = p.X * s + tx; q.Y = p.Y * s + ty;
                precisao += Credito(q, modelo, 1, 0, 0);
            }
            precisao /= d.Count;
            float excesso = Math.Min(1f, FolgaComprimento * cm / Math.Max(1e-4f, cd * s));
            return Math.Min(cobertura, precisao) * excesso;
        }

        // Melhor crédito entre os pontos da nuvem: perto e na mesma direção vale 1.
        static float Credito(Amostra p, List<Amostra> nuvem, float s, float tx, float ty)
        {
            float melhor = 0;
            foreach (var q in nuvem)
            {
                float dx = q.X * s + tx - p.X, dy = q.Y * s + ty - p.Y, e = dx * dx + dy * dy;
                if (e >= Errado * Errado) continue;
                float c = Limitar((Errado - (float)Math.Sqrt(e)) / (Errado - Perfeito));
                if (c <= melhor) continue;
                float cos = Math.Abs(p.Dx * q.Dx + p.Dy * q.Dy);
                c *= Limitar((cos - CosErrado) / (CosPerfeito - CosErrado));
                if (c > melhor) melhor = c;
            }
            return melhor;
        }

        static float Limitar(float v) { return Math.Max(0f, Math.Min(1f, v)); }

        static int MaisPerto(float x, float y, List<Amostra> nuvem, float s, float tx, float ty)
        {
            int k = 0; float m = 1e9f;
            for (int i = 0; i < nuvem.Count; i++)
            {
                float dx = nuvem[i].X * s + tx - x, dy = nuvem[i].Y * s + ty - y, e = dx * dx + dy * dy;
                if (e < m) { m = e; k = i; }
            }
            return k;
        }

        // Encontra a posição e o tamanho que melhor encaixam o desenho no modelo.
        static void Ajustar(List<Amostra> d, List<Amostra> modelo, float s0, ref float s, ref float tx, ref float ty)
        {
            var de = new List<Amostra>(); var para = new List<Amostra>();
            foreach (var p in d)
            {
                de.Add(p);
                para.Add(modelo[MaisPerto(p.X * s + tx, p.Y * s + ty, modelo, 1, 0, 0)]);
            }
            foreach (var m in modelo) { de.Add(d[MaisPerto(m.X, m.Y, d, s, tx, ty)]); para.Add(m); }

            float ax = 0, ay = 0, bx = 0, by = 0; int n = de.Count;
            for (int i = 0; i < n; i++) { ax += de[i].X; ay += de[i].Y; bx += para[i].X; by += para[i].Y; }
            ax /= n; ay /= n; bx /= n; by /= n;
            float num = 0, den = 0;
            for (int i = 0; i < n; i++)
            {
                float ux = de[i].X - ax, uy = de[i].Y - ay;
                num += ux * (para[i].X - bx) + uy * (para[i].Y - by);
                den += ux * ux + uy * uy;
            }
            if (den < 1e-9f) return;
            s = Math.Max(s0 * 0.8f, Math.Min(s0 * 1.25f, num / den));
            tx = bx - ax * s; ty = by - ay * s;
        }

        // Transforma as linhas em pontos igualmente espaçados.
        static List<Amostra> Reamostrar(List<List<Pt>> linhas, float passo, out float comprimento)
        {
            var r = new List<Amostra>(); comprimento = 0;
            for (int n = 0; n < linhas.Count; n++)
            {
                var l = linhas[n];
                int inicio = r.Count;
                float proximo = 0;
                for (int i = 1; i < l.Count; i++)
                {
                    float dx = l[i].X - l[i - 1].X, dy = l[i].Y - l[i - 1].Y;
                    float c = (float)Math.Sqrt(dx * dx + dy * dy);
                    if (c <= 0) continue;
                    comprimento += c; dx /= c; dy /= c;
                    float pos = proximo;
                    for (; pos <= c; pos += passo)
                        r.Add(new Amostra { X = l[i - 1].X + dx * pos, Y = l[i - 1].Y + dy * pos, Dx = dx, Dy = dy, Linha = n });
                    proximo = pos - c;
                }
                // A direção sai dos vizinhos, para o tremor do dedo não atrapalhar.
                var copia = r.GetRange(inicio, r.Count - inicio);
                for (int i = 0; i < copia.Count; i++)
                {
                    var antes = copia[Math.Max(0, i - 1)]; var depois = copia[Math.Min(copia.Count - 1, i + 1)];
                    float dx = depois.X - antes.X, dy = depois.Y - antes.Y, c = (float)Math.Sqrt(dx * dx + dy * dy);
                    if (c < 1e-6f) continue;
                    var q = copia[i]; q.Dx = dx / c; q.Dy = dy / c; r[inicio + i] = q;
                }
            }
            return r;
        }
    }
}
