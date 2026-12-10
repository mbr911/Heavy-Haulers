using System;
using System.IO;
using UnityEngine;

namespace HeavyHaulers.Vehicle
{
    [Serializable]
    public sealed class CompanyBrandingProfile
    {
        public int schemaVersion = CompanyBrandingProfileFile.CurrentSchemaVersion;
        public string companyName = "New Company";
        public string logoId = "construction_default";
        public string primaryColorHex = "#D69A32";
        public string secondaryColorHex = "#20252B";
    }

    public static class CompanyBrandingProfileFile
    {
        public const int CurrentSchemaVersion = 1;
        private const string DefaultFileName = "heavy-haulers-company-branding.json";

        public static string DefaultPath => Path.Combine(Application.persistentDataPath, DefaultFileName);

        public static CompanyBrandingProfile CreateDefault()
        {
            return new CompanyBrandingProfile();
        }

        public static bool Validate(CompanyBrandingProfile profile, out string error)
        {
            error = string.Empty;
            if (profile == null)
            {
                error = "Company branding profile is missing.";
                return false;
            }

            if (profile.schemaVersion != CurrentSchemaVersion)
            {
                error = "Unsupported company branding schema version.";
                return false;
            }

            if (string.IsNullOrWhiteSpace(profile.companyName) ||
                profile.companyName != profile.companyName.Trim() ||
                profile.companyName.Length > 32)
            {
                error = "Company name must contain 1–32 characters without surrounding whitespace.";
                return false;
            }

            for (int i = 0; i < profile.companyName.Length; i++)
            {
                if (char.IsControl(profile.companyName[i]))
                {
                    error = "Company name cannot contain control characters.";
                    return false;
                }
            }

            if (!IsSafeKey(profile.logoId))
            {
                error = "Logo ID contains unsupported characters.";
                return false;
            }

            if (!IsHexColor(profile.primaryColorHex) || !IsHexColor(profile.secondaryColorHex))
            {
                error = "Company colors must use #RRGGBB format.";
                return false;
            }

            return true;
        }

        public static bool TrySave(string path, CompanyBrandingProfile profile, out string error)
        {
            error = string.Empty;
            if (string.IsNullOrWhiteSpace(path))
            {
                error = "Branding save path is empty.";
                return false;
            }

            if (!Validate(profile, out error))
                return false;

            string temporaryPath = path + ".tmp";
            string backupPath = path + ".bak";
            try
            {
                string directory = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(directory))
                    Directory.CreateDirectory(directory);

                File.WriteAllText(temporaryPath, JsonUtility.ToJson(profile, true));
                if (File.Exists(path))
                    File.Copy(path, backupPath, true);

                if (File.Exists(path))
                    File.Delete(path);
                File.Move(temporaryPath, path);
                return true;
            }
            catch (Exception exception)
            {
                error = "Could not save company branding: " + exception.Message;
                try
                {
                    if (!File.Exists(path) && File.Exists(backupPath))
                        File.Copy(backupPath, path, true);
                }
                catch (Exception recoveryException)
                {
                    error += " Backup recovery failed: " + recoveryException.Message;
                }
                return false;
            }
            finally
            {
                try
                {
                    if (File.Exists(temporaryPath))
                        File.Delete(temporaryPath);
                }
                catch (Exception)
                {
                    // A stale temporary file is ignored by the loader.
                }
            }
        }

        public static bool TryLoad(string path, out CompanyBrandingProfile profile, out string error)
        {
            profile = null;
            error = string.Empty;
            if (string.IsNullOrWhiteSpace(path))
            {
                error = "Branding save path is empty.";
                return false;
            }

            if (TryLoadSingle(path, out profile, out string primaryError))
                return true;

            string backupPath = path + ".bak";
            string backupError = string.Empty;
            if (File.Exists(backupPath) && TryLoadSingle(backupPath, out profile, out backupError))
            {
                error = "Primary branding save was unavailable; recovered the backup. " + primaryError;
                return true;
            }

            error = File.Exists(backupPath)
                ? primaryError + " Backup is also unavailable: " + backupError
                : primaryError;
            return false;
        }

        private static bool TryLoadSingle(
            string path, out CompanyBrandingProfile profile, out string error)
        {
            profile = null;
            error = string.Empty;
            if (!File.Exists(path))
            {
                error = "Branding save file does not exist.";
                return false;
            }

            try
            {
                profile = JsonUtility.FromJson<CompanyBrandingProfile>(File.ReadAllText(path));
                if (!Validate(profile, out error))
                {
                    profile = null;
                    return false;
                }
                return true;
            }
            catch (Exception exception)
            {
                profile = null;
                error = "Could not read company branding: " + exception.Message;
                return false;
            }
        }

        private static bool IsSafeKey(string value)
        {
            if (string.IsNullOrWhiteSpace(value) || value.Length > 48)
                return false;

            for (int i = 0; i < value.Length; i++)
            {
                char c = value[i];
                if (!(char.IsLetterOrDigit(c) || c == '_' || c == '-'))
                    return false;
            }
            return true;
        }

        private static bool IsHexColor(string value)
        {
            if (string.IsNullOrEmpty(value) || value.Length != 7 || value[0] != '#')
                return false;

            for (int i = 1; i < value.Length; i++)
            {
                if (!Uri.IsHexDigit(value[i]))
                    return false;
            }
            return true;
        }
    }
}
