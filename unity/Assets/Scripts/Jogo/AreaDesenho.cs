using System;
using System.Collections.Generic;
using Spell.Core;
using UnityEngine;

namespace Spell.Jogo
{
    public struct Toque
    {
        public bool Comecou, Segurando;
        public Vector2 Pos;
    }

    public class Lancamento
    {
        public Avaliacao Avaliacao;
        public float Tempo;
        public bool TempoAcabou;
        public bool Valeu { get { return Avaliacao.Porcentagem >= Avaliador.Minimo; } }
        public bool Forte { get { return Avaliacao.Porcentagem >= Avaliador.Forte; } }
    }

    /// <summary>Metade de baixo da tela: tinta, relógio, porcentagem e botões.</summary>
    public class AreaDesenho
    {
        public const float X = 4.2f, Topo = -1.3f, Base = -7.2f;
        const float CentroY = (Topo + Base) / 2, TamanhoGuia = 4.8f;

        public event Action<Lancamento> AoLancar;
        /// <summary>Escolhe o limite de tempo quando o jogo identifica o feitiço. Zero é sem limite.</summary>
        public Func<Feitico, float> Limite = f => 0;
        public bool Ativa = true;
        public bool Desenhando { get { return linhas.Count > 0; } }

        readonly Transform raiz;
        readonly TextMesh porcentagem, dica;
        readonly SpriteRenderer barra;
        readonly List<List<Pt>> linhas = new List<List<Pt>>();
        readonly List<LineRenderer> tinta = new List<LineRenderer>();
        readonly Botao lancar, limpar;
        Transform guia, faltou;
        bool riscando;
        float tempo, limite, proximaConta, apagarFaltou;

        public AreaDesenho(Transform pai)
        {
            raiz = Arte.Grupo(pai, "Area de desenho");
            Arte.Caixa(raiz, 0, CentroY, X * 2, Topo - Base, Arte.Alfa(Arte.Pedra, 0.55f), 0);
            Arte.Caixa(raiz, 0, Topo + 0.12f, X * 2, 0.16f, Arte.Pedra, 1);
            barra = Arte.Caixa(raiz, 0, Topo + 0.12f, X * 2, 0.16f, Arte.Ambar, 2);
            porcentagem = Arte.Texto(raiz, "", 0, Topo - 0.4f, 0.5f, Arte.Claro);
            dica = Arte.Texto(raiz, "Desenhe aqui", 0, CentroY, 0.5f, Arte.Alfa(Arte.Suave, 0.7f), 5);
            limpar = new Botao(raiz, "Limpar", -2.2f, -8.1f, 3.8f, 1.2f, Arte.Pedra, Arte.Claro);
            lancar = new Botao(raiz, "Lançar", 2.2f, -8.1f, 3.8f, 1.2f, Arte.Ambar, Arte.Fundo);
        }

        public void Guia(Feitico? f)
        {
            if (guia != null) UnityEngine.Object.Destroy(guia.gameObject);
            guia = f.HasValue
                ? Arte.Pontilhado(raiz, f.Value, 0, CentroY - 0.25f, TamanhoGuia, Arte.Alfa(Arte.Suave, 0.6f), 6)
                : null;
            Mostrar();
        }

        public void Apagar()
        {
            foreach (var l in tinta) UnityEngine.Object.Destroy(l.gameObject);
            tinta.Clear(); linhas.Clear();
            riscando = false; tempo = 0; limite = 0; proximaConta = 0;
            porcentagem.text = "";
            Mostrar();
        }

        void Mostrar()
        {
            dica.gameObject.SetActive(!Desenhando && guia == null && faltou == null);
            float p = limite > 0 ? Mathf.Clamp01(1 - tempo / limite) : 1;
            barra.transform.localScale = new Vector3(X * 2 * p, 0.16f, 1);
            barra.color = p < 0.3f ? Arte.Coral : Arte.Ambar;
        }

        /// <summary>Atualiza a área. Devolve verdadeiro se o toque foi usado aqui.</summary>
        public bool Atualizar(Toque t, float dt)
        {
            if (faltou != null && (apagarFaltou -= dt) <= 0) LimparFaltou();
            if (!Ativa) { if (Desenhando) Apagar(); return false; }

            bool usado = false;
            if (t.Comecou)
            {
                if (lancar.Contem(t.Pos)) { usado = true; if (Desenhando) { Concluir(false); return true; } }
                else if (limpar.Contem(t.Pos))
                {
                    // Limpar recomeça o desenho, mas não devolve o tempo já gasto.
                    usado = true;
                    if (Desenhando) LimparTinta();
                }
                else if (Dentro(t.Pos)) { usado = true; ComecarLinha(t.Pos); }
            }
            else if (t.Segurando && riscando) { usado = true; Continuar(t.Pos); }
            else if (!t.Segurando) riscando = false;

            if (Desenhando)
            {
                tempo += dt;
                proximaConta -= dt;
                if (proximaConta <= 0) { Conferir(); proximaConta = 0.15f; }
                if (limite > 0 && tempo >= limite) { Concluir(true); return usado; }
            }
            Mostrar();
            return usado;
        }

        static bool Dentro(Vector2 p) { return Mathf.Abs(p.x) <= X && p.y <= Topo && p.y >= Base; }

        void ComecarLinha(Vector2 p)
        {
            LimparFaltou();
            riscando = true;
            linhas.Add(new List<Pt> { new Pt(p.x, p.y) });
            tinta.Add(Arte.Linha(raiz, Arte.Ambar, 0.16f, 10, p));
        }

        void LimparTinta()
        {
            foreach (var l in tinta) UnityEngine.Object.Destroy(l.gameObject);
            tinta.Clear();
            linhas.Clear();
            linhas.Add(new List<Pt>());
            tinta.Add(Arte.Linha(raiz, Arte.Ambar, 0.16f, 10));
            riscando = false;
        }

        void Continuar(Vector2 p)
        {
            p.x = Mathf.Clamp(p.x, -X, X);
            p.y = Mathf.Clamp(p.y, Base, Topo);
            var l = linhas[linhas.Count - 1];
            var u = l[l.Count - 1];
            if ((new Vector2(u.X, u.Y) - p).sqrMagnitude < 0.0036f) return;
            l.Add(new Pt(p.x, p.y));
            var r = tinta[tinta.Count - 1];
            r.positionCount = l.Count;
            r.SetPosition(l.Count - 1, new Vector3(p.x, p.y, 0));
        }

        void Conferir()
        {
            var a = Avaliador.Avaliar(linhas, Simbolos.Todos);
            bool reconheceu = a.Porcentagem >= 35;
            // Enquanto não reconhece, vale o maior tempo. Depois, o tempo do feitiço identificado.
            float maior = 0;
            foreach (var f in Simbolos.Todos) maior = Mathf.Max(maior, Limite(f));
            limite = reconheceu ? Limite(a.Feitico) : maior;
            porcentagem.text = reconheceu ? Simbolos.Nome(a.Feitico) + "  " + a.Porcentagem + "%" : "...";
            porcentagem.color = CorDaNota(a.Porcentagem);
        }

        public static Color CorDaNota(int p)
        {
            return p >= Avaliador.Forte ? Arte.Ambar : p >= Avaliador.Minimo ? Arte.Verde : Arte.Suave;
        }

        void Concluir(bool acabou)
        {
            var r = new Lancamento { Avaliacao = Avaliador.Avaliar(linhas, Simbolos.Todos), Tempo = tempo, TempoAcabou = acabou };
            Apagar();
            if (!r.Valeu) MostrarFaltou(r.Avaliacao.Faltou);
            if (AoLancar != null) AoLancar(r);
        }

        void MostrarFaltou(List<Pt> pontos)
        {
            LimparFaltou();
            if (pontos.Count == 0) return;
            faltou = Arte.Grupo(raiz, "Faltou");
            foreach (var p in pontos)
                if (Dentro(new Vector2(p.X, p.Y))) Arte.Bola(faltou, p.X, p.Y, 0.14f, Arte.Coral, 11);
            apagarFaltou = 1.5f;
            Mostrar();
        }

        void LimparFaltou()
        {
            if (faltou != null) UnityEngine.Object.Destroy(faltou.gameObject);
            faltou = null;
        }
    }

    public class Botao
    {
        readonly float x, y, w, h;
        public readonly TextMesh Texto;

        public Botao(Transform pai, string s, float x, float y, float w, float h, Color fundo, Color letra)
        {
            this.x = x; this.y = y; this.w = w; this.h = h;
            Arte.Caixa(pai, x, y, w, h, fundo, 20);
            Texto = Arte.Texto(pai, s, x, y, 0.5f, letra);
        }

        public bool Contem(Vector2 p) { return Mathf.Abs(p.x - x) <= w / 2 && Mathf.Abs(p.y - y) <= h / 2; }
    }
}
