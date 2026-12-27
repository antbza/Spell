using System.Collections.Generic;
using Spell.Core;
using UnityEngine;

namespace Spell.Jogo
{
    public enum Peso { Fraunces800, Fraunces600, Nunito400, Nunito600, Nunito800 }

    /// <summary>Formas criadas por código, no visual do Spell (spec 004), para o protótipo não depender de imagens.</summary>
    public static class Arte
    {
        static Sprite circulo, coracaoCheio, coracaoVazio;
        static readonly Dictionary<int, Sprite> arredondados = new Dictionary<int, Sprite>();
        static Material material;
        static readonly Dictionary<Peso, Font> fontes = new Dictionary<Peso, Font>();

        public static Color Alfa(Color c, float a) { return new Color(c.r, c.g, c.b, a); }

        public static Material MaterialPadrao() { return Material(); }

        static Material Material()
        {
            if (material == null) material = new Material(Shader.Find("Sprites/Default"));
            return material;
        }

        static Texture2D Textura(int n, bool mipmaps)
        {
            var t = new Texture2D(n, n, TextureFormat.RGBA32, mipmaps);
            t.wrapMode = TextureWrapMode.Clamp;
            t.filterMode = mipmaps ? FilterMode.Trilinear : FilterMode.Bilinear;
            return t;
        }

        /// <summary>Círculo liso, com mipmaps para ficar bom grande e nos pontinhos.</summary>
        static Sprite Circulo()
        {
            if (circulo != null) return circulo;
            const int n = 512;
            var t = Textura(n, true);
            var px = new Color[n * n];
            float r = n / 2f;
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = x + 0.5f - r, dy = y + 0.5f - r;
                    px[y * n + x] = new Color(1, 1, 1, Mathf.Clamp01(r - Mathf.Sqrt(dx * dx + dy * dy)));
                }
            t.SetPixels(px); t.Apply(true, true);
            return circulo = Sprite.Create(t, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n);
        }

        /// <summary>Retângulo de cantos arredondados em 9 fatias: os cantos não deformam ao esticar.</summary>
        static Sprite Arredondado(float raio)
        {
            int chave = Mathf.RoundToInt(raio * 1000);
            Sprite s;
            if (arredondados.TryGetValue(chave, out s)) return s;
            const int n = 128, r = 48;
            var t = Textura(n, false);
            var px = new Color[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float cx = Mathf.Clamp(x + 0.5f, r, n - r), cy = Mathf.Clamp(y + 0.5f, r, n - r);
                    float dx = x + 0.5f - cx, dy = y + 0.5f - cy;
                    px[y * n + x] = new Color(1, 1, 1, Mathf.Clamp01(r - Mathf.Sqrt(dx * dx + dy * dy) + 0.5f));
                }
            t.SetPixels(px); t.Apply(false, true);
            s = Sprite.Create(t, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), r / raio, 0, SpriteMeshType.FullRect, new Vector4(r + 1, r + 1, r + 1, r + 1));
            arredondados[chave] = s;
            return s;
        }

        static bool DentroDoCoracao(float x, float y)
        {
            // Curva do coração: (x² + y² − 1)³ − x²y³ ≤ 0, com x de −1,2 a 1,2 e y de −1,1 a 1,3.
            float a = x * x + y * y - 1;
            return a * a * a - x * x * y * y * y <= 0;
        }

        static Sprite Coracao(bool cheio)
        {
            if (cheio && coracaoCheio != null) return coracaoCheio;
            if (!cheio && coracaoVazio != null) return coracaoVazio;
            const int n = 128, ss = 4;
            var t = Textura(n, true);
            var px = new Color[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    int dentro = 0;
                    for (int sy = 0; sy < ss; sy++)
                        for (int sx = 0; sx < ss; sx++)
                        {
                            float u = ((x + (sx + 0.5f) / ss) / n) * 2.5f - 1.25f;
                            float v = ((y + (sy + 0.5f) / ss) / n) * 2.5f - 1.15f;
                            bool fora = DentroDoCoracao(u, v);
                            bool miolo = DentroDoCoracao(u / 0.8f, (v - 0.05f) / 0.8f);
                            if (cheio ? fora : fora && !miolo) dentro++;
                        }
                    px[y * n + x] = new Color(1, 1, 1, dentro / (float)(ss * ss));
                }
            t.SetPixels(px); t.Apply(true, true);
            var s = Sprite.Create(t, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n);
            if (cheio) coracaoCheio = s; else coracaoVazio = s;
            return s;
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

        /// <summary>Cartão de cantos arredondados, com o tamanho em unidades do mundo.</summary>
        public static SpriteRenderer Cartao(Transform pai, float x, float y, float w, float h, float raio, Color c, int ordem)
        {
            raio = Mathf.Max(0.01f, Mathf.Min(raio, Mathf.Min(w, h) / 2));
            var g = new GameObject("Cartao");
            g.transform.SetParent(pai, false);
            g.transform.localPosition = new Vector3(x, y, 0);
            var r = g.AddComponent<SpriteRenderer>();
            r.sprite = Arredondado(raio);
            r.drawMode = SpriteDrawMode.Sliced;
            r.size = new Vector2(w, h);
            r.color = c; r.sortingOrder = ordem;
            return r;
        }

        /// <summary>Cartão com contorno: um cartão da cor da borda e outro do fundo por cima.</summary>
        public static SpriteRenderer CartaoComBorda(Transform pai, float x, float y, float w, float h, float raio, Color fundo, Color borda, int ordem)
        {
            Cartao(pai, x, y, w, h, raio, borda, ordem);
            float e = Tema.Contorno;
            return Cartao(pai, x, y, w - 2 * e, h - 2 * e, raio - e, fundo, ordem);
        }

        /// <summary>Quadrado de cor chapada (cantos retos).</summary>
        public static SpriteRenderer Caixa(Transform pai, float x, float y, float w, float h, Color c, int ordem)
        {
            return Cartao(pai, x, y, w, h, 0.01f, c, ordem);
        }

        public static SpriteRenderer Bola(Transform pai, float x, float y, float d, Color c, int ordem)
        {
            return Forma(pai, Circulo(), x, y, d, d, c, ordem);
        }

        /// <summary>Elipse cheia, com os raios em unidades do mundo.</summary>
        public static SpriteRenderer Elipse(Transform pai, float x, float y, float rx, float ry, Color c, int ordem)
        {
            return Forma(pai, Circulo(), x, y, rx * 2, ry * 2, c, ordem);
        }

        /// <summary>Elipse com contorno escuro fino (figuras 2.5D da spec 005).</summary>
        public static SpriteRenderer ElipseComContorno(Transform pai, float x, float y, float rx, float ry, Color c, int ordem)
        {
            Elipse(pai, x, y, rx + 0.025f, ry + 0.025f, Tema.Fundo, ordem);
            return Elipse(pai, x, y, rx, ry, c, ordem);
        }

        /// <summary>Polígono convexo cheio (os pontos em volta, em qualquer sentido).</summary>
        public static MeshRenderer Poligono(Transform pai, Color c, int ordem, params Vector2[] pontos)
        {
            var m = new Malha();
            m.Poligono(c, pontos);
            return m.Criar(pai, ordem);
        }

        public static SpriteRenderer Coracao(Transform pai, float x, float y, float tamanho, bool cheio, int ordem)
        {
            return Forma(pai, Coracao(cheio), x, y, tamanho, tamanho, Tema.Lanterna, ordem);
        }

        public static void TrocarCoracao(SpriteRenderer r, bool cheio) { r.sprite = Coracao(cheio); }

        public static LineRenderer Linha(Transform pai, Color c, float largura, int ordem)
        {
            var g = new GameObject("Linha");
            g.transform.SetParent(pai, false);
            var l = g.AddComponent<LineRenderer>();
            l.sharedMaterial = Material();
            l.useWorldSpace = false;
            l.startWidth = largura; l.endWidth = largura;
            l.startColor = c; l.endColor = c;
            l.numCapVertices = 6; l.numCornerVertices = 6;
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

        /// <summary>Contorno de círculo.</summary>
        public static LineRenderer Anel(Transform pai, float x, float y, float raio, Color c, float largura, int ordem)
        {
            var v = new Vector2[65];
            for (int i = 0; i < v.Length; i++)
            {
                float a = Mathf.PI * 2 * i / 64;
                v[i] = new Vector2(x + Mathf.Cos(a) * raio, y + Mathf.Sin(a) * raio);
            }
            return Linha(pai, c, largura, ordem, v);
        }

        /// <summary>Camada de onda que vai da curva até o pé da tela.</summary>
        public static MeshRenderer Onda(Transform pai, float y, float amplitude, float fase, Color c, int ordem)
        {
            var g = new GameObject("Onda");
            g.transform.SetParent(pai, false);
            const int n = 48;
            const float x0 = -8f, x1 = 8f, pe = -11f;
            var v = new Vector3[(n + 1) * 2];
            var cores = new Color[v.Length];
            var tri = new int[n * 6];
            for (int i = 0; i <= n; i++)
            {
                float x = Mathf.Lerp(x0, x1, i / (float)n);
                float topo = y + amplitude * Mathf.Sin(x * 0.75f + fase);
                v[i * 2] = new Vector3(x, topo, 0);
                v[i * 2 + 1] = new Vector3(x, pe, 0);
                cores[i * 2] = c; cores[i * 2 + 1] = c;
                if (i < n)
                {
                    int k = i * 6, a = i * 2;
                    tri[k] = a; tri[k + 1] = a + 2; tri[k + 2] = a + 1;
                    tri[k + 3] = a + 1; tri[k + 4] = a + 2; tri[k + 5] = a + 3;
                }
            }
            var m = new Mesh { vertices = v, colors = cores, triangles = tri };
            g.AddComponent<MeshFilter>().sharedMesh = m;
            var r = g.AddComponent<MeshRenderer>();
            r.sharedMaterial = Material();
            r.sortingOrder = ordem;
            return r;
        }

        static Font Fonte(Peso p)
        {
            Font f;
            if (fontes.TryGetValue(p, out f) && f != null) return f;
            string nome = p == Peso.Fraunces800 ? "Fraunces-ExtraBold" : p == Peso.Fraunces600 ? "Fraunces-SemiBold"
                : p == Peso.Nunito400 ? "NunitoSans-Regular" : p == Peso.Nunito600 ? "NunitoSans-SemiBold" : "NunitoSans-ExtraBold";
            f = Resources.Load<Font>("Fontes/" + nome);
            if (f == null) f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            fontes[p] = f;
            return f;
        }

        /// <summary>Texto com altura de letra em unidades do mundo (a tela tem 20 de altura).</summary>
        public static TextMesh Texto(Transform pai, string s, float x, float y, float altura, Color c, int ordem = 50,
            Peso peso = Peso.Nunito600, TextAnchor ancora = TextAnchor.MiddleCenter)
        {
            var fonte = Fonte(peso);
            var g = new GameObject("Texto");
            g.transform.SetParent(pai, false);
            g.transform.localPosition = new Vector3(x, y, 0);
            var t = g.AddComponent<TextMesh>();
            t.font = fonte;
            // Fonte rasterizada grande e characterSize menor: mesmo tamanho na tela, letras nítidas.
            const int tamanhoFonte = 160;
            t.fontSize = tamanhoFonte;
            t.characterSize = altura * 10f / tamanhoFonte;
            t.anchor = ancora;
            t.alignment = ancora == TextAnchor.MiddleLeft || ancora == TextAnchor.UpperLeft ? TextAlignment.Left
                : ancora == TextAnchor.MiddleRight || ancora == TextAnchor.UpperRight ? TextAlignment.Right : TextAlignment.Center;
            t.lineSpacing = 1.1f;
            t.color = c;
            t.text = s;
            var r = g.GetComponent<MeshRenderer>();
            r.sharedMaterial = fonte.material;
            r.sortingOrder = ordem;
            return t;
        }

        /// <summary>Rótulo curto em caixa alta, com espaço fino entre as letras.</summary>
        public static TextMesh Rotulo(Transform pai, string s, float x, float y, Color c, int ordem = 50,
            TextAnchor ancora = TextAnchor.MiddleCenter, float altura = Tema.LetraRotulo)
        {
            return Texto(pai, Espacar(s), x, y, altura, c, ordem, Peso.Nunito800, ancora);
        }

        public static string Espacar(string s)
        {
            s = s.ToUpperInvariant();
            if (!Fonte(Peso.Nunito800).HasCharacter(' ')) return s;
            var b = new System.Text.StringBuilder();
            for (int i = 0; i < s.Length; i++)
            {
                b.Append(s[i]);
                if (i < s.Length - 1 && s[i] != ' ' && s[i + 1] != ' ') b.Append(' ');
            }
            return b.ToString();
        }

        /// <summary>Texto com brilho: cópias transparentes em volta, por trás.</summary>
        public static TextMesh TextoComBrilho(Transform pai, string s, float x, float y, float altura, Color c, int ordem, Peso peso)
        {
            float r = altura * 0.06f;
            for (int i = 0; i < 12; i++)
            {
                float a = Mathf.PI * 2 * i / 12;
                float k = i % 2 == 0 ? 1f : 2f;
                Texto(pai, s, x + Mathf.Cos(a) * r * k, y + Mathf.Sin(a) * r * k, altura, Alfa(c, 0.07f), ordem - 1, peso);
            }
            return Texto(pai, s, x, y, altura, c, ordem, peso);
        }

        /// <summary>Desenha o modelo de um feitiço com linhas contínuas, com brilho e o ponto de começo em âmbar.</summary>
        public static Transform Simbolo(Transform pai, Feitico f, float x, float y, float tamanho, Color c, int ordem,
            bool brilho = true, bool comeco = true)
        {
            var g = Grupo(pai, "Simbolo " + f);
            g.localPosition = new Vector3(x, y, 0);
            float largura = Mathf.Max(0.05f, tamanho * 0.045f);
            bool primeira = true;
            foreach (var linha in Simbolos.Modelo(f))
            {
                var v = new Vector2[linha.Count];
                for (int i = 0; i < v.Length; i++) v[i] = new Vector2(linha[i].X * tamanho, linha[i].Y * tamanho);
                if (brilho) Linha(g, Alfa(c, 0.25f), largura * 2.4f, ordem, v);
                Linha(g, c, largura, ordem + 1, v);
                if (comeco && primeira && v.Length > 0) Bola(g, v[0].x, v[0].y, largura * 2.6f, Tema.Lanterna, ordem + 2);
                primeira = false;
            }
            return g;
        }

        /// <summary>Desenha o modelo pontilhado, para cobrir com o dedo.</summary>
        public static Transform Pontilhado(Transform pai, Feitico f, float x, float y, float tamanho, Color c, int ordem)
        {
            var g = Grupo(pai, "Pontilhado " + f);
            g.localPosition = new Vector3(x, y, 0);
            bool primeira = true;
            foreach (var linha in Simbolos.Modelo(f))
            {
                float falta = 0;
                if (primeira && linha.Count > 0)
                    Bola(g, linha[0].X * tamanho, linha[0].Y * tamanho, 0.3f, Alfa(Tema.Lanterna, 0.85f), ordem + 1);
                primeira = false;
                for (int i = 1; i < linha.Count; i++)
                {
                    var a = new Vector2(linha[i - 1].X, linha[i - 1].Y) * tamanho;
                    var b = new Vector2(linha[i].X, linha[i].Y) * tamanho;
                    float comp = (b - a).magnitude;
                    if (comp <= 0) continue;
                    float p = falta;
                    for (; p <= comp; p += 0.22f)
                    {
                        var q = a + (b - a) * (p / comp);
                        Bola(g, q.x, q.y, 0.12f, c, ordem);
                    }
                    falta = p - comp;
                }
            }
            return g;
        }
    }

    /// <summary>Traço do jogador: linha ciano com um traço largo e transparente por baixo.</summary>
    public class Traco
    {
        readonly LineRenderer brilho, nucleo;

        public Traco(Transform pai, Color c, float largura, int ordem)
        {
            brilho = Arte.Linha(pai, Arte.Alfa(c, 0.25f), largura * 2.3f, ordem);
            nucleo = Arte.Linha(pai, c, largura, ordem + 1);
        }

        public void Adicionar(Vector2 p)
        {
            foreach (var l in new[] { brilho, nucleo })
            {
                l.positionCount++;
                l.SetPosition(l.positionCount - 1, new Vector3(p.x, p.y, 0));
            }
        }

        public void Destruir()
        {
            Object.Destroy(brilho.gameObject);
            Object.Destroy(nucleo.gameObject);
        }
    }

    /// <summary>Junta muitos polígonos de cor chapada numa malha só (o chão isométrico tem centenas de blocos).</summary>
    public class Malha
    {
        readonly List<Vector3> v = new List<Vector3>();
        readonly List<Color> c = new List<Color>();
        readonly List<int> t = new List<int>();

        public void Poligono(Color cor, params Vector2[] p)
        {
            int b = v.Count;
            foreach (var q in p) { v.Add(new Vector3(q.x, q.y, 0)); c.Add(cor); }
            for (int i = 1; i + 1 < p.Length; i++) { t.Add(b); t.Add(b + i); t.Add(b + i + 1); t.Add(b); t.Add(b + i + 1); t.Add(b + i); }
        }

        public MeshRenderer Criar(Transform pai, int ordem)
        {
            var g = new GameObject("Malha");
            g.transform.SetParent(pai, false);
            var m = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            m.SetVertices(v); m.SetColors(c); m.SetTriangles(t, 0);
            g.AddComponent<MeshFilter>().sharedMesh = m;
            var r = g.AddComponent<MeshRenderer>();
            r.sharedMaterial = Arte.MaterialPadrao();
            r.sortingOrder = ordem;
            return r;
        }
    }

    /// <summary>Barra fina e arredondada que enche da esquerda para a direita.</summary>
    public class Barra
    {
        readonly SpriteRenderer cheio;
        readonly float x, w, h;

        public Barra(Transform pai, float x, float y, float w, float h, Color fundo, Color cor, int ordem)
        {
            this.x = x; this.w = w; this.h = h;
            Arte.Cartao(pai, x, y, w, h, h / 2, fundo, ordem);
            cheio = Arte.Cartao(pai, x, y, w, h, h / 2, cor, ordem + 1);
        }

        public void Definir(float p, Color? cor = null)
        {
            p = Mathf.Clamp01(p);
            cheio.enabled = p > 0.001f;
            float largura = Mathf.Max(h, w * p);
            cheio.size = new Vector2(largura, h);
            var pos = cheio.transform.localPosition;
            cheio.transform.localPosition = new Vector3(x - w / 2 + largura / 2, pos.y, 0);
            if (cor.HasValue) cheio.color = cor.Value;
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
