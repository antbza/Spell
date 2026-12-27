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
        /// <summary>O desenho como foi lançado, para a tela de resultado.</summary>
        public List<List<Pt>> Linhas;
        public bool Valeu { get { return Avaliacao.Porcentagem >= Avaliador.Minimo; } }
        public bool Forte { get { return Avaliacao.Porcentagem >= Avaliador.Forte; } }
    }

    /// <summary>Metade de baixo da tela: tinta, relógio, porcentagem e botões.</summary>
    public class AreaDesenho
    {
        public const float X = 4.2f, Topo = -1.3f, Base = -7.2f;
        public const float CentroY = (Topo + Base) / 2, TamanhoGuia = 4.8f, GuiaY = CentroY - 0.25f;
        public const float BotoesY = -8.1f, LimparX = -2.2f, LancarX = 2.2f;

        public event Action<Lancamento> AoLancar;
        /// <summary>Escolhe o limite de tempo quando o jogo identifica o feitiço. Zero é sem limite.</summary>
        public Func<Feitico, float> Limite = f => 0;
        /// <summary>Magias que o desenho pode ser (no treino de uma conquista entra a magia nova).</summary>
        public IList<Feitico> Permitidas = Simbolos.Todos;
        public bool Ativa = true;
        public bool Desenhando { get { return linhas.Count > 0; } }

        readonly Transform raiz;
        readonly TextMesh nome, porcentagem, dica;
        readonly Barra barra;
        readonly List<List<Pt>> linhas = new List<List<Pt>>();
        readonly List<Traco> tinta = new List<Traco>();
        readonly Botao lancar, limpar;
        Transform guia, faltou;
        bool riscando;
        float tempo, limite, proximaConta, apagarFaltou;
        string textoDica = "Desenhe aqui";

        public AreaDesenho(Transform pai)
        {
            raiz = Arte.Grupo(pai, "Area de desenho");
            Arte.CartaoComBorda(raiz, 0, CentroY, X * 2, Topo - Base, Tema.RaioArea, Tema.Area, Tema.AreaBorda, 0);
            barra = new Barra(raiz, 0, Topo + 0.3f, X * 2, 0.19f, Tema.Painel, Tema.Lanterna, 1);
            nome = Arte.Rotulo(raiz, "", -X + 0.42f, Topo - 0.42f, Tema.Rotulo, 5, TextAnchor.MiddleLeft);
            porcentagem = Arte.Texto(raiz, "", X - 0.42f, Topo - 0.5f, 0.95f, Tema.Magia, 5, Peso.Fraunces800, TextAnchor.MiddleRight);
            dica = Arte.Texto(raiz, textoDica, 0, Base + 0.42f, 0.33f, Tema.Texto2, 5, Peso.Nunito600);
            limpar = new Botao(raiz, "Limpar", LimparX, BotoesY, 3.8f, Tema.AlturaBotao, Estilo.Secundario);
            lancar = new Botao(raiz, "Lançar", LancarX, BotoesY, 3.8f, Tema.AlturaBotao, Estilo.Principal);
        }

        /// <summary>Dica curta no pé do cartão.</summary>
        public string Dica { set { textoDica = value; dica.text = value; } }

        public void Guia(Feitico? f)
        {
            if (guia != null) UnityEngine.Object.Destroy(guia.gameObject);
            guia = f.HasValue ? Arte.Pontilhado(raiz, f.Value, 0, GuiaY, TamanhoGuia, Tema.BordaForte, 6) : null;
            Mostrar();
        }

        public void Apagar()
        {
            foreach (var l in tinta) l.Destruir();
            tinta.Clear(); linhas.Clear();
            riscando = false; tempo = 0; limite = 0; proximaConta = 0;
            porcentagem.text = ""; nome.text = "";
            Mostrar();
        }

        void Mostrar()
        {
            dica.gameObject.SetActive(faltou == null);
            float p = limite > 0 ? Mathf.Clamp01(1 - tempo / limite) : 1;
            barra.Definir(p, p < 0.3f ? Tema.Coral : Tema.Lanterna);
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
            var tr = new Traco(raiz, Tema.Magia, 0.16f, 10);
            tr.Adicionar(p);
            tinta.Add(tr);
        }

        void LimparTinta()
        {
            foreach (var l in tinta) l.Destruir();
            tinta.Clear();
            linhas.Clear();
            linhas.Add(new List<Pt>());
            tinta.Add(new Traco(raiz, Tema.Magia, 0.16f, 10));
            riscando = false;
        }

        void Continuar(Vector2 p)
        {
            p.x = Mathf.Clamp(p.x, -X, X);
            p.y = Mathf.Clamp(p.y, Base, Topo);
            var l = linhas[linhas.Count - 1];
            if (l.Count > 0)
            {
                var u = l[l.Count - 1];
                if ((new Vector2(u.X, u.Y) - p).sqrMagnitude < 0.0036f) return;
            }
            l.Add(new Pt(p.x, p.y));
            tinta[tinta.Count - 1].Adicionar(p);
        }

        void Conferir()
        {
            var a = Avaliador.Avaliar(linhas, Permitidas);
            bool reconheceu = a.Porcentagem >= 35;
            // Enquanto não reconhece, vale o maior tempo. Depois, o tempo do feitiço identificado.
            float maior = 0;
            foreach (var f in Permitidas) maior = Mathf.Max(maior, Limite(f));
            limite = reconheceu ? Limite(a.Feitico) : maior;
            nome.text = reconheceu ? Arte.Espacar(Simbolos.Nome(a.Feitico)) : "";
            porcentagem.text = reconheceu ? a.Porcentagem + "%" : "…";
            porcentagem.color = reconheceu ? Tema.Faixa(a.Porcentagem) : Tema.Rotulo;
        }

        public static Color CorDaNota(int p) { return Tema.Faixa(p); }

        void Concluir(bool acabou)
        {
            var copia = new List<List<Pt>>();
            foreach (var l in linhas) copia.Add(new List<Pt>(l));
            var r = new Lancamento { Avaliacao = Avaliador.Avaliar(linhas, Permitidas), Tempo = tempo, TempoAcabou = acabou, Linhas = copia };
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
                if (Dentro(new Vector2(p.X, p.Y))) Arte.Bola(faltou, p.X, p.Y, 0.16f, Tema.Coral, 11);
            apagarFaltou = 1.5f;
            Mostrar();
        }

        void LimparFaltou()
        {
            if (faltou != null) UnityEngine.Object.Destroy(faltou.gameObject);
            faltou = null;
        }
    }

    public enum Estilo { Principal, Secundario, Fantasma, Icone }

    public class Botao
    {
        readonly float x, y, w, h;
        public readonly TextMesh Texto;

        public Botao(Transform pai, string s, float x, float y, float w, float h, Estilo estilo)
        {
            this.x = x; this.y = y; this.w = w; this.h = h;
            float raio = estilo == Estilo.Icone ? 0.29f : Tema.RaioBotao;
            Color letra;
            switch (estilo)
            {
                case Estilo.Principal:
                    Arte.Cartao(pai, x, y, w, h, raio, Tema.Lanterna, 20);
                    letra = Tema.TextoEscuro;
                    break;
                case Estilo.Secundario:
                    Arte.CartaoComBorda(pai, x, y, w, h, raio, Arte.Alfa(Tema.Fundo, 0.85f), Tema.BordaForte, 20);
                    letra = Tema.Texto;
                    break;
                case Estilo.Icone:
                    Arte.CartaoComBorda(pai, x, y, w, h, raio, Tema.Painel, Tema.Borda, 20);
                    letra = Tema.Texto;
                    break;
                default:
                    letra = Tema.Texto2;
                    break;
            }
            float altura = estilo == Estilo.Principal ? Tema.LetraBotao : estilo == Estilo.Fantasma ? 0.36f : estilo == Estilo.Icone ? 0.62f : 0.4f;
            var peso = estilo == Estilo.Principal || estilo == Estilo.Icone ? Peso.Nunito800 : Peso.Nunito600;
            Texto = Arte.Texto(pai, s, x, y, altura, letra, 22, peso);
        }

        public bool Contem(Vector2 p) { return Mathf.Abs(p.x - x) <= w / 2 && Mathf.Abs(p.y - y) <= h / 2; }
    }
}
