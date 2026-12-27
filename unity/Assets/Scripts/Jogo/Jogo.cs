using System;
using System.Collections.Generic;
using Spell.Core;
using UnityEngine;

namespace Spell.Jogo
{
    /// <summary>
    /// Conduz o protótipo: título, treino, puzzle, combate e fim.
    /// Tudo é criado por código, então a cena pode ficar vazia.
    /// </summary>
    public class Jogo : MonoBehaviour
    {
        enum Tela { Titulo, Treino, Teste, Puzzle, Combate, Fim }

        const float CameraLenta = 0.25f;
        const int DesenhosPorFeiticoNoTeste = 5;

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
        float multiplicadorTempo = 1f;

        // Treino e teste
        int passo;
        // Puzzle
        PuzzleLanternas puzzle;
        int lanterna;
        Transform aguaT, marcador;
        readonly SpriteRenderer[] luzes = new SpriteRenderer[3];
        // Combate
        Combate combate;
        Transform criaturaT, escudoT, modelosT;
        SpriteRenderer avisoBarra, folegoBarra, vidaBarra;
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
            cam.backgroundColor = Arte.Fundo;
            sons = new Sons(gameObject);
            Titulo();
        }

        // ---------- Base ----------

        void Trocar(Tela t)
        {
            if (raiz != null) Destroy(raiz.gameObject);
            raiz = Arte.Grupo(null, "Tela " + t);
            tela = t; area = null; botoes.Clear(); depois = null; espera = 0; tremor = 0; relogio = 0;
            recado = Arte.Texto(raiz, "", 0, -0.55f, 0.45f, Arte.Claro);
            recadoTempo = 0;
        }

        void CriarArea()
        {
            area = new AreaDesenho(raiz);
            area.AoLancar += Lancou;
        }

        void Botao(string s, float y, Color fundo, Color letra, Action acao, float x = 0, float w = 7.4f, float h = 1.3f)
        {
            botoes.Add(new KeyValuePair<Botao, Action>(new Botao(raiz, s, x, y, w, h, fundo, letra), acao));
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
            float dt = Mathf.Min(Time.deltaTime, 0.1f);
            relogio += dt;
            if (recadoTempo > 0 && (recadoTempo -= dt) <= 0) recado.text = "";

            if (Input.GetKeyDown(KeyCode.Escape) && tela != Tela.Titulo) { Titulo(); return; }

            var t = LerToque();
            if (t.Comecou)
                for (int i = 0; i < botoes.Count; i++)
                    if (botoes[i].Key.Contem(t.Pos)) { botoes[i].Value(); return; }

            var telaAntes = raiz;
            bool usado = area != null && area.Atualizar(t, dt);
            if (raiz != telaAntes) return;

            if (depois != null)
            {
                if ((espera -= dt) <= 0) { var a = depois; depois = null; a(); return; }
            }
            else if (tela == Tela.Puzzle && t.Comecou && !usado) EscolherLanterna(t.Pos);
            else if (tela == Tela.Combate) PassarCombate(area.Desenhando ? dt * CameraLenta : dt);

            if (tela == Tela.Puzzle) AnimarPuzzle(dt);
            if (tela == Tela.Combate) AnimarCombate(dt);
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
            Recado((l.TempoAcabou ? "O tempo acabou: " : "O feitiço falhou: ") + l.Avaliacao.Porcentagem + "%", Arte.Coral);
        }

        // ---------- Título ----------

        void Titulo()
        {
            Trocar(Tela.Titulo);
            registro = new Registro();
            Arte.Texto(raiz, "Spell", 0, 7.2f, 1.1f, Arte.Ambar);
            Arte.Texto(raiz, "Protótipo de uma sala", 0, 6f, 0.45f, Arte.Suave);
            Arte.Simbolo(raiz, Feitico.Faisca, -2.8f, 3.4f, 1.9f, Arte.Claro, 5);
            Arte.Simbolo(raiz, Feitico.Casco, 0, 3.4f, 1.9f, Arte.Claro, 5);
            Arte.Simbolo(raiz, Feitico.Redemoinho, 2.8f, 3.4f, 1.9f, Arte.Claro, 5);
            Arte.Texto(raiz, "Desenhe o símbolo para lançar o feitiço.\nPrecisa de 70% de acerto antes do tempo acabar.", 0, 0.9f, 0.36f, Arte.Claro);
            Botao("Jogar", -1.6f, Arte.Ambar, Arte.Fundo, () => Treino(0));
            Botao("Pular o treino", -3.3f, Arte.Pedra, Arte.Claro, Puzzle);
            Botao("Testar os desenhos", -5f, Arte.Pedra, Arte.Claro, () => Teste(0));
            Botao(TextoTempo(), -6.7f, Arte.Pedra, Arte.Claro, () =>
            {
                multiplicadorTempo = multiplicadorTempo > 1.4f ? 1f : 1.5f;
                Titulo();
            });
        }

        string TextoTempo() { return multiplicadorTempo > 1.4f ? "Tempo: mais longo" : "Tempo: normal"; }

        // ---------- Treino e teste ----------

        void Treino(int i)
        {
            passo = i;
            var f = Simbolos.Todos[i];
            string[] usos = { "ataca e acende lanternas", "bloqueia um ataque", "puxa, gira e baixa a água" };
            Trocar(Tela.Treino);
            Arte.Texto(raiz, "Treino " + (i + 1) + " de 3", 0, 8.6f, 0.4f, Arte.Suave);
            Arte.Texto(raiz, Simbolos.Nome(f), 0, 7.6f, 0.9f, Arte.Ambar);
            Arte.Texto(raiz, usos[i], 0, 6.7f, 0.42f, Arte.Claro);
            Arte.Simbolo(raiz, f, 0, 3.8f, 3.6f, Arte.Claro, 5);
            Arte.Texto(raiz, "Cubra o pontilhado, sem pressa.\nPode levantar o dedo entre as linhas.", 0, 0.8f, 0.38f, Arte.Suave);
            CriarArea();
            area.Guia(f);
        }

        void LancouTreino(Lancamento l)
        {
            var f = Simbolos.Todos[passo];
            registro.Anotar("treino", f, l);
            if (!l.Valeu || l.Avaliacao.Feitico != f) { Falhou(l); return; }
            sons.Tocar(l.Forte ? "forte" : "lancar");
            Recado(l.Avaliacao.Porcentagem + "%! Você aprendeu " + Simbolos.Nome(f) + ".", Arte.Verde);
            area.Guia(null);
            Depois(1.5f, () => { if (passo + 1 < 3) Treino(passo + 1); else Puzzle(); });
        }

        void Teste(int i)
        {
            passo = i;
            int total = 3 * DesenhosPorFeiticoNoTeste;
            if (i >= total) { Fim("Resultado do teste", Arte.Ambar); return; }
            var f = Simbolos.Todos[i % 3];
            Trocar(Tela.Teste);
            Arte.Texto(raiz, "Desenho " + (i + 1) + " de " + total, 0, 8.6f, 0.4f, Arte.Suave);
            Arte.Texto(raiz, Simbolos.Nome(f), 0, 7.6f, 0.9f, Arte.Ambar);
            Arte.Simbolo(raiz, f, 0, 4.4f, 3.6f, Arte.Claro, 5);
            Arte.Texto(raiz, "O relógio começa no primeiro toque.", 0, 1.2f, 0.38f, Arte.Suave);
            CriarArea();
            area.Limite = x => Simbolos.Tempo(f) * multiplicadorTempo;
        }

        void LancouTeste(Lancamento l)
        {
            var f = Simbolos.Todos[passo % 3];
            registro.Anotar("teste", f, l);
            if (l.Valeu && l.Avaliacao.Feitico == f)
            {
                sons.Tocar(l.Forte ? "forte" : "lancar");
                Recado(l.Avaliacao.Porcentagem + "%", Arte.Verde);
            }
            else if (l.Valeu) { sons.Tocar("falha"); Recado("Parecido com " + Simbolos.Nome(l.Avaliacao.Feitico), Arte.Coral); }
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
            Arte.Texto(raiz, "Acenda as lanternas na ordem do mural", 0, 8.8f, 0.42f, Arte.Claro);

            // Mural com a ordem certa
            Arte.Caixa(raiz, 0, 7.4f, 6.4f, 1.6f, Arte.Pedra, 1);
            for (int i = 0; i < 3; i++)
            {
                Marca(raiz, puzzle.Ordem[i], -2f + 2f * i, 7.4f, 0.9f, Arte.Ambar);
                if (i < 2) Arte.Texto(raiz, ">", -1f + 2f * i, 7.4f, 0.45f, Arte.Suave);
            }

            // Parede, porta e lanternas
            Arte.Caixa(raiz, 0, 3.3f, 8.4f, 5.8f, Arte.Alfa(Arte.Pedra, 0.6f), 0);
            for (int i = 0; i < 3; i++)
            {
                float x = LanternaX(i);
                Arte.Caixa(raiz, x, LanternaY - 1.15f, 0.3f, 1f, Arte.PedraClara, 2);
                luzes[i] = Arte.Bola(raiz, x, LanternaY, 1.5f, Arte.PedraClara, 3);
                Marca(raiz, i, x, LanternaY, 0.7f, Arte.Fundo);
            }
            marcador = Arte.Texto(raiz, "v", LanternaX(0), LanternaY + 1.2f, 0.6f, Arte.Claro).transform;
            aguaT = Arte.Caixa(raiz, 0, 0.4f, 8.4f, 3.6f, Arte.Alfa(Arte.Agua, 0.6f), 8).transform;
            AnimarPuzzle(10f);

            CriarArea();
            MiniModelos(5.4f);
            area.Limite = f => Simbolos.Tempo(f) * 2 * multiplicadorTempo;
            Recado("A água está alta demais para acender.", Arte.Suave, 5f);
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
            for (int i = 0; i < 3; i++) Arte.Simbolo(g, Simbolos.Todos[i], -2.8f + 2.8f * i, y, 0.95f, Arte.Alfa(Arte.Claro, 0.8f), 9);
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
                    Recado(p + (puzzle.Agua > 0 ? "A água baixou um pouco." : "Toque em uma lanterna e lance Faísca."), Arte.Verde, 4f);
                    break;
                case Evento.LanternaMolhada: Recado("A lanterna está molhada. Baixe a água.", Arte.Coral); break;
                case Evento.LanternaAcesa: Recado(p + "Acendeu! Escolha a próxima.", Arte.Verde); break;
                case Evento.OrdemErrada: sons.Tocar("falha"); Recado("Ordem errada. Veja o mural.", Arte.Coral); break;
                case Evento.PuzzleResolvido:
                    sons.Tocar("vitoria");
                    Recado("A porta se abriu!", Arte.Ambar);
                    Depois(1.8f, () => Lutar(Criatura.Cascudo, Combate.CoracoesMax));
                    break;
                default: Recado("Nada aconteceu.", Arte.Suave); break;
            }
        }

        void AnimarPuzzle(float dt)
        {
            float alvo = puzzle.Agua * 1.6f + 0.4f;
            float h = Mathf.Lerp(aguaT.localScale.y, alvo, Mathf.Min(1f, dt * 4));
            aguaT.localScale = new Vector3(8.4f, h, 1);
            aguaT.localPosition = new Vector3(0, 0.4f + h / 2, 0);
            marcador.localPosition = new Vector3(LanternaX(lanterna), LanternaY + 1.2f + 0.12f * Mathf.Sin(relogio * 5), 0);
            for (int i = 0; i < 3; i++) luzes[i].color = puzzle.Acesa[i] ? Arte.Ambar : Arte.PedraClara;
        }

        // ---------- Combate ----------

        void Lutar(Criatura c, int vidas)
        {
            Trocar(Tela.Combate);
            combate = new Combate(c, vidas);

            for (int i = 0; i < coracoes.Length; i++) coracoes[i] = Arte.Bola(raiz, -3.8f + 0.7f * i, 8.7f, 0.5f, Arte.Coral, 3);
            Arte.Texto(raiz, "Fôlego", 0.55f, 8.7f, 0.34f, Arte.Suave);
            Arte.Caixa(raiz, 2.8f, 8.7f, 2.8f, 0.3f, Arte.Pedra, 1);
            folegoBarra = Arte.Caixa(raiz, 2.8f, 8.7f, 2.8f, 0.3f, Arte.Agua, 2);

            Arte.Texto(raiz, c == Criatura.Cascudo ? "Cascudo" : "Cuspe-sal", 0, 7.6f, 0.6f, Arte.Claro);
            Arte.Caixa(raiz, 0, 7f, 4f, 0.25f, Arte.Pedra, 1);
            vidaBarra = Arte.Caixa(raiz, 0, 7f, 4f, 0.25f, Arte.Verde, 2);

            criaturaT = Arte.Grupo(raiz, "Criatura");
            if (c == Criatura.Cascudo) DesenharCascudo(criaturaT); else DesenharCuspeSal(criaturaT);

            escudoT = Arte.Linha(raiz, Arte.Ambar, 0.2f, 12, Semicirculo(3.4f)).transform;
            escudoT.localPosition = new Vector3(0, 0.6f, 0);
            Arte.Texto(raiz, "Ataque", -3.3f, 0.35f, 0.34f, Arte.Suave);
            Arte.Caixa(raiz, 0.9f, 0.35f, 6.4f, 0.3f, Arte.Pedra, 1);
            avisoBarra = Arte.Caixa(raiz, 0.9f, 0.35f, 6.4f, 0.3f, Arte.Coral, 2);

            modelosT = MiniModelos(6f);
            modelosT.gameObject.SetActive(false);
            Botao("?", 7.6f, Arte.Pedra, Arte.Claro, () => modelosT.gameObject.SetActive(!modelosT.gameObject.activeSelf), 3.8f, 0.9f, 0.9f);
            CriarArea();
            area.Limite = f => Simbolos.Tempo(f) * multiplicadorTempo;
            Recado(c == Criatura.Cascudo ? "Redemoinho vira a concha. Depois, Faísca!" : "Erga o Casco antes do ataque.", Arte.Suave, 6f);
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
            for (int i = 0; i < 4; i++) Arte.Bola(g, -1.2f + 0.8f * i, -1.1f, 0.6f, Arte.Coral, 3);
            Arte.Bola(g, 0, 0, 3f, Arte.PedraClara, 4);
            Arte.Bola(g, 0, 0.1f, 2.2f, Arte.Pedra, 5);
            Arte.Bola(g, 0, 0.2f, 1.3f, Arte.PedraClara, 6);
            Arte.Bola(g, -0.55f, -1f, 0.45f, Arte.Claro, 7); Arte.Bola(g, 0.55f, -1f, 0.45f, Arte.Claro, 7);
            Arte.Bola(g, -0.55f, -1.05f, 0.2f, Arte.Fundo, 8); Arte.Bola(g, 0.55f, -1.05f, 0.2f, Arte.Fundo, 8);
        }

        static void DesenharCuspeSal(Transform g)
        {
            Arte.Bola(g, 0, 0, 2.6f, Arte.Agua, 4);
            for (int i = 0; i < 5; i++)
            {
                float a = Mathf.PI * (0.1f + 0.2f * i);
                Arte.Bola(g, Mathf.Cos(a) * 1.35f, Mathf.Sin(a) * 1.35f, 0.6f, Arte.Claro, 3);
            }
            Arte.Bola(g, -0.5f, 0.4f, 0.5f, Arte.Claro, 5); Arte.Bola(g, 0.5f, 0.4f, 0.5f, Arte.Claro, 5);
            Arte.Bola(g, -0.5f, 0.35f, 0.22f, Arte.Fundo, 6); Arte.Bola(g, 0.5f, 0.35f, 0.22f, Arte.Fundo, 6);
            Arte.Bola(g, 0, -0.5f, 0.7f, Arte.Fundo, 5);
        }

        void PassarCombate(float dt) { Reagir(combate.Passar(dt), ""); }

        void LancouCombate(Lancamento l)
        {
            registro.Anotar("combate", null, l);
            if (!l.Valeu) { Falhou(l); return; }
            if (!combate.TemFolego(l.Avaliacao.Feitico)) { sons.Tocar("falha"); Recado("Sem fôlego. Espere um pouco.", Arte.Coral); return; }
            sons.Tocar(l.Forte ? "forte" : "lancar");
            Reagir(combate.Lancar(l.Avaliacao.Feitico, l.Forte), l.Avaliacao.Porcentagem + "%  ");
        }

        void Reagir(Evento e, string p)
        {
            switch (e)
            {
                case Evento.Nada: break;
                case Evento.ConchaVirou: tremor = 0.4f; Recado(p + "A concha virou! Ataque!", Arte.Verde); break;
                case Evento.ConchaFechou: Recado("O Cascudo se desvirou.", Arte.Suave); break;
                case Evento.BateuNaConcha: Recado("A concha protege. Use Redemoinho.", Arte.Coral); break;
                case Evento.AcertouCriatura: tremor = 0.4f; Recado(p + "Acertou!", Arte.Verde); break;
                case Evento.EscudoErguido: Recado(p + "Casco erguido.", Arte.Verde); break;
                case Evento.AtaqueBloqueado: tremor = 0.3f; Recado("Bloqueou!", Arte.Verde); break;
                case Evento.CristalDevolvido: tremor = 0.5f; Recado("O cristal voltou nele!", Arte.Verde); break;
                case Evento.HeroiFerido: sons.Tocar("ferido"); Recado("Você foi atingido.", Arte.Coral); break;
                case Evento.HeroiVencido:
                    sons.Tocar("ferido");
                    Recado("Você ficou sem forças.", Arte.Coral);
                    Depois(1.5f, () => Fim("A maré venceu desta vez", Arte.Coral));
                    break;
                case Evento.CriaturaVencida:
                    sons.Tocar("vitoria");
                    Recado(p + "Venceu!", Arte.Ambar);
                    if (combate.Criatura == Criatura.Cascudo) Depois(1.8f, () => Lutar(Criatura.CuspeSal, combate.Coracoes));
                    else Depois(1.8f, () => Fim("Você atravessou a sala!", Arte.Ambar));
                    break;
                default: Recado("Não teve efeito.", Arte.Suave); break;
            }
        }

        static void Encher(SpriteRenderer b, float centro, float largura, float p)
        {
            p = Mathf.Clamp01(p);
            var s = b.transform.localScale;
            b.transform.localScale = new Vector3(largura * p, s.y, 1);
            b.transform.localPosition = new Vector3(centro - largura * (1 - p) / 2, b.transform.localPosition.y, 0);
        }

        void AnimarCombate(float dt)
        {
            for (int i = 0; i < coracoes.Length; i++) coracoes[i].color = i < combate.Coracoes ? Arte.Coral : Arte.Pedra;
            Encher(folegoBarra, 2.8f, 2.8f, combate.Folego / Combate.FolegoMax);
            Encher(vidaBarra, 0, 4f, combate.Vida / (float)combate.VidaMax);
            Encher(avisoBarra, 0.9f, 6.4f, combate.Aviso);
            escudoT.gameObject.SetActive(combate.Escudo > 0);
            tremor = Mathf.Max(0, tremor - dt);
            float x = Mathf.Sin(relogio * 60) * tremor * 0.4f;
            // A criatura cresce quando o ataque está perto.
            float s = combate.Venceu ? 0.5f : 1f + 0.25f * combate.Aviso * combate.Aviso;
            criaturaT.localPosition = new Vector3(x, 3.3f + 0.1f * Mathf.Sin(relogio * 2), 0);
            criaturaT.localScale = new Vector3(s, combate.Virado > 0 ? -s : s, 1);
        }

        // ---------- Fim ----------

        void Fim(string titulo, Color c)
        {
            bool perdeu = tela == Tela.Combate && combate.Perdeu;
            var criatura = perdeu ? combate.Criatura : Criatura.Cascudo;
            Trocar(Tela.Fim);
            Arte.Texto(raiz, titulo, 0, 7.4f, 0.62f, c);
            Arte.Texto(raiz, "Seus desenhos", 0, 5.9f, 0.45f, Arte.Suave);
            Arte.Texto(raiz, registro.Resumo(), 0, 2.4f, 0.42f, Arte.Claro);
            if (perdeu) Botao("Tentar de novo", -3.3f, Arte.Ambar, Arte.Fundo, () => Lutar(criatura, Combate.CoracoesMax));
            Botao("Voltar ao início", -5f, perdeu ? Arte.Pedra : Arte.Ambar, perdeu ? Arte.Claro : Arte.Fundo, Titulo);
        }
    }
}
