using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace Spell.Ferramentas
{
    /// <summary>Versão web do Spell: o mesmo projeto do APK, gerado para WebGL (spec 003).</summary>
    public static partial class Preparar
    {
        const string PastaWeb = "Builds/Web";

        /// <summary>Ajustes da web. O GitHub Pages não envia o cabeçalho de compressão, por isso o Gzip é aberto no navegador.</summary>
        static void ConfigurarWeb()
        {
            Configurar();
            PlayerSettings.WebGL.template = "PROJECT:Spell";
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.nameFilesAsHashes = true;
            PlayerSettings.WebGL.dataCaching = true;
            PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.WebGL, ScriptingImplementation.IL2CPP);
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.WebGL, ManagedStrippingLevel.Low);
            PlayerSettings.runInBackground = false;
            AssetDatabase.SaveAssets();
        }

        [MenuItem("Spell/Gerar versão web")]
        static void GerarWeb()
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.WebGL, BuildTarget.WebGL))
            {
                EditorUtility.DisplayDialog("Falta o módulo Web",
                    "No Unity Hub, abra Installs, clique na engrenagem desta versão, escolha Add modules e marque Web Build Support.", "Entendi");
                return;
            }
            var r = GerarWeb(PastaWeb);
            if (r) EditorUtility.RevealInFinder(Path.Combine(PastaWeb, "index.html"));
            else EditorUtility.DisplayDialog("A versão web não foi gerada", "Copie a primeira mensagem vermelha da janela Console e mande para o Claude.", "Certo");
        }

        static bool GerarWeb(string pasta)
        {
            ConfigurarWeb();
            Directory.CreateDirectory(pasta);
            var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { Cena },
                locationPathName = pasta,
                target = BuildTarget.WebGL,
                targetGroup = BuildTargetGroup.WebGL,
                options = BuildOptions.None
            });
            Debug.Log("Resultado da web: " + r.summary.result + ", " + r.summary.totalErrors + " erros, " +
                      (r.summary.totalSize / (1024f * 1024f)).ToString("0.0") + " MB, " + pasta);
            return r.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded;
        }

        /// <summary>Usado pelo CI (GameCI): lê a versão e a pasta da linha de comando e encerra com 0 ou 1.</summary>
        public static void GerarWebNoCI()
        {
            var args = Environment.GetCommandLineArgs();
            Func<string, string> arg = nome =>
            {
                int i = Array.IndexOf(args, "-" + nome);
                return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
            };
            var versao = arg("buildVersion");
            if (!string.IsNullOrEmpty(versao)) PlayerSettings.bundleVersion = versao;
            var pasta = arg("customBuildPath");
            if (string.IsNullOrEmpty(pasta)) pasta = PastaWeb;
            bool ok = GerarWeb(pasta);
            EditorApplication.Exit(ok ? 0 : 1);
        }
    }
}
