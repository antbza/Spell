using System;
using System.Collections.Generic;
using Spell.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace Spell.Jogo
{
    /// <summary>
    /// Spec 005: travessia do labirinto em visão isométrica (Sala 1, combate no corredor, Sala 2), desenho na tela
    /// inteira em traço contínuo, conquista de magias e diário. As regras ficam no núcleo; aqui só se desenha.
    /// </summary>
    public partial class Jogo
    {
        // Pedra do labirinto (spec 004, seção 2.5D).
        static readonly Color PedraTopo = Cor("1A3A50"), PedraTopo2 = Cor("173447"), PedraEsq = Cor("10283A"), PedraDir = Cor("0D2131");
        static readonly Color Muro = Cor("21465E"), MuroEsq = Cor("14324A"), MuroDir = Cor("0F2638"), Buraco = Cor("050B10");

        static Color Cor(string hex) { Color c; ColorUtility.TryParseHtmlString("#" + hex, out c); return c; }

        Travessia travessia;
        bool emTravessia;
        Sala sala;
        CombateNoCorredor corredor;
        TracoLivre livre;
        Feitico? conquista;
        IList<Feitico> listaTreino = Simbolos.Todos;
        Action aoFimDoTreino;
        Transform cenaT, vivosT;
        readonly Dictionary<int, VistaInimigo> vistas = new Dictionary<int, VistaInimigo>();
        readonly List<KeyValuePair<Transform, float>> sumindo = new List<KeyValuePair<Transform, float>>();
        readonly List<KeyValuePair<LineRenderer, float>> aneis = new List<KeyValuePair<LineRenderer, float>>();
        TextMesh ondaT, pontosT, tremorT, apresentaNome, apresentaLenda;
        Transform apresentaT;
        readonly SpriteRenderer[] luzesSala = new SpriteRenderer[3], halosSala = new SpriteRenderer[3], luzesCorredor = new SpriteRenderer[3], halosCorredor = new SpriteRenderer[3];
        readonly SpriteRenderer[] marcasMural = new SpriteRenderer[3];

        class VistaInimigo
        {
            public Transform Corpo, Placa;
            public SortingGroup Grupo;
            public int Indice = -1;
            public Monstro Tipo;
        }

        static string Uso(Feitico f)
        {
            string e;
            switch (f)
            {
                case Feitico.Corte: e = "Um traço reto, deitado."; break;
                case Feitico.Lanca: e = "Um traço reto, em pé."; break;
                case Feitico.Asa: e = "Desce e sobe, como um V."; break;
                case Feitico.Arco: e = "Meia-lua, por cima."; break;
                case Feitico.Faisca: e = "Acende lanternas."; break;
                case Feitico.Raio: e = "Zigue-zague de quatro pernas."; break;
                case Feitico.Raiz: e = "Cresce raízes e prende os monstros."; break;
                case Feitico.Onda: e = "Um S em pé."; break;
                case Feitico.Gancho: e = "Sobe, desce na diagonal e sobe."; break;
                case Feitico.Laco: e = "Um laço no meio do traço."; break;
                case Feitico.Clarao: e = "Revela o caminho no escuro."; break;
                case Feitico.Casco: e = "Protege uma lanterna."; break;
                case Feitico.Eco: e = "Atordoa todos por um instante."; break;
                case Feitico.Estrela: e = "Tira uma magia de todos."; break;
                case Feitico.Redemoinho: e = "Empurra todos para trás."; break;
                default: e = "Desfaz a sequência de um chefe."; break;
            }
            return "Nível " + Simbolos.Nivel(f) + " · " + e;
        }

        // ---------- Travessia ----------

        void IniciarTravessia()
        {
            travessia = new Travessia(); emTravessia = true;
            SeguirTravessia();
        }

        void SeguirTravessia()
        {
            switch (travessia.Atual)
            {
                case Etapa.Sala: IniciarSala(travessia.NumeroDaSala); break;
                case Etapa.Combate: IniciarCorredor(); break;
                default: Fim("Você atravessou a primeira região!", Tema.Lanterna); break;
            }
        }

        /// <summary>Ao vencer um passo, a magia que ele ensina é conquistada, com um treino curto.</summary>
        void VencerPasso()
        {
            Feitico? f = emTravessia ? travessia.Ensina : null;
            if (emTravessia) travessia.Avancar();
            Action seguir = emTravessia ? (Action)SeguirTravessia : Titulo;
            if (f.HasValue) Conquista(f.Value, seguir); else seguir();
        }

        void Conquista(Feitico f, Action seguir)
        {
            conquista = f;
            Trocar(Tela.Conquista, 5.4f);
            Recado("Magia conquistada", Tema.Rotulo, 999f);
            Arte.TextoComBrilho(raiz, Simbolos.Nome(f), 0, 7.2f, 1.2f, Tema.Magia, 30, Peso.Fraunces800);
            Arte.Rotulo(raiz, "Nível " + Simbolos.Nivel(f), 0, 6.0f, Tema.Rotulo);
            Arte.Bola(raiz, 0, 1.6f, 5.2f, Tema.Area, 1);
            Arte.Anel(raiz, 0, 1.6f, 2.6f, Tema.AreaBorda, 0.05f, 2);
            Arte.Simbolo(raiz, f, 0, 1.6f, 3.4f, Tema.Magia, 5);
            Arte.Texto(raiz, Uso(f), 0, -2.6f, Tema.LetraTexto, Tema.Texto2, 30, Peso.Nunito400);
            Botao("Treinar " + Simbolos.Nome(f), -6.9f, Estilo.Principal, () => Treinar(new[] { f }, seguir));
        }

        void Treinar(IList<Feitico> lista, Action fim) { listaTreino = lista; aoFimDoTreino = fim; Treino(0); }

        IList<Feitico> PermitidasNoTreino()
        {
            var r = new List<Feitico>(Simbolos.Todos);
            foreach (var f in listaTreino) if (!r.Contains(f)) r.Add(f);
            return r;
        }

        HashSet<Feitico> Conhecidas() { return travessia != null ? travessia.Conhecidas : new HashSet<Feitico>(Simbolos.Progressao); }

        // ---------- Cena isométrica (spec 005, R7) ----------

        const float Meio = Isometria.Lado / 2, Quarto = Isometria.Lado / 4;

        /// <summary>Chão e muros em blocos isométricos, numa malha só. vazio(s, d): 1 = buraco, 2 = borda do buraco.</summary>
        Transform Cena(int largura, float yc, Func<int, int, int> vazio = null)
        {
            var m = new Malha();
            var bordas = new List<Vector2>();
            for (int s = -24; s <= 24; s++)
                for (int d = -7; d <= 7; d++)
                {
                    if (((s + d) & 1) != 0) continue;
                    float x = d * Meio, y = yc - s * Quarto;
                    if (y < -11.5f || y > 11.5f) continue;
                    int v = vazio != null ? vazio(s, d) : 0;
                    if (v == 1) { Losango(m, x, y, 0, Buraco, Buraco); continue; }
                    if (Mathf.Abs(d) > largura) Bloco(m, x, y, 1.1f, Muro, MuroEsq, MuroDir);
                    else Losango(m, x, y, 0, ((s + d) & 3) != 0 ? PedraTopo : PedraTopo2, Arte.Alfa(Tema.Borda, 0.55f));
                    if (v == 2) bordas.Add(new Vector2(x, y));
                }
            foreach (var b in bordas)
            {
                m.Poligono(PedraEsq, new Vector2(b.x - Meio, b.y), new Vector2(b.x, b.y - Quarto), new Vector2(b.x, b.y - Quarto - 0.9f), new Vector2(b.x - Meio, b.y - 0.9f));
                m.Poligono(PedraDir, new Vector2(b.x, b.y - Quarto), new Vector2(b.x + Meio, b.y), new Vector2(b.x + Meio, b.y - 0.9f), new Vector2(b.x, b.y - Quarto - 0.9f));
            }
            var g = Arte.Grupo(raiz, "Cena");
            m.Criar(g, -50);
            return g;
        }

        static void Losango(Malha m, float x, float y, float h, Color topo, Color junta)
        {
            m.Poligono(junta, new Vector2(x, y + Quarto + h), new Vector2(x + Meio, y + h), new Vector2(x, y - Quarto + h), new Vector2(x - Meio, y + h));
            const float k = 0.93f;
            m.Poligono(topo, new Vector2(x, y + Quarto * k + h), new Vector2(x + Meio * k, y + h), new Vector2(x, y - Quarto * k + h), new Vector2(x - Meio * k, y + h));
        }

        static void Bloco(Malha m, float x, float y, float h, Color topo, Color esq, Color dir)
        {
            m.Poligono(esq, new Vector2(x - Meio, y + h), new Vector2(x, y - Quarto + h), new Vector2(x, y - Quarto), new Vector2(x - Meio, y));
            m.Poligono(dir, new Vector2(x, y - Quarto + h), new Vector2(x + Meio, y + h), new Vector2(x + Meio, y), new Vector2(x, y - Quarto));
            Losango(m, x, y, h, topo, Arte.Alfa(Tema.Borda, 0.6f));
        }

        static void Sombra(Transform g, float x, float y, float w, int ordem) { Arte.Elipse(g, x, y, w / 2, w / 5, new Color(0, 0, 0, 0.35f), ordem); }

        void Poste(Transform g, float x, float y, float t, SpriteRenderer[] luzes, SpriteRenderer[] halos, int i)
        {
            Sombra(g, x, y, 0.9f * t, 1);
            Arte.Cartao(g, x, y + 0.55f * t, 0.2f * t, 1.1f * t, 0.08f, Tema.BordaForte, 2);
            halos[i] = Arte.Bola(g, x, y + 1.3f * t, 2.2f * t, Arte.Alfa(Tema.Lanterna, 0.2f), 3);
            Arte.Elipse(g, x, y + 1.3f * t, 0.38f * t, 0.44f * t, Tema.Fundo, 4);
            luzes[i] = Arte.Elipse(g, x, y + 1.3f * t, 0.36f * t, 0.42f * t, Tema.PainelClaro, 5);
        }

        static void Jogadora(Transform pai, float x, float y)
        {
            var g = Arte.Grupo(pai, "Jogadora");
            Sombra(g, x, y, 1.1f, 1);
            Arte.ElipseComContorno(g, x, y + 0.55f, 0.5f, 0.6f, Cor("1F5E66"), 2);
            Arte.Elipse(g, x, y + 0.75f, 0.38f, 0.45f, Cor("2C7F86"), 3);
            Arte.ElipseComContorno(g, x, y + 1.35f, 0.3f, 0.3f, Cor("2C7F86"), 4);
            Arte.Bola(g, x + 0.32f, y + 1.0f, 0.18f, Tema.Magia, 5);
        }

        void Anel(float x, float y, Color c)
        {
            var l = Arte.Anel(raiz, x, y, 1.2f, c, 0.08f, 80);
            aneis.Add(new KeyValuePair<LineRenderer, float>(l, 0.6f));
        }

        void AnimarAneis(float dt)
        {
            for (int i = aneis.Count - 1; i >= 0; i--)
            {
                var a = aneis[i]; float t = a.Value - dt;
                if (a.Key == null) { aneis.RemoveAt(i); continue; }
                if (t <= 0) { Destroy(a.Key.gameObject); aneis.RemoveAt(i); continue; }
                a.Key.transform.localScale = Vector3.one * (1.6f - t);
                var c = a.Key.startColor; c.a = Mathf.Min(1, t * 2); a.Key.startColor = c; a.Key.endColor = c;
                aneis[i] = new KeyValuePair<LineRenderer, float>(a.Key, t);
            }
        }

        // ---------- Salas ----------

        void IniciarSala(int n)
        {
            Trocar(Tela.Sala, -8.9f);
            sala = new Sala(n);
            Voltar();
            const float yc = 0.6f;
            Arte.Rotulo(raiz, "Sala " + n, 0, 9.3f, Tema.Rotulo);
            if (n == 1)
            {
                cenaT = Cena(5, yc);
                // Mural com a ordem das lanternas e o traço da Faísca gravado na pedra (a pista, sem texto).
                Arte.CartaoComBorda(raiz, 0, 4.6f, 6.8f, 2.2f, Tema.RaioCartao, Arte.Alfa(Tema.Painel, 0.92f), Tema.Borda, 5);
                for (int i = 0; i < 3; i++)
                {
                    var g = Arte.Grupo(raiz, "Marca"); g.localPosition = new Vector3(-2.4f + 1.6f * i, 4.6f, 0);
                    Marca(g, sala.Lanternas.Ordem[i], 0, 0, 0.8f, Tema.Texto2);
                    if (i < 2) Arte.Texto(raiz, "›", -1.6f + 1.6f * i, 4.62f, 0.45f, Tema.Rotulo, 30, Peso.Nunito800);
                }
                Arte.Pontilhado(raiz, Feitico.Faisca, 2.55f, 4.6f, 1.6f, Arte.Alfa(Tema.Magia, 0.8f), 8);
                foreach (var a in sala.Alvos)
                {
                    var g = Arte.Grupo(raiz, "Lanterna " + a.Indice);
                    Poste(g, a.X, a.Y - 1.3f, 1, luzesSala, halosSala, a.Indice);
                    Marca(g, a.Indice, a.X, a.Y - 2.0f, 0.55f, Tema.Texto2);
                }
            }
            else
            {
                var a = sala.Alvos[0];
                int s0 = Mathf.RoundToInt((yc - a.Y) / Quarto);
                cenaT = Cena(5, yc, (s, d) => Mathf.Abs(s - s0) <= 2 ? 1 : s == s0 - 3 ? 2 : 0);
                Arte.Pontilhado(raiz, Feitico.Raiz, -2.9f, a.Y + 2.5f, 1.3f, Arte.Alfa(Tema.Casco, 0.95f), 8);
                Arte.Pontilhado(raiz, Feitico.Raiz, 2.9f, a.Y + 2.5f, 1.3f, Arte.Alfa(Tema.Casco, 0.95f), 8);
            }
            Arte.CartaoComBorda(raiz, 0, 7.4f, 2.2f, 2.6f, 0.4f, Tema.Fundo, Tema.BordaForte, 4);
            Jogadora(raiz, 0, -6.6f);
            AnimarSala();
            livre = new TracoLivre(raiz, () =>
            {
                var r = new List<Feitico>(Conhecidas());
                foreach (var a in sala.Alvos) { var f = Alvo.FeiticoDe(a.Tipo); if (!r.Contains(f)) r.Add(f); }
                return r;
            }, LancouNaSala);
        }

        void LancouNaSala(List<Pt> linha, Avaliacao a)
        {
            if (a == null || a.Porcentagem < Avaliador.Minimo) { sons.Tocar("falha"); return; }
            var desenho = new List<List<Pt>> { linha };
            var c = Sala.Centro(desenho);
            sons.Tocar(a.Porcentagem >= Avaliador.Forte ? "forte" : "lancar");
            Anel(c.X, c.Y, Tema.Magia);
            var e = sala.Lancar(a.Feitico, c);
            if (e == Evento.OrdemErrada) { sons.Tocar("falha"); tremor = 0.4f; }
            if (e == Evento.PonteCresceu || (e == Evento.PuzzleResolvido && sala.Numero == 2)) Ponte();
            if (e == Evento.PuzzleResolvido) { sons.Tocar("vitoria"); Depois(1.6f, VencerPasso); }
            AnimarSala();
        }

        void Ponte()
        {
            var a = sala.Alvos[0];
            Destroy(cenaT.gameObject);
            int s0 = Mathf.RoundToInt((0.6f - a.Y) / Quarto);
            cenaT = Cena(5, 0.6f, (s, d) => Mathf.Abs(s - s0) <= 2 && Mathf.Abs(d) > 1 ? 1 : s == s0 - 3 && Mathf.Abs(d) > 1 ? 2 : 0);
            for (int k = 0; k < 8; k++) Arte.Linha(raiz, Tema.CascoSulco, 0.07f, 6, new Vector2(-1.25f, a.Y - 1.4f + k * 0.4f), new Vector2(1.25f, a.Y - 1.4f + k * 0.4f));
            foreach (var sx in new[] { -1f, 1f })
                Arte.Linha(raiz, Tema.Casco, 0.16f, 7, new Vector2(sx * 1.35f, a.Y - 1.6f), new Vector2(sx * 1.15f, a.Y), new Vector2(sx * 1.35f, a.Y + 1.6f));
        }

        void AnimarSala()
        {
            if (sala.Lanternas == null) return;
            for (int i = 0; i < 3; i++)
            {
                if (luzesSala[i] == null) continue;
                luzesSala[i].color = sala.Lanternas.Acesa[i] ? Tema.Lanterna : Tema.PainelClaro;
                halosSala[i].enabled = sala.Lanternas.Acesa[i];
            }
        }

        // ---------- Combate no corredor ----------

        void IniciarCorredor()
        {
            Trocar(Tela.Corredor, 2.4f);
            corredor = new CombateNoCorredor(null, emTravessia && travessia.Atual == Etapa.Combate ? travessia.Conhecidas : null);
            vistas.Clear(); sumindo.Clear();
            Voltar();
            cenaT = Cena(3, 1.2f);
            for (int k = 0; k < CombateNoCorredor.LanternasMax; k++)
                Poste(Arte.Grupo(raiz, "Lanterna"), -2.4f + 2.4f * k, -7.9f, 0.8f, luzesCorredor, halosCorredor, k);
            Jogadora(raiz, 0, -6.4f);
            vivosT = Arte.Grupo(raiz, "Monstros");
            ondaT = Arte.Texto(raiz, "", -4.1f, -9.35f, 0.34f, Tema.Texto2, 60, Peso.Nunito800, TextAnchor.MiddleLeft);
            pontosT = Arte.Texto(raiz, "0", 4.1f, -9.35f, 0.42f, Tema.Lanterna, 60, Peso.Nunito800, TextAnchor.MiddleRight);
            tremorT = Arte.Texto(raiz, "", 0, -4.6f, 0.3f, Tema.Coral, 60, Peso.Nunito600);
            apresentaT = Arte.Grupo(raiz, "Apresentacao");
            Arte.CartaoComBorda(apresentaT, 0, 9.25f, 8.8f, 1.3f, 0.35f, Arte.Alfa(Tema.Fundo, 0.92f), Tema.BordaForte, 500);
            apresentaNome = Arte.Texto(apresentaT, "", 0, 9.5f, 0.42f, Tema.Lanterna, 501, Peso.Fraunces800);
            apresentaLenda = Arte.Texto(apresentaT, "", 0, 9.0f, 0.27f, Tema.Texto2, 501, Peso.Nunito400);
            livre = new TracoLivre(raiz, () => corredor.Pedidas(), LancouNoCorredor);
            AnimarCorredor(0);
        }

        void LancouNoCorredor(List<Pt> linha, Avaliacao a)
        {
            var antes = new Dictionary<int, Vector2>();
            foreach (var i in corredor.Inimigos) antes[i.Id] = new Vector2(i.X, i.Y);
            var r = corredor.Lancar(new List<List<Pt>> { linha });
            if (r.Evento == EventoCorredor.Acertou || r.Evento == EventoCorredor.AcertouForte)
            {
                sons.Tocar(r.Evento == EventoCorredor.AcertouForte ? "forte" : "lancar");
                foreach (var id in r.Ids) { Vector2 p; if (antes.TryGetValue(id, out p)) Anel(p.x, p.y + 0.6f, r.Evento == EventoCorredor.AcertouForte ? Tema.Lanterna : Tema.Magia); }
                if (r.Acertados > 1) Recado(r.Acertados + " de uma vez · +" + r.Pontos, Tema.Lanterna, 1.2f);
            }
            else if (r.Evento == EventoCorredor.Falhou || r.Evento == EventoCorredor.SemAlvo) sons.Tocar("falha");
        }

        void PassarCorredor(float dt)
        {
            if (corredor.Acabou) return;
            foreach (var e in corredor.Passar(dt, livre != null && livre.Riscando))
            {
                switch (e)
                {
                    case EventoCorredor.LanternaApagada: sons.Tocar("ferido"); tremor = 0.5f; break;
                    case EventoCorredor.OndaComecou: Recado("Onda " + (corredor.Onda + 1) + " de " + corredor.Tabela.Count, Tema.Texto2, 1.6f); break;
                    case EventoCorredor.Derrota: Depois(1.4f, () => Fim("Os monstros passaram desta vez", Tema.Coral)); break;
                    case EventoCorredor.Vitoria: sons.Tocar("vitoria"); Recado("Você venceu a Cuca!", Tema.Lanterna, 3f); Depois(2f, VencerPasso); break;
                }
            }
        }

        void AnimarCorredor(float dt)
        {
            var c = corredor;
            ondaT.text = "Onda " + Mathf.Max(1, c.Onda + 1) + " de " + c.Tabela.Count;
            pontosT.text = c.Pontos.ToString();
            tremorT.text = c.Tremendo ? "A Pisadeira faz o traço tremer" : "";
            for (int k = 0; k < 3; k++) { luzesCorredor[k].color = k < c.Lanternas ? Tema.Lanterna : Tema.PainelClaro; halosCorredor[k].enabled = k < c.Lanternas; }
            var ap = c.EmApresentacao;
            apresentaT.gameObject.SetActive(ap != null);
            if (ap != null) { apresentaNome.text = ap.Especie.Nome; apresentaLenda.text = ap.Especie.Lenda; }

            var vivos = new HashSet<int>();
            foreach (var i in c.Inimigos)
            {
                if (!i.Vivo) continue;
                vivos.Add(i.Id);
                VistaInimigo v;
                if (!vistas.TryGetValue(i.Id, out v))
                {
                    v = new VistaInimigo { Tipo = i.Tipo };
                    v.Corpo = Arte.Grupo(vivosT, i.Especie.Nome);
                    v.Grupo = v.Corpo.gameObject.AddComponent<SortingGroup>();
                    Figura(v.Corpo, i.Tipo);
                    vistas[i.Id] = v;
                }
                // Mais embaixo na tela = mais perto da câmera = desenhado por cima.
                v.Grupo.sortingOrder = 100 + Mathf.RoundToInt((10 - i.Y) * 10);
                float h = 1 + 0.03f * Mathf.Sin(i.Idade * 3);
                v.Corpo.localPosition = new Vector3(i.X, i.Y, 0);
                v.Corpo.localScale = new Vector3(1, h, 1);
                bool sumido = i.Tipo == Monstro.Saci && i.Sumido;
                v.Corpo.gameObject.SetActive(!sumido);
                if (v.Indice != i.Indice)
                {
                    if (v.Placa != null) Destroy(v.Placa.gameObject);
                    v.Placa = Placa(i);
                    v.Indice = i.Indice;
                }
                float px, py, pl, pa; i.Placa(out px, out py, out pl, out pa);
                v.Placa.localPosition = new Vector3(px, py, 0);
                v.Placa.GetComponent<SortingGroup>().sortingOrder = 400 + Mathf.RoundToInt((10 - i.Y) * 5);
            }
            var fora = new List<int>();
            foreach (var kv in vistas) if (!vivos.Contains(kv.Key)) fora.Add(kv.Key);
            foreach (var id in fora)
            {
                var v = vistas[id];
                if (v.Placa != null) Destroy(v.Placa.gameObject);
                sumindo.Add(new KeyValuePair<Transform, float>(v.Corpo, 0.5f));
                vistas.Remove(id);
            }
            for (int k = sumindo.Count - 1; k >= 0; k--)
            {
                var s = sumindo[k]; float t = s.Value - dt;
                if (t <= 0 || s.Key == null) { if (s.Key != null) Destroy(s.Key.gameObject); sumindo.RemoveAt(k); continue; }
                s.Key.gameObject.SetActive(true);
                s.Key.localScale = Vector3.one * (1 + (0.5f - t));
                sumindo[k] = new KeyValuePair<Transform, float>(s.Key, t);
            }
        }

        /// <summary>Placa da fila de magias: a próxima em destaque e tamanho cheio, as seguintes menores, numa linha.</summary>
        Transform Placa(Inimigo i)
        {
            var g = Arte.Grupo(vivosT, "Placa " + i.Id);
            g.gameObject.AddComponent<SortingGroup>();
            float px, py, pl, pa; i.Placa(out px, out py, out pl, out pa);
            Arte.CartaoComBorda(g, 0, 0, pl, pa, 0.3f, Arte.Alfa(Tema.Painel, 0.96f), Tema.BordaForte, 0);
            float x = -pl / 2 + CombateNoCorredor.VaoDaPlaca;
            for (int k = i.Indice; k < i.Fila.Count; k++)
            {
                float l = k == i.Indice ? CombateNoCorredor.LadoDaPlaca : CombateNoCorredor.LadoMenor;
                if (k == i.Indice) Arte.Cartao(g, x + l / 2, 0, l, l, 0.22f, Arte.Alfa(Tema.Magia, 0.14f), 2);
                Arte.Simbolo(g, i.Fila[k], x + l / 2, 0, l * 0.72f, k == i.Indice ? Tema.Magia : Tema.Texto2, 4, k == i.Indice, false);
                x += l + CombateNoCorredor.VaoDaPlaca;
            }
            return g;
        }

        /// <summary>Figuras 2.5D próprias do Spell para os monstros do folclore: 2 a 3 tons, contorno e sombra.</summary>
        static void Figura(Transform g, Monstro m)
        {
            switch (m)
            {
                case Monstro.Saci:
                    Sombra(g, 0, 0, 0.8f, 0);
                    Arte.Cartao(g, 0, 0.3f, 0.16f, 0.6f, 0.08f, Cor("4A3328"), 1);
                    Arte.ElipseComContorno(g, 0, 0.85f, 0.32f, 0.38f, Cor("5C3F31"), 2);
                    Arte.ElipseComContorno(g, 0, 1.35f, 0.24f, 0.24f, Cor("6B4A39"), 3);
                    Arte.Poligono(g, Tema.Coral, 4, new Vector2(-0.24f, 1.45f), new Vector2(0.24f, 1.45f), new Vector2(0.05f, 1.95f));
                    Arte.Bola(g, -0.08f, 1.36f, 0.08f, Tema.Texto, 5); Arte.Bola(g, 0.08f, 1.36f, 0.08f, Tema.Texto, 5);
                    break;
                case Monstro.Curupira:
                    Sombra(g, 0, 0, 0.9f, 0);
                    Arte.ElipseComContorno(g, -0.15f, 0.12f, 0.16f, 0.08f, Cor("2F5E52"), 1); Arte.ElipseComContorno(g, 0.15f, 0.12f, 0.16f, 0.08f, Cor("2F5E52"), 1);
                    Arte.Elipse(g, -0.15f, 0.04f, 0.06f, 0.05f, Cor("1D3D35"), 2); Arte.Elipse(g, 0.15f, 0.04f, 0.06f, 0.05f, Cor("1D3D35"), 2);
                    Arte.ElipseComContorno(g, 0, 0.75f, 0.34f, 0.45f, Tema.Casco, 3);
                    Arte.ElipseComContorno(g, 0, 1.35f, 0.27f, 0.27f, Cor("4E8B75"), 4);
                    for (int q = 0; q < 5; q++) { float a = Mathf.PI * (0.15f + 0.175f * q); Arte.Elipse(g, Mathf.Cos(a) * 0.3f, 1.45f + Mathf.Sin(a) * 0.3f, 0.12f, 0.2f, q % 2 == 1 ? Tema.Coral : Tema.Lanterna, 5); }
                    Arte.Bola(g, -0.09f, 1.36f, 0.08f, Tema.Lanterna, 6); Arte.Bola(g, 0.09f, 1.36f, 0.08f, Tema.Lanterna, 6);
                    break;
                case Monstro.MulaSemCabeca:
                    Sombra(g, 0, 0, 1.6f, 0);
                    foreach (var dx in new[] { -0.45f, -0.2f, 0.2f, 0.45f }) Arte.Cartao(g, dx, 0.3f, 0.14f, 0.55f, 0.06f, Cor("3A2A22"), 1);
                    Arte.ElipseComContorno(g, 0, 0.8f, 0.75f, 0.38f, Cor("5A3E2E"), 2);
                    Arte.Elipse(g, -0.1f, 0.9f, 0.5f, 0.22f, Cor("6E4C38"), 3);
                    for (int q = 0; q < 3; q++) Arte.Elipse(g, 0.6f, 1.2f + q * 0.2f, 0.2f - q * 0.05f, 0.22f - q * 0.04f, q == 0 ? Tema.Coral : Tema.Lanterna, 4);
                    break;
                case Monstro.Pisadeira:
                    Sombra(g, 0, 0, 0.9f, 0);
                    Arte.Poligono(g, Tema.Fundo, 1, new Vector2(-0.48f, 0.08f), new Vector2(0.48f, 0.08f), new Vector2(0.25f, 1.43f), new Vector2(-0.25f, 1.43f));
                    Arte.Poligono(g, Cor("59666B"), 2, new Vector2(-0.45f, 0.1f), new Vector2(0.45f, 0.1f), new Vector2(0.22f, 1.4f), new Vector2(-0.22f, 1.4f));
                    Arte.Poligono(g, Cor("6F7D82"), 3, new Vector2(-0.25f, 0.2f), new Vector2(0.05f, 0.2f), new Vector2(-0.02f, 1.3f));
                    Arte.ElipseComContorno(g, 0, 1.6f, 0.25f, 0.27f, Cor("8B8B80"), 4);
                    foreach (var s in new[] { -1f, 1f }) for (int q = 0; q < 3; q++) Arte.Linha(g, Tema.Texto2, 0.04f, 5, new Vector2(s * 0.42f, 0.8f), new Vector2(s * (0.62f + q * 0.04f), 0.55f - q * 0.1f));
                    Arte.Bola(g, -0.08f, 1.6f, 0.07f, Tema.Coral, 6); Arte.Bola(g, 0.08f, 1.6f, 0.07f, Tema.Coral, 6);
                    break;
                case Monstro.Boitata:
                    for (int q = 4; q >= 0; q--)
                    {
                        float sx = Mathf.Sin(q * 0.7f) * 0.5f, sy = 0.3f + q * 0.42f;
                        Sombra(g, sx, sy - 0.25f, 0.9f, 0);
                        Arte.ElipseComContorno(g, sx, sy, 0.42f - q * 0.04f, 0.3f - q * 0.02f, q % 2 == 1 ? Cor("C8562F") : Tema.Coral, 10 - q * 2);
                        Arte.Elipse(g, sx, sy + 0.08f, 0.24f - q * 0.03f, 0.12f, Tema.Lanterna, 11 - q * 2);
                    }
                    Arte.Bola(g, -0.13f, 0.36f, 0.12f, Tema.Texto, 12); Arte.Bola(g, 0.13f, 0.36f, 0.12f, Tema.Texto, 12);
                    Arte.Bola(g, -0.13f, 0.36f, 0.06f, Tema.Fundo, 13); Arte.Bola(g, 0.13f, 0.36f, 0.06f, Tema.Fundo, 13);
                    break;
                case Monstro.Cuca:
                    Sombra(g, 0, 0, 2.2f, 0);
                    Arte.Poligono(g, Cor("2E3A4A"), 1, new Vector2(-0.9f, 0.1f), new Vector2(0.9f, 0.1f), new Vector2(0.5f, 1.9f), new Vector2(-0.5f, 1.9f));
                    Arte.Poligono(g, Cor("3A4A5C"), 2, new Vector2(-0.6f, 0.2f), new Vector2(-0.1f, 0.2f), new Vector2(-0.3f, 1.7f));
                    Arte.ElipseComContorno(g, 0, 2.25f, 0.55f, 0.45f, Cor("4F7A4E"), 3);
                    Arte.Elipse(g, 0, 1.95f, 0.45f, 0.2f, Cor("3F6A40"), 4);
                    for (int q = 0; q < 6; q++) Arte.Linha(g, Tema.Lanterna, 0.07f, 5, new Vector2(-0.5f + q * 0.2f, 2.6f), new Vector2(-0.6f + q * 0.24f, 3.0f));
                    Arte.Bola(g, -0.18f, 2.35f, 0.16f, Tema.Lanterna, 6); Arte.Bola(g, 0.18f, 2.35f, 0.16f, Tema.Lanterna, 6);
                    Arte.Bola(g, -0.18f, 2.35f, 0.06f, Tema.Fundo, 7); Arte.Bola(g, 0.18f, 2.35f, 0.06f, Tema.Fundo, 7);
                    break;
                default:
                    Sombra(g, 0, 0, 1, 0);
                    Arte.ElipseComContorno(g, 0, 0.8f, 0.45f, 0.6f, Tema.Painel, 1);
                    Arte.ElipseComContorno(g, 0, 1.5f, 0.3f, 0.3f, Tema.PainelClaro, 2);
                    break;
            }
        }

        // ---------- Diário de magias ----------

        void Diario()
        {
            Trocar(Tela.Diario, -8.6f);
            Voltar();
            Arte.Rotulo(raiz, "Diário de magias", 0, 9.3f, Tema.Rotulo);
            var conhecidas = Conhecidas();
            for (int k = 0; k < Simbolos.Progressao.Length; k++)
            {
                var f = Simbolos.Progressao[k];
                float x = -3.3f + 2.2f * (k % 4), y = 7.6f - 2.15f * (k / 4);
                bool tem = conhecidas.Contains(f);
                Arte.CartaoComBorda(raiz, x, y, 2.0f, 1.95f, 0.3f, Tema.Painel, tem ? Tema.BordaForte : Tema.Borda, 1);
                Arte.Simbolo(raiz, f, x, y + 0.2f, 1.05f, tem ? Tema.Magia : Arte.Alfa(Tema.Texto2, 0.45f), 4, tem, false);
                Arte.Texto(raiz, Simbolos.Nome(f), x, y - 0.68f, 0.27f, tem ? Tema.Texto : Tema.Rotulo, 30, Peso.Nunito600);
            }
            Arte.Texto(raiz, "Desenhe em qualquer lugar para praticar.", 0, -1.4f, 0.34f, Tema.Texto2, 30, Peso.Nunito600);
            livre = new TracoLivre(raiz, () => Simbolos.Progressao, (l, a) =>
            {
                if (a != null && a.Porcentagem >= Avaliador.Minimo)
                {
                    sons.Tocar(a.Porcentagem >= Avaliador.Forte ? "forte" : "lancar");
                    Recado(Simbolos.Nome(a.Feitico) + " · " + a.Porcentagem + "% · " + Tema.NomeDaFaixa(a.Porcentagem), Tema.Faixa(a.Porcentagem), 3f);
                }
                else { sons.Tocar("falha"); Recado("Não reconheci: " + (a != null ? a.Porcentagem : 0) + "%", Tema.Coral, 2f); }
            });
        }
    }

    /// <summary>
    /// Desenho na tela inteira, num traço contínuo (spec 005, R1): começa onde o dedo toca, a magia sai quando o dedo
    /// levanta. Perto do dedo aparece a magia reconhecida e a porcentagem. O rastro some em 0,6 s.
    /// </summary>
    public class TracoLivre
    {
        readonly Transform raiz;
        readonly Func<IList<Feitico>> permitidas;
        readonly Action<List<Pt>, Avaliacao> aoSoltar;
        readonly List<Pt> linha = new List<Pt>();
        readonly List<KeyValuePair<Traco, float>> rastros = new List<KeyValuePair<Traco, float>>();
        readonly Transform nota;
        readonly TextMesh notaTexto;
        Traco tinta;
        float conta;
        public bool Ativo = true;
        public bool Riscando { get; private set; }
        public int Pontos { get { return Riscando ? linha.Count : 0; } }
        public Avaliacao Ultima { get; private set; }

        public TracoLivre(Transform pai, Func<IList<Feitico>> permitidas, Action<List<Pt>, Avaliacao> aoSoltar)
        {
            raiz = Arte.Grupo(pai, "Traco livre");
            this.permitidas = permitidas; this.aoSoltar = aoSoltar;
            nota = Arte.Grupo(raiz, "Nota");
            Arte.CartaoComBorda(nota, 0, 0, 2.6f, 0.95f, 0.3f, Arte.Alfa(Tema.Fundo, 0.88f), Tema.Borda, 900);
            notaTexto = Arte.Texto(nota, "", 0, 0, 0.38f, Tema.Magia, 901, Peso.Nunito800);
            nota.gameObject.SetActive(false);
        }

        Avaliacao Avaliar()
        {
            var ids = permitidas();
            if (ids.Count == 0 || linha.Count < 2) return null;
            return Avaliador.Avaliar(new List<List<Pt>> { linha }, ids);
        }

        /// <summary>Atualiza com o dedo. Devolve verdadeiro se o toque foi usado aqui.</summary>
        public bool Atualizar(Toque t, float dt)
        {
            for (int i = rastros.Count - 1; i >= 0; i--)
            {
                var r = rastros[i]; float v = r.Value - dt;
                if (v <= 0) { r.Key.Destruir(); rastros.RemoveAt(i); continue; }
                rastros[i] = new KeyValuePair<Traco, float>(r.Key, v);
            }
            if (!Ativo) { if (Riscando) Cancelar(); return false; }
            if (t.Comecou)
            {
                linha.Clear();
                linha.Add(new Pt(t.Pos.x, t.Pos.y));
                tinta = new Traco(raiz, Tema.Magia, 0.16f, 800);
                tinta.Adicionar(t.Pos);
                Riscando = true; conta = 0; Ultima = null;
                return true;
            }
            if (!Riscando) return false;
            if (t.Segurando)
            {
                var p = new Vector2(Mathf.Clamp(t.Pos.x, -4.5f, 4.5f), Mathf.Clamp(t.Pos.y, -10f, 10f));
                var u = linha[linha.Count - 1];
                if ((new Vector2(u.X, u.Y) - p).sqrMagnitude >= 0.0036f) { linha.Add(new Pt(p.x, p.y)); tinta.Adicionar(p); }
                if ((conta -= dt) <= 0 && linha.Count > 3) { conta = 0.15f; MostrarNota(Avaliar(), p); }
                return true;
            }
            // O dedo levantou: lança.
            Riscando = false;
            nota.gameObject.SetActive(false);
            var copia = new List<Pt>(linha);
            var a = linha.Count >= 3 ? Avaliar() : null;
            Ultima = a;
            rastros.Add(new KeyValuePair<Traco, float>(tinta, 0.6f));
            tinta = null;
            if (copia.Count >= 3) aoSoltar(copia, a);
            return true;
        }

        void MostrarNota(Avaliacao a, Vector2 p)
        {
            bool mostra = a != null && a.Porcentagem >= 35;
            nota.gameObject.SetActive(mostra);
            if (!mostra) return;
            nota.localPosition = new Vector3(Mathf.Clamp(p.x, -3.2f, 3.2f), Mathf.Min(9.2f, p.y + 1.1f), 0);
            notaTexto.text = Simbolos.Nome(a.Feitico) + " " + a.Porcentagem + "%";
            notaTexto.color = Tema.Faixa(a.Porcentagem);
        }

        void Cancelar()
        {
            Riscando = false;
            if (tinta != null) { tinta.Destruir(); tinta = null; }
            nota.gameObject.SetActive(false);
        }
    }
}
