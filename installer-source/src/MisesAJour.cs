// Mises a jour : une liste en ligne (ou dans un dossier du PC) donne la derniere version de l'installateur et de chaque mod.
// Tout est telecharge a part, puis verifie (taille et SHA-256), avant de toucher a quoi que ce soit.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;

namespace ModsVR
{
    static class Preferences
    {
        public static string Mode = "ask";                                              // ask, auto, never
        public static HashSet<string> Betas = new HashSet<string>();
        static string Fichier { get { return Path.Combine(Outils.Racine, "preferences.json"); } }
        public static void Lire()
        {
            try { if (!File.Exists(Fichier)) return; var d = Outils.LireJson(Fichier); string m = Outils.Champ(d, "updates"); if (m == "auto" || m == "never") Mode = m; Betas = new HashSet<string>(Outils.Liste(d, "beta")); }
            catch (Exception e) { Outils.Noter("Unreadable preferences.json: " + e.Message); }
        }
        public static void Garder()
        {
            try { Outils.EcrireJson(Fichier, new Dictionary<string, object> { { "updates", Mode }, { "beta", Betas.ToList() } }); } catch (Exception e) { Outils.Noter("preferences.json: " + e.Message); }
        }
    }

    class Publie                                                                        // une version publiee : installateur ou mod
    {
        public string Version, Adresse, Empreinte, Nouveautes, Minimum; public long Taille; public bool Beta;
        public static Publie Lire(Dictionary<string, object> d, bool beta)
        {
            if (d == null) return null; long t; long.TryParse(Outils.Champ(d, "size"), out t);
            var p = new Publie { Version = Outils.Champ(d, "version"), Adresse = Outils.Champ(d, "url"), Empreinte = Outils.Champ(d, "sha256").ToLowerInvariant(), Nouveautes = Outils.Champ(d, "notes").Replace("\r", "").Trim(), Minimum = Outils.Champ(d, "minInstaller"), Taille = t, Beta = beta };
            return Paquet.VersionValable(p.Version) && p.Adresse != "" && Regex.IsMatch(p.Empreinte, "^[0-9a-f]{64}$") && t > 0 && t < 2000000000 && (p.Minimum == "" || Paquet.VersionValable(p.Minimum)) ? p : null;
        }
        public bool Accepte { get { return Minimum == "" || Paquet.Comparer(Outils.Version, Minimum) >= 0; } }
    }

    static class MisesAJour
    {
        // Adresse de la liste (branche principale du depot). Un fichier updates.txt a cote du programme la remplace (essais, dossier partage).
        public const string AdresseParDefaut = "https://raw.githubusercontent.com/solarskin42/Solarskin-VR-Mods/HEAD/" + NomListe;
        public const string NomListe = "mods-vr-v1.json";
        static Dictionary<string, object> liste; static string source = ""; static DateTime quand = DateTime.MinValue; static readonly object verrou = new object();
        public static string Telechargements { get { return Path.Combine(Outils.Racine, "downloads"); } }

        public static string Source()
        {
            string f = Path.Combine(Outils.DossierProgramme, "updates.txt"), a = AdresseParDefaut;
            try { if (File.Exists(f)) a = File.ReadAllText(f, Encoding.UTF8).Trim(); } catch (IOException) { }
            if (a != "" && !EnLigne(a)) { a = Path.GetFullPath(Path.Combine(Outils.DossierProgramme, a)); if (Directory.Exists(a)) a = Path.Combine(a, NomListe); }
            return a;
        }
        static bool EnLigne(string a) { return a.StartsWith("http://", StringComparison.OrdinalIgnoreCase) || a.StartsWith("https://", StringComparison.OrdinalIgnoreCase); }
        public static bool Possible { get { return Preferences.Mode != "never" && Source() != ""; } }

        // Rend vrai si la liste a pu etre lue. Sans Internet, on garde ce qu'on sait deja : jamais une raison de ne pas jouer.
        public static bool Interroger(int ageMaxi, int attente)
        {
            lock (verrou)
            {
                string s = Source(); if (s == "") { liste = null; source = ""; return false; }
                if (liste != null && s == source && (DateTime.UtcNow - quand).TotalSeconds < ageMaxi) return true;
                try
                {
                    byte[] b = null; Exception souci = null;
                    var fil = new System.Threading.Thread(delegate() { try { using (var m = new MemoryStream()) { Lire(s, 2000000, attente, m, null); b = m.ToArray(); } } catch (Exception e) { souci = e; } }) { IsBackground = true };
                    fil.Start(); if (!fil.Join(attente + 1000)) throw new Souci("no answer");
                    if (souci != null) throw souci;
                    var d = new System.Web.Script.Serialization.JavaScriptSerializer().Deserialize<Dictionary<string, object>>(Encoding.UTF8.GetString(b).TrimStart('\uFEFF'));
                    if (Outils.Champ(d, "schema") != "1") throw new Souci("unknown list format");
                    liste = d; source = s; quand = DateTime.UtcNow; return true;
                }
                catch (Exception e) { Outils.Noter("Update check: " + e.Message); return false; }
            }
        }
        public static Publie Installateur() { Publie p = Publie.Lire(Outils.Objet(liste, "installer"), false); return p != null && Paquet.Comparer(p.Version, Outils.Version) > 0 ? p : null; }
        public static Publie Beta(string id) { var m = Outils.Objet(Outils.Objet(liste, "mods"), id); Publie s = Publie.Lire(m, false), b = Publie.Lire(Outils.Objet(m, "beta"), true); return b != null && (s == null || Paquet.Comparer(b.Version, s.Version) > 0) ? b : null; }
        public static Publie Mod(string id) { Publie b = Preferences.Betas.Contains(id) ? Beta(id) : null; return b ?? Publie.Lire(Outils.Objet(Outils.Objet(liste, "mods"), id), false); }
        public static void Oublier() { lock (verrou) { liste = null; quand = DateTime.MinValue; } }

        // Une adresse courte (« Steep-0.14.zip ») se trouve a cote de la liste.
        static string Complete(string adresse)
        {
            if (EnLigne(adresse)) return adresse;
            return EnLigne(source) ? new Uri(new Uri(source), adresse).AbsoluteUri : Outils.Dedans(Path.GetDirectoryName(source), adresse);
        }
        static void ExigerSur(Uri u) { if (u.Scheme != "https" && !u.IsLoopback) throw new Souci("Unsafe download address refused: " + u.Host); }
        static void Lire(string adresse, long maxi, int attente, Stream vers, Action<long> lus)
        {
            Stream s; WebResponse r = null;
            if (EnLigne(adresse))
            {
                ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12; ExigerSur(new Uri(adresse));
                var q = (HttpWebRequest)WebRequest.Create(adresse); q.UserAgent = "Mods-VR/" + Outils.Version; q.Timeout = attente; q.ReadWriteTimeout = attente; q.CachePolicy = new System.Net.Cache.RequestCachePolicy(System.Net.Cache.RequestCacheLevel.BypassCache);
                r = q.GetResponse(); ExigerSur(r.ResponseUri); s = r.GetResponseStream();
            }
            else s = new FileStream(adresse, FileMode.Open, FileAccess.Read, FileShare.Read);
            using (r) using (s)
            {
                var t = new byte[1 << 16]; long total = 0; int n;
                while ((n = s.Read(t, 0, t.Length)) > 0) { total += n; if (total > maxi) throw new Souci("The download is larger than announced."); vers.Write(t, 0, n); if (lus != null) lus(total); }
            }
        }
        public static string Telecharger(Publie p, string nom, Action<int> progres)
        {
            string cible = Path.Combine(Telechargements, nom), part = cible + ".part"; Directory.CreateDirectory(Telechargements);
            try { if (new DriveInfo(Path.GetPathRoot(Telechargements)).AvailableFreeSpace < p.Taille * 4 + 50000000) throw new Souci("Not enough free disk space to download the update."); } catch (ArgumentException) { }
            try
            {
                using (var f = new FileStream(part, FileMode.Create, FileAccess.Write)) Lire(Complete(p.Adresse), p.Taille, 20000, f, x => progres((int)(x * 100 / p.Taille)));
            }
            catch (Souci) { File.Delete(part); throw; }
            catch (Exception e) { Outils.Noter(e.ToString()); if (File.Exists(part)) File.Delete(part); throw new Souci("The download did not finish (" + e.Message + "). Nothing was changed."); }
            if (new FileInfo(part).Length != p.Taille || Outils.Empreinte(part) != p.Empreinte) { File.Delete(part); throw new Souci("The downloaded file is damaged. Nothing was changed: try again."); }
            if (File.Exists(cible)) File.Delete(cible); File.Move(part, cible); return cible;
        }
        // Telecharge et ouvre un mod dans un dossier a part. Installation.Installer le verifie ensuite fichier par fichier.
        public static Paquet Mod(Jeu jeu, Publie p, Action<int> progres)
        {
            if (!p.Accepte) throw new Souci(string.Format("{0} {1} needs Solarskin VR Mods {2} or newer. Update Solarskin VR Mods first.", jeu.Nom, p.Version, p.Minimum));
            Outils.Dire(string.Format("{0} {1}: downloading ({2:0} MB)...", jeu.Nom, p.Version, Math.Max(1, p.Taille / 1e6)));
            string zip = Telecharger(p, jeu.Id + "-" + p.Version + ".zip", progres), dossier = Path.Combine(Telechargements, jeu.Id + "-" + p.Version); Installation.Effacer(dossier);
            try
            {
                using (ZipArchive a = ZipFile.OpenRead(zip)) foreach (ZipArchiveEntry e in a.Entries)
                    {
                        if (e.FullName.EndsWith("/") || e.FullName.EndsWith("\\")) continue;
                        string x = Outils.Dedans(dossier, e.FullName.Replace('/', '\\')); Directory.CreateDirectory(Path.GetDirectoryName(x)); using (Stream s = e.Open()) using (var f = new FileStream(x, FileMode.Create)) s.CopyTo(f);
                    }
                Paquet q = Paquet.Lire(dossier); if (q == null || q.Version != p.Version || (q.Jeu != "" && q.Jeu != jeu.Id)) throw new Souci("This download is not the announced mod. Nothing was changed."); return q;
            }
            catch (InvalidDataException) { throw new Souci("The downloaded archive is unreadable. Nothing was changed."); }
            finally { File.Delete(zip); }
        }
        public static void Nettoyer() { try { Installation.Effacer(Telechargements); } catch (Exception e) { Outils.Noter("downloads: " + e.Message); } }

        // Remplace le programme : le nouveau est d'abord essaye, l'ancien reste a cote en secours (Solarskin_VR.old.exe).
        public const int CodeEssai = 42;
        public static void Installer(Publie p, string exe, Action<int> progres)
        {
            Outils.Dire("Solarskin VR Mods " + p.Version + ": downloading..."); string neuf = Telecharger(p, "Solarskin_VR-" + p.Version + ".exe", progres);
            if (Essai(neuf) != CodeEssai) { File.Delete(neuf); throw new Souci("The new version of Solarskin VR Mods does not start on this PC (antivirus or Smart App Control?). The current version is kept."); }
            Remplacer(neuf, exe); File.Delete(neuf); Outils.Dire("Solarskin VR Mods " + p.Version + " installed.");
        }
        static bool Programme64(string exe)
        {
            using (var r = new BinaryReader(File.OpenRead(exe)))
            {
                if (r.BaseStream.Length < 1024 || r.ReadUInt16() != 0x5A4D) return false; r.BaseStream.Position = 60; int pe = r.ReadInt32(); if (pe < 64 || pe > r.BaseStream.Length - 24) return false;
                r.BaseStream.Position = pe; return r.ReadUInt32() == 0x4550 && r.ReadUInt16() == 0x8664;
            }
        }
        static int Essai(string exe)
        {
            if (!Programme64(exe)) return -1;                                           // sinon Windows ouvrirait sa propre fenetre d'erreur, et attendrait
            try { using (Process p = Process.Start(new ProcessStartInfo(exe, "--check") { UseShellExecute = false, CreateNoWindow = true })) { if (p.WaitForExit(20000)) return p.ExitCode; p.Kill(); return -1; } }
            catch (Exception e) { Outils.Noter("New version: " + e.Message); return -1; }
        }
        public static string Ancien(string exe) { return Path.Combine(Path.GetDirectoryName(exe), Path.GetFileNameWithoutExtension(exe) + ".old.exe"); }
        public static void Remplacer(string neuf, string exe)
        {
            string vieux = Ancien(exe);
            try { if (File.Exists(vieux)) File.Delete(vieux); File.Move(exe, vieux); }
            catch (Exception e) { if (e is UnauthorizedAccessException || e is IOException) throw new Souci("Windows does not allow Solarskin VR Mods to replace itself in this folder. Move it to another folder, for example Documents."); throw; }
            try { Outils.Copier(neuf, exe); } catch (Exception) { Remettre(exe); throw; }
        }
        public static void Remettre(string exe) { if (File.Exists(Ancien(exe))) { if (File.Exists(exe)) File.Delete(exe); File.Move(Ancien(exe), exe); } }
    }
}
