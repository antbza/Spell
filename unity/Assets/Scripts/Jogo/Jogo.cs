using System;
using System.Collections.Generic;
using Spell.Core;
using UnityEngine;

namespace Spell.Jogo
{
    /// <summary>
    /// Conduz o protótipo: título, treino, resultado, teste, puzzle, combate e fim, no visual do Spell (spec 004).
    /// Tudo é criado por código, então a cena pode ficar vazia.
    /// </summary>
    public partial class Jogo : MonoBehaviour
    {
        enum Tela { Titulo, Treino, Resultado, Teste, Puzzle, Combate, Fim, Sala, Corredor, Conquista, Diario }

        const float CameraLenta = 0.25f;
        const int DesenhosPorFeiticoNoTeste = 5;
        const float Largura = 8.3f;

        Tela tela;
        Transform raiz;
        AreaDesenho area;
        Sons sons;
        Registro registro = new Registro();
        Camera cam;
        TextMesh recado;
        float recadoTempo, espera, relogio;
        Action depois;
        readonly List<KeyValuePair<Botao, Action>> botoes = new List<KeyValuePair<Botao, Action>>();
        float multiplicadorTempo = 1f, ultimoVoltar = -10f;

        // Treino e teste
        int passo;
        // Puzzle
        PuzzleLanternas puzzle;
        int lanterna;
        SpriteRenderer agua;
        Transform marcador;
        readonly SpriteRenderer[] luzes = new SpriteRenderer[3], halos = new SpriteRenderer[3];
        // Combate
        Combate combate;
        Transform criaturaT, escudoT, modelosT;
        Barra avisoBarra, folegoBarra, vidaBarra;
        readonly SpriteRenderer[] coracoes = new SpriteRenderer[Combate.CoracoesMax];
        float tremor;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Iniciar() { new GameObject("Jogo").AddComponent<Jogo>(); }

        void Awake()
        {
            Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            Input.multiTouchEnabled = false;
            cam = Camera.main;
            if (cam == null)
            {
                var g = new GameObject("Camera");
                g.tag = "MainCamera";
                cam = g.AddComponent<Camera>();
                g.AddComponent<AudioListener>();
            }
            // Antialiasing 4x: linhas dos símbolos e bordas dos círculos sem serrilhado.
            QualitySettings.antiAliasing = 4;
            cam.allowMSAA = true;
            cam.orthographic = true;
            cam.transform.position = new Vector3(0, 0, -10);
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Tema.Fundo;
            sons = new Sons(gameObject);
            IniciarWeb();
            Titulo();
        }

        // ---------- Base ----------

        void Trocar(Tela t, float recadoY = -0.55f)
        {
            if (raiz != null) Destroy(raiz.gameObject);
            raiz = Arte.Grupo(null, "Tela " + t);
            AnotarTela(NomeDaTela(t));
            tela = t; area = null; livre = null; cenaT = null; aneis.Clear(); botoes.Clear(); depois = null; espera = 0; tremor = 0; relogio = 0;
            recado = Arte.Texto(raiz, "", 0, recadoY, 0.4f, Tema.Texto, 60, Peso.Nunito800);
            recadoTempo = 0;
        }

        void CriarArea(string dica)
        {
            area = new AreaDesenho(raiz);
            area.AoLancar += Lancou;
            area.Dica = dica;
        }

        void Botao(string s, float y, Estilo e, Action acao, float x = 0, float w = Largura, float h = Tema.AlturaBotao)
        {
            botoes.Add(new KeyValuePair<Botao, Action>(new Botao(raiz, s, x, y, w, h, e), acao));
        }

        void Voltar()
        {
            Botao("‹", 9f, Estilo.Icone, Titulo, -3.63f, Tema.LadoIcone, Tema.LadoIcone);
        }

        void Recado(string s, Color c, float tempo = 2.5f)
        {
            recado.text = s; recado.color = c; recadoTempo = tempo;
        }

        void Depois(float segundos, Action a)
        {
            espera = segundos; depois = a;
            if (area != null) area.Ativa = false;
        }

        Toque LerToque()
        {
            var w = cam.ScreenToWorldPoint(Input.mousePosition);
            return new Toque { Comecou = Input.GetMouseButtonDown(0), Segurando = Input.GetMouseButton(0), Pos = new Vector2(w.x, w.y) };
        }

        void Update()
        {
            // A tela tem 20 unidades de altura e pelo menos 9 de largura em qualquer celular.
            cam.orthographicSize = Mathf.Max(10f, 4.5f / cam.aspect);
            float dt = Mathf.Min(Time.deltaTime, 0.1f) * aceleracao;
            relogio += dt;
            if (recadoTempo > 0 && (recadoTempo -= dt) <= 0) recado.text = "";

            // Voltar do Android (Esc): o gesto na borda da tela disparava sem querer e levava ao título.
            // Agora é preciso apertar duas vezes em até 1,5 s.
            if (Input.GetKeyDown(KeyCode.Escape) && tela != Tela.Titulo)
            {
                if (Time.unscaledTime - ultimoVoltar < 1.5f) { Titulo(); return; }
                ultimoVoltar = Time.unscaledTime;
                Recado("Aperte Voltar de novo para ir ao início.", Tema.Texto2, 1.5f);
            }

            var t = LerToque();
            if (t.Comecou)
                for (int i = 0; i < botoes.Count; i++)
                    if (botoes[i].Key.Contem(t.Pos)) { botoes[i].Value(); return; }

            var telaAntes = raiz;
            bool usado = area != null && area.Atualizar(t, dt);
            if (raiz != telaAntes) return;
            if (livre != null) { livre.Ativo = depois == null; usado |= livre.Atualizar(t, dt); if (raiz != telaAntes) return; }
            AnimarAneis(dt);

            if (depois != null)
            {
                if ((espera -= dt) <= 0) { var a = depois; depois = null; a(); return; }
            }
            else if (tela == Tela.Puzzle && t.Comecou && !usado) EscolherLanterna(t.Pos);
            else if (tela == Tela.Combate) PassarCombate(area.Desenhando ? dt * CameraLenta : dt);
            else if (tela == Tela.Corredor) { PassarCorredor(dt); if (raiz != telaAntes) return; }
            if (tela == Tela.Corredor) AnimarCorredor(dt);
            if (tela == Tela.Sala && cenaT != null) { tremor = Mathf.Max(0, tremor - dt); cenaT.localPosition = new Vector3(Mathf.Sin(relogio * 60) * tremor * 0.3f, 0, 0); }

            if (tela == Tela.Puzzle) AnimarPuzzle(dt);
            if (tela == Tela.Combate) AnimarCombate(dt);
            PublicarEstado();
        }

        void Lancou(Lancamento l)
        {
            switch (tela)
            {
                case Tela.Treino: LancouTreino(l); break;
                case Tela.Teste: LancouTeste(l); break;
                case Tela.Puzzle: LancouPuzzle(l); break;
                case Tela.Combate: LancouCombate(l); break;
            }
        }

        /// <summary>Recado padrão quando o desenho não chega ao acerto mínimo.</summary>
        void Falhou(Lancamento l)
        {
            sons.Tocar("falha");
            Recado((l.TempoAcabou ? "O tempo acabou: " : "O feitiço falhou: ") + l.Avaliacao.Porcentagem + "%", Tema.Coral);
        }

        static string Segundos(float s) { return s.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture).Replace('.', ',') + " s"; }

        // ---------- Título ----------

        void Titulo()
        {
            Trocar(Tela.Titulo, -1.6f);
            registro = new Registro();
            travessia = null; emTravessia = false;
            Arte.Onda(raiz, -4.4f, 0.3f, 0f, Tema.Onda1, 0);
            Arte.Onda(raiz, -5.7f, 0.3f, 1.3f, Tema.Onda2, 1);
            Arte.Onda(raiz, -7.0f, 0.25f, 2.4f, Tema.Onda3, 2);
            Arte.Bola(raiz, 3.3f, 8.0f, 1.05f, Arte.Alfa(Tema.Lanterna, 0.18f), 3);
            Arte.Bola(raiz, 3.3f, 8.0f, 0.48f, Tema.Lanterna, 4);

            Arte.Rotulo(raiz, "Porto Salgueiro", 0, 8.1f, Tema.Rotulo);
            Arte.TextoComBrilho(raiz, "Spell", 0, 6.6f, 1.8f, Tema.Magia, 30, Peso.Fraunces800);
            Arte.Texto(raiz, "Desenhe o feitiço certo\nantes que a maré suba.", 0, 4.9f, Tema.LetraTexto, Tema.Texto2, 30, Peso.Nunito400);
            Arte.Bola(raiz, 0, 1.6f, 4.4f, Arte.Alfa(Tema.Area, 0.6f), 4);
            Arte.Anel(raiz, 0, 1.6f, 2.2f, Tema.AreaBorda, 0.05f, 5);
            Arte.Simbolo(raiz, Feitico.Faisca, 0, 1.6f, 2.6f, Tema.Magia, 6);

            Botao("Começar a travessia", -3.0f, Estilo.Principal, () => Treinar(Simbolos.Todos, IniciarTravessia));
            Botao("Treinar símbolos", -4.55f, Estilo.Secundario, () => Teste(0), 0, Largura, 1.23f);
            Botao("Pular o treino", -6.0f, Estilo.Secundario, IniciarTravessia, -2.1f, 4.1f, 1.1f);
            Botao("Diário de magias", -7.45f, Estilo.Secundario, Diario, 0, Largura, 1.1f);
            Botao(TextoTempo(), -6.0f, Estilo.Secundario, () =>
            {
                multiplicadorTempo = multiplicadorTempo > 1.4f ? 1f : 1.5f;
                Titulo();
            }, 2.1f, 4.1f, 1.1f);
            Arte.Texto(raiz, "Região 1: o labirinto", 0, -8.9f, Tema.LetraRotulo, Tema.Rotulo, 30, Peso.Nunito600);
        }

        string TextoTempo() { return multiplicadorTempo > 1.4f ? "Tempo: longo" : "Tempo: normal"; }

        // ---------- Treino, resultado e teste ----------

        void Cabecalho(string rotulo, Feitico f, string uso)
        {
            Voltar();
            Arte.Rotulo(raiz, rotulo, 0, 9f, Tema.Rotulo);
            Arte.Texto(raiz, Simbolos.Nome(f), 0, 7.85f, 1.0f, Tema.Texto, 30, Peso.Fraunces800);
            if (uso != null) Arte.Texto(raiz, uso, 0, 6.85f, Tema.LetraTexto, Tema.Texto2, 30, Peso.Nunito400);
        }

        void Treino(int i)
        {
            passo = i;
            var f = listaTreino[i];
            Trocar(Tela.Treino);
            Cabecalho("Treino " + (i + 1) + " de " + listaTreino.Count, f, Uso(f));
            Arte.Cartao(raiz, 0, 3.45f, Largura, 4.6f, Tema.RaioCartao, Tema.Painel, 1);
            Arte.Simbolo(raiz, f, 0, 3.45f, 3.0f, Tema.Magia, 5);
            CriarArea("Cubra o pontilhado, sem pressa.");
            area.Guia(f);
            area.Permitidas = PermitidasNoTreino();
        }

        void LancouTreino(Lancamento l)
        {
            var f = listaTreino[passo];
            registro.Anotar("treino", f, l);
            if (!l.Valeu || l.Avaliacao.Feitico != f) { Falhou(l); return; }
            sons.Tocar(l.Forte ? "forte" : "lancar");
            Resultado(f, l);
        }

        void Resultado(Feitico f, Lancamento l)
        {
            int p = l.Avaliacao.Porcentagem;
            int i = passo;
            Trocar(Tela.Resultado, 4.45f);
            Arte.Rotulo(raiz, Tema.NomeDaFaixa(p), 0, 8.5f, Tema.Rotulo);
            Arte.TextoComBrilho(raiz, p + "%", 0, 6.95f, 2.3f, Tema.Faixa(p), 30, Peso.Fraunces800);
            Arte.Texto(raiz, Simbolos.Nome(f), 0, 5.3f, 0.72f, Tema.Texto, 30, Peso.Fraunces600);
            Recado("Você aprendeu " + Simbolos.Nome(f) + ".", Tema.Texto2, 999f);
            Arte.Texto(raiz, Uso(f), 0, 3.85f, Tema.LetraTexto, Tema.Texto2, 30, Peso.Nunito400);

            // O desenho do jogador sobre o modelo.
            const float y = 0.55f, k = 0.78f;
            Arte.Bola(raiz, 0, y, 5.3f, Tema.Area, 1);
            Arte.Anel(raiz, 0, y, 2.65f, Tema.AreaBorda, 0.04f, 2);
            Arte.Simbolo(raiz, f, 0, y, AreaDesenho.TamanhoGuia * k, Tema.Borda, 3, true, false);
            foreach (var linha in l.Linhas)
            {
                if (linha.Count == 0) continue;
                var tr = new Traco(raiz, Tema.Magia, 0.09f, 6);
                foreach (var q in linha) tr.Adicionar(new Vector2(q.X * k, (q.Y - AreaDesenho.GuiaY) * k + y));
            }

            string[] nomes = { "Acerto", "Tempo", "Mínimo" };
            string[] valores = { p + "%", Segundos(l.Tempo), Avaliador.Minimo + "%" };
            for (int c = 0; c < 3; c++)
            {
                float x = -2.83f + 2.83f * c;
                Arte.Cartao(raiz, x, -3.45f, 2.64f, 1.6f, 0.33f, Tema.Painel, 1);
                Arte.Texto(raiz, nomes[c], x, -3.08f, 0.29f, Tema.Rotulo, 30, Peso.Nunito600);
                Arte.Texto(raiz, valores[c], x, -3.7f, 0.5f, Tema.Texto, 30, Peso.Nunito800);
            }
            Botao("Continuar", -6.9f, Estilo.Principal, () => { if (i + 1 < listaTreino.Count) Treino(i + 1); else (aoFimDoTreino ?? IniciarTravessia)(); });
            Botao("Voltar ao início", -8.4f, Estilo.Fantasma, Titulo, 0, Largura, 1.1f);
        }

        void Teste(int i)
        {
            passo = i;
            int total = Simbolos.Todos.Length * DesenhosPorFeiticoNoTeste;
            if (i >= total) { Fim("Resultado do teste", Tema.Lanterna); return; }
            var f = Simbolos.Todos[i % Simbolos.Todos.Length];
            Trocar(Tela.Teste);
            Cabecalho("Desenho " + (i + 1) + " de " + total, f, null);
            Arte.Cartao(raiz, 0, 3.75f, Largura, 5.0f, Tema.RaioCartao, Tema.Painel, 1);
            Arte.Simbolo(raiz, f, 0, 3.75f, 3.3f, Tema.Magia, 5);
            CriarArea("O relógio começa no primeiro toque.");
            area.Limite = x => Simbolos.Tempo(f) * multiplicadorTempo;
        }

        void LancouTeste(Lancamento l)
        {
            var f = Simbolos.Todos[passo % Simbolos.Todos.Length];
            registro.Anotar("teste", f, l);
            if (l.Valeu && l.Avaliacao.Feitico == f)
            {
                sons.Tocar(l.Forte ? "forte" : "lancar");
                Recado(l.Avaliacao.Porcentagem + "% · " + Tema.NomeDaFaixa(l.Avaliacao.Porcentagem), Tema.Faixa(l.Avaliacao.Porcentagem));
            }
            else if (l.Valeu) { sons.Tocar("falha"); Recado("Parecido com " + Simbolos.Nome(l.Avaliacao.Feitico), Tema.Coral); }
            else Falhou(l);
            Depois(1.2f, () => Teste(passo + 1));
        }

        // ---------- Puzzle ----------

        static float LanternaX(int i) { return -2.8f + 2.8f * i; }
        const float LanternaY = 2.6f;

        void Puzzle()
        {
            Trocar(Tela.Puzzle);
            puzzle = new PuzzleLanternas(); lanterna = 0;
            Voltar();
            Arte.Rotulo(raiz, "Sala das Lanternas", 0, 9f, Tema.Rotulo);
            Arte.Texto(raiz, "Acenda as lanternas na ordem do mural", 0, 8.05f, 0.36f, Tema.Texto, 30, Peso.Nunito600);

            // Mural com a ordem certa
            Arte.CartaoComBorda(raiz, 0, 6.95f, 6.4f, 1.3f, Tema.RaioCartao, Tema.Painel, Tema.Borda, 1);
            for (int i = 0; i < 3; i++)
            {
                Marca(raiz, puzzle.Ordem[i], -2f + 2f * i, 6.95f, 0.9f, Tema.Lanterna);
                if (i < 2) Arte.Texto(raiz, "›", -1f + 2f * i, 6.98f, 0.5f, Tema.Rotulo, 30, Peso.Nunito800);
            }

            // Parede, lanternas e água
            Arte.Cartao(raiz, 0, 2.65f, Largura, 4.5f, Tema.RaioCartao, Tema.Painel, 0);
            for (int i = 0; i < 3; i++)
            {
                float x = LanternaX(i);
                Arte.Cartao(raiz, x, LanternaY - 1.1f, 0.26f, 1f, 0.13f, Tema.BordaForte, 2);
                halos[i] = Arte.Bola(raiz, x, LanternaY, 2.2f, Arte.Alfa(Tema.Lanterna, 0.18f), 2);
                luzes[i] = Arte.Bola(raiz, x, LanternaY, 1.4f, Tema.PainelClaro, 3);
                Marca(raiz, i, x, LanternaY, 0.7f, Tema.Fundo);
            }
            marcador = Arte.Bola(raiz, LanternaX(0), LanternaY + 1.15f, 0.3f, Tema.Magia, 7).transform;
            agua = Arte.Cartao(raiz, 0, 0.6f, Largura, 0.4f, Tema.RaioCartao, Arte.Alfa(Tema.AguaFunda, 0.75f), 8);
            AnimarPuzzle(10f);

            CriarArea("Toque numa lanterna para escolher o alvo.");
            MiniModelos(5.4f);
            area.Limite = f => Simbolos.Tempo(f) * 2 * multiplicadorTempo;
            Recado("A água está alta demais para acender.", Tema.Texto2, 5f);
        }

        /// <summary>Sinal que liga cada lanterna ao mural: um, dois ou três pontos.</summary>
        static void Marca(Transform pai, int i, float x, float y, float tamanho, Color c)
        {
            for (int k = 0; k <= i; k++)
                Arte.Bola(pai, x + (k - i / 2f) * tamanho * 0.42f, y, tamanho * 0.32f, c, 6);
        }

        Transform MiniModelos(float y)
        {
            var g = Arte.Grupo(raiz, "Modelos");
            for (int i = 0; i < 3; i++) Arte.Simbolo(g, Simbolos.Seis[i], -2.8f + 2.8f * i, y, 0.95f, Arte.Alfa(Tema.Magia, 0.85f), 9, false, false);
            return g;
        }

        void EscolherLanterna(Vector2 p)
        {
            for (int i = 0; i < 3; i++)
                if (Mathf.Abs(p.x - LanternaX(i)) < 1.35f && Mathf.Abs(p.y - LanternaY) < 1.6f) lanterna = i;
        }

        void LancouPuzzle(Lancamento l)
        {
            registro.Anotar("puzzle", null, l);
            if (!l.Valeu) { Falhou(l); return; }
            sons.Tocar(l.Forte ? "forte" : "lancar");
            string p = l.Avaliacao.Porcentagem + "%  ";
            switch (puzzle.Lancar(l.Avaliacao.Feitico, lanterna))
            {
                case Evento.AguaDesceu:
                    Recado(p + (puzzle.Agua > 0 ? "A água baixou um pouco." : "Toque em uma lanterna e lance Faísca."), Tema.Magia, 4f);
                    break;
                case Evento.LanternaMolhada: Recado("A lanterna está molhada. Baixe a água.", Tema.Coral); break;
                case Evento.LanternaAcesa: Recado(p + "Acendeu! Escolha a próxima.", Tema.Magia); break;
                case Evento.OrdemErrada: sons.Tocar("falha"); Recado("Ordem errada. Veja o mural.", Tema.Coral); break;
                case Evento.PuzzleResolvido:
                    sons.Tocar("vitoria");
                    Recado("A porta se abriu!", Tema.Lanterna);
                    Depois(1.8f, () => Lutar(Criatura.Cascudo, Combate.CoracoesMax));
                    break;
                default: Recado("Nada aconteceu.", Tema.Texto2); break;
            }
        }

        void AnimarPuzzle(float dt)
        {
            float alvo = puzzle.Agua * 1.6f + 0.4f;
            float h = Mathf.Lerp(agua.size.y, alvo, Mathf.Min(1f, dt * 4));
            agua.size = new Vector2(Largura, h);
            agua.transform.localPosition = new Vector3(0, 0.4f + h / 2, 0);
            marcador.localPosition = new Vector3(LanternaX(lanterna), LanternaY + 1.15f + 0.12f * Mathf.Sin(relogio * 5), 0);
            for (int i = 0; i < 3; i++)
            {
                luzes[i].color = puzzle.Acesa[i] ? Tema.Lanterna : Tema.PainelClaro;
                halos[i].enabled = puzzle.Acesa[i];
            }
        }

        // ---------- Combate (spec 004: só cores, fontes e componentes; layout igual) ----------

        void Lutar(Criatura c, int vidas)
        {
            Trocar(Tela.Combate);
            combate = new Combate(c, vidas);

            for (int i = 0; i < coracoes.Length; i++) coracoes[i] = Arte.Coracao(raiz, -3.8f + 0.7f * i, 8.7f, 0.56f, true, 3);
            Arte.Texto(raiz, "Fôlego", 0.55f, 8.7f, 0.34f, Tema.Rotulo, 30, Peso.Nunito600);
            folegoBarra = new Barra(raiz, 2.8f, 8.7f, 2.8f, 0.22f, Tema.Painel, Tema.Folego, 1);

            Arte.Texto(raiz, c == Criatura.Cascudo ? "Cascudo" : "Cuspe-sal", 0, 7.6f, 0.6f, Tema.Texto, 30, Peso.Fraunces800);
            vidaBarra = new Barra(raiz, 0, 7f, 4f, 0.22f, Tema.Painel, Tema.Coral, 1);

            criaturaT = Arte.Grupo(raiz, "Criatura");
            if (c == Criatura.Cascudo) DesenharCascudo(criaturaT); else DesenharCuspeSal(criaturaT);

            var arco = Semicirculo(3.4f);
            escudoT = Arte.Grupo(raiz, "Escudo");
            Arte.Linha(escudoT, Arte.Alfa(Tema.Magia, 0.25f), 0.45f, 11, arco);
            Arte.Linha(escudoT, Tema.Magia, 0.18f, 12, arco);
            escudoT.localPosition = new Vector3(0, 0.6f, 0);
            Arte.Texto(raiz, "Ataque", -3.3f, 0.35f, 0.34f, Tema.Rotulo, 30, Peso.Nunito600);
            avisoBarra = new Barra(raiz, 0.9f, 0.35f, 6.4f, 0.22f, Tema.Painel, Tema.Coral, 1);

            modelosT = MiniModelos(6f);
            modelosT.gameObject.SetActive(false);
            Botao("?", 7.6f, Estilo.Icone, () => modelosT.gameObject.SetActive(!modelosT.gameObject.activeSelf), 3.8f, 1f, 1f);
            CriarArea("Desenhe um símbolo. Mínimo 70%.");
            area.Limite = f => Simbolos.Tempo(f) * multiplicadorTempo;
            Recado(c == Criatura.Cascudo ? "Redemoinho vira a concha. Depois, Faísca!" : "Erga o Casco antes do ataque.", Tema.Texto2, 6f);
            AnimarCombate(0);
        }

        static Vector2[] Semicirculo(float r)
        {
            var v = new Vector2[25];
            for (int i = 0; i < 25; i++) { float a = Mathf.PI * i / 24; v[i] = new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r * 0.35f); }
            return v;
        }

        static void DesenharCascudo(Transform g)
        {
            for (int i = 0; i < 4; i++) Arte.Bola(g, -1.2f + 0.8f * i, -1.1f, 0.6f, Tema.CascoSulco, 3);
            Arte.Bola(g, 0, 0, 3f, Tema.Casco, 4);
            Arte.Bola(g, 0, 0.1f, 2.2f, Tema.CascoEscuro, 5);
            Arte.Bola(g, 0, 0.2f, 1.3f, Tema.Casco, 6);
            Arte.Bola(g, -0.55f, -1f, 0.45f, Tema.Lanterna, 7); Arte.Bola(g, 0.55f, -1f, 0.45f, Tema.Lanterna, 7);
            Arte.Bola(g, -0.55f, -1.05f, 0.2f, Tema.Fundo, 8); Arte.Bola(g, 0.55f, -1.05f, 0.2f, Tema.Fundo, 8);
        }

        static void DesenharCuspeSal(Transform g)
        {
            Arte.Bola(g, 0, 0, 2.6f, Tema.AguaFunda, 4);
            for (int i = 0; i < 5; i++)
            {
                float a = Mathf.PI * (0.1f + 0.2f * i);
                Arte.Bola(g, Mathf.Cos(a) * 1.35f, Mathf.Sin(a) * 1.35f, 0.6f, Tema.Texto2, 3);
            }
            Arte.Bola(g, -0.5f, 0.4f, 0.5f, Tema.Texto, 5); Arte.Bola(g, 0.5f, 0.4f, 0.5f, Tema.Texto, 5);
            Arte.Bola(g, -0.5f, 0.35f, 0.22f, Tema.Fundo, 6); Arte.Bola(g, 0.5f, 0.35f, 0.22f, Tema.Fundo, 6);
            Arte.Bola(g, 0, -0.5f, 0.7f, Tema.Fundo, 5);
        }

        void PassarCombate(float dt) { Reagir(combate.Passar(dt), ""); }

        void LancouCombate(Lancamento l)
        {
            registro.Anotar("combate", null, l);
            if (!l.Valeu) { Falhou(l); return; }
            if (!combate.TemFolego(l.Avaliacao.Feitico)) { sons.Tocar("falha"); Recado("Sem fôlego. Espere um pouco.", Tema.Coral); return; }
            sons.Tocar(l.Forte ? "forte" : "lancar");
            Reagir(combate.Lancar(l.Avaliacao.Feitico, l.Forte), l.Avaliacao.Porcentagem + "%  ");
        }

        void Reagir(Evento e, string p)
        {
            switch (e)
            {
                case Evento.Nada: break;
                case Evento.ConchaVirou: tremor = 0.4f; Recado(p + "A concha virou! Ataque!", Tema.Magia); break;
                case Evento.ConchaFechou: Recado("O Cascudo se desvirou.", Tema.Texto2); break;
                case Evento.BateuNaConcha: Recado("A concha protege. Use Redemoinho.", Tema.Coral); break;
                case Evento.AcertouCriatura: tremor = 0.4f; Recado(p + "Acertou!", Tema.Magia); break;
                case Evento.EscudoErguido: Recado(p + "Casco erguido.", Tema.Magia); break;
                case Evento.AtaqueBloqueado: tremor = 0.3f; Recado("Bloqueou!", Tema.Magia); break;
                case Evento.CristalDevolvido: tremor = 0.5f; Recado("O cristal voltou nele!", Tema.Magia); break;
                case Evento.HeroiFerido: sons.Tocar("ferido"); Recado("Você foi atingido.", Tema.Coral); break;
                case Evento.HeroiVencido:
                    sons.Tocar("ferido");
                    Recado("Você ficou sem forças.", Tema.Coral);
                    Depois(1.5f, () => Fim("A maré venceu desta vez", Tema.Coral));
                    break;
                case Evento.CriaturaVencida:
                    sons.Tocar("vitoria");
                    Recado(p + "Venceu!", Tema.Lanterna);
                    if (combate.Criatura == Criatura.Cascudo) Depois(1.8f, () => Lutar(Criatura.CuspeSal, combate.Coracoes));
                    else Depois(1.8f, () => Fim("Você atravessou a sala!", Tema.Lanterna));
                    break;
                default: Recado("Não teve efeito.", Tema.Texto2); break;
            }
        }

        void AnimarCombate(float dt)
        {
            for (int i = 0; i < coracoes.Length; i++) Arte.TrocarCoracao(coracoes[i], i < combate.Coracoes);
            folegoBarra.Definir(combate.Folego / Combate.FolegoMax);
            vidaBarra.Definir(combate.Vida / (float)combate.VidaMax);
            avisoBarra.Definir(combate.Aviso);
            escudoT.gameObject.SetActive(combate.Escudo > 0);
            tremor = Mathf.Max(0, tremor - dt);
            float x = Mathf.Sin(relogio * 60) * tremor * 0.4f;
            // A criatura cresce quando o ataque está perto.
            float s = combate.Venceu ? 0.5f : 1f + 0.25f * combate.Aviso * combate.Aviso;
            criaturaT.localPosition = new Vector3(x, 3.3f + 0.1f * Mathf.Sin(relogio * 2), 0);
            criaturaT.localScale = new Vector3(s, combate.Virado > 0 ? -s : s, 1);
        }

        // ---------- Capturas (validação visual) ----------

        /// <summary>Lançamento de exemplo: o modelo do feitiço desenhado na guia, com um leve tremido.</summary>
        static Lancamento Exemplo(Feitico f)
        {
            var linhas = new List<List<Pt>>();
            var sorte = new System.Random(7);
            foreach (var l in Simbolos.Modelo(f))
            {
                var nova = new List<Pt>();
                foreach (var q in l)
                    nova.Add(new Pt(q.X * AreaDesenho.TamanhoGuia + (float)(sorte.NextDouble() - 0.5) * 0.12f,
                        q.Y * AreaDesenho.TamanhoGuia + AreaDesenho.GuiaY + (float)(sorte.NextDouble() - 0.5) * 0.12f));
                linhas.Add(nova);
            }
            return new Lancamento { Avaliacao = Avaliador.Avaliar(linhas, new[] { f }), Tempo = 2.4f, Linhas = linhas };
        }

        /// <summary>Passa por cada tela e grava um PNG 1080×1920 de cada uma na pasta.</summary>
        public System.Collections.IEnumerator Capturar(string pasta)
        {
            System.IO.Directory.CreateDirectory(pasta);
            var telas = new KeyValuePair<string, Action>[]
            {
                new KeyValuePair<string, Action>("1-titulo", Titulo),
                new KeyValuePair<string, Action>("2-treino", () => { listaTreino = Simbolos.Todos; Treino(0); }),
                new KeyValuePair<string, Action>("3-resultado", () => { passo = 0; Resultado(Feitico.Corte, Exemplo(Feitico.Corte)); }),
                new KeyValuePair<string, Action>("4-sala1", () => { travessia = new Travessia(); emTravessia = true; IniciarSala(1); }),
                new KeyValuePair<string, Action>("5-corredor", () => { IniciarCorredor(); for (int k = 0; k < 120; k++) corredor.Passar(0.1f, false); AnimarCorredor(0); }),
                new KeyValuePair<string, Action>("6-conquista", () => Conquista(Feitico.Faisca, Titulo)),
                new KeyValuePair<string, Action>("7-sala2", () => IniciarSala(2)),
                new KeyValuePair<string, Action>("8-diario", Diario),
                new KeyValuePair<string, Action>("9-fim", () => Fim("Você atravessou a primeira região!", Tema.Lanterna)),
            };
            var rt = new RenderTexture(1080, 1920, 24) { antiAliasing = 4 };
            var img = new Texture2D(1080, 1920, TextureFormat.RGB24, false);
            foreach (var t in telas)
            {
                t.Value();
                yield return null;
                yield return null;
                cam.targetTexture = rt;
                cam.orthographicSize = Mathf.Max(10f, 4.5f / (1080f / 1920f));
                cam.Render();
                RenderTexture.active = rt;
                img.ReadPixels(new Rect(0, 0, 1080, 1920), 0, 0);
                img.Apply();
                RenderTexture.active = null;
                cam.targetTexture = null;
                System.IO.File.WriteAllBytes(System.IO.Path.Combine(pasta, t.Key + ".png"), img.EncodeToPNG());
            }
            Destroy(img); rt.Release();
            Titulo();
            Debug.Log("Spell: capturas gravadas em " + pasta);
        }

        // ---------- Fim ----------

        void Fim(string titulo, Color c)
        {
            bool perdeu = tela == Tela.Combate && combate.Perdeu;
            bool perdeuCorredor = tela == Tela.Corredor && corredor != null && corredor.Perdeu;
            var criatura = perdeu ? combate.Criatura : Criatura.Cascudo;
            Trocar(Tela.Fim);
            Arte.TextoComBrilho(raiz, titulo, 0, 7.6f, 0.62f, c, 30, Peso.Fraunces800);
            Arte.Rotulo(raiz, "Seus desenhos", 0, 6.4f, Tema.Rotulo);
            Arte.Cartao(raiz, 0, 2.5f, Largura, 6.6f, Tema.RaioCartao, Tema.Painel, 1);
            Arte.Texto(raiz, registro.Resumo().Trim(), 0, 2.5f, 0.36f, Tema.Texto, 30, Peso.Nunito600);
            if (perdeu) Botao("Tentar de novo", -3.3f, Estilo.Principal, () => Lutar(criatura, Combate.CoracoesMax));
            else if (perdeuCorredor) Botao("Tentar de novo", -3.3f, Estilo.Principal, IniciarCorredor);
            Botao("Voltar ao início", -4.9f, perdeu || perdeuCorredor ? Estilo.Secundario : Estilo.Principal, Titulo);
        }
    }
}
