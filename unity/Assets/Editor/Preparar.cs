using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Spell.Ferramentas
{
    /// <summary>Prepara o projeto sozinho na primeira abertura e gera o APK pelo menu.</summary>
    [InitializeOnLoad]
    public static partial class Preparar
    {
        const string Cena = "Assets/Cenas/Sala.unity";
        const string Apk = "Builds/Spell.apk";

        static Preparar() { EditorApplication.delayCall += PrimeiraVez; }

        static void PrimeiraVez()
        {
            if (File.Exists(Cena) || EditorApplication.isPlayingOrWillChangePlaymode) return;
            Configurar();
            Debug.Log("Spell está pronto. Aperte Play para jogar.");
        }

        [MenuItem("Spell/Preparar projeto")]
        static void Configurar()
        {
            if (!File.Exists(Cena))
            {
                Directory.CreateDirectory("Assets/Cenas");
                var cena = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
                EditorSceneManager.SaveScene(cena, Cena);
            }
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(Cena, true) };

            PlayerSettings.companyName = "Porto Salgueiro";
            PlayerSettings.productName = "Spell";
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.portosalgueiro.spell");
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            ConferirToque();
            AssetDatabase.SaveAssets();
        }

        // O protótipo lê o toque pelo Input clássico. Se o projeto estiver só com o sistema novo, corrige.
        static void ConferirToque()
        {
            var ajustes = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
            if (ajustes.Length == 0) return;
            var so = new SerializedObject(ajustes[0]);
            var p = so.FindProperty("activeInputHandler");
            if (p == null || p.intValue != 1) return;
            p.intValue = 0;
            so.ApplyModifiedProperties();
            EditorUtility.DisplayDialog("Reinicie o Unity", "Ajustei a leitura do toque. Feche e abra o projeto uma vez.", "Certo");
        }

        [MenuItem("Spell/Gerar APK")]
        static void GerarApk() { Gerar(BuildOptions.None); }

        [MenuItem("Spell/Gerar e abrir no celular conectado")]
        static void GerarEAbrir() { Gerar(BuildOptions.AutoRunPlayer); }

        static void Gerar(BuildOptions opcoes)
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android))
            {
                EditorUtility.DisplayDialog("Falta o módulo Android",
                    "No Unity Hub, abra Installs, clique na engrenagem desta versão, escolha Add modules e marque Android Build Support com os dois itens dentro dele.", "Entendi");
                return;
            }
            Configurar();
            Directory.CreateDirectory("Builds");
            EditorUserBuildSettings.buildAppBundle = false;
            var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { Cena },
                locationPathName = Apk,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = opcoes
            });
            if (r.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded)
            {
                Debug.Log("APK pronto em " + Path.GetFullPath(Apk));
                if (opcoes == BuildOptions.None) EditorUtility.RevealInFinder(Apk);
            }
            else EditorUtility.DisplayDialog("O APK não foi gerado", "Copie a primeira mensagem vermelha da janela Console e mande para o Claude.", "Certo");
        }

        /// <summary>
        /// Usado pelo CI (GitHub Actions + GameCI). Lê a versão, o caminho e a chave de assinatura
        /// da linha de comando, gera o APK e encerra com código 0 (deu certo) ou 1 (falhou).
        /// </summary>
        public static void GerarNoCI()
        {
            var args = Environment.GetCommandLineArgs();
            Func<string, string> arg = nome =>
            {
                int i = Array.IndexOf(args, "-" + nome);
                return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
            };

            Configurar();
            var versao = arg("buildVersion");
            if (!string.IsNullOrEmpty(versao)) PlayerSettings.bundleVersion = versao;
            int codigo;
            if (int.TryParse(arg("androidVersionCode"), out codigo)) PlayerSettings.Android.bundleVersionCode = codigo;

            var chave = arg("androidKeystoreName");
            if (!string.IsNullOrEmpty(chave) && File.Exists(chave))
            {
                PlayerSettings.Android.useCustomKeystore = true;
                PlayerSettings.Android.keystoreName = Path.GetFullPath(chave);
                PlayerSettings.Android.keystorePass = arg("androidKeystorePass");
                PlayerSettings.Android.keyaliasName = arg("androidKeyaliasName");
                PlayerSettings.Android.keyaliasPass = arg("androidKeyaliasPass");
            }
            else Debug.LogWarning("Sem chave de assinatura: o APK sai com a chave de depuração.");

            var caminho = arg("customBuildPath");
            if (string.IsNullOrEmpty(caminho)) caminho = Apk;
            if (!caminho.EndsWith(".apk")) caminho = Path.Combine(caminho, "Spell.apk");
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(caminho)));

            EditorUserBuildSettings.buildAppBundle = false;
            var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { Cena },
                locationPathName = caminho,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = BuildOptions.None
            });
            Debug.Log("Resultado do APK: " + r.summary.result + ", " + r.summary.totalErrors + " erros, " + caminho);
            EditorApplication.Exit(r.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded ? 0 : 1);
        }
    }
}
