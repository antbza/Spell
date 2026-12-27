using System;
using System.Collections.Generic;

namespace Spell.Core
{
    /// <summary>Os 27 monstros do folclore brasileiro (spec 005, R5). A ordem é a da tabela da spec.</summary>
    public enum Monstro
    {
        Saci, Curupira, MulaSemCabeca, Pisadeira, Boto, PeDeGarrafa, Romaozinho, MaoDeCabelo, BichoPapao,
        PapaFigo, Bradador, CabecaDeCuia,
        Iara, Boitata, Caipora, Lobisomem, CorpoSeco, MatintaPerera, Capelobo, Labatut, Ipupiara, Alamoa,
        CobraNorato, MaeDoOuro,
        Cuca, Mapinguari, Boiuna
    }

    public enum Classe { Comum, Forte, Chefe }

    public class Especie
    {
        public Monstro Tipo;
        public string Nome, Lenda, Jeito;
        public Classe Classe;
        public int Regiao;
        /// <summary>Magias fixas (os comuns sempre pedem as mesmas).</summary>
        public Feitico[] Fixas;
        /// <summary>Para fortes e chefes: quantas magias e de que níveis, sorteadas entre as já conquistadas.</summary>
        public int Quantas, NivelMin = 1, NivelMax = 1;
        /// <summary>Magias que sempre entram na fila sorteada (por exemplo, a Faísca da Cuca).</summary>
        public Feitico[] Obrigatorias = new Feitico[0];
        /// <summary>Velocidade em relação à da onda.</summary>
        public float Ritmo = 1;
        /// <summary>Já tem comportamento e arte no jogo (primeiro jogável).</summary>
        public bool Pronto;

        public int TotalDeMagias { get { return Fixas != null ? Fixas.Length : Quantas; } }
    }

    public static class Bestiario
    {
        public static readonly List<Especie> Todas = new List<Especie>();
        static readonly Dictionary<Monstro, Especie> porTipo = new Dictionary<Monstro, Especie>();

        static void C(Monstro t, string nome, int regiao, string lenda, string jeito, float ritmo, bool pronto, params Feitico[] fixas)
        {
            Add(new Especie { Tipo = t, Nome = nome, Classe = Classe.Comum, Regiao = regiao, Lenda = lenda, Jeito = jeito, Ritmo = ritmo, Pronto = pronto, Fixas = fixas });
        }

        static void F(Monstro t, string nome, Classe c, int regiao, string lenda, string jeito, float ritmo, bool pronto, int quantas, int min, int max, params Feitico[] obrigatorias)
        {
            Add(new Especie { Tipo = t, Nome = nome, Classe = c, Regiao = regiao, Lenda = lenda, Jeito = jeito, Ritmo = ritmo, Pronto = pronto, Quantas = quantas, NivelMin = min, NivelMax = max, Obrigatorias = obrigatorias });
        }

        static void Add(Especie e) { Todas.Add(e); porTipo[e.Tipo] = e; }

        public static Especie De(Monstro t) { return porTipo[t]; }

        static Bestiario()
        {
            // Comuns: uma ou duas magias simples, sempre as mesmas.
            C(Monstro.Saci, "Saci", 1, "Menino de uma perna e gorro vermelho que vira redemoinho.", "pula de um lado do corredor para o outro e some num redemoinho", 1f, true, Feitico.Corte);
            C(Monstro.Curupira, "Curupira", 1, "Protetor da mata, de pés virados para trás.", "anda de costas e finge recuar antes de avançar", 1f, true, Feitico.Lanca);
            C(Monstro.MulaSemCabeca, "Mula sem cabeça", 1, "Mula que corre soltando fogo pelo pescoço.", "corre reto e rápida", 1.5f, true, Feitico.Asa);
            C(Monstro.Pisadeira, "Pisadeira", 1, "Velha que senta no peito de quem dorme.", "para e dá um bote; perto da jogadora, o traço treme", 0.9f, true, Feitico.Arco, Feitico.Corte);
            C(Monstro.Boto, "Boto", 2, "Boto que vira moço nas festas à beira do rio.", "mergulha nas salas inundadas e reaparece mais perto", 1f, false, Feitico.Arco);
            C(Monstro.PeDeGarrafa, "Pé de garrafa", 2, "Ser da mata que deixa pegadas de fundo de garrafa.", "aparece onde surgem pegadas no chão", 1f, false, Feitico.Corte, Feitico.Lanca);
            C(Monstro.Romaozinho, "Romãozinho", 2, "Menino travesso que atira pedras.", "para e atira uma pedra com símbolo próprio", 0.9f, false, Feitico.Asa);
            C(Monstro.MaoDeCabelo, "Mão de cabelo", 2, "Mão que sai do escuro e puxa quem não dorme.", "sai da parede perto da jogadora, lenta", 0.6f, false, Feitico.Laco);
            C(Monstro.BichoPapao, "Bicho-papão", 2, "Vulto que some no escuro.", "o corpo só aparece na luz; a placa fica sempre visível", 1f, false, Feitico.Gancho);
            C(Monstro.PapaFigo, "Papa-figo", 3, "Velho do saco que ronda as cidades.", "derrotado, o saco solta dois monstrinhos", 0.8f, false, Feitico.Raio);
            C(Monstro.Bradador, "Bradador", 3, "Alma que grita nas matas à noite.", "o grito faz as placas tremerem", 1f, false, Feitico.Onda, Feitico.Corte);
            C(Monstro.CabecaDeCuia, "Cabeça de cuia", 3, "Pescador cabeçudo do rio Parnaíba.", "sai da água e dá uma investida curta", 1.1f, false, Feitico.Arco, Feitico.Gancho);
            // Fortes: duas a quatro magias, uma delas mais complexa.
            F(Monstro.Iara, "Iara", Classe.Forte, 1, "Mãe-d'água que encanta com o canto.", "o canto espelha os símbolos dos vizinhos", 0.9f, false, 2, 2, 2);
            F(Monstro.Boitata, "Boitatá", Classe.Forte, 1, "Cobra de fogo que protege os campos.", "corpo comprido, uma magia por pedaço do corpo", 0.75f, true, 4, 1, 2);
            F(Monstro.Caipora, "Caipora", Classe.Forte, 2, "Protetora dos bichos, montada num porco-do-mato.", "chama dois bichos menores", 0.9f, false, 2, 2, 3);
            F(Monstro.Lobisomem, "Lobisomem", Classe.Forte, 2, "Homem que vira lobo na lua cheia.", "fica mais rápido sob a luz das lanternas", 1.1f, false, 2, 2, 2);
            F(Monstro.CorpoSeco, "Corpo-seco", Classe.Forte, 2, "Morto que a terra rejeitou.", "só cai com magia de nível 3", 0.8f, false, 1, 3, 3);
            F(Monstro.MatintaPerera, "Matinta Perera", Classe.Forte, 2, "Velha do assobio que vira pássaro.", "o assobio troca o símbolo dela uma vez", 1f, false, 1, 2, 2);
            F(Monstro.Capelobo, "Capelobo", Classe.Forte, 3, "Corpo de homem e focinho de anta.", "devolve uma magia a um vizinho de tempos em tempos", 0.9f, false, 2, 2, 3);
            F(Monstro.Labatut, "Labatut", Classe.Forte, 3, "Gigante de um olho só do sertão.", "lento, com três símbolos", 0.6f, false, 3, 1, 3);
            F(Monstro.Ipupiara, "Ipupiara", Classe.Forte, 3, "Homem-peixe do litoral nas crônicas antigas.", "avança em zigue-zague", 1f, false, 2, 2, 2);
            F(Monstro.Alamoa, "Alamoa", Classe.Forte, 3, "Moça de luz das ilhas.", "clarão que ofusca a tela; as placas continuam visíveis", 0.9f, false, 1, 3, 3);
            F(Monstro.CobraNorato, "Cobra Norato", Classe.Forte, 3, "Rapaz encantado em cobra no Pará.", "alterna a magia pedida de tempos em tempos", 0.9f, false, 1, 2, 3);
            F(Monstro.MaeDoOuro, "Mãe do ouro", Classe.Forte, 3, "Bola de fogo que guarda tesouros.", "voa por cima dos muros, fora dos corredores", 1.3f, false, 1, 3, 3);
            // Chefes: sequência longa, com magias complexas.
            F(Monstro.Cuca, "Cuca", Classe.Chefe, 1, "Bruxa-jacaré do caldeirão.", "chama Sacis e pede uma sequência; se demorar, uma magia volta", 0.4f, true, 4, 1, 3, Feitico.Faisca, Feitico.Faisca);
            F(Monstro.Mapinguari, "Mapinguari", Classe.Chefe, 2, "Gigante peludo com a boca na barriga.", "o rugido embaralha a ordem da sequência", 0.3f, false, 5, 3, 4);
            F(Monstro.Boiuna, "Boiúna", Classe.Chefe, 3, "Cobra grande do mar e dos rios.", "mergulha e surge em pontos diferentes; a luta mais longa", 0.3f, false, 6, 3, 4);
        }

        /// <summary>Sorteia a fila de magias de um monstro entre as já conhecidas.</summary>
        public static Feitico[] Sortear(Especie e, ICollection<Feitico> conhecidas, Random r)
        {
            if (e.Fixas != null) return (Feitico[])e.Fixas.Clone();
            var fila = new List<Feitico>(e.Obrigatorias);
            var opcoes = new List<Feitico>();
            foreach (var f in conhecidas) { int n = Simbolos.Nivel(f); if (n >= e.NivelMin && n <= e.NivelMax) opcoes.Add(f); }
            if (opcoes.Count == 0) throw new InvalidOperationException(e.Nome + " não tem magia conhecida entre os níveis " + e.NivelMin + " e " + e.NivelMax);
            while (fila.Count < e.Quantas) fila.Insert(r.Next(fila.Count + 1), opcoes[r.Next(opcoes.Count)]);
            // Duas iguais seguidas viram uma só no desenho: evita repetir a anterior quando houver escolha.
            for (int i = 1; i < fila.Count; i++)
                if (fila[i] == fila[i - 1] && opcoes.Count > 1 && Array.IndexOf(e.Obrigatorias, fila[i]) < 0)
                    while (fila[i] == fila[i - 1]) fila[i] = opcoes[r.Next(opcoes.Count)];
            return fila.ToArray();
        }
    }
}
