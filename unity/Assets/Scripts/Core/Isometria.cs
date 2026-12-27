using System;

namespace Spell.Core
{
    /// <summary>
    /// Projeção isométrica 2:1 da grade do labirinto (spec 005, R7). O bloco (i, j) vai para a tela em
    /// x = (i − j)·L/2 e y = Y0 − (i + j)·L/4; a volta é a inversa exata. Quanto maior i + j, mais perto da
    /// câmera: é desenhado por cima.
    /// </summary>
    public static class Isometria
    {
        public const float Lado = 1.8f, Y0 = 7.6f;

        public static Pt ParaTela(float i, float j) { return new Pt((i - j) * Lado / 2, Y0 - (i + j) * Lado / 4); }

        public static void ParaGrade(Pt p, out float i, out float j)
        {
            float a = p.X / (Lado / 2), b = (Y0 - p.Y) / (Lado / 4);
            i = (a + b) / 2; j = (b - a) / 2;
        }

        /// <summary>Bloco da grade sob um ponto da tela.</summary>
        public static void Bloco(Pt p, out int i, out int j)
        {
            float fi, fj; ParaGrade(p, out fi, out fj);
            i = (int)Math.Floor(fi + 0.5f); j = (int)Math.Floor(fj + 0.5f);
        }

        /// <summary>Ordem de desenho: maior na frente.</summary>
        public static float Profundidade(float i, float j) { return i + j; }

        /// <summary>Profundidade de um ponto da tela (quem está mais embaixo está mais à frente).</summary>
        public static float Profundidade(Pt p) { return (Y0 - p.Y) / (Lado / 4); }
    }
}
