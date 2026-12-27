using System;
using System.Collections.Generic;
using System.Linq;
using Spell.Core;
using Xunit;
using Xunit.Abstractions;

namespace Spell.Core.Testes
{
    /// <summary>
    /// Jogadora de teste: desenha a próxima magia do monstro mais perto, levando um tempo por nível
    /// (spec 005, G2: 0,8 s no nível 1, 1,2 s no 2, 2 s no 3 e 3 s no 4).
    /// </summary>
    public class Robo
    {
        public static readonly float[] PorNivel = { 0, 0.8f, 1.2f, 2f, 3f };
        public float Pausa = 0.25f, Lentidao = 1;
        public int Porcentagem = 85;
        public bool Parado;
        float desenhando = -1, pausa, duracao;
        Feitico alvo;

        public bool Desenhando { get { return desenhando >= 0; } }

        public void Passo(CombateNoCorredor c, float dt)
        {
            if (Parado) return;
            if (desenhando >= 0)
            {
                desenhando += dt;
                if (desenhando >= duracao) { c.Lancar(alvo, Porcentagem); desenhando = -1; pausa = Pausa; }
                return;
            }
            if ((pausa -= dt) > 0) return;
            Inimigo perto = null;
            foreach (var i in c.Inimigos) if (i.Vivo && (perto == null || i.Y < perto.Y)) perto = i;
            if (perto == null) return;
            alvo = perto.Proxima; desenhando = 0; duracao = PorNivel[Simbolos.Nivel(alvo)] * Lentidao;
        }

        /// <summary>Joga até acabar (ou até o limite). Devolve a duração de cada onda, em segundos reais.</summary>
        public List<float> Jogar(CombateNoCorredor c, float limite = 900, Action<CombateNoCorredor> aCadaPasso = null)
        {
            const float dt = 1 / 30f;
            var duracoes = new List<float>();
            float t = 0, inicio = 0;
            while (!c.Acabou && t < limite)
            {
                Passo(c, dt);
                foreach (var e in c.Passar(dt, Desenhando))
                {
                    if (e == EventoCorredor.OndaComecou) inicio = t;
                    if (e == EventoCorredor.OndaVencida) duracoes.Add(t - inicio);
                }
                aCadaPasso?.Invoke(c);
                t += dt;
            }
            return duracoes;
        }
    }

    public class TestesDoCorredor
    {
        readonly ITestOutputHelper saida;
        public TestesDoCorredor(ITestOutputHelper saida) { this.saida = saida; }

        static List<OndaDoCorredor> Uma(params Monstro[] m)
        {
            var o = new OndaDoCorredor { Velocidade = 1, Intervalo = 0, Maximo = 9 };
            float x = -2.5f;
            foreach (var t in m) { o.Entradas.Add(new Entrada { Tipo = t, X = x }); x += 2.5f; }
            return new List<OndaDoCorredor> { o };
        }

        static CombateNoCorredor Comecar(List<OndaDoCorredor> tabela)
        {
            var c = new CombateNoCorredor(tabela);
            for (int i = 0; i < 70; i++) c.Passar(1 / 30f, false); // passa a pausa e solta a onda
            return c;
        }

        [Fact]
        public void MagiaCertaAcertaTodosQueAPedemAgora()
        {
            var c = Comecar(Uma(Monstro.Saci, Monstro.Saci, Monstro.Curupira));
            Assert.Equal(3, c.Vivos);
            var r = c.Lancar(Feitico.Corte, 80);
            Assert.Equal(EventoCorredor.Acertou, r.Evento);
            Assert.Equal(2, r.Acertados);
            Assert.Equal(2, r.Derrotados);
            Assert.Equal(1, c.Vivos);
            Assert.Equal(EventoCorredor.SemAlvo, c.Lancar(Feitico.Corte, 80).Evento);
        }

        [Fact]
        public void DesenhoAbaixoDoMinimoFalha()
        {
            var c = Comecar(Uma(Monstro.Saci));
            Assert.Equal(EventoCorredor.Falhou, c.Lancar(Feitico.Corte, 60).Evento);
            Assert.Equal(1, c.Vivos);
        }

        [Fact]
        public void FilaDoMonstroForteSaiNaOrdem()
        {
            var c = Comecar(Uma(Monstro.Pisadeira));
            var p = c.Inimigos[0];
            Assert.Equal(new[] { Feitico.Arco, Feitico.Corte }, p.Fila);
            Assert.Equal(EventoCorredor.SemAlvo, c.Lancar(Feitico.Corte, 80).Evento);
            Assert.Equal(EventoCorredor.Acertou, c.Lancar(Feitico.Arco, 80).Evento);
            Assert.False(p.Derrotado);
            c.Lancar(Feitico.Corte, 95);
            Assert.True(p.Derrotado);
        }

        [Fact]
        public void ForteDaMaisPontosEComboMultiplica()
        {
            var a = Comecar(Uma(Monstro.Saci)); a.Lancar(Feitico.Corte, 80);
            var b = Comecar(Uma(Monstro.Saci)); b.Lancar(Feitico.Corte, 95);
            var c = Comecar(Uma(Monstro.Saci, Monstro.Saci, Monstro.Saci)); c.Lancar(Feitico.Corte, 80);
            Assert.True(b.Pontos > a.Pontos);
            Assert.True(c.Pontos > 3 * a.Pontos);
            Assert.Equal(3, c.MaiorCombo);
        }

        [Fact]
        public void CucaDevolveUmaMagiaSeDemorar()
        {
            var c = Comecar(Uma(Monstro.Cuca));
            var cuca = c.Inimigos[0];
            Assert.Equal(4, cuca.Fila.Count);
            Assert.True(cuca.Fila.Count(f => f == Feitico.Faisca) >= 2);
            c.Lancar(cuca.Proxima, 80);
            Assert.Equal(1, cuca.Indice);
            for (int i = 0; i < 30 * 7; i++) c.Passar(1 / 30f, false);
            Assert.Equal(0, cuca.Indice);
        }

        [Fact]
        public void TempoFicaLentoEnquantoDesenha()
        {
            var c = Comecar(Uma(Monstro.MulaSemCabeca));
            float y = c.Inimigos[0].Y;
            c.Passar(0.5f, true);
            float lento = y - c.Inimigos[0].Y;
            y = c.Inimigos[0].Y;
            c.Passar(0.5f, false);
            Assert.True(Math.Abs(lento - (y - c.Inimigos[0].Y) * CombateNoCorredor.TempoLento) < 0.01f);
        }

        [Fact]
        public void SoAvaliaContraAsMagiasPedidas()
        {
            var c = Comecar(Uma(Monstro.MulaSemCabeca));
            var desenho = Simbolos.Modelo(Feitico.Asa).Select(l => l.Select(p => new Pt(p.X * 4, p.Y * 4)).ToList()).ToList();
            var r = c.Lancar(desenho);
            Assert.Equal(Feitico.Asa, r.Avaliacao.Feitico);
            Assert.Equal(EventoCorredor.AcertouForte, r.Evento);
        }

        [Fact]
        public void MonstroQueChegaApagaUmaLanterna()
        {
            var c = Comecar(Uma(Monstro.MulaSemCabeca));
            for (int i = 0; i < 30 * 20 && c.Lanternas == 3; i++) c.Passar(1 / 30f, false);
            Assert.Equal(2, c.Lanternas);
        }

        // ---------- Validação de game design (spec 005) ----------

        /// <summary>G2: a jogadora de referência vence as 8 ondas.</summary>
        [Fact]
        public void G2_RoboDeReferenciaVenceAsOitoOndas()
        {
            var c = new CombateNoCorredor();
            var duracoes = new Robo().Jogar(c);
            saida.WriteLine("ondas (s): " + string.Join(", ", duracoes.Select(d => d.ToString("0.0"))) + " · pontos " + c.Pontos + " · lanternas " + c.Lanternas + " · combo " + c.MaiorCombo);
            Assert.True(c.Venceu, "o robô parou na onda " + (c.Onda + 1) + " com " + c.Lanternas + " lanternas");
        }

        /// <summary>Mais lento que a referência, perde: o combate pede atenção.</summary>
        [Fact]
        public void RoboMuitoLentoPerde()
        {
            var c = new CombateNoCorredor();
            new Robo { Lentidao = 3f, Pausa = 0.6f }.Jogar(c);
            Assert.True(c.Perdeu);
        }

        /// <summary>G1: cada onda dura entre 6 e 60 s para o robô; a velocidade fica entre 0,4 e 2,0 unidades por segundo.</summary>
        [Fact]
        public void G1_TempoDasOndasEVelocidadeNaFaixa()
        {
            var duracoes = new Robo().Jogar(new CombateNoCorredor());
            Assert.Equal(Ondas.PorFase, duracoes.Count);
            foreach (var d in duracoes) Assert.InRange(d, 6f, 60f);
            foreach (var o in Ondas.Regiao1())
                foreach (var e in o.Entradas) Assert.InRange(o.Velocidade * Bestiario.De(e.Tipo).Ritmo, 0.4f, 2.0f);
        }

        /// <summary>G7: sem desenhar, perde antes da onda 3.</summary>
        [Fact]
        public void G7_SemDesenharPerdeAntesDaOnda3()
        {
            var c = new CombateNoCorredor();
            new Robo { Parado = true }.Jogar(c);
            Assert.True(c.Perdeu);
            Assert.True(c.Onda < 2, "chegou à onda " + (c.Onda + 1));
        }

        /// <summary>G4: placa com lado de pelo menos 56 px num celular de 732 px de altura (a tela tem 20 unidades).</summary>
        [Fact]
        public void G4_PlacaLegivel()
        {
            Assert.True(CombateNoCorredor.LadoDaPlaca * 732 / 20 >= 56);
        }

        /// <summary>G5: placas sempre dentro da tela e abaixo do HUD, durante uma partida inteira.</summary>
        [Fact]
        public void G5_PlacasSempreDentroDaTela()
        {
            int vistas = 0;
            new Robo().Jogar(new CombateNoCorredor(), aCadaPasso: c =>
            {
                foreach (var i in c.Inimigos)
                {
                    if (!i.Vivo) continue;
                    i.Placa(out var x, out var y, out var l, out var a);
                    Assert.InRange(x - l / 2, -4.5f, 4.5f); Assert.InRange(x + l / 2, -4.5f, 4.5f);
                    Assert.InRange(y + a / 2, -10f, 8.4f); Assert.InRange(y - a / 2, -10f, 8.4f);
                    vistas++;
                }
            });
            Assert.True(vistas > 100);
        }

        /// <summary>G6: dificuldade crescente com respiros; a última onda pesa pelo menos o dobro da primeira.</summary>
        [Fact]
        public void G6_CurvaDeDificuldadeCrescente()
        {
            var t = Ondas.Regiao1();
            saida.WriteLine("pesos: " + string.Join(", ", t.Select(o => o.Peso.ToString("0.0"))));
            float maior = t[0].Peso;
            for (int i = 1; i < t.Count; i++) { Assert.True(t[i].Peso <= 1.6f * maior, "onda " + (i + 1) + " pula demais"); maior = Math.Max(maior, t[i].Peso); }
            Assert.True(t[t.Count - 1].Peso >= 2 * t[0].Peso);
            Assert.True(t.Max(o => o.Peso) >= 3 * t[0].Peso);
            for (int i = 1; i < t.Count; i++) { Assert.True(t[i].Intervalo <= t[0].Intervalo); Assert.True(t[i].Maximo >= t[0].Maximo); }
        }

        /// <summary>G8: cadência. Nunca mais que o máximo na tela, intervalo mínimo respeitado, e todo tipo aparece primeiro sozinho.</summary>
        [Fact]
        public void G8_CadenciaDasEntradas()
        {
            var vistos = new HashSet<Monstro>();
            var ultimaEntrada = new Dictionary<int, float>();
            int conhecidosAntes = 0; float relogio = 0; int ids = 0;
            new Robo().Jogar(new CombateNoCorredor(), aCadaPasso: c =>
            {
                var onda = c.OndaAtual;
                if (onda == null) return;
                Assert.True(c.Vivos <= onda.Maximo, "onda " + (c.Onda + 1) + " com " + c.Vivos + " na tela");
                foreach (var i in c.Inimigos)
                {
                    if (i.Id <= ids) continue;
                    ids = i.Id;
                    bool chamado = c.Inimigos.Any(o => o.Tipo == Monstro.Cuca && o != i) && i.Tipo == Monstro.Saci;
                    if (!chamado && ultimaEntrada.TryGetValue(c.Onda, out var antes))
                        Assert.True(c.Relogio - antes >= onda.Intervalo - 1e-3f, "entrada cedo demais na onda " + (c.Onda + 1));
                    if (!chamado) ultimaEntrada[c.Onda] = c.Relogio;
                    if (vistos.Add(i.Tipo))
                        Assert.True(c.Vivos == 1, i.Especie.Nome + " apareceu pela primeira vez com " + (c.Vivos - 1) + " outros no corredor");
                }
            });
            Assert.True(vistos.Count >= 6);
        }

        /// <summary>G9: nenhum monstro pede magia ainda não conquistada, em toda a aventura.</summary>
        [Fact]
        public void G9_NenhumMonstroPedeMagiaNaoConquistada()
        {
            var r = new Random(1);
            for (int k = 0; k < Aventura.Passos.Length; k++)
            {
                var p = Aventura.Passos[k];
                if (p.Etapa != Etapa.Combate) continue;
                var conhecidas = Aventura.ConhecidasAntes(k);
                foreach (var m in p.Novos)
                    for (int n = 0; n < 20; n++)
                        foreach (var f in Bestiario.Sortear(Bestiario.De(m), conhecidas, r))
                            Assert.True(conhecidas.Contains(f), Bestiario.De(m).Nome + " pede " + Simbolos.Nome(f) + " no combate " + p.Numero);
            }
            // O combate do primeiro jogável usa as conhecidas depois da Sala 1.
            Assert.Equal(Aventura.ConhecidasAntes(1), new HashSet<Feitico>(CombateNoCorredor.DoPrimeiroJogavel));
        }

        [Fact]
        public void AventuraEnsinaTodasAsMagiasEUsaTodosOsMonstros()
        {
            var ensinadas = new HashSet<Feitico>(Aventura.DoInicio);
            foreach (var p in Aventura.Passos) if (p.Ensina.HasValue) Assert.True(ensinadas.Add(p.Ensina.Value), Simbolos.Nome(p.Ensina.Value) + " ensinada duas vezes");
            Assert.Equal(Simbolos.Progressao.Length, ensinadas.Count);
            var monstros = Aventura.Passos.SelectMany(p => p.Novos).ToList();
            Assert.Equal(monstros.Count, monstros.Distinct().Count());
            Assert.True(Bestiario.Todas.Count >= 25);
            Assert.Equal(Bestiario.Todas.Count, monstros.Count);
            foreach (var e in Bestiario.Todas) { Assert.False(string.IsNullOrWhiteSpace(e.Lenda)); Assert.False(string.IsNullOrWhiteSpace(e.Jeito)); }
            Assert.True(Bestiario.Todas.Count(e => e.Pronto) >= 6);
        }

        /// <summary>Comuns pedem nível 1 e 2; fortes até 3; chefes até 4 (spec 005, R5).</summary>
        [Fact]
        public void ClassesPedemNiveisCertos()
        {
            foreach (var e in Bestiario.Todas)
            {
                int max = e.Fixas != null ? e.Fixas.Max(Simbolos.Nivel) : e.NivelMax;
                Assert.True(max <= (e.Classe == Classe.Comum ? 2 : e.Classe == Classe.Forte ? 3 : 4), e.Nome);
                if (e.Classe == Classe.Comum) Assert.InRange(e.TotalDeMagias, 1, 2);
                if (e.Classe == Classe.Chefe) Assert.True(e.TotalDeMagias >= 4);
            }
        }

        /// <summary>G11: isometria. Tela → grade → tela volta ao mesmo ponto; quem está mais à frente tem profundidade maior.</summary>
        [Fact]
        public void G11_ProjecaoIsometricaIdaEVolta()
        {
            for (float i = -2.83f; i <= 9; i += 0.7f)
                for (float j = -2.83f; j <= 9; j += 0.7f)
                {
                    var p = Isometria.ParaTela(i, j);
                    Isometria.ParaGrade(p, out var i2, out var j2);
                    Assert.InRange(i2 - i, -1e-3f, 1e-3f); Assert.InRange(j2 - j, -1e-3f, 1e-3f);
                    Isometria.Bloco(p, out var bi, out var bj);
                    Assert.Equal((int)Math.Floor(i + 0.5f), bi);
                    Assert.True(Isometria.Profundidade(Isometria.ParaTela(i + 1, j)) > Isometria.Profundidade(p));
                }
        }
    }
    public class TestesDasSalas
    {
        static List<List<Pt>> Em(Feitico f, float x, float y) =>
            Simbolos.Modelo(f).Select(l => l.Select(p => new Pt(x + p.X * 3, y + p.Y * 3)).ToList()).ToList();

        [Fact]
        public void Sala1_FeiticoAgeNaLanternaOndeFoiDesenhado()
        {
            var s = new Sala(1);
            // A ordem do mural é 1, 2, 0: desenhar Faísca sobre a lanterna do meio acende a do meio.
            Assert.Equal(Evento.LanternaAcesa, s.Lancar(Feitico.Faisca, Sala.Centro(Em(Feitico.Faisca, 0.2f, 1.8f))));
            Assert.True(s.Lanternas.Acesa[1]);
            Assert.Equal(Evento.OrdemErrada, s.Lancar(Feitico.Faisca, new Pt(-2.9f, 1.7f)));
            Assert.Equal(Evento.LanternaAcesa, s.Lancar(Feitico.Faisca, new Pt(0, 1.6f)));
            Assert.Equal(Evento.LanternaAcesa, s.Lancar(Feitico.Faisca, new Pt(2.6f, 1.4f)));
            Assert.Equal(Evento.PuzzleResolvido, s.Lancar(Feitico.Faisca, new Pt(-2.9f, 1.7f)));
            Assert.True(s.Resolvida);
        }

        [Fact]
        public void FeiticoLongeDoAlvoNaoFazNada()
        {
            var s = new Sala(1);
            Assert.Equal(Evento.SemEfeito, s.Lancar(Feitico.Faisca, new Pt(0, -7)));
            var s2 = new Sala(2);
            Assert.Equal(Evento.SemEfeito, s2.Lancar(Feitico.Raiz, new Pt(0, 7)));
            Assert.Equal(Evento.SemEfeito, s2.Lancar(Feitico.Faisca, new Pt(0, 0.2f)));
        }

        [Fact]
        public void Sala2_RaizSobreOVaoViraPonteEAbreAPorta()
        {
            var s = new Sala(2);
            Assert.Equal(Evento.PuzzleResolvido, s.Lancar(Feitico.Raiz, Sala.Centro(Em(Feitico.Raiz, 0.5f, 0))));
            Assert.True(s.Resolvida);
        }

        /// <summary>G5: as pistas e os alvos ficam dentro da tela, fora do HUD (topo acima de 8,4).</summary>
        [Fact]
        public void G5_AlvosDentroDaTela()
        {
            foreach (var n in new[] { 1, 2 })
                foreach (var a in new Sala(n).Alvos)
                {
                    Assert.InRange(a.X, -4f, 4f);
                    Assert.InRange(a.Y, -8.5f, 8.4f);
                }
        }

        [Fact]
        public void TravessiaVaiDaSala1AoCombateEDepoisASala2()
        {
            var t = new Travessia();
            Assert.Equal(Etapa.Sala, t.Atual); Assert.Equal(1, t.NumeroDaSala);
            Assert.Equal(Feitico.Faisca, t.Ensina);
            Assert.Equal(Etapa.Combate, t.Avancar());
            Assert.Contains(Feitico.Faisca, t.Conhecidas);
            Assert.Equal(Feitico.Raio, t.Ensina);
            Assert.Equal(Etapa.Sala, t.Avancar()); Assert.Equal(2, t.NumeroDaSala);
            Assert.Equal(Etapa.Fim, t.Avancar());
        }
    }
}
