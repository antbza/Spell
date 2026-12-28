using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Spell.Core;
using Spell.Web;
using UnityEngine;

namespace Spell.Jogo
{
    /// <summary>
    /// Spec 003, T6: no build WebGL, o jogo publica em <c>window.spell</c> o mesmo estado, dados e histórico da web leve
    /// e obedece aos mesmos comandos (irPara, tocar, continuar, soltar, acelerar, travessia, lancarMagia).
    /// Assim os testes da web (fumaça, estabilidade, e2e) rodam igual nos dois motores.
    /// </summary>
    public partial class Jogo
    {
        float aceleracao = 1f;
        readonly StringBuilder historicoWeb = new StringBuilder();
        int trocasDeTela;
        string ultimoEstado;

        void IniciarWeb()
        {
            PonteWeb.AoComando += Comando;
            if (!PonteWeb.NaWeb) return;
            PonteWeb.Publicar("dados", Retrato.Dados());
            var l = new StringBuilder("{");
            l.Append("\"jogar\":").Append(Ponto(0, -3.0f))
             .Append(",\"lancar\":").Append(Ponto(AreaDesenho.LancarX, AreaDesenho.BotoesY))
             .Append(",\"limpar\":").Append(Ponto(AreaDesenho.LimparX, AreaDesenho.BotoesY))
             .Append(",\"centroGuia\":").Append(Ponto(0, AreaDesenho.GuiaY))
             .Append(",\"tamanhoGuia\":").Append(Retrato.N(AreaDesenho.TamanhoGuia))
             .Append(",\"continuar\":").Append(Ponto(0, -6.9f))
             .Append(",\"treinar\":").Append(Ponto(0, -4.55f))
             .Append(",\"diario\":").Append(Ponto(0, -7.45f)).Append('}');
            PonteWeb.Publicar("layout", l.ToString());
        }

        void OnDestroy() { PonteWeb.AoComando -= Comando; }

        static string Ponto(float x, float y) { return "{\"x\":" + Retrato.N(x) + ",\"y\":" + Retrato.N(y) + "}"; }

        /// <summary>Cada troca de tela, com o momento, para os testes acharem pulos sozinhos.</summary>
        void AnotarTela(string nome)
        {
            historicoWeb.Append(trocasDeTela++ > 0 ? "," : "").Append("{\"tela\":\"").Append(nome).Append("\",\"ms\":")
                .Append(Mathf.RoundToInt(Time.realtimeSinceStartup * 1000)).Append('}');
            if (PonteWeb.NaWeb) PonteWeb.Publicar("historico", "[" + historicoWeb + "]");
        }

        static string NomeDaTela(Tela t) { return t.ToString().ToLowerInvariant(); }

        void PublicarEstado()
        {
            if (!PonteWeb.NaWeb) return;
            var s = new StringBuilder("{");
            s.Append("\"tela\":\"").Append(NomeDaTela(tela)).Append('"')
             .Append(",\"recado\":").Append(Retrato.Texto(recado != null ? recado.text : ""))
             .Append(",\"sala\":").Append(Retrato.Sala(sala))
             .Append(",\"corredor\":").Append(Retrato.Corredor(corredor))
             .Append(",\"etapa\":").Append(travessia != null ? "\"" + travessia.Atual + "\"" : "null")
             .Append(",\"conquista\":").Append(conquista.HasValue ? ((int)conquista.Value).ToString() : "null")
             .Append(",\"livre\":");
            if (livre == null) s.Append("null");
            else s.Append("{\"pontos\":").Append(livre.Pontos).Append(",\"riscando\":").Append(livre.Riscando ? "true" : "false")
                  .Append(",\"nota\":").Append(Retrato.Nota(livre.Ultima)).Append('}');
            var json = s.Append('}').ToString();
            if (json == ultimoEstado) return;
            ultimoEstado = json;
            PonteWeb.Publicar("estado", json);
        }

        void Comando(PonteWeb.Comando c)
        {
            var p = new Vector2(c.x, c.y);
            switch (c.c)
            {
                case "irPara": IrPara(c.t); break;
                case "tocar": ToqueDaPagina(new Toque { Comecou = true, Segurando = true, Pos = p }); break;
                case "continuar": ToqueDaPagina(new Toque { Comecou = false, Segurando = true, Pos = p }); break;
                case "soltar": ToqueDaPagina(new Toque { Comecou = false, Segurando = false, Pos = p }); break;
                case "acelerar": aceleracao = Mathf.Clamp(c.x, 1, 8); break;
                case "travessia": IniciarTravessia(); break;
                case "lancarMagia":
                    if (corredor == null) break;
                    int id;
                    if (!int.TryParse(c.t, NumberStyles.Integer, CultureInfo.InvariantCulture, out id)) break;
                    var r = corredor.Lancar((Feitico)id, c.x > 0 ? Mathf.RoundToInt(c.x) : 85);
                    PonteWeb.Publicar("lancamento", "{\"evento\":\"" + r.Evento + "\",\"acertados\":" + r.Acertados + "}");
                    break;
                default: Debug.LogWarning("Comando desconhecido da página: " + c.c); break;
            }
            PublicarEstado();
        }

        void IrPara(string nome)
        {
            switch (nome)
            {
                case "titulo": Titulo(); break;
                case "treino": Treinar(Simbolos.Todos, IniciarTravessia); break;
                case "teste": Teste(0); break;
                case "puzzle": Puzzle(); break;
                case "sala1": emTravessia = false; IniciarSala(1); break;
                case "sala2": emTravessia = false; IniciarSala(2); break;
                case "corredor": emTravessia = false; IniciarCorredor(); break;
                case "diario": Diario(); break;
                case "conquista": Conquista(Feitico.Faisca, Titulo); break;
                case "combate": Lutar(Criatura.Cascudo, Combate.CoracoesMax - 1); break;
                case "fim": Fim("Você atravessou a primeira região!", Tema.Lanterna); break;
                default: Debug.LogWarning("Tela desconhecida: " + nome); break;
            }
        }

        /// <summary>Toque vindo da página (testes): passa pelo mesmo caminho do dedo, na hora, sem esperar o quadro.</summary>
        void ToqueDaPagina(Toque t)
        {
            if (t.Comecou)
                for (int i = 0; i < botoes.Count; i++)
                    if (botoes[i].Key.Contem(t.Pos)) { botoes[i].Value(); return; }
            var antes = raiz;
            bool usado = area != null && area.Atualizar(t, 0);
            if (raiz != antes) return;
            if (livre != null && depois == null) usado |= livre.Atualizar(t, 0);
            if (raiz != antes) return;
            if (tela == Tela.Puzzle && t.Comecou && !usado && depois == null) EscolherLanterna(t.Pos);
        }
    }
}
