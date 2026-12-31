// Installer, mettre a jour, revenir a la version precedente, desinstaller exactement.
// Racine\<jeu>\<version>\ : le mod ; Racine\<jeu>\etat.json : ce qui est installe ; Racine\reglages : reglages gardes ; Racine\<jeu>\sauvegardes : fichiers du jeu remplaces.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace ModsVR
{
    class Paquet                                                                        // un mod pret a installer : paquets\<jeu>\<version>\
    {
        public string Dossier, Version, Empreinte, Jeu;
        public List<Dictionary<string, object>> Fichiers;
        public const string Manifeste = "manifest.json";

        public static Paquet Lire(string dossier)
        {
            string f = Path.Combine(dossier, Manifeste); if (!File.Exists(f)) return null;
            var d = Outils.LireJson(f); var p = new Paquet { Dossier = dossier, Version = Outils.Champ(d, "version"), Jeu = Outils.Champ(d, "game"), Fichiers = Outils.Objets(d, "files"), Empreinte = Outils.Empreinte(f) };
            return VersionValable(p.Version) && p.Fichiers.Count > 0 ? p : null;
        }
        public static bool VersionValable(string v) { return Regex.IsMatch(v, @"^\d{1,6}(\.\d{1,6}){0,4}(-[A-Za-z]{1,12}\d{0,6})?$"); }
        public static List<Paquet> Disponibles(string dossierPaquets, Jeu jeu)          // du plus recent au plus ancien
        {
            string d = Path.Combine(dossierPaquets, jeu.Id); var r = new List<Paquet>();
            if (Directory.Exists(d)) foreach (string v in Directory.GetDirectories(d)) { try { Paquet p = Lire(v); if (p != null) r.Add(p); } catch (Exception e) { Outils.Noter("Unreadable package " + v + ": " + e.Message); } }
            r.Sort((a, b) => Comparer(b.Version, a.Version)); return r;
        }
        // 0.9 < 0.10 < 1.0-beta1 < 1.0 < 1.0.1
        public static int Comparer(string a, string b)
        {
            string[] x = a.Split(new[] { '-' }, 2), y = b.Split(new[] { '-' }, 2); int[] m = x[0].Split('.').Select(int.Parse).ToArray(), n = y[0].Split('.').Select(int.Parse).ToArray();
            for (int i = 0; i < Math.Max(m.Length, n.Length); ++i) { int c = (i < m.Length ? m[i] : 0).CompareTo(i < n.Length ? n[i] : 0); if (c != 0) return c; }
            if (x.Length != y.Length) return x.Length > y.Length ? -1 : 1;
            if (x.Length < 2) return 0;
            Match s = Regex.Match(x[1], @"^(.*?)(\d*)$"), t = Regex.Match(y[1], @"^(.*?)(\d*)$"); int e = string.CompareOrdinal(s.Groups[1].Value, t.Groups[1].Value);
            return e != 0 ? e : (s.Groups[2].Value == "" ? 0 : int.Parse(s.Groups[2].Value)).CompareTo(t.Groups[2].Value == "" ? 0 : int.Parse(t.Groups[2].Value));
        }
        // Verifie chaque fichier : present, bonne taille, bonne empreinte. Rend la liste des fichiers abimes.
        public static List<string> Abimes(string dossier, List<Dictionary<string, object>> fichiers, string saufReglages, Action<int> progres)
        {
            var r = new List<string>(); int n = 0;
            foreach (var f in fichiers)
            {
                string nom = Outils.Champ(f, "name"), plein = Outils.Dedans(dossier, nom);
                if (!File.Exists(plein)) r.Add(nom);
                else if (nom != saufReglages && (new FileInfo(plein).Length != long.Parse(Outils.Champ(f, "size")) || Outils.Empreinte(plein) != Outils.Champ(f, "sha256"))) r.Add(nom);
                if (progres != null) progres(++n * 100 / fichiers.Count);
            }
            return r;
        }
    }

    class Etat
    {
        public string Version = "", Precedente = "", Empreinte = "", Exe = "", Boutique = "";
        public Dictionary<string, object> Sauvegardes = new Dictionary<string, object>();                      // nom du fichier du jeu -> copie de l'original
        readonly string fichier;
        public Etat(Jeu jeu)
        {
            fichier = Path.Combine(Outils.Racine, jeu.Id, "state.json"); if (!File.Exists(fichier)) return;
            try
            {
                var d = Outils.LireJson(fichier); Version = Outils.Champ(d, "version"); Precedente = Outils.Champ(d, "previous"); Empreinte = Outils.Champ(d, "manifest"); Exe = Outils.Champ(d, "exe"); Boutique = Outils.Champ(d, "store");
                Sauvegardes = Outils.Objet(d, "backups") ?? Sauvegardes;
            }
            catch (Exception e) { Outils.Noter("Unreadable state.json: " + e.Message); }
        }
        public void Garder() { Outils.EcrireJson(fichier, new Dictionary<string, object> { { "version", Version }, { "previous", Precedente }, { "manifest", Empreinte }, { "exe", Exe }, { "store", Boutique }, { "backups", Sauvegardes } }); }
    }

    static class Installation
    {
        const string Modele = ".default";                                               // reglages livres avec la version, pour reconnaitre ceux que le joueur a changes
        public static string Dossier(Jeu jeu, string version) { return Path.Combine(Outils.Racine, jeu.Id, version); }
        static string ReglagesGardes(Jeu jeu) { return Path.Combine(Outils.Racine, "settings", jeu.Id, jeu.Reglages); }

        public static bool Installe(Jeu jeu, Etat e) { return e.Version != "" && File.Exists(Path.Combine(Dossier(jeu, e.Version), jeu.Lanceur)); }

        public static void Installer(Jeu jeu, Paquet paquet, Trouve ou, Action<int> progres)
        {
            jeu.ExigerFerme(); ExigerPlace(jeu, ou.Dossier);
            Outils.Dire(string.Format("{0} {1}: checking the package...", jeu.Nom, paquet.Version));
            var abimes = Paquet.Abimes(paquet.Dossier, paquet.Fichiers, null, x => progres(x * 30 / 100));
            if (abimes.Count > 0) throw new Souci("The package is incomplete or modified, nothing was installed. Download it again.\r\n" + string.Join(", ", abimes.Take(5)));
            var etat = new Etat(jeu); string cible = Dossier(jeu, paquet.Version), neuf = cible + ".new", ancien = cible + ".old";
            ExigerDisque(paquet);
            Reparer(jeu); Effacer(neuf);
            try
            {
                int n = 0;
                foreach (var f in paquet.Fichiers) { string nom = Outils.Champ(f, "name"); Outils.Copier(Outils.Dedans(paquet.Dossier, nom), Outils.Dedans(neuf, nom)); progres(30 + ++n * 40 / paquet.Fichiers.Count); }
                abimes = Paquet.Abimes(neuf, paquet.Fichiers, null, x => progres(70 + x * 25 / 100));
                if (abimes.Count > 0) throw new Souci("A file was not copied correctly (antivirus?): " + string.Join(", ", abimes.Take(5)));
                File.Copy(Path.Combine(paquet.Dossier, Paquet.Manifeste), Path.Combine(neuf, Paquet.Manifeste), true);
                // Reglages du joueur : ceux de la version en place, sinon ceux gardes a la desinstallation.
                string livres = Path.Combine(neuf, jeu.Reglages); File.Copy(livres, livres + Modele, true);
                string joueur = etat.Version != "" ? Path.Combine(Dossier(jeu, etat.Version), jeu.Reglages) : ReglagesGardes(jeu);
                if (File.Exists(joueur)) { Reglages.Fusionner(livres, joueur, joueur + Modele); Outils.Dire("Your settings are kept."); }
                EcrireChemin(jeu, neuf, ou.Exe);
            }
            catch (Exception) { Effacer(neuf); throw; }
            // A partir d'ici, tout ou rien : au moindre souci, la version d'avant est remise.
            string avant = etat.Precedente, aRetirer = ""; bool coquille = Vide(cible);
            try
            {
                if (coquille) Effacer(cible); else if (Directory.Exists(cible)) Directory.Move(cible, ancien);
                if (!Directory.Exists(cible)) Directory.Move(neuf, cible);
                else { foreach (string x in Directory.GetFileSystemEntries(neuf)) Directory.Move(x, Path.Combine(cible, Path.GetFileName(x))); Directory.Delete(neuf); }
                Sauvegarder(jeu, etat, ou.Dossier, cible);
                if (etat.Version != "" && etat.Version != paquet.Version) { etat.Precedente = etat.Version; if (avant != "" && avant != paquet.Version && avant != etat.Precedente) aRetirer = avant; }
                etat.Version = paquet.Version; etat.Empreinte = paquet.Empreinte; etat.Exe = ou.Exe; etat.Boutique = ou.Boutique; if (Panne != null) Panne(); etat.Garder();
            }
            catch (Exception)
            {
                if (Directory.Exists(ancien)) { Effacer(cible); Directory.Move(ancien, cible); } else if (coquille || !Directory.Exists(neuf)) Effacer(cible); 
                Effacer(neuf); Outils.Dire("The install did not finish: everything was put back as before."); throw;
            }
            try { Effacer(ancien); if (aRetirer != "") Effacer(Dossier(jeu, aRetirer)); } catch (Exception e) { Outils.Noter("Cleanup: " + e.Message); }
            progres(100);
            Outils.Dire(string.Format("{0}: mod {1} installed.", jeu.Nom, paquet.Version));
        }
        public static Action Panne = null;                                                   // essais : simule une panne au pire moment
        // PC coupe en pleine installation : remet la version mise de cote, retire les copies inachevees.
        public static void Reparer(Jeu jeu)
        {
            string racine = Path.Combine(Outils.Racine, jeu.Id); if (!Directory.Exists(racine)) return;
            foreach (string d in Directory.GetDirectories(racine, "*.old")) { string c = d.Substring(0, d.Length - 4); if (Directory.Exists(c)) Effacer(d); else { Directory.Move(d, c); Outils.Dire("An interrupted install was repaired."); } }
            foreach (string d in Directory.GetDirectories(racine, "*.new")) Effacer(d);
        }

        public static void Revenir(Jeu jeu)
        {
            jeu.ExigerFerme(); var etat = new Etat(jeu); string avant = etat.Precedente, dossier = Dossier(jeu, avant);
            if (avant == "" || !Directory.Exists(dossier)) throw new Souci("No previous version.");
            Paquet p = Paquet.Lire(dossier); var abimes = p == null ? new List<string> { Paquet.Manifeste } : Paquet.Abimes(dossier, p.Fichiers, jeu.Reglages, null);
            if (abimes.Count > 0) throw new Souci("The previous version is damaged: " + string.Join(", ", abimes.Take(5)));
            etat.Precedente = etat.Version; etat.Version = avant; etat.Empreinte = p.Empreinte; if (etat.Exe != "") EcrireChemin(jeu, dossier, etat.Exe); etat.Garder();
            Outils.Dire(string.Format("{0}: back to version {1}, with its own settings.", jeu.Nom, avant));
        }

        public static void Desinstaller(Jeu jeu)
        {
            jeu.ExigerFerme(); var etat = new Etat(jeu); string dossierJeu = etat.Exe == "" ? "" : Path.GetDirectoryName(etat.Exe), racineJeu = Path.Combine(Outils.Racine, jeu.Id);
            if (dossierJeu != "" && Directory.Exists(dossierJeu))
            {
                if (!RetirerDuJeu(jeu, etat, dossierJeu))                                // dossier protege (Program Files) : Windows demande l'accord du joueur
                {
                    Outils.Dire("Windows asks for your approval to remove the mod from the game folder.");
                    Elever("--retirer " + jeu.Id + " \"" + Outils.Racine.TrimEnd('\\') + "\"");
                    if (!RetirerDuJeu(jeu, etat, dossierJeu)) throw new Souci("Some mod files are still in the game folder. Nothing else was removed: try again and accept the Windows prompt.");
                }
            }
            else if (dossierJeu != "") Outils.Dire("The game folder no longer exists: nothing to remove there.");
            foreach (string f in jeu.FichiersDuJoueur) { string x = Environment.ExpandEnvironmentVariables(f); if (File.Exists(x)) File.Delete(x); string d = Path.GetDirectoryName(x); if (Directory.Exists(d) && Directory.GetFileSystemEntries(d).Length == 0) Directory.Delete(d); }
            if (etat.Version != "")
            {
                string reglages = Path.Combine(Dossier(jeu, etat.Version), jeu.Reglages);
                if (File.Exists(reglages)) { string g = ReglagesGardes(jeu); Outils.Copier(reglages, g); if (File.Exists(reglages + Modele)) Outils.Copier(reglages + Modele, g + Modele); }
            }
            Effacer(racineJeu);
            Outils.Dire(string.Format("{0}: mod removed, the game is as before. Your VR settings are kept for a future install.", jeu.Nom));
        }

        // Verifie les fichiers installes, sans les reglages, qui appartiennent au joueur.
        public static List<string> Verifier(Jeu jeu, Action<int> progres)
        {
            var etat = new Etat(jeu); Paquet p = Paquet.Lire(Dossier(jeu, etat.Version));
            return p == null ? new List<string> { Paquet.Manifeste } : Paquet.Abimes(p.Dossier, p.Fichiers, jeu.Reglages, progres);
        }

        // La DLL d'un autre mod est deja a cette place ?
        public static string AutreMod(Jeu jeu, string dossierJeu, bool bloquantSeulement)
        {
            foreach (FichierDuJeu f in jeu.Poses) if (f.Marque != "" && (f.Bloque || !bloquantSeulement)) { string x = Path.Combine(dossierJeu, f.Nom); if (File.Exists(x) && !Outils.Contient(x, f.Marque)) return f.Nom; }
            return "";
        }
        static void ExigerPlace(Jeu jeu, string dossierJeu)
        {
            string autre = AutreMod(jeu, dossierJeu, true);
            if (autre != "") throw new Souci(string.Format("Another mod already uses {0} in the {1} folder. Nothing was changed.", autre, jeu.Nom));
        }
        static void ExigerDisque(Paquet p)
        {
            long besoin = p.Fichiers.Sum(f => long.Parse(Outils.Champ(f, "size"))) + 50000000;
            try { if (new DriveInfo(Path.GetPathRoot(Outils.Racine)).AvailableFreeSpace < besoin) throw new Souci(string.Format("{0} MB of free disk space are needed.", besoin / 1000000)); } catch (ArgumentException) { }
        }

        // Fichiers du jeu que le mod remplacera, et qui ne sont pas a nous : copie datee, rendue a la desinstallation.
        static void Sauvegarder(Jeu jeu, Etat etat, string dossierJeu, string dossierMod)
        {
            foreach (FichierDuJeu f in jeu.Poses.Where(x => x.CommeLePaquet))
            {
                string x = Path.Combine(dossierJeu, f.Nom), notre = Path.Combine(dossierMod, f.Nom);
                if (etat.Sauvegardes.ContainsKey(f.Nom) || !File.Exists(x) || !File.Exists(notre) || Outils.Empreinte(x) == Outils.Empreinte(notre)) continue;
                string copie = Path.Combine(Outils.Racine, jeu.Id, "backups", DateTime.Now.ToString("yyyyMMdd-HHmmss"), f.Nom); Outils.Copier(x, copie); etat.Sauvegardes[f.Nom] = copie;
            }
        }
        // Rend vrai si plus rien du mod n'est dans le dossier du jeu. Ne touche jamais au fichier d'un autre mod.
        public static bool RetirerDuJeu(Jeu jeu, Etat etat, string dossierJeu)
        {
            bool tout = true;
            foreach (FichierDuJeu f in jeu.Poses)
            {
                string x = Path.Combine(dossierJeu, f.Nom); if (!File.Exists(x)) continue;
                if (f.Marque != "" && !Outils.Contient(x, f.Marque)) { Outils.Dire(string.Format("{0} belongs to another mod: left in place.", f.Nom)); continue; }
                if (f.CommeLePaquet && !Notre(jeu, etat, f.Nom, x)) { Outils.Noter(f.Nom + ": not ours, left in place."); continue; }
                try
                {
                    File.SetAttributes(x, FileAttributes.Normal); File.Delete(x); object copie;
                    if (etat.Sauvegardes.TryGetValue(f.Nom, out copie) && File.Exists((string)copie)) { Outils.Copier((string)copie, x); Outils.Noter(f.Nom + ": original restored."); } else Outils.Noter(f.Nom + ": removed.");
                }
                catch (UnauthorizedAccessException) { tout = false; }
                catch (IOException e) { Outils.Noter(f.Nom + " : " + e.Message); tout = false; }
            }
            return tout;
        }
        static bool Notre(Jeu jeu, Etat etat, string nom, string fichier)
        {
            string e = null;
            foreach (string v in new[] { etat.Version, etat.Precedente }) { string n = v == "" ? "" : Path.Combine(Dossier(jeu, v), nom); if (n != "" && File.Exists(n) && Outils.Empreinte(n) == (e ?? (e = Outils.Empreinte(fichier)))) return true; }
            return false;
        }
        static void Elever(string arguments)
        {
            try { using (Process p = Process.Start(new ProcessStartInfo(System.Reflection.Assembly.GetEntryAssembly().Location, arguments) { Verb = "runas", UseShellExecute = true })) if (p != null) p.WaitForExit(); }
            catch (System.ComponentModel.Win32Exception) { }                            // refus du joueur : l'appelant regarde le resultat
        }

        // Un dossier vide peut rester : Epic ou Steam, ouvert depuis ce dossier, le tient occupe jusqu'a sa fermeture. Il ne gene ni la suppression ni une nouvelle installation.
        static bool Vide(string dossier) { return Directory.Exists(dossier) && Directory.GetFiles(dossier, "*", SearchOption.AllDirectories).Length == 0; }
        // Efface un dossier de notre racine, et seulement la.
        public static void Effacer(string dossier)
        {
            if (!Directory.Exists(dossier)) return;
            string r = Path.GetFullPath(Outils.Racine).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
            if (!Path.GetFullPath(dossier).StartsWith(r, StringComparison.OrdinalIgnoreCase)) throw new InvalidOperationException(dossier);
            foreach (string f in Directory.GetFiles(dossier, "*", SearchOption.AllDirectories)) File.SetAttributes(f, FileAttributes.Normal);
            for (int essai = 0; ; ++essai) try { Directory.Delete(dossier, true); return; } catch (IOException) { if (essai == 5) { if (!Vide(dossier)) throw; Outils.Noter("Empty folder still in use, left: " + dossier); return; } System.Threading.Thread.Sleep(300); }
        }
        static void EcrireChemin(Jeu jeu, string dossier, string exe)                   // evite au lanceur du mod de rechercher ou de demander le jeu
        {
            if (jeu.CheminFichier == "") return; string f = Path.Combine(dossier, jeu.CheminFichier);
            if (jeu.CheminCle == "") File.WriteAllText(f, Path.GetDirectoryName(exe)); else Reglages.Ecrire(f, jeu.CheminSection, jeu.CheminCle, exe);
        }
    }

    // Fichiers .ini : lus et ecrits octet pour octet, commentaires compris.
    static class Reglages
    {
        static readonly Regex Ligne = new Regex(@"^\s*([^;#=\[\s][^=]*?)\s*=(.*)$"), Section = new Regex(@"^\s*\[([^\]]+)\]");
        static Dictionary<string, string> Lire(string fichier)
        {
            var r = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase); string s = "";
            if (File.Exists(fichier)) foreach (string l in File.ReadAllLines(fichier, Outils.Octets)) { Match m = Section.Match(l); if (m.Success) { s = m.Groups[1].Value; continue; } m = Ligne.Match(l); if (m.Success) r[s + "|" + m.Groups[1].Value] = m.Groups[2].Value.Trim(); }
            return r;
        }
        // Le modele de la nouvelle version, avec les valeurs du joueur. Une valeur qu'il n'a jamais changee suit la nouvelle valeur d'origine.
        public static void Fusionner(string nouveau, string joueur, string ancienModele)
        {
            var siens = Lire(joueur); var origine = Lire(ancienModele); string s = ""; string[] l = File.ReadAllLines(nouveau, Outils.Octets);
            for (int i = 0; i < l.Length; ++i)
            {
                Match m = Section.Match(l[i]); if (m.Success) { s = m.Groups[1].Value; continue; }
                m = Ligne.Match(l[i]); if (!m.Success) continue;
                string cle = s + "|" + m.Groups[1].Value, v, o; if (!siens.TryGetValue(cle, out v)) continue;
                if (origine.TryGetValue(cle, out o) && o == v) continue;
                l[i] = m.Groups[1].Value + "=" + v;
            }
            // Reglages ajoutes par le mod lui-meme (case User des couleurs...) : absents des deux modeles, ils suivent le joueur.
            var ajouts = origine.Count == 0 ? new List<string>() : siens.Keys.Where(k => !origine.ContainsKey(k) && !Lire(nouveau).ContainsKey(k)).ToList();
            File.WriteAllText(nouveau, string.Join("\r\n", l) + "\r\n", Outils.Octets);
            foreach (string k in ajouts) { int c = k.IndexOf('|'); if (c > 0) Poser(nouveau, k.Substring(0, c), k.Substring(c + 1), siens[k]); }
        }
        public static void Ecrire(string fichier, string section, string cle, string valeur)
        {
            Poser(fichier, section, cle, Outils.Octets.GetString(System.Text.Encoding.Default.GetBytes(valeur)));      // Windows lit un .ini dans la page de code du PC
        }
        static void Poser(string fichier, string section, string cle, string octets)
        {
            var l = File.Exists(fichier) ? File.ReadAllLines(fichier, Outils.Octets).ToList() : new List<string>(); string s = ""; int fin = -1;
            for (int i = 0; i < l.Count; ++i)
            {
                Match m = Section.Match(l[i]); if (m.Success) { s = m.Groups[1].Value; if (s.Equals(section, StringComparison.OrdinalIgnoreCase)) fin = i + 1; continue; }
                if (!s.Equals(section, StringComparison.OrdinalIgnoreCase)) continue;
                m = Ligne.Match(l[i]); if (m.Success) { fin = i + 1; if (m.Groups[1].Value.Equals(cle, StringComparison.OrdinalIgnoreCase)) { l[i] = cle + "=" + octets; File.WriteAllText(fichier, string.Join("\r\n", l) + "\r\n", Outils.Octets); return; } }
            }
            if (fin < 0) { l.Add("[" + section + "]"); fin = l.Count; }
            l.Insert(fin, cle + "=" + octets); File.WriteAllText(fichier, string.Join("\r\n", l) + "\r\n", Outils.Octets);
        }
    }
}
