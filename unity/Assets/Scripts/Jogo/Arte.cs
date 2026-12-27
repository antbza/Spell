using System.Collections.Generic;
using Spell.Core;
using UnityEngine;

namespace Spell.Jogo
{
    /// <summary>Formas simples criadas por código, para o protótipo não depender de imagens.</summary>
    public static class Arte
    {
        public static readonly Color Fundo = Cor(0x10, 0x1B, 0x2D);
        public static readonly Color Pedra = Cor(0x24, 0x38, 0x52);
        public static readonly Color PedraClara = Cor(0x4A, 0x65, 0x85);
        public static readonly Color Agua = Cor(0x2B, 0x8C, 0x9E);
        public static readonly Color Coral = Cor(0xF0, 0x7A, 0x6A);
        public static readonly Color Ambar = Cor(0xFF, 0xC2, 0x5C);
        public static readonly Color Claro = Cor(0xEE, 0xF3, 0xF7);
        public static readonly Color Suave = Cor(0x9F, 0xB4, 0xC8);
        public static readonly Color Verde = Cor(0x7F, 0xD8, 0xA4);

        static Sprite quadrado, circulo;
        static Material material;
        static Font fonte;

        static Color Cor(int r, int g, int b) { return new Color(r / 255f, g / 255f, b / 255f, 1f); }

        public static Color Alfa(Color c, float a) { return new Color(c.r, c.g, c.b, a); }

        static Sprite Criar(int n, bool redondo)
        {
            // O quadrado é cor chapada: Point evita bordas borradas ao esticar uma textura pequena.
            // O círculo usa mipmaps para continuar liso tanto grande quanto nos pontinhos pequenos.
            var t = new Texture2D(n, n, TextureFormat.RGBA32, redondo);
            t.wrapMode = TextureWrapMode.Clamp;
            t.filterMode = redondo ? FilterMode.Trilinear : FilterMode.Point;
            t.anisoLevel = 0;
            var px = new Color[n * n];
            float r = n / 2f;
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = x + 0.5f - r, dy = y + 0.5f - r;
                    float a = redondo ? Mathf.Clamp01(r - Mathf.Sqrt(dx * dx + dy * dy)) : 1f;
                    px[y * n + x] = new Color(1f, 1f, 1f, a);
                }
            t.SetPixels(px);
            t.Apply(redondo, true);
            return Sprite.Create(t, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n);
        }

        public static Transform Grupo(Transform pai, string nome)
        {
            var g = new GameObject(nome);
            g.transform.SetParent(pai, false);
            return g.transform;
        }

        static SpriteRenderer Forma(Transform pai, Sprite s, float x, float y, float w, float h, Color c, int ordem)
        {
            var g = new GameObject("Forma");
            g.transform.SetParent(pai, false);
            g.transform.localPosition = new Vector3(x, y, 0);
            g.transform.localScale = new Vector3(w, h, 1);
            var r = g.AddComponent<SpriteRenderer>();
            r.sprite = s; r.color = c; r.sortingOrder = ordem;
            return r;
        }

        public static SpriteRenderer Caixa(Transform pai, float x, float y, float w, float h, Color c, int ordem)
        {
            if (quadrado == null) quadrado = Criar(4, false);
            return Forma(pai, quadrado, x, y, w, h, c, ordem);
        }

        public static SpriteRenderer Bola(Transform pai, float x, float y, float d, Color c, int ordem)
        {
            if (circulo == null) circulo = Criar(512, true);
            return Forma(pai, circulo, x, y, d, d, c, ordem);
        }

        public static LineRenderer Linha(Transform pai, Color c, float largura, int ordem)
        {
            if (material == null) material = new Material(Shader.Find("Sprites/Default"));
            var g = new GameObject("Linha");
            g.transform.SetParent(pai, false);
            var l = g.AddComponent<LineRenderer>();
            l.sharedMaterial = material;
            l.useWorldSpace = false;
            l.startWidth = largura; l.endWidth = largura;
            l.startColor = c; l.endColor = c;
            l.numCapVertices = 4; l.numCornerVertices = 4;
            l.sortingOrder = ordem;
            l.positionCount = 0;
            return l;
        }

        public static LineRenderer Linha(Transform pai, Color c, float largura, int ordem, params Vector2[] pontos)
        {
            var l = Linha(pai, c, largura, ordem);
            l.positionCount = pontos.Length;
            for (int i = 0; i < pontos.Length; i++) l.SetPosition(i, new Vector3(pontos[i].x, pontos[i].y, 0));
            return l;
        }

        /// <summary>Texto com altura de letra em unidades do mundo (a tela tem 20 de altura).</summary>
        public static TextMesh Texto(Transform pai, string s, float x, float y, float altura, Color c, int ordem = 50)
        {
            if (fonte == null) fonte = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var g = new GameObject("Texto");
            g.transform.SetParent(pai, false);
            g.transform.localPosition = new Vector3(x, y, 0);
            var t = g.AddComponent<TextMesh>();
            t.font = fonte;
            // Fonte rasterizada grande e characterSize menor: mesmo tamanho na tela, letras nítidas.
            const int tamanhoFonte = 160;
            t.fontSize = tamanhoFonte;
            t.characterSize = altura * 10f / tamanhoFonte;
            t.anchor = TextAnchor.MiddleCenter;
            t.alignment = TextAlignment.Center;
            t.color = c;
            t.text = s;
            var r = g.GetComponent<MeshRenderer>();
            r.sharedMaterial = fonte.material;
            r.sortingOrder = ordem;
            return t;
        }

        /// <summary>Desenha o modelo de um feitiço com linhas contínuas.</summary>
        public static Transform Simbolo(Transform pai, Feitico f, float x, float y, float tamanho, Color c, int ordem)
        {
            var g = Grupo(pai, "Simbolo " + f);
            g.localPosition = new Vector3(x, y, 0);
            foreach (var linha in Simbolos.Modelo(f))
            {
                var v = new Vector2[linha.Count];
                for (int i = 0; i < v.Length; i++) v[i] = new Vector2(linha[i].X * tamanho, linha[i].Y * tamanho);
                Linha(g, c, tamanho * 0.05f, ordem, v);
            }
            return g;
        }

        /// <summary>Desenha o modelo pontilhado, para cobrir com o dedo.</summary>
        public static Transform Pontilhado(Transform pai, Feitico f, float x, float y, float tamanho, Color c, int ordem)
        {
            var g = Grupo(pai, "Pontilhado " + f);
            g.localPosition = new Vector3(x, y, 0);
            foreach (var linha in Simbolos.Modelo(f))
            {
                float falta = 0;
                for (int i = 1; i < linha.Count; i++)
                {
                    var a = new Vector2(linha[i - 1].X, linha[i - 1].Y) * tamanho;
                    var b = new Vector2(linha[i].X, linha[i].Y) * tamanho;
                    float comp = (b - a).magnitude;
                    if (comp <= 0) continue;
                    float p = falta;
                    for (; p <= comp; p += 0.2f)
                    {
                        var q = a + (b - a) * (p / comp);
                        Bola(g, q.x, q.y, 0.1f, c, ordem);
                    }
                    falta = p - comp;
                }
            }
            return g;
        }
    }

    /// <summary>Sons curtos gerados por código.</summary>
    public class Sons
    {
        readonly AudioSource fonte;
        readonly Dictionary<string, AudioClip> clipes = new Dictionary<string, AudioClip>();

        public Sons(GameObject dono)
        {
            fonte = dono.AddComponent<AudioSource>();
            Criar("lancar", 0.25f, 440, 880);
            Criar("forte", 0.4f, 440, 1320);
            Criar("falha", 0.3f, 220, 140);
            Criar("ferido", 0.35f, 160, 70);
            Criar("vitoria", 0.7f, 523, 1047);
        }

        void Criar(string nome, float duracao, float de, float ate)
        {
            const int taxa = 22050;
            int n = (int)(taxa * duracao);
            var d = new float[n];
            float fase = 0;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)n;
                fase += 2 * Mathf.PI * Mathf.Lerp(de, ate, t) / taxa;
                d[i] = Mathf.Sin(fase) * Mathf.Min(1f, t * 20f) * (1 - t) * 0.3f;
            }
            var c = AudioClip.Create(nome, n, 1, taxa, false);
            c.SetData(d, 0);
            clipes[nome] = c;
        }

        public void Tocar(string nome) { fonte.PlayOneShot(clipes[nome]); }
    }
}
