using System;
using System.Collections.Generic;

namespace Spell.Core
{
    public enum TipoAlvo { Lanterna, Agua, Vao, Sino, Escuro, Pedras }

    /// <summary>Objeto da sala que reage a um feitiço desenhado sobre ele.</summary>
    public class Alvo
    {
        public TipoAlvo Tipo;
        public float X, Y;
        public int Indice;
        /// <summary>Precisa estar feito para a porta abrir.</summary>
        public bool Necessario = true;
        public bool Feito;

        public static Feitico FeiticoDe(TipoAlvo t)
        {
            switch (t)
            {
                case TipoAlvo.Lanterna: return Feitico.Faisca;
                case TipoAlvo.Agua: return Feitico.Redemoinho;
                case TipoAlvo.Vao: return Feitico.Raiz;
                case TipoAlvo.Sino: return Feitico.Eco;
                case TipoAlvo.Escuro: return Feitico.Clarao;
                default: return Feitico.Casco;
            }
        }
    }

    /// <summary>
    /// Sala do labirinto (spec 005). O feitiço age no lugar onde foi desenhado: vale o objeto mais
    /// próximo do centro do desenho que aquele feitiço afeta, até <see cref="Alcance"/> de distância.
    /// </summary>
    public class Sala
    {
        public const float Alcance = 2.6f;
        public readonly int Numero;
        public readonly List<Alvo> Alvos = new List<Alvo>();
        /// <summary>Só a Sala 1: o puzzle das lanternas de antes, agora desenhando sobre elas.</summary>
        public readonly PuzzleLanternas Lanternas;
        bool aberta;

        public Sala(int numero)
        {
            Numero = numero;
            if (numero == 1)
            {
                // A água saiu da Sala 1 (volta na Sala 7, com o Redemoinho): só as lanternas, na ordem do mural.
                Lanternas = new PuzzleLanternas { Agua = 0 };
                for (int i = 0; i < 3; i++) Alvos.Add(new Alvo { Tipo = TipoAlvo.Lanterna, X = -2.8f + 2.8f * i, Y = 1.6f, Indice = i });
            }
            else
            {
                Alvos.Add(new Alvo { Tipo = TipoAlvo.Vao, X = 0, Y = 0.2f });
            }
        }

        public bool Resolvida { get { return aberta; } }

        /// <summary>Centro do desenho: a média dos pontos.</summary>
        public static Pt Centro(List<List<Pt>> desenho)
        {
            double x = 0, y = 0; int n = 0;
            foreach (var l in desenho) foreach (var p in l) { x += p.X; y += p.Y; n++; }
            return n == 0 ? new Pt(0, 0) : new Pt((float)(x / n), (float)(y / n));
        }

        public Alvo Escolher(Feitico f, Pt centro)
        {
            Alvo melhor = null; float m = Alcance * Alcance;
            foreach (var a in Alvos)
            {
                if (Alvo.FeiticoDe(a.Tipo) != f) continue;
                // A água é uma faixa larga: vale a altura, não o lado.
                float dx = a.Tipo == TipoAlvo.Agua ? 0 : a.X - centro.X, dy = a.Y - centro.Y, d = dx * dx + dy * dy;
                if (d <= m) { m = d; melhor = a; }
            }
            return melhor;
        }

        public Evento Lancar(Feitico f, Pt centro)
        {
            if (aberta) return Evento.Nada;
            var alvo = Escolher(f, centro);
            if (alvo == null) return Evento.SemEfeito;
            Evento e;
            if (Lanternas != null)
            {
                e = Lanternas.Lancar(f, alvo.Tipo == TipoAlvo.Lanterna ? alvo.Indice : 0);
                for (int i = 0; i < 3; i++) Alvos[i].Feito = Lanternas.Acesa[i];
                aberta = Lanternas.Resolvido;
                return e;
            }
            if (alvo.Feito) return Evento.SemEfeito;
            alvo.Feito = true;
            aberta = true;
            foreach (var a in Alvos) if (a.Necessario && !a.Feito) aberta = false;
            e = alvo.Tipo == TipoAlvo.Vao ? Evento.PonteCresceu : Evento.AlvoFeito;
            return aberta ? Evento.PuzzleResolvido : e;
        }
    }

    public enum Etapa { Sala, Combate, Fim }

    /// <summary>Um passo da aventura: uma sala com puzzle ou um combate no corredor, e a magia que ele ensina.</summary>
    public class Passo
    {
        public Etapa Etapa;
        public int Numero, Regiao;
        /// <summary>Magia conquistada ao vencer este passo (ou nenhuma).</summary>
        public Feitico? Ensina;
        /// <summary>Monstros novos que aparecem neste combate.</summary>
        public Monstro[] Novos = new Monstro[0];
    }

    /// <summary>As 9 salas e os combates entre elas (spec 005, R2 e R6). É dado: a ordem de conquista das magias.</summary>
    public static class Aventura
    {
        public static readonly Feitico[] DoInicio = { Feitico.Corte, Feitico.Lanca, Feitico.Asa, Feitico.Arco };

        static Passo S(int n, int r, Feitico? f) { return new Passo { Etapa = Etapa.Sala, Numero = n, Regiao = r, Ensina = f }; }
        static Passo C(int n, int r, Feitico? f, params Monstro[] novos) { return new Passo { Etapa = Etapa.Combate, Numero = n, Regiao = r, Ensina = f, Novos = novos }; }

        public static readonly Passo[] Passos =
        {
            S(1, 1, Feitico.Faisca),
            C(1, 1, Feitico.Raio, Monstro.Saci, Monstro.Curupira, Monstro.MulaSemCabeca, Monstro.Pisadeira, Monstro.Boitata, Monstro.Cuca),
            S(2, 1, Feitico.Raiz),
            S(3, 1, Feitico.Onda),
            C(2, 2, Feitico.Gancho, Monstro.Iara, Monstro.Boto, Monstro.PeDeGarrafa, Monstro.Romaozinho, Monstro.Caipora),
            S(4, 2, Feitico.Laco),
            C(3, 2, null, Monstro.MaoDeCabelo, Monstro.BichoPapao, Monstro.Lobisomem, Monstro.MatintaPerera),
            S(5, 2, Feitico.Clarao),
            C(4, 2, Feitico.Casco, Monstro.CorpoSeco, Monstro.Mapinguari),
            S(6, 3, Feitico.Eco),
            C(5, 3, Feitico.Estrela, Monstro.PapaFigo, Monstro.Bradador, Monstro.CabecaDeCuia, Monstro.Capelobo, Monstro.Labatut, Monstro.Alamoa),
            S(7, 3, Feitico.Redemoinho),
            C(6, 3, null, Monstro.Ipupiara, Monstro.CobraNorato, Monstro.MaeDoOuro),
            S(8, 3, Feitico.No),
            S(9, 3, null),
            C(7, 3, null, Monstro.Boiuna),
        };

        /// <summary>Magias já conquistadas antes do passo k.</summary>
        public static HashSet<Feitico> ConhecidasAntes(int k)
        {
            var r = new HashSet<Feitico>(DoInicio);
            for (int i = 0; i < k && i < Passos.Length; i++) if (Passos[i].Ensina.HasValue) r.Add(Passos[i].Ensina.Value);
            return r;
        }
    }

    /// <summary>A travessia do primeiro jogável: Sala 1, combate no corredor, Sala 2.</summary>
    public class Travessia
    {
        public static readonly Etapa[] Ordem = { Etapa.Sala, Etapa.Combate, Etapa.Sala, Etapa.Fim };
        public int Passo;
        public int NumeroDaSala { get { int n = 0; for (int i = 0; i <= Passo && i < Ordem.Length; i++) if (Ordem[i] == Etapa.Sala) n++; return n; } }
        public Etapa Atual { get { return Ordem[Math.Min(Passo, Ordem.Length - 1)]; } }
        /// <summary>Magias conquistadas até aqui (as do início mais as dos passos vencidos).</summary>
        public HashSet<Feitico> Conhecidas { get { return Aventura.ConhecidasAntes(Passo); } }
        /// <summary>Magia que o passo atual ensina ao ser vencido.</summary>
        public Feitico? Ensina { get { return Passo < Aventura.Passos.Length && Atual != Etapa.Fim ? Aventura.Passos[Passo].Ensina : null; } }
        public Etapa Avancar() { if (Passo < Ordem.Length - 1) Passo++; return Atual; }
    }
}