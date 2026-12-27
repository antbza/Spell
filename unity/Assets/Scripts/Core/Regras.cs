using System;

namespace Spell.Core
{
    public enum Evento
    {
        Nada, SemEfeito,
        AguaDesceu, LanternaMolhada, LanternaAcesa, OrdemErrada, PuzzleResolvido,
        ConchaVirou, ConchaFechou, BateuNaConcha, AcertouCriatura, CriaturaVencida,
        EscudoErguido, AtaqueBloqueado, CristalDevolvido, HeroiFerido, HeroiVencido,
        PonteCresceu, AlvoFeito
    }

    /// <summary>Puzzle: baixar a água com Redemoinho e acender as lanternas na ordem do mural.</summary>
    public class PuzzleLanternas
    {
        public int Agua = 2;
        public readonly bool[] Acesa = new bool[3];
        /// <summary>Ordem certa, da primeira à última lanterna.</summary>
        public readonly int[] Ordem = { 1, 2, 0 };
        public int Acesas;
        public bool Resolvido { get { return Acesas == Ordem.Length; } }

        public Evento Lancar(Feitico f, int lanterna)
        {
            if (Resolvido) return Evento.Nada;
            if (f == Feitico.Redemoinho)
            {
                if (Agua == 0) return Evento.SemEfeito;
                Agua--;
                return Evento.AguaDesceu;
            }
            if (f != Feitico.Faisca || Acesa[lanterna]) return Evento.SemEfeito;
            if (Agua > 0) return Evento.LanternaMolhada;
            if (Ordem[Acesas] != lanterna)
            {
                for (int i = 0; i < Acesa.Length; i++) Acesa[i] = false;
                Acesas = 0;
                return Evento.OrdemErrada;
            }
            Acesa[lanterna] = true;
            Acesas++;
            return Resolvido ? Evento.PuzzleResolvido : Evento.LanternaAcesa;
        }
    }

    public enum Criatura { Cascudo, CuspeSal }

    /// <summary>Regras do combate contra uma criatura. Os números de balanceamento ficam aqui.</summary>
    public class Combate
    {
        public const int CoracoesMax = 5;
        public const float FolegoMax = 100, FolegoPorSegundo = 10;
        public const float DuracaoEscudo = 6, DuracaoVirado = 9;

        public readonly Criatura Criatura;
        public readonly int VidaMax = 6;
        public int Vida = 6;
        public int Coracoes;
        public float Folego = FolegoMax;
        public float Escudo, Virado;
        /// <summary>Aviso do ataque, de 0 a 1. Em 1 a criatura ataca.</summary>
        public float Aviso;
        public bool Venceu { get { return Vida <= 0; } }
        public bool Perdeu { get { return Coracoes <= 0; } }

        public Combate(Criatura criatura, int coracoes) { Criatura = criatura; Coracoes = coracoes; }

        public float TempoDoAviso { get { return Criatura == Criatura.Cascudo ? 11f : 9f; } }

        public static float Custo(Feitico f) { return f == Feitico.Redemoinho ? 25 : 15; }

        public Evento Passar(float dt)
        {
            if (Venceu || Perdeu) return Evento.Nada;
            Folego = Math.Min(FolegoMax, Folego + FolegoPorSegundo * dt);
            Escudo = Math.Max(0, Escudo - dt);
            if (Virado > 0)
            {
                Virado -= dt;
                if (Virado > 0) return Evento.Nada;
                Virado = 0;
                return Evento.ConchaFechou;
            }
            Aviso += dt / TempoDoAviso;
            if (Aviso < 1) return Evento.Nada;
            Aviso = 0;
            if (Escudo > 0)
            {
                Escudo = 0;
                if (Criatura != Criatura.CuspeSal) return Evento.AtaqueBloqueado;
                Vida -= 2;
                return Venceu ? Evento.CriaturaVencida : Evento.CristalDevolvido;
            }
            Coracoes--;
            return Perdeu ? Evento.HeroiVencido : Evento.HeroiFerido;
        }

        public bool TemFolego(Feitico f) { return Folego >= Custo(f); }

        public Evento Lancar(Feitico f, bool forte)
        {
            if (Venceu || Perdeu || !TemFolego(f)) return Evento.Nada;
            Folego -= Custo(f);
            switch (f)
            {
                case Feitico.Casco:
                    Escudo = DuracaoEscudo * (forte ? 1.5f : 1f);
                    return Evento.EscudoErguido;
                case Feitico.Redemoinho:
                    if (Criatura != Criatura.Cascudo) return Evento.SemEfeito;
                    Virado = DuracaoVirado * (forte ? 1.5f : 1f);
                    Aviso = 0;
                    return Evento.ConchaVirou;
                default:
                    if (Criatura == Criatura.Cascudo && Virado <= 0) return Evento.BateuNaConcha;
                    Vida -= forte ? 2 : 1;
                    return Venceu ? Evento.CriaturaVencida : Evento.AcertouCriatura;
            }
        }
    }
}
