// Ou est le jeu ? Steam, Ubisoft Connect, Epic Games, liste des programmes de Windows, dossiers voisins.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace ModsVR
{
    class Trouve { public string Exe, Boutique; public string Dossier { get { return Path.GetDirectoryName(Exe); } } }

    static class Boutiques
    {
        public static List<Trouve> Chercher(Jeu jeu)
        {
            var r = new List<Trouve>();
            Action<string, string> ajouter = delegate(string dossier, string boutique)
            {
                if (string.IsNullOrEmpty(dossier)) return;
                try
                {
                    string exe = Path.GetFullPath(Path.Combine(dossier.Trim().Trim('"').Replace('/', Path.DirectorySeparatorChar), jeu.Exe));
                    if (exe.IndexOf("steamapps", StringComparison.OrdinalIgnoreCase) >= 0) boutique = "Steam";                  // la version Steam est aussi notee par Ubisoft Connect
                    if (File.Exists(exe) && !r.Any(x => Outils.MemeChemin(x.Exe, exe))) r.Add(new Trouve { Exe = Outils.VraiChemin(exe), Boutique = boutique });
                }
                catch (ArgumentException) { }
                catch (NotSupportedException) { }
                catch (PathTooLongException) { }
            };
            if (jeu.Steam != "") Essayer("Steam", () => { foreach (string d in DossiersSteam(jeu.Steam)) ajouter(d, "Steam"); });
            if (jeu.Ubisoft) Essayer("Ubisoft", () => { foreach (string d in DossiersUbisoft()) ajouter(d, "Ubisoft Connect"); });
            var voisins = new List<string>();
            if (jeu.Epic) Essayer("Epic", () => { foreach (string d in DossiersEpic()) { ajouter(d, "Epic Games"); string v = Path.GetDirectoryName(d.TrimEnd('\\', '/')); if (v != null) voisins.Add(v); } });
            if (r.Count == 0) Essayer("Windows", () => { foreach (string d in DossiersWindows(jeu.Nom)) ajouter(d, "Windows"); });
            if (r.Count == 0 && jeu.Epic) Essayer("nearby folders", () =>                                    // le nouveau lanceur d'Epic ne note pas tous les jeux
            {
                foreach (DriveInfo l in DriveInfo.GetDrives()) if (l.DriveType == DriveType.Fixed && l.IsReady) { voisins.Add(Path.Combine(l.Name, "Epic Games")); voisins.Add(Path.Combine(l.Name, "Program Files", "Epic Games")); }
                foreach (string v in voisins.Distinct(StringComparer.OrdinalIgnoreCase)) if (Directory.Exists(v)) foreach (string d in Directory.GetDirectories(v)) ajouter(d, "Epic Games");
            });
            return r;
        }
        // Lancer le jeu normal, comme le ferait sa boutique. Sans boutique connue : son programme.
        public static string Adresse(Jeu jeu, string exe)
        {
            if (exe.IndexOf("steamapps", StringComparison.OrdinalIgnoreCase) >= 0 && jeu.Steam != "") return "steam://rungameid/" + jeu.Steam;
            if (jeu.Ubisoft)
                foreach (string c in ClesUbisoft) using (RegistryKey k = Registry.LocalMachine.OpenSubKey(c))
                    if (k != null) foreach (string n in k.GetSubKeyNames()) { string d = Registre(k, n, "InstallDir"); if (!string.IsNullOrEmpty(d) && Outils.MemeChemin(d.Replace('/', Path.DirectorySeparatorChar), Path.GetDirectoryName(exe))) return "uplay://launch/" + n + "/0"; }
            return jeu.EpicAdresse != "" ? "com.epicgames.launcher://apps/" + jeu.EpicAdresse + "?action=launch&silent=true" : exe;
        }
        static readonly string[] ClesUbisoft = { @"SOFTWARE\WOW6432Node\Ubisoft\Launcher\Installs", @"SOFTWARE\Ubisoft\Launcher\Installs" };
        static void Essayer(string nom, Action a) { try { a(); } catch (Exception e) { Outils.Noter("Search " + nom + ": " + e.Message); } }

        static string Registre(RegistryKey racine, string chemin, string valeur) { using (RegistryKey k = racine.OpenSubKey(chemin)) return k == null ? null : k.GetValue(valeur) as string; }

        static IEnumerable<string> DossiersSteam(string numero)
        {
            var racines = new[] { Registre(Registry.CurrentUser, @"Software\Valve\Steam", "SteamPath"), Registre(Registry.LocalMachine, @"SOFTWARE\WOW6432Node\Valve\Steam", "InstallPath"), Registre(Registry.LocalMachine, @"SOFTWARE\Valve\Steam", "InstallPath") };
            var bibliotheques = new List<string>();
            foreach (string r in racines.Where(x => !string.IsNullOrEmpty(x)))
            {
                bibliotheques.Add(r); string liste = Path.Combine(r, "steamapps", "libraryfolders.vdf");
                if (File.Exists(liste)) foreach (Match m in Regex.Matches(File.ReadAllText(liste, Encoding.UTF8), "\"path\"\\s+\"([^\"]+)\"")) bibliotheques.Add(m.Groups[1].Value.Replace(@"\\", @"\"));
            }
            foreach (string b in bibliotheques.Distinct(StringComparer.OrdinalIgnoreCase))
            {
                string carte = Path.Combine(b, "steamapps", "appmanifest_" + numero + ".acf");
                if (!File.Exists(carte)) continue;
                Match m = Regex.Match(File.ReadAllText(carte, Encoding.UTF8), "\"installdir\"\\s+\"([^\"]+)\"");
                if (m.Success) yield return Path.Combine(b, "steamapps", "common", m.Groups[1].Value);
            }
        }
        static IEnumerable<string> DossiersUbisoft()
        {
            foreach (string c in ClesUbisoft)
                using (RegistryKey k = Registry.LocalMachine.OpenSubKey(c))
                    if (k != null) foreach (string n in k.GetSubKeyNames()) { string d = Registre(k, n, "InstallDir"); if (!string.IsNullOrEmpty(d)) yield return d; }
        }
        static IEnumerable<string> DossiersEpic()
        {
            string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), commun = Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData);
            var racines = new List<string> { Path.Combine(commun, "Epic") };                                   // installe pour tous, ou pour un seul compte
            foreach (string c in new[] { Registre(Registry.CurrentUser, @"Software\Epic Games\EpicGamesLauncher", "AppDataPath"), Registre(Registry.LocalMachine, @"SOFTWARE\WOW6432Node\Epic Games\EpicGamesLauncher", "AppDataPath") }) if (!string.IsNullOrEmpty(c)) racines.Add(c);
            if (Directory.Exists(local)) racines.AddRange(Directory.GetDirectories(local, "*epic*"));
            foreach (string f in racines.Distinct(StringComparer.OrdinalIgnoreCase).SelectMany(x => Fichiers(x, 6)))
            {
                string nom = Path.GetFileName(f);
                if (!nom.EndsWith(".item", StringComparison.OrdinalIgnoreCase) && !nom.Equals("LauncherInstalled.dat", StringComparison.OrdinalIgnoreCase)) continue;
                Dictionary<string, object> j; try { j = Outils.LireJson(f); } catch (Exception) { continue; }
                if (j == null) continue;
                string d = Outils.Champ(j, "InstallLocation"); if (d != "") yield return d;
                foreach (var i in Outils.Objets(j, "InstallationList")) { d = Outils.Champ(i, "InstallLocation"); if (d != "") yield return d; }
            }
        }
        static IEnumerable<string> Fichiers(string dossier, int niveaux)
        {
            string[] f, d;
            try { f = Directory.GetFiles(dossier); d = niveaux > 0 ? Directory.GetDirectories(dossier) : new string[0]; } catch (Exception) { yield break; }
            foreach (string x in f) yield return x;
            foreach (string s in d) foreach (string x in Fichiers(s, niveaux - 1)) yield return x;
        }
        static IEnumerable<string> DossiersWindows(string nom)
        {
            const string cle = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall", cle32 = @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall";
            foreach (var p in new[] { new { R = Registry.CurrentUser, C = cle }, new { R = Registry.LocalMachine, C = cle }, new { R = Registry.LocalMachine, C = cle32 } })
                using (RegistryKey k = p.R.OpenSubKey(p.C))
                    if (k != null) foreach (string n in k.GetSubKeyNames())
                        {
                            string titre = Registre(k, n, "DisplayName"), d = Registre(k, n, "InstallLocation");
                            if (titre != null && !string.IsNullOrEmpty(d) && titre.IndexOf(nom, StringComparison.OrdinalIgnoreCase) >= 0) yield return d;
                        }
        }
    }
}
