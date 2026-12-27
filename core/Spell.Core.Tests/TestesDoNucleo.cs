using System;
using System.Collections.Generic;
using System.Linq;
using Spell.Core;
using Xunit;

namespace Spell.Core.Testes
{
    /// <summary>
    /// Testes do núcleo. Rodam no CI antes de publicar: se algum falhar, nenhuma versão sai.
    /// </summary>
    public class TestesDoAvaliador
    {
        // Transforma o modelo (lado 1, y para cima) em um "desenho" na tela, com tamanho,
        // posição e um tremor de dedo determinístico.
        static List<List<Pt>> Desenhar(Feitico f, float escala = 300, float dx = 40, float dy = -20, float tremor = 0, int semente = 1)
        {
            var r = new Random(semente);
            return Simbolos.Modelo(f)
                .Select(l => l.Select(p => new Pt(
                    p.X * escala + dx + (float)(r.NextDouble() - 0.5) * tremor,
                    p.Y * escala + dy + (float)(r.NextDouble() - 0.5) * tremor)).ToList())
                .ToList();
        }

        [Theory]
        [InlineData(Feitico.Faisca)]
        [InlineData(Feitico.Casco)]
        [InlineData(Feitico.Redemoinho)]
        public void DesenhoPerfeitoDaNotaAlta(Feitico f)
        {
            var a = Avaliador.Avaliar(Desenhar(f), Simbolos.Progressao);
            Assert.Equal(f, a.Feitico);
            Assert.True(a.Porcentagem >= Avaliador.Forte, f + " deu " + a.Porcentagem + "%");
        }

        [Theory]
        [InlineData(Feitico.Faisca)]
        [InlineData(Feitico.Casco)]
        [InlineData(Feitico.Redemoinho)]
        public void DesenhoComTremorAindaValeOFeitico(Feitico f)
        {
            var a = Avaliador.Avaliar(Desenhar(f, tremor: 8, semente: 7), Simbolos.Progressao);
            Assert.Equal(f, a.Feitico);
            Assert.True(a.Porcentagem >= Avaliador.Minimo, f + " deu " + a.Porcentagem + "%");
        }

        [Fact]
        public void TamanhoEPosicaoNaoMudamANota()
        {
            int pequeno = Avaliador.Comparar(Desenhar(Feitico.Casco, 60, 0, 0), Feitico.Casco).Porcentagem;
            int grande = Avaliador.Comparar(Desenhar(Feitico.Casco, 900, -500, 300), Feitico.Casco).Porcentagem;
            Assert.InRange(Math.Abs(pequeno - grande), 0, 3);
        }

        [Fact]
        public void DesenhoIncompletoNaoValeOFeitico()
        {
            // Só a primeira metade do traço da Faísca.
            var traco = Desenhar(Feitico.Faisca)[0];
            var d = new List<List<Pt>> { traco.Take(traco.Count / 2).ToList() };
            var a = Avaliador.Comparar(d, Feitico.Faisca);
            Assert.True(a.Porcentagem < Avaliador.Minimo, "deu " + a.Porcentagem + "%");
            Assert.NotEmpty(a.Faltou);
        }

        [Fact]
        public void RiscoQualquerNaoValeNenhumFeitico()
        {
            var r = new Random(5);
            var zigue = new List<List<Pt>> { Enumerable.Range(0, 50).Select(i => new Pt((float)r.NextDouble() * 200, (float)r.NextDouble() * 200)).ToList() };
            var a = Avaliador.Avaliar(zigue, Simbolos.Todos);
            Assert.True(a.Porcentagem < Avaliador.Minimo, a.Feitico + " deu " + a.Porcentagem + "%");
        }

        [Fact]
        public void UmFeiticoNaoValeComoOutro()
        {
            foreach (var f in Simbolos.Todos)
                foreach (var g in Simbolos.Todos.Where(g => g != f))
                {
                    int p = Avaliador.Comparar(Desenhar(f), g).Porcentagem;
                    Assert.True(p < Avaliador.Minimo, f + " comparado com " + g + " deu " + p + "%");
                }
        }

        [Fact]
        public void DesenhoVazioDaZero()
        {
            var a = Avaliador.Comparar(new List<List<Pt>> { new List<Pt> { new Pt(5, 5) } }, Feitico.Faisca);
            Assert.Equal(0, a.Porcentagem);
        }
    }

    public class TestesDasRegras
    {
        [Fact]
        public void PuzzleNaOrdemCertaAbreAPorta()
        {
            var p = new PuzzleLanternas();
            Assert.Equal(Evento.LanternaMolhada, p.Lancar(Feitico.Faisca, 1));
            Assert.Equal(Evento.AguaDesceu, p.Lancar(Feitico.Redemoinho, 0));
            Assert.Equal(Evento.AguaDesceu, p.Lancar(Feitico.Redemoinho, 0));
            Assert.Equal(Evento.SemEfeito, p.Lancar(Feitico.Redemoinho, 0));
            Assert.Equal(Evento.LanternaAcesa, p.Lancar(Feitico.Faisca, 1));
            Assert.Equal(Evento.LanternaAcesa, p.Lancar(Feitico.Faisca, 2));
            Assert.Equal(Evento.PuzzleResolvido, p.Lancar(Feitico.Faisca, 0));
            Assert.True(p.Resolvido);
        }

        [Fact]
        public void PuzzleNaOrdemErradaApagaTudo()
        {
            var p = new PuzzleLanternas { Agua = 0 };
            p.Lancar(Feitico.Faisca, 1);
            Assert.Equal(Evento.OrdemErrada, p.Lancar(Feitico.Faisca, 0));
            Assert.Equal(0, p.Acesas);
            Assert.DoesNotContain(true, p.Acesa);
        }

        [Fact]
        public void CascudoSoApanhaVirado()
        {
            var c = new Combate(Criatura.Cascudo, Combate.CoracoesMax);
            Assert.Equal(Evento.BateuNaConcha, c.Lancar(Feitico.Faisca, false));
            c.Folego = Combate.FolegoMax;
            Assert.Equal(Evento.ConchaVirou, c.Lancar(Feitico.Redemoinho, false));
            Assert.Equal(Evento.AcertouCriatura, c.Lancar(Feitico.Faisca, true));
            Assert.Equal(c.VidaMax - 2, c.Vida);
        }

        [Fact]
        public void AtaqueSemEscudoTiraUmCoracao()
        {
            var c = new Combate(Criatura.CuspeSal, 3);
            var e = Evento.Nada;
            for (int i = 0; i < 200 && e == Evento.Nada; i++) e = c.Passar(0.1f);
            Assert.Equal(Evento.HeroiFerido, e);
            Assert.Equal(2, c.Coracoes);
        }

        [Fact]
        public void CascoDevolveOCristalDoCuspeSal()
        {
            // O escudo dura menos que o aviso inteiro, então é erguido perto do ataque.
            var c = new Combate(Criatura.CuspeSal, 3) { Aviso = 0.8f };
            Assert.Equal(Evento.EscudoErguido, c.Lancar(Feitico.Casco, false));
            var e = Evento.Nada;
            for (int i = 0; i < 200 && e == Evento.Nada; i++) e = c.Passar(0.05f);
            Assert.Equal(Evento.CristalDevolvido, e);
            Assert.Equal(c.VidaMax - 2, c.Vida);
        }

        [Fact]
        public void SemFolegoNaoLanca()
        {
            var c = new Combate(Criatura.CuspeSal, 3) { Folego = 10 };
            Assert.False(c.TemFolego(Feitico.Faisca));
            Assert.Equal(Evento.Nada, c.Lancar(Feitico.Faisca, false));
        }
    }
}
