using System;
using System.Collections.Generic;
using System.Linq;
using Spell.Core;
using Xunit;
using Xunit.Abstractions;

namespace Spell.Core.Testes
{
    /// <summary>Validações de game design da spec 005, conferidas a cada build.</summary>
    public class TestesDeGameDesign
    {
        readonly ITestOutputHelper saida;
        public TestesDeGameDesign(ITestOutputHelper saida) { this.saida = saida; }

        static List<List<Pt>> Desenhar(Feitico f, float escala = 300, float tremor = 0, int semente = 1)
        {
            var r = new Random(semente);
            return Simbolos.Modelo(f)
                .Select(l => l.Select(p => new Pt(
                    p.X * escala + 30 + (float)(r.NextDouble() - 0.5) * tremor,
                    p.Y * escala - 10 + (float)(r.NextDouble() - 0.5) * tremor)).ToList())
                .ToList();
        }

        [Fact]
        public void OsSeisSimbolosPerfeitosDaoFeiticoForte()
        {
            foreach (var f in Simbolos.Progressao)
            {
                var a = Avaliador.Avaliar(Desenhar(f, tremor: 6), Simbolos.Progressao);
                Assert.Equal(f, a.Feitico);
                Assert.True(a.Porcentagem >= Avaliador.Forte, Simbolos.Nome(f) + " deu " + a.Porcentagem + "%");
            }
        }

        /// <summary>G3: um símbolo desenhado perfeito não vale como nenhum outro.</summary>
        [Fact]
        public void G3_SimbolosSaoDistintosEntreSi()
        {
            int pior = 0; string par = "";
            foreach (var a in Simbolos.Progressao)
            {
                var linha = new List<string>();
                foreach (var b in Simbolos.Progressao)
                {
                    int p = Avaliador.Comparar(Desenhar(a), b).Porcentagem;
                    linha.Add(p.ToString().PadLeft(4));
                    if (a != b && p > pior) { pior = p; par = Simbolos.Nome(a) + " contra " + Simbolos.Nome(b); }
                }
                saida.WriteLine(Simbolos.Nome(a).PadRight(11) + Simbolos.Nivel(a) + " " + Simbolos.Complexidade(a).ToString("0.0").PadLeft(5) + string.Concat(linha));
            }
            Assert.True(pior < Avaliador.Minimo, "o par mais parecido é " + par + ": " + pior + "%");
        }

        [Fact]
        public void SaoPeloMenosQuinzeMagiasEmTracoContinuo()
        {
            Assert.True(Simbolos.Progressao.Length >= 15);
            foreach (var f in Simbolos.Progressao) Assert.Single(Simbolos.Modelo(f));
        }

        /// <summary>A complexidade medida do desenho sobe com o nível, e cada nível fica numa faixa própria.</summary>
        [Fact]
        public void ComplexidadeCresceComONivel()
        {
            for (int n = 1; n < 4; n++)
            {
                float maior = Simbolos.Progressao.Where(f => Simbolos.Nivel(f) == n).Max(Simbolos.Complexidade);
                float menor = Simbolos.Progressao.Where(f => Simbolos.Nivel(f) == n + 1).Min(Simbolos.Complexidade);
                Assert.True(maior < menor, "nível " + n + " vai até " + maior.ToString("0.0") + " e o nível " + (n + 1) + " começa em " + menor.ToString("0.0"));
            }
        }

        [Fact]
        public void RabiscoNaoValeComoNenhumSimbolo()
        {
            var r = new Random(3);
            var rabisco = new List<Pt>();
            for (int i = 0; i < 60; i++) rabisco.Add(new Pt((float)r.NextDouble() * 300, (float)r.NextDouble() * 300));
            var a = Avaliador.Avaliar(new List<List<Pt>> { rabisco }, Simbolos.Progressao);
            Assert.True(a.Porcentagem < Avaliador.Minimo, "o rabisco deu " + a.Porcentagem + "% como " + a.Feitico);
        }
    }
}
