using UnityEngine;

namespace Spell.Jogo
{
    /// <summary>
    /// Tokens do Visual do Spell (spec 004). A web usa as mesmas cores, com os mesmos nomes,
    /// nas variáveis CSS de web/Spell.Web/wwwroot/index.html.
    /// Medidas em unidades do mundo: a tela tem 20 de altura, então 1 unidade ≈ 42 px num celular de 844 px.
    /// </summary>
    public static class Tema
    {
        public static readonly Color Fundo = Hex(0x0B1620);
        public static readonly Color Painel = Hex(0x11273A);
        public static readonly Color PainelClaro = Hex(0x163248);
        public static readonly Color Borda = Hex(0x2B5266);
        public static readonly Color BordaForte = Hex(0x3C6A7E);
        public static readonly Color Area = Hex(0x0F2130);
        public static readonly Color AreaBorda = Hex(0x1E4258);
        public static readonly Color Magia = Hex(0x6FE3D6);
        public static readonly Color Lanterna = Hex(0xF2B35B);
        public static readonly Color Coral = Hex(0xE5735C);
        public static readonly Color Folego = Hex(0x9DB8FF);
        public static readonly Color Texto = Hex(0xEAF2F0);
        public static readonly Color Texto2 = Hex(0xB9CFCC);
        public static readonly Color Rotulo = Hex(0x8FB3B0);
        public static readonly Color TextoEscuro = Hex(0x1A1206);
        public static readonly Color Onda1 = Hex(0x11273A);
        public static readonly Color Onda2 = Hex(0x163248);
        public static readonly Color Onda3 = Hex(0x1B3D56);
        // Criaturas (só desenho, não são cores de interface).
        public static readonly Color Casco = Hex(0x3F7A68);
        public static readonly Color CascoEscuro = Hex(0x2F5E52);
        public static readonly Color CascoSulco = Hex(0x24493F);
        public static readonly Color AguaFunda = Hex(0x2F6F86);

        // Componentes (px de referência / 42,2).
        public const float RaioBotao = 0.38f;      // 16 px
        public const float RaioCartao = 0.43f;     // 18 px
        public const float RaioArea = 0.57f;       // 24 px
        public const float AlturaBotao = 1.33f;    // 56 px
        public const float LadoIcone = 1.04f;      // 44 px
        public const float Contorno = 0.036f;      // 1,5 px
        public const float LetraBotao = 0.43f;     // 18 px
        public const float LetraTexto = 0.38f;     // 16 px
        public const float LetraRotulo = 0.31f;    // 13 px

        /// <summary>Cor da faixa de acerto: âmbar forte, ciano válido, coral falhou.</summary>
        public static Color Faixa(int porcentagem)
        {
            return porcentagem >= Spell.Core.Avaliador.Forte ? Lanterna : porcentagem >= Spell.Core.Avaliador.Minimo ? Magia : Coral;
        }

        /// <summary>Nome da faixa, para a cor nunca ser a única informação.</summary>
        public static string NomeDaFaixa(int porcentagem)
        {
            return porcentagem >= Spell.Core.Avaliador.Forte ? "Feitiço forte" : porcentagem >= Spell.Core.Avaliador.Minimo ? "Feitiço válido" : "Falhou";
        }

        static Color Hex(int rgb)
        {
            return new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, 1f);
        }
    }
}
