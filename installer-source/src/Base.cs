// Mods VR : outils communs (journal, JSON, empreintes).
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Web.Script.Serialization;

namespace ModsVR
{
    // Une erreur que le joueur peut comprendre : son texte est affiche tel quel.
    class Souci : Exception { public Souci(string texte) : base(texte) { } }

    static class Outils
    {
        public const string Version = "1.01";
        public static string DossierProgramme = AppDomain.CurrentDomain.BaseDirectory;
        public static string Racine = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Mods_VR");
        public static readonly Encoding Octets = Encoding.GetEncoding(28591);             // un octet = un caractere : un .ini est rendu a l'identique
        public static Action<string> Afficher = delegate { };
        static readonly object verrou = new object();

        public static void Dire(string texte) { Noter(texte); Afficher(texte); }
        public static void Noter(string texte)
        {
            try
            {
                lock (verrou)
                {
                    Directory.CreateDirectory(Racine);
                    string journal = Path.Combine(Racine, "installer.log");
                    if (File.Exists(journal) && new FileInfo(journal).Length > 1000000) { string vieux = journal + ".1"; if (File.Exists(vieux)) File.Delete(vieux); File.Move(journal, vieux); }
                    File.AppendAllText(journal, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss ") + texte + "\r\n", new UTF8Encoding(false));
                }
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        public static Dictionary<string, object> LireJson(string fichier)
        {
            return new JavaScriptSerializer { MaxJsonLength = 20000000 }.Deserialize<Dictionary<string, object>>(File.ReadAllText(fichier, Encoding.UTF8));
        }
        public static void EcrireJson(string fichier, object valeur)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(fichier));
            string neuf = fichier + ".new";                                             // jamais de fichier a moitie ecrit
            File.WriteAllText(neuf, new JavaScriptSerializer { MaxJsonLength = 20000000 }.Serialize(valeur), new UTF8Encoding(false));
            if (File.Exists(fichier)) File.Delete(fichier);
            File.Move(neuf, fichier);
        }
        public static string Champ(IDictionary<string, object> d, string nom) { object v; return d != null && d.TryGetValue(nom, out v) && v != null ? Convert.ToString(v, CultureInfo.InvariantCulture) : ""; }
        public static bool Vrai(IDictionary<string, object> d, string nom) { return Champ(d, nom) == "True"; }
        public static List<string> Liste(IDictionary<string, object> d, string nom)
        {
            var r = new List<string>(); object v;
            if (d != null && d.TryGetValue(nom, out v) && v is IEnumerable && !(v is string)) foreach (object x in (IEnumerable)v) r.Add(Convert.ToString(x, CultureInfo.InvariantCulture));
            return r;
        }
        public static List<Dictionary<string, object>> Objets(IDictionary<string, object> d, string nom)
        {
            var r = new List<Dictionary<string, object>>(); object v;
            if (d != null && d.TryGetValue(nom, out v) && v is IEnumerable) foreach (object x in (IEnumerable)v) { var o = x as Dictionary<string, object>; if (o != null) r.Add(o); }
            return r;
        }
        public static Dictionary<string, object> Objet(IDictionary<string, object> d, string nom) { object v; return d != null && d.TryGetValue(nom, out v) ? v as Dictionary<string, object> : null; }

        public static string Empreinte(string fichier)
        {
            using (var s = new FileStream(fichier, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete)) using (var h = SHA256.Create())
                return BitConverter.ToString(h.ComputeHash(s)).Replace("-", "").ToLowerInvariant();
        }
        // Copie du contenu seul : la marque « venu d'Internet » de Windows, qui bloque les DLL, ne suit pas.
        public static void Copier(string source, string cible)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(cible));
            using (var a = new FileStream(source, FileMode.Open, FileAccess.Read, FileShare.ReadWrite)) using (var b = new FileStream(cible, FileMode.Create, FileAccess.Write)) a.CopyTo(b, 1 << 20);
        }
        public static bool Contient(string fichier, string marque)
        {
            var info = new FileInfo(fichier); if (!info.Exists || info.Length > 50000000) return false;
            return Octets.GetString(File.ReadAllBytes(fichier)).IndexOf(marque, StringComparison.Ordinal) >= 0;
        }
        // Les boutiques notent parfois tout en minuscules (« c:\\jeux ») : rend le chemin tel qu'il est ecrit sur le disque.
        public static string VraiChemin(string chemin)
        {
            try
            {
                string plein = Path.GetFullPath(chemin), r = Path.GetPathRoot(plein).ToUpperInvariant();
                foreach (string n in plein.Substring(r.Length).Split(new[] { Path.DirectorySeparatorChar }, StringSplitOptions.RemoveEmptyEntries)) { string[] l = Directory.GetFileSystemEntries(r, n); r = l.Length == 1 ? l[0] : Path.Combine(r, n); }
                return r;
            }
            catch (Exception) { return chemin; }
        }
        public static bool MemeChemin(string a, string b) { return string.Equals(Path.GetFullPath(a).TrimEnd('\\', '/'), Path.GetFullPath(b).TrimEnd('\\', '/'), StringComparison.OrdinalIgnoreCase); }
        // Un chemin relatif d'un manifeste ne doit jamais sortir de son dossier.
        public static string Dedans(string dossier, string relatif)
        {
            string plein = Path.GetFullPath(Path.Combine(dossier, relatif.Replace('\\', Path.DirectorySeparatorChar))), racine = Path.GetFullPath(dossier).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
            if (!plein.StartsWith(racine, StringComparison.OrdinalIgnoreCase)) throw new Souci("Path refused: " + relatif);
            return plein;
        }
    }
}
