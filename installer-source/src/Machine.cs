// Ce que l'installateur doit savoir du PC : runtime OpenXR, protections de Windows, carte graphique. Et le rapport de diagnostic.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace ModsVR
{
    static class Machine
    {
        static string Lire(string chemin, string nom)
        {
            try { using (RegistryKey b = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64)) using (RegistryKey k = b.OpenSubKey(chemin)) { object v = k == null ? null : k.GetValue(nom); return v == null ? "" : Convert.ToString(v); } } catch (Exception) { return ""; }
        }
        // Le logiciel qui parle au casque. Virtual Desktop peut choisir le sien seulement pendant la connexion du casque.
        public static string Runtime()
        {
            string f = Environment.GetEnvironmentVariable("XR_RUNTIME_JSON"); if (string.IsNullOrEmpty(f)) f = Lire(@"SOFTWARE\Khronos\OpenXR\1", "ActiveRuntime"); if (f == "" || !File.Exists(f)) return "";
            string l = f.ToLowerInvariant();
            if (l.Contains("virtualdesktop") || l.Contains("virtual desktop")) return "Virtual Desktop (VDXR)";
            if (l.Contains("steamxr") || l.Contains("steamvr")) return "SteamVR";
            if (l.Contains("oculus") || l.Contains("meta horizon")) return "Meta Horizon Link";
            if (l.Contains("pimax") || l.Contains("pitool")) return "Pimax";
            if (l.Contains("vive")) return "VIVE";
            if (l.Contains("varjo")) return "Varjo";
            if (l.Contains("mixedreality")) return "Windows Mixed Reality";
            try { string n = Outils.Champ(Outils.Objet(Outils.LireJson(f), "runtime"), "name"); if (n != "") return n; } catch (Exception) { }
            return Path.GetFileNameWithoutExtension(f);
        }
        public static bool SmartAppControl { get { return Lire(@"SYSTEM\CurrentControlSet\Control\CI\Policy", "VerifiedAndReputablePolicyState") == "1"; } }
        public static bool VisualCpp { get { string s = Environment.GetFolderPath(Environment.SpecialFolder.System); return Path.DirectorySeparatorChar != '\\' || (File.Exists(Path.Combine(s, "vcruntime140_1.dll")) && File.Exists(Path.Combine(s, "msvcp140.dll"))); } }
        public static string Windows()
        {
            const string c = @"SOFTWARE\Microsoft\Windows NT\CurrentVersion"; int n; string b = Lire(c, "CurrentBuildNumber"); int.TryParse(b, out n);
            return "Windows " + (n >= 22000 ? "11" : "10") + " " + Lire(c, "DisplayVersion") + " (" + b + ")";
        }
        public static string Processeur() { return Lire(@"HARDWARE\DESCRIPTION\System\CentralProcessor\0", "ProcessorNameString").Trim(); }
        public static List<string> Cartes()
        {
            var r = new List<string>(); const string c = @"SYSTEM\CurrentControlSet\Control\Class\{4d36e968-e325-11ce-bfc1-08002be10318}";
            for (int i = 0; i < 16; ++i) { string k = c + "\\" + i.ToString("0000"), n = Lire(k, "DriverDesc"); if (n != "" && !n.StartsWith("Microsoft")) r.Add(n + " (" + Lire(k, "DriverVersion") + ")"); }
            return r.Distinct().ToList();
        }
        public static List<string> Alertes()
        {
            var r = new List<string>();
            if (Runtime() == "") r.Add("No active OpenXR runtime: open your headset software (Virtual Desktop, SteamVR, Meta Horizon Link, Pimax...).");
            if (SmartAppControl) r.Add("Smart App Control is on: Windows will probably block the mods, which are not signed.");
            if (!VisualCpp) r.Add("Microsoft Visual C++ 2015-2022 (x64) is missing: FSR 4 and 3.1 will not work in Steep.");
            return r;
        }

        // Programmes qui se glissent entre le jeu et le casque (couches OpenXR allumees) : certains genent les mods VR.
        static string NomDeCouche(string json)
        {
            string p = Path.GetFileName(Path.GetDirectoryName(json)) + "\\" + Path.GetFileName(json); p = p.ToLowerInvariant();
            foreach (var x in new[] { "xrframebridge|OFXR Bridge", "ofxr|OFXR Bridge", "toolkit|OpenXR Toolkit", "reshade|ReShade", "obs|OBS" }) if (p.Contains(x.Split('|')[0])) return x.Split('|')[1];
            try { string n = Outils.Champ(Outils.Objet(Outils.LireJson(json), "api_layer"), "name"); if (n != "") return n.StartsWith("XR_APILAYER_") ? n.Substring(12) : n; } catch (Exception) { }
            return Path.GetFileNameWithoutExtension(json);
        }
        public static List<string> Couches()
        {
            var r = new List<string>(); const string c = @"SOFTWARE\Khronos\OpenXR\1\ApiLayers\Implicit";
            foreach (RegistryHive h in new[] { RegistryHive.LocalMachine, RegistryHive.CurrentUser })
                try
                {
                    using (RegistryKey b = RegistryKey.OpenBaseKey(h, RegistryView.Registry64)) using (RegistryKey k = b.OpenSubKey(c))
                        if (k != null) foreach (string n in k.GetValueNames())
                            {
                                if (Convert.ToString(k.GetValue(n)) == "0" && File.Exists(n)) r.Add(NomDeCouche(n));
                            }
                }
                catch (Exception) { }
            return r.Distinct().ToList();
        }

        // La derniere partie : la ligne RESULT des journaux du mod, ou la raison donnee par son lanceur s'il s'est arrete avant le jeu.
        static string FichierEchec(Jeu j) { return Path.Combine(Outils.Racine, j.Id, "last-failure.txt"); }
        public static void NoterEchec(Jeu j, string raison) { try { if (Directory.Exists(Path.GetDirectoryName(FichierEchec(j)))) File.WriteAllText(FichierEchec(j), raison); } catch (Exception) { } }
        public static string DernierePartie(Jeu j, Etat e, out bool vr)
        {
            vr = false; string dit = ""; DateTime quand = DateTime.MinValue; if (e == null || e.Version == "") return "";
            foreach (string n in j.Journaux.Where(x => x.EndsWith(".log")))
                try
                {
                    string f = Path.Combine(Installation.Dossier(j, e.Version), n); if (!File.Exists(f) || File.GetLastWriteTime(f) <= quand) continue; string t;
                    using (var s = new FileStream(f, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete)) using (var l = new StreamReader(s, Outils.Octets)) t = l.ReadToEnd();
                    Match m = Regex.Match(t, @"RESULT: ([^|\r\n]+)\| ([^\r\n]*)"); if (!m.Success) continue;
                    quand = File.GetLastWriteTime(f); vr = m.Groups[1].Value.StartsWith("VR"); dit = vr ? m.Groups[2].Value.Split('|')[0].Trim() : m.Groups[2].Value.Trim();
                }
                catch (Exception) { }
            string echec = FichierEchec(j); if (File.Exists(echec) && File.GetLastWriteTime(echec) > quand) { quand = File.GetLastWriteTime(echec); vr = false; try { dit = File.ReadAllText(echec).Trim(); } catch (Exception) { } }
            if (quand == DateTime.MinValue) return "";
            return (vr ? "VR started (" + dit + ")" : "not in VR: " + dit.Replace("\r", "").Replace("\n", " ")) + "  \u00b7  " + quand.ToString("MMM d, HH:mm", System.Globalization.CultureInfo.InvariantCulture);
        }

        // Rassemble les journaux dans un fichier zip, sans nom d'utilisateur ni nom de PC.
        public static string Diagnostic(List<Jeu> jeux, string dossier)
        {
            string zip = Path.Combine(dossier, "Solarskin-VR-Mods-diagnostic-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".zip"); var t = new StringBuilder();
            t.AppendLine("Solarskin VR Mods " + Outils.Version + "   " + DateTime.Now.ToString("yyyy-MM-dd HH:mm")).AppendLine(Windows()).AppendLine(Processeur());
            foreach (string c in Cartes()) t.AppendLine(c);
            string rt = Runtime(); t.AppendLine("OpenXR: " + (rt == "" ? "-" : rt)).AppendLine("Smart App Control: " + (SmartAppControl ? "on" : "off")).AppendLine("Visual C++: " + (VisualCpp ? "ok" : "-")).AppendLine("OpenXR layers: " + string.Join(", ", Couches())).AppendLine("Updates: " + Preferences.Mode);
            using (var a = new ZipArchive(new FileStream(zip, FileMode.Create), ZipArchiveMode.Create))
            {
                foreach (Jeu j in jeux)
                {
                    var e = new Etat(j); t.AppendLine().AppendLine(j.Nom + ": mod " + (e.Version == "" ? "-" : e.Version) + (e.Precedente == "" ? "" : "  (" + e.Precedente + ")"));
                    bool vr; string dernier = DernierePartie(j, e, out vr); if (dernier != "") t.AppendLine("  Last game: " + dernier);
                    if (e.Exe != "" && File.Exists(e.Exe)) t.AppendLine("  " + e.Boutique + "  " + e.Exe).AppendLine("  sha256 " + Outils.Empreinte(e.Exe) + (j.Connus.Contains(Outils.Empreinte(e.Exe)) ? "  known" : "  UNKNOWN"));
                    if (e.Exe != "" && Directory.Exists(Path.GetDirectoryName(e.Exe))) foreach (FichierDuJeu f in j.Poses) if (File.Exists(Path.Combine(Path.GetDirectoryName(e.Exe), f.Nom))) t.AppendLine("  " + f.Nom + (f.Marque == "" ? "" : Outils.Contient(Path.Combine(Path.GetDirectoryName(e.Exe), f.Nom), f.Marque) ? "  (mod)" : "  (OTHER MOD)"));
                    if (e.Version != "") foreach (string f in j.Journaux) Ajouter(a, j.Id + "/" + f, Path.Combine(Installation.Dossier(j, e.Version), f));
                }
                Ajouter(a, "installer.log", Path.Combine(Outils.Racine, "installer.log"));
                using (var w = new StreamWriter(a.CreateEntry("report.txt").Open(), new UTF8Encoding(true))) w.Write(Anonyme(t.ToString()));
            }
            return zip;
        }
        static void Ajouter(ZipArchive a, string nom, string fichier)
        {
            if (!File.Exists(fichier)) return; const int max = 2000000; byte[] b;
            using (var s = new FileStream(fichier, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete)) { if (s.Length > max) s.Seek(-max, SeekOrigin.End); using (var m = new MemoryStream()) { s.CopyTo(m); b = m.ToArray(); } }
            using (Stream o = a.CreateEntry(nom).Open()) { byte[] x = Outils.Octets.GetBytes(Anonyme(Outils.Octets.GetString(b))); o.Write(x, 0, x.Length); }
        }
        public static string Anonyme(string t)
        {
            t = Regex.Replace(t, @"(?i)([\\/]+Users[\\/]+)[^\\/""<>|:*?\r\n]+", "$1player");
            foreach (string mot in new[] { Environment.UserName, Environment.MachineName }) if (mot.Length >= 3) t = Regex.Replace(t, @"(?i)(?<![\p{L}\d])" + Regex.Escape(mot) + @"(?![\p{L}\d])", "player");
            return t;
        }
    }

    // Lance le mod par son propre lanceur, et montre ce qu'il dit.
    static class Partie
    {
        // Le jeu normal, sur l'ecran, par sa boutique. Une demande de VR restee en attente est d'abord retiree.
        public static void JouerNormal(Jeu jeu, string exe)
        {
            jeu.ExigerFerme(); foreach (string f in jeu.FichiersDuJoueur) { string x = Environment.ExpandEnvironmentVariables(f); if (File.Exists(x)) File.Delete(x); }
            string a = Boutiques.Adresse(jeu, exe);
            using (Process p = Process.Start(new ProcessStartInfo(a) { UseShellExecute = true, WorkingDirectory = a == exe ? Path.GetDirectoryName(exe) : Environment.SystemDirectory })) { }
        }
        public static void Jouer(Jeu jeu)
        {
            jeu.ExigerFerme(); var etat = new Etat(jeu); string dossier = Installation.Dossier(jeu, etat.Version), lanceur = Path.Combine(dossier, jeu.Lanceur);
            if (etat.Version == "" || !File.Exists(lanceur)) throw new Souci("The mod is not installed.");
            string commande = "[Console]::OutputEncoding=[Text.Encoding]::UTF8; $global:LASTEXITCODE=0; try { & '" + lanceur.Replace("'", "''") + "' } catch { Write-Host $_.Exception.Message; exit 1 }; exit " + (jeu.CodeDeSortie ? "$global:LASTEXITCODE" : "0");
            // Commande en clair, et scripts locaux seulement (RemoteSigned) : une commande encodee ressemble a un programme malveillant (alertes de Windows, 29/12/2026).
            // Dossier de depart : jamais celui du mod. Steam ou Epic, s'ils sont ouverts par le mod, le garderaient occupe et la desinstallation echouerait (29/12/2026).
            var s = new ProcessStartInfo(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), @"WindowsPowerShell\v1.0\powershell.exe"), "-NoProfile -ExecutionPolicy RemoteSigned -Command \"" + commande + "\"")
            { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true, WorkingDirectory = Environment.SystemDirectory, StandardOutputEncoding = Encoding.UTF8, StandardErrorEncoding = Encoding.UTF8 };
            var dernieres = new List<string>();
            using (var p = new Process { StartInfo = s })
            {
                p.OutputDataReceived += (o, e) => { if (string.IsNullOrWhiteSpace(e.Data)) return; lock (dernieres) dernieres.Add(e.Data.Trim()); Outils.Dire(e.Data.TrimEnd()); };
                p.ErrorDataReceived += (o, e) => { if (!string.IsNullOrWhiteSpace(e.Data) && !e.Data.StartsWith("#< CLIXML") && !e.Data.StartsWith("<Objs")) Outils.Noter("[error] " + e.Data); };
                p.Start(); p.BeginOutputReadLine(); p.BeginErrorReadLine();
                while (!p.WaitForExit(500)) { }                                          // sans attendre la fin des sorties : le compagnon du mod peut les garder ouvertes pendant toute la partie
                System.Threading.Thread.Sleep(400);
                if (p.ExitCode != 0) { string dit; lock (dernieres) dit = string.Join("\r\n", dernieres.Skip(Math.Max(0, dernieres.Count - 3))); if (dit == "") dit = "The launch failed. Create a diagnostic file."; Machine.NoterEchec(jeu, dit); throw new Souci(dit); }
            }
        }
    }
}
