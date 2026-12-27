using System;
using System.Collections.Generic;

namespace Spell.Core
{
    public enum EventoCorredor
    {
        Nada, Acertou, AcertouForte, Falhou, SemAlvo, Derrotado, MagiaVoltou, Chamou, Apresentou,
        LanternaApagada, LanternaProtegida, OndaComecou, OndaVencida, Vitoria, Derrota
    }

    /// <summary>Um monstro andando no corredor, com a fila de magias que pede.</summary>
    public class Inimigo
    {
        public int Id;
        public Especie Especie;
        public Monstro Tipo { get { return Especie.Tipo; } }
        public float X0, X, Y, Velocidade, Idade, UltimoAcerto;
        public readonly List<Feitico> Fila = new List<Feitico>();
        public int Indice;
        public bool Derrotado, Sumido, Apresentado;
        /// <summary>Segundos parado por Raiz ou Eco.</summary>
        public float Preso;

        public Feitico Proxima { get { return Fila[Math.Min(Indice, Fila.Count - 1)]; } }
        public int Restantes { get { return Fila.Count - Indice; } }
        public bool Vivo { get { return !Derrotado; } }

        /// <summary>
        /// Placa com as magias que faltam, numa linha: a próxima em tamanho cheio e as seguintes menores.
        /// Fica sempre dentro da tela e abaixo do HUD.
        /// </summary>
        public void Placa(out float cx, out float cy, out float largura, out float altura)
        {
            int n = Math.Max(1, Restantes);
            float v = CombateNoCorredor.VaoDaPlaca;
            largura = CombateNoCorredor.LadoDaPlaca + (n - 1) * CombateNoCorredor.LadoMenor + (n + 1) * v;
            altura = CombateNoCorredor.LadoDaPlaca + 2 * v;
            float meia = CombateNoCorredor.MeiaLargura - largura / 2;
            cx = Math.Max(-meia, Math.Min(meia, X));
            cy = Math.Min(Y + CombateNoCorredor.AlturaDoCorpo + altura / 2, CombateNoCorredor.TopoDasPlacas - altura / 2);
        }
    }

    public struct Entrada
    {
        public Monstro Tipo;
        public float X;
        /// <summary>Primeira vez deste tipo: entra com o corredor vazio e mostra o nome e a lenda.</summary>
        public bool Apresenta;
    }

    public class OndaDoCorredor
    {
        public float Velocidade = 1, Intervalo = 2.5f;
        public int Maximo = 3;
        public readonly List<Entrada> Entradas = new List<Entrada>();

        /// <summary>Peso para a curva de dificuldade: níveis das magias vezes a velocidade de cada entrada.</summary>
        public float Peso
        {
            get
            {
                float p = 0;
                foreach (var e in Entradas)
                {
                    var s = Bestiario.De(e.Tipo);
                    float niveis = 0;
                    if (s.Fixas != null) foreach (var f in s.Fixas) niveis += Simbolos.Nivel(f);
                    else niveis = s.Quantas * (s.NivelMin + s.NivelMax) / 2f;
                    p += niveis * Velocidade * s.Ritmo;
                }
                return p / Intervalo * 2.5f;
            }
        }
    }

    /// <summary>Tabelas de ondas. É dado: mude aqui para deixar mais fácil ou mais difícil.</summary>
    public static class Ondas
    {
        public const int PorFase = 8;

        static OndaDoCorredor O(float v, float intervalo, int maximo, Random r, params Monstro[] m)
        {
            var o = new OndaDoCorredor { Velocidade = v, Intervalo = intervalo, Maximo = maximo };
            foreach (var t in m) o.Entradas.Add(new Entrada { Tipo = t, X = (float)(r.NextDouble() * 2 - 1) * 2.6f });
            return o;
        }

        /// <summary>O combate da região 1 (primeiro jogável): oito ondas, com a Cuca no fim.</summary>
        public static List<OndaDoCorredor> Regiao1(int semente = 1)
        {
            var r = new Random(semente);
            const Monstro S = Monstro.Saci, C = Monstro.Curupira, M = Monstro.MulaSemCabeca, P = Monstro.Pisadeira, B = Monstro.Boitata;
            var l = new List<OndaDoCorredor>
            {
                O(1.00f, 2.4f, 2, r, S, S, S, S, S),
                O(1.05f, 2.2f, 3, r, C, S, C, S, C, S),
                O(1.10f, 2.0f, 3, r, M, S, C, S, M, C),
                O(1.15f, 1.8f, 4, r, P, S, M, C, P, S, M),
                O(1.10f, 1.8f, 4, r, S, C, M, S, C, S),                       // respiro
                O(1.20f, 1.7f, 5, r, B, S, C, M, P, S, M, C),
                O(1.25f, 1.3f, 6, r, M, S, B, C, P, M, S, C, M),
                O(1.20f, 1.4f, 5, r, Monstro.Cuca, S, M, C, S, P, M, S),
            };
            MarcarApresentacoes(l);
            return l;
        }

        /// <summary>A primeira entrada de cada tipo vira apresentação.</summary>
        public static void MarcarApresentacoes(List<OndaDoCorredor> l)
        {
            var vistos = new HashSet<Monstro>();
            foreach (var o in l)
                for (int i = 0; i < o.Entradas.Count; i++)
                {
                    var e = o.Entradas[i];
                    e.Apresenta = vistos.Add(e.Tipo);
                    o.Entradas[i] = e;
                }
        }
    }

    public class ResultadoDoCorredor
    {
        public EventoCorredor Evento;
        public Avaliacao Avaliacao;
        public int Acertados, Derrotados, Pontos;
        public readonly List<int> Ids = new List<int>();
    }

    /// <summary>
    /// Combate no corredor do labirinto (spec 005, R3 e R4). Os monstros entram pelo fundo e andam até a jogadora;
    /// desenhar a próxima magia de um monstro tira essa magia da placa de todos que a pedem agora.
    /// Coordenadas da tela do jogo: x de -4,5 a 4,5, y de -10 a 10, com y para cima.
    /// </summary>
    public class CombateNoCorredor
    {
        public const int LanternasMax = 3;
        public const float Entrada = 5.4f, Chegada = -5.2f, TempoLento = 0.6f, Pausa = 2f, LimiteX = 2.9f;
        public const float LadoDaPlaca = 1.6f, LadoMenor = 1.0f, VaoDaPlaca = 0.12f, AlturaDoCorpo = 2.0f, TopoDasPlacas = 8.3f, MeiaLargura = 4.4f;
        public const float EsperaDoChefe = 6f, ChamadoDaCuca = 8f, TempoDaApresentacao = 6f, TremorDaPisadeira = 8;

        public readonly List<OndaDoCorredor> Tabela;
        public readonly List<Inimigo> Inimigos = new List<Inimigo>();
        public readonly List<EventoCorredor> Eventos = new List<EventoCorredor>();
        public readonly HashSet<Feitico> Conhecidas;
        public int Lanternas = LanternasMax, Onda = -1, Pontos, Derrotados, Escudos, MaiorCombo, MaxNaTela;
        public float RelogioDaOnda, Espera = Pausa, DesdeAUltima = 99, Relogio;
        /// <summary>Monstro sendo apresentado agora (nome e lenda na tela).</summary>
        public Inimigo EmApresentacao;
        float apresentando;
        int proxima, ids;
        readonly Random sorte;

        public bool Perdeu { get { return Lanternas <= 0; } }
        public bool Venceu { get { return Onda >= Tabela.Count; } }
        public bool Acabou { get { return Perdeu || Venceu; } }
        public int Vivos { get { int n = 0; foreach (var i in Inimigos) if (i.Vivo) n++; return n; } }
        public OndaDoCorredor OndaAtual { get { return Onda >= 0 && Onda < Tabela.Count ? Tabela[Onda] : null; } }

        /// <summary>Uma Pisadeira perto da jogadora deixa o traço tremido: o desenho vale um pouco menos.</summary>
        public bool Tremendo { get { foreach (var i in Inimigos) if (i.Vivo && i.Tipo == Monstro.Pisadeira && i.Y < -1.5f) return true; return false; } }

        public static readonly Feitico[] DoPrimeiroJogavel = { Feitico.Corte, Feitico.Lanca, Feitico.Asa, Feitico.Arco, Feitico.Faisca };

        public CombateNoCorredor(List<OndaDoCorredor> tabela = null, IEnumerable<Feitico> conhecidas = null, int semente = 7)
        {
            Tabela = tabela ?? Ondas.Regiao1();
            Conhecidas = new HashSet<Feitico>(conhecidas ?? DoPrimeiroJogavel);
            sorte = new Random(semente);
        }

        public static float Escala(bool desenhando) { return desenhando ? TempoLento : 1f; }

        /// <summary>Avança o tempo (dt real). Devolve os eventos do passo.</summary>
        public List<EventoCorredor> Passar(float dt, bool desenhando)
        {
            Eventos.Clear();
            if (Acabou) return Eventos;
            float w = dt * Escala(desenhando);
            Relogio += w;
            Inimigos.RemoveAll(i => i.Derrotado);

            if (Onda < 0 || (proxima >= Tabela[Onda].Entradas.Count && Vivos == 0))
            {
                Espera -= w;
                if (Espera > 0) return Eventos;
                if (Onda >= 0) Eventos.Add(EventoCorredor.OndaVencida);
                Onda++;
                if (Venceu) { Eventos.Add(EventoCorredor.Vitoria); return Eventos; }
                proxima = 0; RelogioDaOnda = 0; Espera = Pausa; DesdeAUltima = 99;
                Eventos.Add(EventoCorredor.OndaComecou);
            }

            var onda = Tabela[Onda];
            RelogioDaOnda += w; DesdeAUltima += w;
            if (EmApresentacao != null && (EmApresentacao.Derrotado || !Inimigos.Contains(EmApresentacao) || (apresentando += w) >= TempoDaApresentacao)) EmApresentacao = null;
            if (proxima < onda.Entradas.Count)
            {
                var e = onda.Entradas[proxima];
                bool pode = DesdeAUltima >= onda.Intervalo && Vivos < onda.Maximo && EmApresentacao == null;
                if (e.Apresenta) pode &= Vivos == 0;
                if (pode) { Soltar(e, onda); proxima++; }
            }

            for (int k = Inimigos.Count - 1; k >= 0; k--)
            {
                var i = Inimigos[k];
                i.Idade += w;
                Mover(i, w, onda);
                if (i.Y <= Chegada)
                {
                    Inimigos.RemoveAt(k);
                    if (i == EmApresentacao) EmApresentacao = null;
                    if (Escudos > 0) { Escudos--; Eventos.Add(EventoCorredor.LanternaProtegida); continue; }
                    Lanternas--;
                    Eventos.Add(EventoCorredor.LanternaApagada);
                    if (Perdeu) { Eventos.Add(EventoCorredor.Derrota); return Eventos; }
                }
            }
            MaxNaTela = Math.Max(MaxNaTela, Vivos);
            return Eventos;
        }

        void Mover(Inimigo i, float w, OndaDoCorredor onda)
        {
            if (i.Preso > 0) { i.Preso -= w; return; }
            float v = i.Velocidade, t = i.Idade;
            switch (i.Tipo)
            {
                case Monstro.Saci:
                    // A cada 2,8 s some 0,6 s num redemoinho e reaparece do outro lado, um pouco à frente.
                    float c = t % 2.8f;
                    bool sumido = c > 2.2f;
                    if (i.Sumido && !sumido) { i.X0 = Math.Max(-LimiteX, Math.Min(LimiteX, -i.X0 * 0.8f)); i.Y -= 0.7f; }
                    i.Sumido = sumido;
                    i.X = i.X0;
                    if (!sumido) i.Y -= v * w;
                    break;
                case Monstro.Curupira:
                    // Finge recuar (pés virados) e depois avança mais rápido.
                    i.Y += (t % 3f < 0.7f ? 0.5f * v : -1.3f * v) * w;
                    i.X = i.X0 + 0.4f * (float)Math.Sin(t * 1.3f);
                    break;
                case Monstro.Pisadeira:
                    // Anda, para, e dá um bote.
                    float p = t % 2.6f;
                    i.Y -= (p < 1.4f ? 0.8f : p < 2.1f ? 0 : 2.6f) * v * w;
                    break;
                case Monstro.Boitata:
                    i.Y -= v * w;
                    i.X = i.X0 + 0.9f * (float)Math.Sin(t * 1.4f);
                    break;
                case Monstro.Cuca:
                    i.Y -= v * w;
                    if (i.Indice > 0 && t - i.UltimoAcerto > EsperaDoChefe) { i.Indice--; i.UltimoAcerto = t; Eventos.Add(EventoCorredor.MagiaVoltou); }
                    if (t % ChamadoDaCuca < w && t > 1 && Vivos < onda.Maximo)
                    {
                        Soltar(new Entrada { Tipo = Monstro.Saci, X = Math.Max(-LimiteX, Math.Min(LimiteX, i.X + (sorte.NextDouble() < 0.5 ? -1.6f : 1.6f))) }, onda, i.Y - 0.5f);
                        Eventos.Add(EventoCorredor.Chamou);
                    }
                    break;
                default:
                    i.Y -= v * w;
                    i.X = i.X0;
                    break;
            }
        }

        void Soltar(Entrada e, OndaDoCorredor onda, float y = Entrada)
        {
            var s = Bestiario.De(e.Tipo);
            float x = Math.Max(-LimiteX, Math.Min(LimiteX, e.X));
            var i = new Inimigo { Id = ++ids, Especie = s, X0 = x, X = x, Y = y, Velocidade = onda.Velocidade * s.Ritmo, Apresentado = e.Apresenta };
            i.Fila.AddRange(Bestiario.Sortear(s, Conhecidas, sorte));
            Inimigos.Add(i);
            DesdeAUltima = 0;
            if (e.Apresenta) { EmApresentacao = i; apresentando = 0; Eventos.Add(EventoCorredor.Apresentou); }
            MaxNaTela = Math.Max(MaxNaTela, Vivos);
        }

        /// <summary>Magias pedidas agora (a próxima de cada monstro), para o Avaliador só comparar com o que está na tela.</summary>
        public List<Feitico> Pedidas()
        {
            var r = new List<Feitico>();
            foreach (var i in Inimigos) if (i.Vivo && !r.Contains(i.Proxima)) r.Add(i.Proxima);
            return r;
        }

        /// <summary>Avalia o desenho (um traço) só contra as magias pedidas e lança.</summary>
        public ResultadoDoCorredor Lancar(List<List<Pt>> desenho)
        {
            var pedidas = Pedidas();
            if (pedidas.Count == 0 || desenho.Count == 0) return new ResultadoDoCorredor { Evento = EventoCorredor.Nada };
            var a = Avaliador.Avaliar(desenho, pedidas);
            int p = a.Porcentagem - (Tremendo ? (int)TremorDaPisadeira : 0);
            var r = Lancar(a.Feitico, p);
            r.Avaliacao = a;
            return r;
        }

        public ResultadoDoCorredor Lancar(Feitico f, int porcentagem)
        {
            var r = new ResultadoDoCorredor { Evento = EventoCorredor.Nada };
            if (Acabou) return r;
            if (porcentagem < Avaliador.Minimo) { r.Evento = EventoCorredor.Falhou; return r; }
            var alvos = new List<Inimigo>();
            foreach (var i in Inimigos) if (i.Vivo && i.Proxima == f) alvos.Add(i);
            if (alvos.Count == 0) { r.Evento = EventoCorredor.SemAlvo; return r; }

            bool forte = porcentagem >= Avaliador.Forte;
            float mult = Math.Min(3f, 1f + 0.25f * (alvos.Count - 1)) * (forte ? 1.5f : 1f);
            int nivel = Simbolos.Nivel(f);
            foreach (var i in alvos)
            {
                i.Indice++; i.UltimoAcerto = i.Idade;
                r.Ids.Add(i.Id);
                r.Pontos += (int)(100 * nivel * mult);
                if (i.Restantes <= 0) { i.Derrotado = true; Derrotados++; r.Derrotados++; r.Pontos += (int)(50 * mult); }
            }
            Efeito(f, alvos);
            r.Acertados = alvos.Count;
            MaiorCombo = Math.Max(MaiorCombo, alvos.Count);
            Pontos += r.Pontos;
            r.Evento = forte ? EventoCorredor.AcertouForte : EventoCorredor.Acertou;
            return r;
        }

        // Efeitos das magias de nível 3 e 4 (spec 005, R2).
        void Efeito(Feitico f, List<Inimigo> alvos)
        {
            switch (f)
            {
                case Feitico.Raiz: case Feitico.Eco:
                    foreach (var i in Inimigos) if (i.Vivo) i.Preso = Math.Max(i.Preso, 1f);
                    break;
                case Feitico.Casco: Escudos++; break;
                case Feitico.Redemoinho:
                    foreach (var i in Inimigos) if (i.Vivo) i.Y = Math.Min(Entrada, i.Y + 2f);
                    break;
                case Feitico.Estrela:
                    foreach (var i in Inimigos)
                        if (i.Vivo && !alvos.Contains(i)) { i.Indice++; if (i.Restantes <= 0) { i.Derrotado = true; Derrotados++; } }
                    break;
            }
        }
    }
}
