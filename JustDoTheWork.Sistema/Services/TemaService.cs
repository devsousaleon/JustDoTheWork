using DevExpress.LookAndFeel;
using DevExpress.XtraEditors;
using System.Configuration;
using System.Diagnostics;
using System.IO;

namespace JustDoTheWork.Sistema.Services
{
    internal static class TemaService
    {
        private const string NomePreferencia = "TemaEscuro";
        private static ExeConfigurationFileMap _mapaPreferencias;

        public static bool Escuro { get; private set; } = true;

        public static void Inicializa(string pastaDadosUsuario)
        {
            WindowsFormsSettings.EnableFormSkins();

            _mapaPreferencias = string.IsNullOrEmpty(pastaDadosUsuario) ? null : new ExeConfigurationFileMap
            {
                ExeConfigFilename = Path.Combine(pastaDadosUsuario, "JustDoTheWork", "preferencias.config")
            };

            Escuro = LePreferencia();
            AplicaTemaAtual();
        }

        public static void Altera(bool escuro)
        {
            if (Escuro == escuro)
                return;

            Escuro = escuro;
            AplicaTemaAtual();

            if (_mapaPreferencias == null)
                return;

            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(_mapaPreferencias.ExeConfigFilename));
                var preferencias = AbrePreferencias();
                var configuracoes = preferencias.AppSettings.Settings;
                configuracoes.Remove(NomePreferencia);
                configuracoes.Add(NomePreferencia, escuro.ToString());
                preferencias.Save(ConfigurationSaveMode.Modified);
            }
            catch (Exception ex) when (ex is ConfigurationErrorsException or IOException or UnauthorizedAccessException)
            {
                Trace.TraceWarning("Não foi possível salvar a preferência de tema: {0}", ex.Message);
            }
        }

        private static bool LePreferencia()
        {
            if (_mapaPreferencias == null)
                return true;

            try
            {
                var preferencia = AbrePreferencias().AppSettings.Settings[NomePreferencia]?.Value;
                return !bool.TryParse(preferencia, out var escuro) || escuro;
            }
            catch (Exception ex) when (ex is ConfigurationErrorsException or IOException or UnauthorizedAccessException)
            {
                Trace.TraceWarning("Não foi possível ler a preferência de tema: {0}", ex.Message);
                return true;
            }
        }

        private static Configuration AbrePreferencias()
            => ConfigurationManager.OpenMappedExeConfiguration(_mapaPreferencias, ConfigurationUserLevel.None);

        private static void AplicaTemaAtual()
            => UserLookAndFeel.Default.SetSkinStyle(Escuro ? SkinSvgPalette.WXI.Darkness : SkinSvgPalette.WXI.Default);
    }
}
